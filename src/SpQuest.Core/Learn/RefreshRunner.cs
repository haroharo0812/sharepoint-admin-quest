using System.Diagnostics;
using SpQuest.Core.Spec;

namespace SpQuest.Core.Learn;

/// <summary>進み具合 (画面に出す)。</summary>
public sealed record RefreshProgress(int Done, int Total, string Current);

/// <summary>1 回の確認のまとめ。</summary>
public sealed record RefreshSummary(
    int Pages, int Same, int Updated, int Moved, int Gone, int Failed,
    int FactsOk, int FactsAttention, int TocAdded, int TocRemoved, int CmdletsAdded, int CmdletsRemoved, double Seconds);

/// <summary>
/// Microsoft Learn を取り直して、控えと比べる。
/// 1) 目次 (toc.json) とコマンドレット一覧を取り、増えた・消えたページを出す
/// 2) 見張るページを同時 6 本で取り、ms.date を比べる (転送・404 も記録)
/// 3) 事実ごとに照合語が本文に残っているかを調べる
/// 値は自動で書き換えない (人が抜粋を読んで決める)。
/// </summary>
public sealed class RefreshRunner
{
    private readonly ILearnClient _client;
    private readonly SpecView _view;

    public int Parallel { get; init; } = 6;

    public RefreshRunner(ILearnClient client, SpecView view)
    {
        _client = client;
        _view = view;
    }

    public async Task<RefreshSummary> RunAsync(RefreshMode mode, IProgress<RefreshProgress>? progress, CancellationToken cancel)
    {
        var sw = Stopwatch.StartNew();
        var old = _view.Store.State;
        var state = new RefreshState
        {
            LastMode = mode.ToString(),
            // 今回取らないページの結果は残す (出典だけの確認で、目次の全ページの結果を消さない)
            Pages = new Dictionary<string, PageCheck>(old.Pages, StringComparer.OrdinalIgnoreCase),
            Facts = new Dictionary<string, FactCheck>(old.Facts),
            Toc = old.Toc,
            Cmdlets = old.Cmdlets,
        };

        progress?.Report(new RefreshProgress(0, 1, "目次を取得中"));
        state.Toc = await CheckTocAsync(cancel).ConfigureAwait(false);
        state.Cmdlets = await CheckCmdletsAsync(cancel).ConfigureAwait(false);

        var pages = _view.WatchList(mode);
        var done = 0;
        using var gate = new SemaphoreSlim(Math.Max(1, Parallel));
        var results = new System.Collections.Concurrent.ConcurrentDictionary<string, (PageCheck Check, string? Text)>(StringComparer.OrdinalIgnoreCase);
        var tasks = pages.Select(async p =>
        {
            await gate.WaitAsync(cancel).ConfigureAwait(false);
            try
            {
                results[p.Url] = await CheckPageAsync(p, cancel).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
                var n = Interlocked.Increment(ref done);
                progress?.Report(new RefreshProgress(n, pages.Count, p.Title));
            }
        }).ToList();
        await Task.WhenAll(tasks).ConfigureAwait(false);

        foreach (var (url, (check, text)) in results)
        {
            state.Pages[url] = check;
            if (text is not null) _view.Store.SavePageText(url, text);
        }

        // 事実ごとの照合
        foreach (var f in _view.Snapshot.Facts)
        {
            var key = TocParser.Canonical(f.Url);
            if (!results.TryGetValue(key, out var r)) continue;
            if (r.Text is null)
            {
                state.Facts.Remove(f.Id);
                continue;
            }
            var hits = TokenMatcher.Match(f.Tokens, r.Text);
            state.Facts[f.Id] = new FactCheck
            {
                Found = hits.Where(h => h.Found).Select(h => h.Token).ToList(),
                Missing = hits.Where(h => !h.Found).Select(h => h.Token).ToList(),
                Excerpt = hits.FirstOrDefault(h => h.Found)?.Excerpt ?? "",
                CheckedAt = r.Check.CheckedAt,
            };
        }

        state.LastRun = DateTime.Now;
        state.LastSeconds = sw.Elapsed.TotalSeconds;
        _view.Store.ReplaceState(state);
        return Summarize(state, pages, sw.Elapsed.TotalSeconds);
    }

