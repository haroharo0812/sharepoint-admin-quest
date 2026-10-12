using SpQuest.App.Engine;
using SpQuest.Core.Kit;
using SpQuest.Core.Learn;
using SpQuest.Core.Spec;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Scenes;

/// <summary>最後に報告された進み具合だけを持つ (描画のたびに読む)。</summary>
public sealed class LatestProgress : IProgress<RefreshProgress>
{
    private RefreshProgress _last = new(0, 1, "");
    private readonly Lock _lock = new();

    public void Report(RefreshProgress value)
    {
        lock (_lock) _last = value;
    }

    public RefreshProgress Last
    {
        get
        {
            lock (_lock) return _last;
        }
    }
}

/// <summary>
/// Learn 更新センター。事前に確かめた仕様 (控え) を、今の Microsoft Learn と照らし合わせる。
/// 1: 出典ページだけ確認 / 2: 目次の全ページも確認。目次 (toc.json) とコマンドレット一覧の増減も出す。
/// 値は自動では書き換えない。抜粋を見て「確認済み」(R) か「書き換え」(E) を選ぶ。W でレポートを書き出す。
/// </summary>
public sealed class UpdateScene : Scene
{
    public static readonly string[] Tabs = ["概要", "ページ", "事実", "目次の差分", "コマンドの差分"];

    private readonly Func<Scene> _back;
    private readonly int[] _sel = new int[Tabs.Length];
    private Task<RefreshSummary>? _task;
    private CancellationTokenSource? _cancel;
    private readonly LatestProgress _progress = new();
    private string _status;

    public int Tab { get; set; }

    /// <summary>ページ・事実タブで「要確認だけ」を出すか。</summary>
    public bool OnlyAttention { get; set; } = true;

    public RefreshSummary? LastSummary { get; private set; }

    public UpdateScene(Game game, Func<Scene> back) : base(game)
    {
        _back = back;
        _status = game.Spec.Store.State.LastRun is null
            ? "まだ確認していません。1 で出典ページ (約 200)、2 で目次の全ページ (約 450) を Learn から取り直します。"
            : "1 出典だけ確認  2 全部確認  W レポートを書き出す";
    }

    public bool Running => _task is { IsCompleted: false };

    /*================================================================ 確認の実行 */

    public void Start(RefreshMode mode)
    {
        if (Running) return;
        _cancel = new CancellationTokenSource();
        var client = Game.LearnClientFactory();
        var runner = new RefreshRunner(client, Game.Spec);
        _status = mode == RefreshMode.All ? "目次の全ページを確認中… (Esc で中止)" : "出典ページを確認中… (Esc で中止)";
        var token = _cancel.Token;
        _task = Task.Run(async () =>
        {
            try
            {
                return await runner.RunAsync(mode, _progress, token).ConfigureAwait(false);
            }
            finally
            {
                (client as IDisposable)?.Dispose();
            }
        }, token);
        Game.Sfx.Play(Sound.Confirm);
    }

    /// <summary>終わった確認の結果を受け取る (Update から呼ぶ)。</summary>
    public void Collect()
    {
        if (_task is null || !_task.IsCompleted) return;
        var t = _task;
        _task = null;
        if (t.IsCanceled || t.Exception?.InnerException is OperationCanceledException)
        {
            _status = "中止しました (それまでの結果は保存していません)";
            return;
        }
        if (t.IsFaulted)
        {
            _status = "確認に失敗しました: " + t.Exception?.InnerException?.Message;
            Game.Sfx.Play(Sound.Wrong);
            return;
        }
        LastSummary = t.Result;
        var s = t.Result;
        _status = $"確認しました ({s.Seconds:0} 秒): ページ {s.Pages} のうち更新 {s.Updated}・移動 {s.Moved}・無くなった {s.Gone}・失敗 {s.Failed}。要確認の事実 {s.FactsAttention} 件";
        Game.Sfx.Play(s.FactsAttention + s.Updated + s.TocAdded > 0 ? Sound.Clear : Sound.Correct);
        Tab = s.FactsAttention > 0 ? 2 : s.Updated + s.Moved + s.Gone > 0 ? 1 : 0;
    }

