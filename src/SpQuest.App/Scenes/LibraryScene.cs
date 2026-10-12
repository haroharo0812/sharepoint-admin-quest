using SpQuest.App.Engine;
using SpQuest.Core.Spec;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Scenes;

/// <summary>
/// 仕様書庫。事前に Microsoft Learn で確かめた事実を分野ごとに読む。
/// 更新センターで照らし合わせた結果 (一致・ページ更新あり・語が見当たらない) を色で出し、
/// 確かめたら「確認済み」にする・値を書き換える (控えは残る) ことができる。
/// 「コマンド」タブは SharePoint Online 管理シェルの全コマンドレット、「引数」タブは Set-SPOTenant / Set-SPOSite の全パラメーター。
/// </summary>
public sealed class LibraryScene : Scene
{
    public static readonly string[] Filters = ["全部", "要確認だけ", "書き換え済み"];

    private readonly Func<Scene> _back;
    private readonly string[] _tabs;
    private readonly int[] _sel;
    private string _status;

    public int Tab { get; set; }
    public int Filter { get; set; }

    public LibraryScene(Game game, Func<Scene> back, string? focusFactId = null) : base(game)
    {
        _back = back;
        var areas = game.Spec.Snapshot.Areas;
        _tabs = [.. areas.Select(a => Short(a.Key)), "コマンド", "引数"];
        _sel = new int[_tabs.Length];
        _status = "←→ 分野  ↑↓ 選ぶ  F 絞り込み  Enter 開く  R 確認済み  E 書き換え";
        if (focusFactId is not null && game.Spec.Snapshot.Fact(focusFactId) is { } f)
        {
            Tab = Math.Max(0, areas.FindIndex(a => a.Key == f.Area));
            _sel[Tab] = Math.Max(0, Facts().FindIndex(x => x.Id == f.Id));
        }
    }

    public static string Short(string area) => area switch
    {
        "limits" => "制限",
        "sites" => "サイト",
        "sharing" => "共有",
        "security" => "統制",
        "content" => "リスト",
        "ops" => "運用",
        _ => area,
    };

    private int AreaCount => Game.Spec.Snapshot.Areas.Count;
    public bool IsCmdletTab => Tab == AreaCount;
    public bool IsParamTab => Tab == AreaCount + 1;

    /// <summary>今のタブの事実 (絞り込み後)。</summary>
    public List<SpecFact> Facts()
    {
        if (Tab >= AreaCount) return [];
        var key = Game.Spec.Snapshot.Areas[Tab].Key;
        return Game.Spec.Facts.Where(f => f.Area == key).Where(f => Filter switch
        {
            1 => SpecView.NeedsAttention(Game.Spec.Status(f)),
            2 => Game.Spec.Edited(f),
            _ => true,
        }).ToList();
    }

    private List<(string Name, string Url, string Note, bool Known)> Params()
    {
        var s = Game.Spec.Snapshot;
        var text = string.Join("\n", s.Facts.Select(f => f.Value + f.Detail).Concat(s.Ops.Select(o => o.Ps)));
        return
        [
            .. s.TenantParams.Select(p => ("Set-SPOTenant -" + p, "https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-spotenant", "", text.Contains(p, StringComparison.Ordinal))),
            .. s.SiteParams.Select(p => ("Set-SPOSite -" + p, "https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-sposite", "", text.Contains(p, StringComparison.Ordinal))),
        ];
    }

    private int Count => IsCmdletTab ? Game.Spec.Snapshot.Cmdlets.Count : IsParamTab ? Params().Count : Facts().Count;

    public int Selected => _sel[Tab];

    public void Select(int i) => _sel[Tab] = Math.Clamp(i, 0, Math.Max(0, Count - 1));

    public SpecFact? Current => Facts() is { Count: > 0 } l ? l[Math.Min(Selected, l.Count - 1)] : null;

    public static int StatusColor(FactStatus s) => s switch
    {
        FactStatus.Ok => Green,
        FactStatus.Reviewed => Sky,
        FactStatus.PageUpdated => Orange,
        FactStatus.TokenMissing or FactStatus.PageProblem => Red,
        _ => White,
    };

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        var spec = Game.Spec;
        var attention = spec.Facts.Count(f => SpecView.NeedsAttention(spec.Status(f)));
        Ui.Hud(c, "仕様書庫 (Microsoft Learn で確かめた事実)", $"{spec.Facts.Count} 件  要確認 {attention}", Green);
        ListPane.Tabs(c, _tabs, Tab);
        c.Text(Filters[Filter], 384 - 6 - PixelCanvas.Measure(Filters[Filter], FontSize.Small), 17, Filter == 0 ? Silver : Orange, FontSize.Small);

