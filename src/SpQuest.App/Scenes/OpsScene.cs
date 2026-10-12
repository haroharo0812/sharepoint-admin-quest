using SpQuest.App.Engine;
using SpQuest.Core.Spec;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Scenes;

/// <summary>
/// 運用手順。SharePoint 管理者の作業を「いつやるか」で分けて、管理センターの場所・手順・PowerShell を見せる。
/// PowerShell はコマンドレットのリファレンスで存在を確かめたものだけ (無い作業は画面の操作だけ)。
/// C でコマンドをクリップボードへ写す。
/// </summary>
public sealed class OpsScene : Scene
{
    public static readonly string[] Whens = ["全部", "初期設定", "日次", "週次", "月次", "四半期", "随時", "障害時"];

    private readonly Func<Scene> _back;
    private readonly int[] _sel = new int[Whens.Length];
    private string _status = "←→ 時期  ↑↓ 選ぶ  C PowerShell を写す  Enter Learn を開く  Esc もどる";

    public int Tab { get; set; }

    public OpsScene(Game game, Func<Scene> back) : base(game) => _back = back;

    public List<OpsTask> Items() =>
        Game.Spec.Snapshot.Ops.Where(o => Tab == 0 || o.When == Whens[Tab])
            .OrderBy(o => Array.IndexOf(Whens, o.When)).ThenBy(o => o.Id).ToList();

    /// <summary>タブの見出し (件数付き。幅に収めるため「初期設定」は「初期」)。</summary>
    public List<string> TabLabels() =>
        Whens.Select(w => w == "全部" ? w : $"{(w == "初期設定" ? "初期" : w)}{Game.Spec.Snapshot.Ops.Count(o => o.When == w)}").ToList();

    public int Selected => _sel[Tab];

    public void Select(int i) => _sel[Tab] = Math.Clamp(i, 0, Math.Max(0, Items().Count - 1));

    public OpsTask? Current => Items() is { Count: > 0 } l ? l[Math.Min(Selected, l.Count - 1)] : null;

    public static int WhenColor(string when) => when switch
    {
        "初期設定" => Peach,
        "日次" or "週次" => Green,
        "月次" or "四半期" => Sky,
        "障害時" => Red,
        _ => White,
    };

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        var all = Game.Spec.Snapshot.Ops;
        Ui.Hud(c, "運用手順 (SharePoint 管理者の作業)", $"{all.Count} 作業  PowerShell あり {all.Count(o => o.Ps.Length > 0)}", Lavender);
        ListPane.Tabs(c, TabLabels(), Tab);
        var items = Items();
        ListPane.Draw(c, 2, 30, 140, 10, items.Select(o => (o.Task, WhenColor(o.When))).ToList(), Selected, Lavender);
        c.Window(144, 30, 238, 118, Black, Lavender);
        c.Window(2, 150, 380, 64, Navy, Lavender);
        if (Current is not { } o)
        {
            c.Text("この時期の作業はありません", 152, 40, Silver, FontSize.Small);
            return;
        }
        c.Text(PixelCanvas.Ellipsis(o.Task, 224, FontSize.Small), 150, 34, Yellow, FontSize.Small);
        c.Label(o.When, 150, 47, Black, WhenColor(o.When));
        var lx = 158 + PixelCanvas.Measure(o.When, FontSize.Small);
        c.Text(PixelCanvas.Ellipsis($"{o.Id}  {LibraryScene.Short(o.Area)}", 370 - lx, FontSize.Small), lx, 47, Silver, FontSize.Small);
        var y = 60;
        if (o.Ui.Length > 0)
        {
            y += 10 * ListPane.Paragraph(c, "画面: " + o.Ui, 150, y, 226, 2, Sky);
        }
        for (var i = 0; i < o.Steps.Count && y < 136; i++)
        {
            var lines = PixelCanvas.Wrap($"{i + 1}. {o.Steps[i]}", 226, FontSize.Small);
            var room = (136 - y) / 10;
            if (room <= 0) break;
            y += 10 * ListPane.Paragraph(c, $"{i + 1}. {o.Steps[i]}", 150, y, 226, Math.Min(lines.Count, room), White);
        }
        c.Text(PixelCanvas.Ellipsis(o.Url.Replace("https://learn.microsoft.com/en-us/", "") + "  ms.date " + o.MsDate, 226, FontSize.Small), 150, 137, Slate, FontSize.Small);

        var py = 155;
        if (o.Ps.Length > 0)
            py += 10 * ListPane.Paragraph(c, "PS> " + o.Ps, 10, py, 362, 2, Lavender);
        else
        {
            c.Text("PowerShell: リファレンスで確かめられた方法が無い作業 (画面で行う)", 10, py, Slate, FontSize.Small);
            py += 10;
        }
        if (o.Notes.Length > 0) ListPane.Paragraph(c, "注意: " + o.Notes, 10, py, 362, 4 - (py - 155) / 10, Orange);
        c.Text(_status, 10, 200, Slate, FontSize.Small);
    }

    public bool CopyPs()
    {
        if (Current is not { Ps.Length: > 0 } o)
        {
            _status = "この作業には PowerShell の例がありません";
            Game.Sfx.Play(Sound.Wrong);
            return false;
        }
        if (!Game.Headless)
        {
            try
            {
                Clipboard.SetText(o.Ps);
            }
            catch
            {
                _status = "クリップボードに写せませんでした";
                return false;
            }
        }
        _status = "PowerShell をクリップボードに写しました (先に Connect-SPOService で接続)";
        Game.Sfx.Play(Sound.Confirm);
        return true;
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + Whens.Length - 1) % Whens.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Whens.Length;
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
            case Keys.C:
                CopyPs();
                break;
            case Keys.Enter:
                if (Current is { } o) Game.OpenUrl(o.Url);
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
        var t = ListPane.TabHit(TabLabels(), x, y);
        if (t >= 0)
        {
            Tab = t;
            return;
        }
        var row = ListPane.Hit(x, y, 2, 30, 140, 10, Selected, Items().Count);
        if (row >= 0) Select(row);
    }
}