    /// <summary>テスト・自動撮影用: 終わるまで待って結果を受け取る。</summary>
    public void WaitForCompletion(TimeSpan timeout)
    {
        _task?.Wait(timeout);
        Collect();
    }

    public override void Update(double dt)
    {
        base.Update(dt);
        Collect();
    }

    public IReadOnlyList<string> WriteReport()
    {
        if (Game.Headless)
        {
            _status = "この画面ではファイルを書きません (自動撮影・テスト中)";
            return [];
        }
        try
        {
            var files = UpdateReport.Write(Path.Combine(Game.KitDir, "更新レポート"), Game.Spec);
            _status = "書き出しました: " + files[0];
            Game.OpenUrl(files[0]);
            return files;
        }
        catch (Exception ex)
        {
            _status = "書き出せませんでした: " + ex.Message;
            return [];
        }
    }

    /*================================================================ 一覧 */

    public List<WatchedPage> Pages()
    {
        var v = Game.Spec;
        return v.WatchList(RefreshMode.All)
            .Where(p => !OnlyAttention || v.PageState(p.Url) is PageStatus.Updated or PageStatus.Moved or PageStatus.Gone or PageStatus.Failed)
            .OrderBy(p => Order(v.PageState(p.Url))).ThenBy(p => p.Path).ThenBy(p => p.Url).ToList();
    }

    private static int Order(PageStatus s) => s switch
    {
        PageStatus.Gone => 0,
        PageStatus.Moved => 1,
        PageStatus.Updated => 2,
        PageStatus.Failed => 3,
        PageStatus.Same => 4,
        _ => 5,
    };

    public List<SpecFact> FactItems()
    {
        var v = Game.Spec;
        return v.Facts.Where(f => !OnlyAttention || SpecView.NeedsAttention(v.Status(f)) || v.Status(f) == FactStatus.Reviewed)
            .OrderBy(f => v.Status(f) == FactStatus.Reviewed ? 1 : 0).ThenBy(f => f.Id).ToList();
    }

    private List<WatchedPage> DiffItems(CatalogDiff? d) => d is null ? [] : [.. d.Added, .. d.Removed];

    private int Count => Tab switch
    {
        1 => Pages().Count,
        2 => FactItems().Count,
        3 => DiffItems(Game.Spec.Store.State.Toc).Count,
        4 => DiffItems(Game.Spec.Store.State.Cmdlets).Count,
        _ => 0,
    };

    public int Selected => _sel[Tab];

    public void Select(int i) => _sel[Tab] = Math.Clamp(i, 0, Math.Max(0, Count - 1));