        if (IsCmdletTab) DrawCmdlets(c);
        else if (IsParamTab) DrawParams(c);
        else DrawFacts(c);
    }

    private void DrawFacts(PixelCanvas c)
    {
        var spec = Game.Spec;
        var facts = Facts();
        ListPane.Draw(c, 2, 30, 150, 10, facts.Select(f => ($"{f.Id} {f.Topic}", StatusColor(spec.Status(f)))).ToList(), Selected);
        c.Window(154, 30, 228, 118, Black, Green);
        c.Window(2, 150, 380, 64, Navy, Green);
        if (Current is not { } f)
        {
            c.Text("この絞り込みに当たる事実はありません", 162, 40, Silver, FontSize.Small);
            c.Text(_status, 10, 200, Silver, FontSize.Small);
            return;
        }
        var st = spec.Status(f);
        c.Text(PixelCanvas.Ellipsis(f.Topic, 214, FontSize.Small), 160, 34, Yellow, FontSize.Small);
        var badge = SpecView.StatusText(st) + (spec.Edited(f) ? " ・書き換え済み" : "");
        c.Label(badge, 160, 47, Black, StatusColor(st) == White ? Silver : StatusColor(st));
        c.Text(PixelCanvas.Ellipsis(f.Group, 206 - PixelCanvas.Measure(badge, FontSize.Small), FontSize.Small), 170 + PixelCanvas.Measure(badge, FontSize.Small), 47, Lavender, FontSize.Small);
        var n = ListPane.Paragraph(c, spec.Value(f), 160, 60, 216, 5, White);
        var y = 62 + n * 10;
        c.Text("照合語: " + PixelCanvas.Ellipsis(string.Join(" / ", f.Tokens), 170, FontSize.Small), 160, y, Lavender, FontSize.Small);
        var check = spec.FactResult(f);
        if (check is { Missing.Count: > 0 })
            c.Text(PixelCanvas.Ellipsis("無い語: " + string.Join(" / ", check.Missing), 214, FontSize.Small), 160, y + 10, Red, FontSize.Small);
        var page = spec.Check(f.Url);
        var dateLine = $"ms.date {spec.BaselineMsDate(f.Url)}" + (page is { MsDate.Length: > 0 } && page.MsDate != spec.BaselineMsDate(f.Url) ? $" → 今 {page.MsDate}" : "");
        c.Text(dateLine, 160, 124, page is null ? Silver : Sky, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(f.Url.Replace("https://learn.microsoft.com/en-us/", ""), 214, FontSize.Small), 160, 135, Slate, FontSize.Small);

        var detail = spec.Detail(f);
        ListPane.Paragraph(c, detail.Length > 0 ? detail : "(補足なし)", 10, 155, 362, 4, detail.Length > 0 ? Silver : Slate);
        c.Text(_status, 10, 200, Slate, FontSize.Small);
    }

    private void DrawCmdlets(PixelCanvas c)
    {
        var list = Game.Spec.Snapshot.Cmdlets;
        ListPane.Draw(c, 2, 30, 150, 10, list.Select(k => (k.Name, k.Used ? Green : White)).ToList(), Selected);
        c.Window(154, 30, 228, 118, Black, Lavender);
        c.Window(2, 150, 380, 64, Navy, Lavender);
        if (list.Count == 0) return;
        var k = list[Math.Min(Selected, list.Count - 1)];
        c.Text(k.Name, 160, 34, Yellow, FontSize.Small);
        c.Label(k.Group, 160, 47, Black, Lavender);
        var ops = Game.Spec.Snapshot.Ops.Where(o => o.Ps.Contains(k.Name, StringComparison.OrdinalIgnoreCase)).ToList();
        c.Text(ops.Count > 0 ? "この中の運用作業で使う:" : "この中の運用作業では使っていない", 160, 62, ops.Count > 0 ? Green : Silver, FontSize.Small);
        for (var i = 0; i < ops.Count && i < 5; i++)
            c.Text(PixelCanvas.Ellipsis($"{ops[i].Id} {ops[i].Task}", 214, FontSize.Small), 166, 74 + i * 10, White, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis(k.Url.Replace("https://learn.microsoft.com/en-us/", ""), 214, FontSize.Small), 160, 135, Slate, FontSize.Small);
        var used = list.Count(x => x.Used);
        ListPane.Paragraph(c, $"SharePoint Online 管理シェルのコマンドレット {list.Count} 個 (モジュールのページの一覧)。緑はこのアプリの運用作業で使う {used} 個。説明は Enter で Learn を開いて読む。", 10, 155, 362, 3, Silver);
        c.Text("←→ 分野  ↑↓ 選ぶ  PgUp/PgDn 10 件  Enter Learn を開く  Esc もどる", 10, 200, Slate, FontSize.Small);
    }

    private void DrawParams(PixelCanvas c)
    {
        var list = Params();
        ListPane.Draw(c, 2, 30, 190, 10, list.Select(p => (p.Name, p.Known ? Green : White)).ToList(), Selected);
        c.Window(194, 30, 188, 118, Black, Lavender);
        c.Window(2, 150, 380, 64, Navy, Lavender);
        if (list.Count == 0) return;
        var p = list[Math.Min(Selected, list.Count - 1)];
        ListPane.Paragraph(c, p.Name, 200, 34, 176, 2, Yellow);
        var name = p.Name.Split('-').Last();
        var facts = Game.Spec.Facts.Where(f => (f.Value + f.Detail).Contains(name, StringComparison.Ordinal)).ToList();
        var ops = Game.Spec.Snapshot.Ops.Where(o => o.Ps.Contains(name, StringComparison.Ordinal)).ToList();
        var y = 58;
        if (facts.Count + ops.Count == 0) c.Text("このアプリでは未解説 (Learn で読む)", 200, y, Silver, FontSize.Small);
        foreach (var f in facts.Take(4))
        {
            c.Text(PixelCanvas.Ellipsis($"{f.Id} {f.Topic}", 176, FontSize.Small), 200, y, Green, FontSize.Small);
            y += 10;
        }
        foreach (var o in ops.Take(3))
        {
            c.Text(PixelCanvas.Ellipsis($"{o.Id} {o.Task}", 176, FontSize.Small), 200, y, Sky, FontSize.Small);
            y += 10;
        }
        var s = Game.Spec.Snapshot;
        ListPane.Paragraph(c, $"リファレンスの構文にある全パラメーター: Set-SPOTenant {s.TenantParams.Count} 個・Set-SPOSite {s.SiteParams.Count} 個。緑はこのアプリの事実・運用作業で扱うもの。", 10, 155, 362, 3, Silver);
        c.Text("↑↓ 選ぶ  PgUp/PgDn 10 件  Enter Learn を開く  Esc もどる", 10, 200, Slate, FontSize.Small);
    }

    /*================================================================ 操作 */

    private string? CurrentUrl()
    {
        if (IsCmdletTab)
        {
            var l = Game.Spec.Snapshot.Cmdlets;
            return l.Count > 0 ? l[Math.Min(Selected, l.Count - 1)].Url : null;
        }
        if (IsParamTab)
        {
            var l = Params();
            return l.Count > 0 ? l[Math.Min(Selected, l.Count - 1)].Url : null;
        }
        return Current?.Url;
    }

    public void MarkReviewed()
    {
        if (Current is not { } f) return;
        Game.Spec.MarkReviewed(f);
        _status = $"{f.Id} を確認済みにしました (ページの今の ms.date を基準にします)";
        Game.Sfx.Play(Sound.Confirm);
    }

    public void EditCurrent()
    {
        if (Current is not { } f) return;
        var value = Game.Prompt($"{f.Id} {f.Topic} の値 (控え: {f.Value})", Game.Spec.Value(f));
        if (value is null) return;
        var note = Game.Prompt("書き換えた理由・確かめたページの記述 (更新レポートに載ります)", "") ?? "";
        Game.Spec.Edit(f, value.Trim(), Game.Spec.Detail(f), note.Trim());
        _status = $"{f.Id} を書き換えました。X で控えの値に戻せます";
        Game.Sfx.Play(Sound.Correct);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + _tabs.Length - 1) % _tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % _tabs.Length;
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
            case Keys.Home:
                Select(0);
                break;
            case Keys.End:
                Select(Count - 1);
                break;
            case Keys.F:
                Filter = (Filter + 1) % Filters.Length;
                _sel[Tab] = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Enter:
                if (CurrentUrl() is { } url) Game.OpenUrl(url);
                break;
            case Keys.R:
                MarkReviewed();
                break;
            case Keys.E:
                EditCurrent();
                break;
            case Keys.X when Current is { } f && Game.Spec.Edited(f):
                Game.Spec.Revert(f);
                _status = $"{f.Id} を控えの値に戻しました";
                break;
            case Keys.Escape:
            case Keys.Back:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right)
        {
            Game.Go(_back());
            return;
        }
        var t = ListPane.TabHit(_tabs, x, y);
        if (t >= 0)
        {
            Tab = t;
            return;
        }
        var row = ListPane.Hit(x, y, 2, 30, IsParamTab ? 190 : 150, 10, Selected, Count);
        if (row >= 0) Select(row);
    }
}