    private RefreshSummary Summarize(RefreshState state, IReadOnlyList<WatchedPage> pages, double seconds)
    {
        int Count(PageStatus s) => pages.Count(p => _view.PageState(p.Url) == s);
        var facts = _view.Snapshot.Facts.Select(_view.Status).ToList();
        return new RefreshSummary(
            pages.Count, Count(PageStatus.Same), Count(PageStatus.Updated), Count(PageStatus.Moved), Count(PageStatus.Gone), Count(PageStatus.Failed),
            facts.Count(s => s == FactStatus.Ok), facts.Count(SpecView.NeedsAttention),
            state.Toc?.Added.Count ?? 0, state.Toc?.Removed.Count ?? 0, state.Cmdlets?.Added.Count ?? 0, state.Cmdlets?.Removed.Count ?? 0, seconds);
    }

    private async Task<(PageCheck, string?)> CheckPageAsync(WatchedPage p, CancellationToken cancel)
    {
        var baseline = _view.BaselineMsDate(p.Url);
        var check = new PageCheck { CheckedAt = DateTime.Now, BaselineMsDate = baseline, Title = p.Title };
        var res = await _client.GetAsync(p.Url, cancel).ConfigureAwait(false);
        if (!res.Ok)
        {
            check.Status = res.Status is 404 or 410 ? PageStatus.Gone : PageStatus.Failed;
            check.Error = res.Error ?? "";
            return (check, null);
        }
        var page = LearnHtml.Parse(res.Html);
        check.MsDate = page.MsDate ?? page.UpdatedAt ?? "";
        check.Title = page.Title ?? p.Title;
        check.FinalUrl = res.FinalUrl ?? p.Url;
        var expected = TocParser.Canonical(p.Final.Length > 0 ? p.Final : p.Url);
        if (res.FinalUrl is not null && TocParser.Canonical(res.FinalUrl) != expected)
            check.Status = PageStatus.Moved;
        else
            check.Status = string.CompareOrdinal(check.MsDate, baseline) > 0 ? PageStatus.Updated : PageStatus.Same;
        return (check, page.Text);
    }

    /// <summary>目次の今の全ページと、控え (目次から来たページ) を比べる。</summary>
    public async Task<CatalogDiff> CheckTocAsync(CancellationToken cancel)
    {
        var diff = new CatalogDiff { CheckedAt = DateTime.Now };
        var res = await _client.GetAsync(TocParser.SharePointToc, cancel).ConfigureAwait(false);
        if (!res.Ok)
        {
            diff.Error = res.Error ?? "目次を取得できませんでした";
            return diff;
        }
        IReadOnlyList<TocEntry> now;
        try
        {
            now = TocParser.Parse(res.Html!, TocParser.SharePointToc);
        }
        catch (Exception ex)
        {
            diff.Error = "目次を読めませんでした: " + ex.Message;
            return diff;
        }
        diff.Total = now.Count;
        var known = _view.Snapshot.Pages.Where(p => p.Source == "toc").Select(p => TocParser.Canonical(p.Url))
            .Concat(_view.Store.Review.ExtraPages.Select(p => TocParser.Canonical(p.Url)))
            .Concat(_view.Snapshot.TocSkipped.Select(TocParser.Canonical))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var current = now.Select(e => TocParser.Canonical(e.Url)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var e in now.Where(e => !known.Contains(TocParser.Canonical(e.Url))))
            diff.Added.Add(new WatchedPage { Url = TocParser.Canonical(e.Url), Title = e.Title, Path = e.Path, Source = "toc" });
        foreach (var p in _view.Snapshot.Pages.Where(p => p.Source == "toc" && !current.Contains(TocParser.Canonical(p.Url))))
            diff.Removed.Add(p);
        return diff;
    }

    /// <summary>モジュールのページのコマンドレット一覧と控えを比べる。</summary>
    public async Task<CatalogDiff> CheckCmdletsAsync(CancellationToken cancel)
    {
        var diff = new CatalogDiff { CheckedAt = DateTime.Now };
        var res = await _client.GetAsync(TocParser.ModulePage, cancel).ConfigureAwait(false);
        if (!res.Ok)
        {
            diff.Error = res.Error ?? "コマンドレット一覧を取得できませんでした";
            return diff;
        }
        var now = TocParser.ParseModule(res.Html!);
        if (now.Count == 0)
        {
            diff.Error = "コマンドレット一覧の表が見つかりませんでした (ページの作りが変わった可能性)";
            return diff;
        }
        diff.Total = now.Count;
        var known = _view.Snapshot.Cmdlets.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var current = now.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, url) in now.Where(c => !known.Contains(c.Name)))
            diff.Added.Add(new WatchedPage { Url = url, Title = name, Source = "cmdlet" });
        foreach (var c in _view.Snapshot.Cmdlets.Where(c => !current.Contains(c.Name)))
            diff.Removed.Add(new WatchedPage { Url = c.Url, Title = c.Name, Source = "cmdlet" });
        return diff;
    }
}