    public static int PageColor(PageStatus s) => s switch
    {
        PageStatus.Same => Green,
        PageStatus.Updated => Orange,
        PageStatus.Moved or PageStatus.Gone or PageStatus.Failed => Red,
        _ => Silver,
    };

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        var st = Game.Spec.Store.State;
        Ui.Hud(c, "Learn 更新センター", st.LastRun is { } r ? $"最後の確認 {r:yyyy-MM-dd HH:mm}" : "まだ確認していません", Yellow);
        ListPane.Tabs(c, Tabs, Tab);
        if (Tab is 1 or 2) c.Text(OnlyAttention ? "要確認だけ (F)" : "全部 (F)", 300, 17, OnlyAttention ? Orange : Silver, FontSize.Small);
        switch (Tab)
        {
            case 1: DrawPages(c); break;
            case 2: DrawFacts(c); break;
            case 3: DrawDiff(c, st.Toc, "目次 (toc.json)"); break;
            case 4: DrawDiff(c, st.Cmdlets, "コマンドレット一覧"); break;
            default: DrawSummary(c); break;
        }
        c.Window(2, 172, 380, 42, Navy, Yellow);
        ListPane.Paragraph(c, _status, 10, 177, 362, 2, White);
        c.Text(Help(), 10, 200, Slate, FontSize.Small);
    }

    private string Help() => Tab switch
    {
        1 => "↑↓ 選ぶ  A この版を基準にする  Enter 開く  F 絞り込み  Esc もどる",
        2 => "↑↓ 選ぶ  R 確認済み  E 値を書き換え  Enter 開く  F 絞り込み",
        3 => "↑↓ 選ぶ  A 見張りに追加  D 見張りから外す  Enter 開く",
        4 => "↑↓ 選ぶ  Enter リファレンスを開く  (増えたものは書庫に載っていない)",
        _ => "1 出典だけ確認  2 全部確認  W レポート  ←→ タブ  Esc もどる",
    };

    private void DrawSummary(PixelCanvas c)
    {
        var v = Game.Spec;
        var s = v.Snapshot;
        c.Window(2, 30, 380, 140, Black, Yellow);
        c.Text($"控え: {s.Baseline} に Microsoft Learn (英語版) で確かめた仕様", 10, 36, White, FontSize.Small);
        c.Text($"事実 {s.Facts.Count}・運用作業 {s.Ops.Count}・見張るページ {s.Pages.Count} (目次 {s.Pages.Count(p => p.Source == "toc")})・コマンドレット {s.Cmdlets.Count}", 10, 48, Silver, FontSize.Small);
        c.Text($"出典ページ {v.WatchList(RefreshMode.Sources).Count}・全部 {v.WatchList(RefreshMode.All).Count}", 10, 60, Silver, FontSize.Small);

        if (Running)
        {
            var p = _progress.Last;
            c.Text("確認中…", 10, 80, Yellow);
            c.Bar(10, 96, 360, 8, p.Total == 0 ? 0 : p.Done / (double)p.Total, Yellow);
            c.Text($"{p.Done} / {p.Total}", 10, 108, White, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(p.Current, 300, FontSize.Small), 70, 108, Silver, FontSize.Small);
            for (var i = 0; i < 6; i++)
                c.Sprite("file", 20 + ((int)(Time * 60) + i * 60) % 340, 128, 1);
            return;
        }

        (FactStatus S, int Color)[] rows =
        [
            (FactStatus.Ok, Green), (FactStatus.PageUpdated, Orange), (FactStatus.TokenMissing, Red),
            (FactStatus.PageProblem, Red), (FactStatus.Reviewed, Sky), (FactStatus.NotChecked, Slate),
        ];
        var total = Math.Max(1, s.Facts.Count);
        for (var i = 0; i < rows.Length; i++)
        {
            var n = v.Count(rows[i].S);
            var y = 76 + i * 12;
            c.Text(SpecView.StatusText(rows[i].S), 10, y, rows[i].Color, FontSize.Small);
            c.Bar(100, y + 2, 200, 6, n / (double)total, rows[i].Color, Black);
            c.Text($"{n}", 306, y, White, FontSize.Small);
        }
        var st = v.Store.State;
        var toc = st.Toc;
        var cm = st.Cmdlets;
        c.Text(toc is null ? "目次: 未確認" : toc.Error.Length > 0 ? "目次: " + toc.Error : $"目次: 今 {toc.Total} 件・増 {toc.Added.Count}・減 {toc.Removed.Count}", 10, 152, toc is { Added.Count: > 0 } or { Removed.Count: > 0 } ? Orange : Silver, FontSize.Small);
        c.Text(cm is null ? "コマンドレット: 未確認" : cm.Error.Length > 0 ? "コマンド: " + PixelCanvas.Ellipsis(cm.Error, 140, FontSize.Small) : $"コマンドレット: 今 {cm.Total}・増 {cm.Added.Count}・減 {cm.Removed.Count}", 190, 152, cm is { Added.Count: > 0 } or { Removed.Count: > 0 } ? Orange : Silver, FontSize.Small);
        c.Sprite("robot", 336, 70 + Bob(), 2, false, "6c51");
    }

    private int Bob() => (int)(Math.Sin(Time * 3) * 1.5);

    private void DrawPages(PixelCanvas c)
    {
        var v = Game.Spec;
        var pages = Pages();
        ListPane.Draw(c, 2, 30, 170, 11, pages.Select(p => (Title(p), PageColor(v.PageState(p.Url)))).ToList(), Selected, Yellow);
        c.Window(174, 30, 208, 140, Black, Yellow);
        if (pages.Count == 0)
        {
            c.Text(v.Store.State.LastRun is null ? "まだ確認していません" : "変化のあったページはありません", 182, 40, Silver, FontSize.Small);
            return;
        }
        var p = pages[Math.Min(Selected, pages.Count - 1)];
        var state = v.PageState(p.Url);
        var chk = v.Check(p.Url);
        ListPane.Paragraph(c, chk?.Title is { Length: > 0 } t ? t : p.Title, 180, 34, 196, 2, Yellow);
        c.Label(UpdateReport.PageText(state), 180, 58, Black, PageColor(state));
        c.Text(p.Source switch { "toc" => "目次", "cmdlet" => "コマンド", "extra" => "追加", _ => "出典" }, 240, 58, Silver, FontSize.Small);
        ListPane.Paragraph(c, p.Path.Length > 0 ? p.Path : p.Url.Replace("https://learn.microsoft.com/en-us/", ""), 180, 72, 196, 2, Slate);
        c.Text($"基準 {v.BaselineMsDate(p.Url)}", 180, 96, White, FontSize.Small);
        c.Text($"今   {chk?.MsDate ?? "-"}", 180, 106, state == PageStatus.Updated ? Orange : White, FontSize.Small);
        if (state == PageStatus.Moved) ListPane.Paragraph(c, "転送先 " + (chk?.FinalUrl ?? "").Replace("https://learn.microsoft.com/en-us/", ""), 180, 118, 196, 2, Red);
        if (chk is { Error.Length: > 0 }) ListPane.Paragraph(c, chk.Error, 180, 118, 196, 2, Red);
        var facts = v.Facts.Where(f => TocParser.Canonical(f.Url) == TocParser.Canonical(p.Url)).ToList();
        c.Text($"このページの事実 {facts.Count} 件 (要確認 {facts.Count(f => SpecView.NeedsAttention(v.Status(f)))})", 180, 140, facts.Count > 0 ? Green : Slate, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(string.Join(" ", facts.Take(6).Select(f => f.Id)), 196, FontSize.Small), 180, 152, Silver, FontSize.Small);
    }

    private static string Title(WatchedPage p) => p.Title.Length > 0 ? p.Title.Replace(" - SharePoint in Microsoft 365", "") : p.Url.Split('/').Last();

    private void DrawFacts(PixelCanvas c)
    {
        var v = Game.Spec;
        var facts = FactItems();
        ListPane.Draw(c, 2, 30, 150, 11, facts.Select(f => ($"{f.Id} {f.Topic}", LibraryScene.StatusColor(v.Status(f)))).ToList(), Selected, Yellow);
        c.Window(154, 30, 228, 140, Black, Yellow);
        if (facts.Count == 0)
        {
            c.Text(v.Store.State.LastRun is null ? "まだ確認していません" : "要確認の事実はありません", 162, 40, Silver, FontSize.Small);
            return;
        }
        var f = facts[Math.Min(Selected, facts.Count - 1)];
        var st = v.Status(f);
        c.Text(PixelCanvas.Ellipsis(f.Topic, 214, FontSize.Small), 160, 34, Yellow, FontSize.Small);
        c.Label(SpecView.StatusText(st), 160, 46, Black, LibraryScene.StatusColor(st));
        var y = 60 + 10 * ListPane.Paragraph(c, v.Value(f), 160, 60, 216, 3, White);
        var chk = v.FactResult(f);
        if (chk is { Missing.Count: > 0 })
        {
            c.Text(PixelCanvas.Ellipsis("無い語: " + string.Join(" / ", chk.Missing), 214, FontSize.Small), 160, y + 2, Red, FontSize.Small);
            y += 12;
        }
        var page = v.Check(f.Url);
        c.Text($"ms.date {v.BaselineMsDate(f.Url)} → {page?.MsDate ?? "-"}", 160, y + 2, Sky, FontSize.Small);
        y += 14;
        // 取り直した本文の抜粋 (照合語が見つかったあたり。どれも無ければ本文の冒頭)
        var hits = v.Hits(f);
        var excerpt = hits.FirstOrDefault(h => h.Found)?.Excerpt;
        if (excerpt is null)
        {
            var text = v.Store.PageText(TocParser.Canonical(f.Url));
            excerpt = text is null ? "(本文の控えなし)" : TokenMatcher.Excerpt(TokenMatcher.Normalize(text), 0, 0, 150);
        }
        c.Text("今の本文:", 160, y, Lavender, FontSize.Small);
        ListPane.Paragraph(c, excerpt, 160, y + 10, 216, Math.Max(1, (166 - y - 10) / 10), Silver);
    }

    private void DrawDiff(PixelCanvas c, CatalogDiff? d, string name)
    {
        var items = DiffItems(d);
        var added = d?.Added.Count ?? 0;
        ListPane.Draw(c, 2, 30, 200, 11, items.Select((p, i) => ((i < added ? "+ " : "- ") + p.Title, i < added ? Orange : Red)).ToList(), Selected, Yellow);
        c.Window(204, 30, 178, 140, Black, Yellow);
        if (d is null)
        {
            c.Text($"{name}: まだ確認していません", 210, 40, Silver, FontSize.Small);
            return;
        }
        c.Text($"今 {d.Total} 件", 210, 36, White, FontSize.Small);
        c.Text($"増えた {d.Added.Count}  消えた {d.Removed.Count}", 210, 48, Orange, FontSize.Small);
        if (d.Error.Length > 0) ListPane.Paragraph(c, d.Error, 210, 62, 166, 3, Red);
        if (items.Count == 0)
        {
            c.Text("控えと同じです", 210, 96, Green, FontSize.Small);
            return;
        }
        var p = items[Math.Min(Selected, items.Count - 1)];
        var isAdded = Selected < added;
        c.Label(isAdded ? "増えた" : "消えた", 210, 92, Black, isAdded ? Orange : Red);
        ListPane.Paragraph(c, p.Title, 210, 106, 166, 2, Yellow);
        ListPane.Paragraph(c, p.Path.Length > 0 ? p.Path : p.Url.Replace("https://learn.microsoft.com/en-us/", ""), 210, 128, 166, 3, Slate);
        var watched = Game.Spec.Store.Review.ExtraPages.Any(x => TocParser.Canonical(x.Url) == TocParser.Canonical(p.Url));
        var dropped = Game.Spec.Store.Review.DroppedPages.Contains(TocParser.Canonical(p.Url), StringComparer.OrdinalIgnoreCase);
        if (watched) c.Text("見張りに追加済み", 210, 160, Green, FontSize.Small);
        if (dropped) c.Text("見張りから外し済み", 210, 160, Silver, FontSize.Small);
    }

    /*================================================================ 操作 */

    public override void Key(Keys key)
    {
        if (Running)
        {
            if (key == Keys.Escape) _cancel?.Cancel();
            return;
        }
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Up:
                Select(Selected - 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                Select(Selected + 1);
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.PageUp:
                Select(Selected - 10);
                break;
            case Keys.PageDown:
                Select(Selected + 10);
                break;
            case Keys.D1 or Keys.NumPad1:
                Start(RefreshMode.Sources);
                break;
            case Keys.D2 or Keys.NumPad2:
                Start(RefreshMode.All);
                break;
            case Keys.W:
                WriteReport();
                break;
            case Keys.F:
                OnlyAttention = !OnlyAttention;
                _sel[Tab] = 0;
                break;
            case Keys.Enter:
                if (CurrentUrl() is { } url) Game.OpenUrl(url);
                break;
            case Keys.A:
                Accept();
                break;
            case Keys.D:
                Drop();
                break;
            case Keys.R:
                Review();
                break;
            case Keys.E:
                EditFact();
                break;
            case Keys.Escape:
            case Keys.Back:
                Game.Go(_back());
                break;
        }
    }

    private string? CurrentUrl() => Tab switch
    {
        1 => Pages() is { Count: > 0 } p ? p[Math.Min(Selected, p.Count - 1)].Url : null,
        2 => FactItems() is { Count: > 0 } f ? f[Math.Min(Selected, f.Count - 1)].Url : null,
        3 => DiffItems(Game.Spec.Store.State.Toc) is { Count: > 0 } d ? d[Math.Min(Selected, d.Count - 1)].Url : null,
        4 => DiffItems(Game.Spec.Store.State.Cmdlets) is { Count: > 0 } d ? d[Math.Min(Selected, d.Count - 1)].Url : null,
        _ => null,
    };

    /// <summary>ページタブ: 今の ms.date を基準にする / 目次の差分: 増えたページを見張りに足す。</summary>
    public void Accept()
    {
        if (Tab == 1 && Pages() is { Count: > 0 } pages)
        {
            var p = pages[Math.Min(Selected, pages.Count - 1)];
            Game.Spec.AcceptPage(p.Url);
            _status = "このページの今の ms.date を基準にしました";
            Game.Sfx.Play(Sound.Confirm);
        }
        else if (Tab == 3 && Game.Spec.Store.State.Toc is { } d && Selected < d.Added.Count)
        {
            Game.Spec.Watch(d.Added[Selected]);
            _status = "見張るページに追加しました (次の「全部確認」から取り直します)";
            Game.Sfx.Play(Sound.Confirm);
        }
    }

    public void Drop()
    {
        if (Tab == 3 && Game.Spec.Store.State.Toc is { } d && DiffItems(d) is { Count: > 0 } items)
        {
            Game.Spec.Drop(items[Math.Min(Selected, items.Count - 1)].Url);
            _status = "このページを見張りから外しました";
            Game.Sfx.Play(Sound.Select);
        }
    }

    private SpecFact? CurrentFact() => Tab == 2 && FactItems() is { Count: > 0 } f ? f[Math.Min(Selected, f.Count - 1)] : null;

    public void Review()
    {
        if (CurrentFact() is not { } f) return;
        Game.Spec.MarkReviewed(f);
        _status = $"{f.Id} を確認済みにしました";
        Game.Sfx.Play(Sound.Confirm);
    }

    public void EditFact()
    {
        if (CurrentFact() is not { } f) return;
        var value = Game.Prompt($"{f.Id} {f.Topic} の値 (控え: {f.Value})", Game.Spec.Value(f));
        if (value is null) return;
        var note = Game.Prompt("書き換えた理由・確かめたページの記述 (更新レポートに載ります)", "") ?? "";
        Game.Spec.Edit(f, value.Trim(), Game.Spec.Detail(f), note.Trim());
        _status = $"{f.Id} を書き換えました (控えは残っていて、仕様書庫の X で戻せます)";
        Game.Sfx.Play(Sound.Correct);
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right)
        {
            Game.Go(_back());
            return;
        }
        var t = ListPane.TabHit(Tabs, x, y);
        if (t >= 0)
        {
            Tab = t;
            return;
        }
        var w = Tab switch { 1 => 170, 2 => 150, _ => 200 };
        var row = ListPane.Hit(x, y, 2, 30, w, 11, Selected, Count);
        if (row >= 0) Select(row);
    }

    public override void Leave()
    {
        _cancel?.Cancel();
    }
}
