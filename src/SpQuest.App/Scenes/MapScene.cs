using SpQuest.App.Engine;
using SpQuest.Core.Content;
using SpQuest.Core.Game;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Scenes;

/// <summary>
/// ステージを選ぶワールドマップ (1〜10: 地図 → サイト → リスト → 共有 → 権限 → 容量 → 統制 → 運用 → 更新)。
/// </summary>
public sealed class MapScene : Scene
{
    public static readonly (int X, int Y)[] Nodes =
    [
        (24, 110), (64, 80), (100, 112), (140, 80), (176, 112), (214, 78), (250, 112), (286, 80), (322, 112), (358, 78),
    ];

    public static int StageCount => Nodes.Length;

    private static (int X, int Y) Pos(int index) => Nodes[index];

    private int _selected;
    private int _from;
    private double _walk = 1;

    public MapScene(Game game, int? select = null) : base(game)
    {
        var firstOpen = StageCatalog.All.FirstOrDefault(s => !game.Progress.Of(s.No).Cleared)?.No ?? StageCatalog.All.Count;
        _selected = Math.Clamp((select ?? firstOpen) - 1, 0, StageCount - 1);
        _from = _selected;
    }

    public int Selected => _selected + 1;

    public override void Update(double dt)
    {
        base.Update(dt);
        _walk = Math.Min(1, _walk + dt * 3.5);
    }

    public override void Draw(PixelCanvas c)
    {
        var p = Game.Progress;
        c.Clear(Navy);
        (int X, int W, int Color, string Name)[] regions =
        [
            (0, 44, Brown, "地図"), (44, 76, Forest, "サイト"), (120, 38, Plum, "リスト"), (158, 74, Navy, "共有と権限"),
            (232, 36, Brown, "容量"), (268, 36, Forest, "統制"), (304, 36, Plum, "運用"), (340, 44, Navy, "更新"),
        ];
        foreach (var (rx, rw, col, name) in regions)
        {
            c.Fill(rx, 14, rw, 136, col);
            c.Dither(rx, 14, rw, 136, Black, 1);
            c.Text(name, rx + 2, 136, White, FontSize.Small);
        }
        c.Sprite("key", 12, 26, 2);
        c.Sprite("house", 74, 22, 1);
        c.Sprite("file", 134, 24, 1);
        c.Sprite("person", 190, 22, 1);
        c.Sprite("disk", 244, 24, 1);
        c.Sprite("shield", 280, 24, 1);
        c.Sprite("gear", 318, 26, 1);
        c.Sprite("cloud", 350, 26, 1);
        DrawPanel(c, p);
    }

    private void DrawPanel(PixelCanvas c, GameProgress p)
    {
        var first = 0;
        var last = Nodes.Length;
        for (var i = first; i + 1 < last; i++)
            c.Line(Pos(i).X, Pos(i).Y, Pos(i + 1).X, Pos(i + 1).Y, White, 3, (int)(Time * 6));

        foreach (var s in StageCatalog.All.Where(s => s.No - 1 >= first && s.No - 1 < last))
        {
            var (x, y) = Pos(s.No - 1);
            var rec = p.Of(s.No);
            if (!p.IsUnlocked(s.No))
            {
                c.Circle(x, y, 7, Slate, true);
                c.Sprite("lock", x - 4, y - 5, 1, false, "a69a");
                continue;
            }
            c.Circle(x, y, 8, Black, true);
            c.Circle(x, y, 7, rec.Cleared ? Yellow : Ui.PhaseColor(s.Phase), true);
            c.TextCenter(s.No.ToString(), x + 1, y - 5, Black);
            if (rec.Cleared) Ui.Stars(c, x - 13, y + 10, GameProgress.Stars(rec.BestCorrect, s.Quiz.Count));
        }

        var a = Pos(_from);
        var b = Pos(_selected);
        var hx = a.X + (int)((b.X - a.X) * _walk);
        var hy = a.Y + (int)((b.Y - a.Y) * _walk);
        c.Sprite("robot", hx - 12, hy - 30 + (int)(Math.Sin(Time * (_walk < 1 ? 12 : 4)) * 1.5), 2, b.X < a.X, "6c51");

        var st = StageCatalog.Get(Selected);
        var r = p.Of(Selected);
        Ui.Hud(c, "ワールドマップ", $"総得点 {p.TotalScore:N0}  クリア {p.ClearedCount}/{StageCatalog.All.Count}");

        c.Window(4, 150, 376, 64, Navy, Ui.PhaseColor(st.Phase));
        c.Label(PhaseText.Name(st.Phase), 14, 157, Black, Ui.PhaseColor(st.Phase));
        c.Text($"STAGE {st.No}  {st.Title}", 80, 156, Yellow);
        c.Text(PixelCanvas.Ellipsis(st.Goal, 350, FontSize.Normal), 14, 174, White);
        if (!p.IsUnlocked(st.No))
            c.Text("前のステージをクリアすると進めます", 14, 194, Slate, FontSize.Small);
        else
        {
            c.Text(r.Cleared ? $"最高点 {r.BestScore}" : "Enter で出発", 14, 194, r.Cleared ? Green : Silver, FontSize.Small);
            if (r.Cleared) Ui.Stars(c, 90, 194, GameProgress.Stars(r.BestCorrect, st.Quiz.Count));
            c.Text($"{st.Beats.Count} コマ ＋ クイズ {st.Quiz.Count} 問", 200, 194, Silver, FontSize.Small);
            c.Text("G 図鑑  S 書庫  O 手順  L 工房  U 更新", 200, 202, Slate, FontSize.Small);
        }
    }

    private void Move(int delta)
    {
        var next = Math.Clamp(_selected + delta, 0, StageCount - 1);
        if (next == _selected) return;
        _from = _selected;
        _selected = next;
        _walk = 0;
        Game.Sfx.Play(Sound.Select);
    }

    private void Enter()
    {
        if (!Game.Progress.IsUnlocked(Selected))
        {
            Game.Sfx.Play(Sound.Wrong);
            return;
        }
        Game.Sfx.Play(Sound.Confirm);
        Game.Go(new StageScene(Game, StageCatalog.Get(Selected)));
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Right:
            case Keys.Down:
                Move(1);
                break;
            case Keys.Left:
            case Keys.Up:
                Move(-1);
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Z:
                Enter();
                break;
            case Keys.S:
                Game.Go(new LibraryScene(Game, () => new MapScene(Game, Selected)));
                break;
            case Keys.O:
                Game.Go(new OpsScene(Game, () => new MapScene(Game, Selected)));
                break;
            case Keys.U:
                Game.Go(new UpdateScene(Game, () => new MapScene(Game, Selected)));
                break;
            case Keys.G:
                Game.Go(new GlossaryScene(Game, () => new MapScene(Game, Selected)));
                break;
            case Keys.L:
                Game.Go(new LabScene(Game, () => new MapScene(Game, Selected)));
                break;
            case Keys.Escape:
                Game.Go(new TitleScene(Game));
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        for (var i = 0; i < Nodes.Length; i++)
        {
            var (nx, ny) = Pos(i);
            if (Math.Abs(nx - x) <= 10 && Math.Abs(ny - y) <= 10)
            {
                if (i == _selected) Enter();
                else
                {
                    _from = _selected;
                    _selected = i;
                    _walk = 0;
                    Game.Sfx.Play(Sound.Select);
                }
                return;
            }
        }
        if (y >= 150) Enter();
    }
}
