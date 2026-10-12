using System.Net;
using System.Text;
using System.Text.Json;
using SpQuest.Core.Learn;
using SpQuest.Core.Spec;

namespace SpQuest.Tests;

/// <summary>
/// 通信しない Learn。控え (SpecSnapshot) から「今の Learn」を組み立てて返す。
/// 何も変えなければ全ページが控えと同じ。Bump / Drop / Gone / Move / AddToc で変化を仕込む。
/// </summary>
public sealed class FakeLearn : ILearnClient
{
    private readonly SpecSnapshot _s;

    /// <summary>ms.date を新しくするページ。</summary>
    public Dictionary<string, string> Bumped { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>本文から消す語 (ページ → 語)。</summary>
    public Dictionary<string, HashSet<string>> Removed { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> GonePages { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Moved { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<(string Title, string Href)> ExtraToc { get; } = [];
    public HashSet<string> DroppedToc { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> ExtraCmdlets { get; } = [];
    public HashSet<string> DroppedCmdlets { get; } = new(StringComparer.OrdinalIgnoreCase);
    public int Calls;

    public FakeLearn(SpecSnapshot s) => _s = s;

    /// <summary>撮影用: いくつか変化を仕込んだ Learn。</summary>
    public static FakeLearn Changed(SpecSnapshot s)
    {
        var f = new FakeLearn(s);
        var limits = s.Facts.First(x => x.Id == "LIM-017").Url;
        f.Bumped[limits] = "2026-11-20";
        f.Removed[limits] = ["25 TB"];
        var sharing = s.Facts.First(x => x.Id == "SHR-024").Url;
        f.Bumped[sharing] = "2026-11-02";
        f.GonePages.Add(s.Pages.First(p => p.Source == "toc" && s.Facts.All(x => TocParser.Canonical(x.Url) != TocParser.Canonical(p.Url))).Url);
        f.ExtraToc.Add(("Manage SharePoint agents at scale", "manage-agents-at-scale"));
        f.ExtraCmdlets.Add("Set-SPOAgentPolicy");
        return f;
    }

    public Task<LearnResponse> GetAsync(string url, CancellationToken cancel)
    {
        Interlocked.Increment(ref Calls);
        var key = TocParser.Canonical(url);
        if (key == TocParser.Canonical(TocParser.SharePointToc)) return Task.FromResult(new LearnResponse(200, Toc(), null, url));
        if (key == TocParser.Canonical(TocParser.ModulePage)) return Task.FromResult(new LearnResponse(200, Module(), null, url));
        if (GonePages.Contains(key)) return Task.FromResult(LearnResponse.Failure("HTTP 404 Not Found", 404));
        var final = Moved.TryGetValue(key, out var m) ? m : _s.Pages.FirstOrDefault(p => TocParser.Canonical(p.Url) == key)?.Final is { Length: > 0 } fin ? fin : url;
        return Task.FromResult(new LearnResponse(200, Page(key), null, final));
    }

    private string Page(string key)
    {
        var page = _s.Pages.FirstOrDefault(p => TocParser.Canonical(p.Url) == key);
        var date = Bumped.TryGetValue(key, out var b) ? b
            : page?.MsDate is { Length: > 0 } d ? d
            : _s.Facts.FirstOrDefault(f => TocParser.Canonical(f.Url) == key)?.MsDate
              ?? _s.Ops.FirstOrDefault(o => TocParser.Canonical(o.Url) == key)?.MsDate ?? "2026-01-01";
        var removed = Removed.TryGetValue(key, out var r) ? r : [];
        var sb = new StringBuilder();
        sb.Append($"<html><head><title>{WebUtility.HtmlEncode(page?.Title ?? key)} | Microsoft Learn</title>");
        sb.Append($"<meta name=\"ms.date\" content=\"{date}T00:00:00Z\"></head><body><nav>menu 25 TB</nav><main><h1>{WebUtility.HtmlEncode(page?.Title ?? "")}</h1>");
        foreach (var f in _s.Facts.Where(f => TocParser.Canonical(f.Url) == key))
            foreach (var t in f.Tokens.Where(t => !removed.Contains(t)))
                sb.Append($"<p>... {WebUtility.HtmlEncode(t)} ...</p>");
        sb.Append("</main></body></html>");
        return sb.ToString();
    }

    private string Toc()
    {
        var items = _s.Pages.Where(p => p.Source == "toc" && !DroppedToc.Contains(TocParser.Canonical(p.Url)))
            .Select(p => (object)new { toc_title = p.Title, href = p.Url }).ToList();
        // 本物の目次には開けないページも載っている
        foreach (var u in _s.TocSkipped) items.Add(new { toc_title = "skipped", href = u });
        foreach (var (title, href) in ExtraToc) items.Add(new { toc_title = title, href });
        return JsonSerializer.Serialize(new { items = new[] { new { toc_title = "SharePoint and OneDrive", children = items } } });
    }

    private string Module()
    {
        var date = _s.Pages.FirstOrDefault(p => TocParser.Canonical(p.Url) == TocParser.Canonical(TocParser.ModulePage))?.MsDate
            ?? _s.Facts.FirstOrDefault(f => TocParser.Canonical(f.Url) == TocParser.Canonical(TocParser.ModulePage))?.MsDate ?? "2026-01-01";
        var sb = new StringBuilder($"<html><head><meta name=\"ms.date\" content=\"{date}T00:00:00Z\"></head><body><main><table>");
        foreach (var c in _s.Cmdlets.Where(c => !DroppedCmdlets.Contains(c.Name)).Select(c => c.Name).Concat(ExtraCmdlets))
            sb.Append($"<tr><td><a href=\"{c.ToLowerInvariant()}?view=sharepoint-ps\" data-linktype=\"relative-path\">{c}</a></td><td>desc</td></tr>");
        sb.Append("</table>");
        // モジュールのページを出典にした事実もある (照合語を本文に入れる)
        foreach (var f in _s.Facts.Where(f => TocParser.Canonical(f.Url) == TocParser.Canonical(TocParser.ModulePage)))
            foreach (var t in f.Tokens) sb.Append($"<p>{WebUtility.HtmlEncode(t)}</p>");
        sb.Append("</main></body></html>");
        return sb.ToString();
    }
}
