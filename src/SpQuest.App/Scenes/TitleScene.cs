using SpQuest.App.Engine;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Scenes;

/// <summary>タイトル画面。</summary>
public sealed class TitleScene : Scene
{
    public static readonly string[] Items = ["ぼうけんを はじめる", "仕様書庫", "運用手順", "工房 (シミュレーター)", "Learn 更新センター", "用語ずかん", "おわる"];
    private int _cursor;

    private static readonly string[] Rain =
    [
        "Set-SPOTenant", "Get-SPOSite", "Hub", "Anyone", "Guests", "5,000", "25 TB", "93 days", "Limited Access", "Versions",
        "Lock", "Archive", "RAC", "Term store", "App catalog", "OneDrive", "Sharing", "Quota", "ms.date", "toc.json",
        "Full Control", "Visitors", "Members", "Owners",
    ];

    public TitleScene(Game game) : base(game)
    {
    }

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Black);
        for (var col = 0; col < 12; col++)
        {
            var y = (int)((Time * (10 + col % 4 * 4) + col * 37) % 260) - 40;
            for (var i = 0; i < 5; i++)
            {
                var s = Rain[(col * 3 + i) % Rain.Length];
                c.Text(s.Length > 12 ? s[..12] : s, 4 + col * 32, y - i * 11, i == 0 ? Forest : Navy, FontSize.Small);
            }
        }
        c.Dither(0, 10, PixelCanvas.W, 56, Black, 3);
        c.Fill(0, 186, PixelCanvas.W, 30, Navy);
        c.Dither(0, 186, PixelCanvas.W, 4, Sky, 2);

        var tw = PixelCanvas.Measure("管理者クエスト") * 3;
        var bob = (int)(Math.Sin(Time * 2) * 2);
        c.BigText("管理者クエスト", (PixelCanvas.W - tw) / 2, 8 + bob, Yellow, 3, Forest);
        c.TextCenter("SharePoint 編 ～ 仕様を確かめて運用する ～", 192, 52, White, FontSize.Normal, true);

        c.Sprite("robot", 22, 116, 4, false, "6c51");
        c.Sprite("db", 312, 122, 4, false, "c3");

        c.Window(110, 68, 164, 116, Navy, White);
        for (var i = 0; i < Items.Length; i++)
        {
            var y = 75 + i * 15;
            c.Text(Items[i], 132, y, i == _cursor ? Yellow : White);
            if (i == _cursor) Ui.Pointer(c, 120, y + 2, Time);
        }

        var s0 = Game.Spec.Snapshot;
        var attention = s0.Facts.Count(f => Core.Spec.SpecView.NeedsAttention(Game.Spec.Status(f)));
        var last = Game.Spec.Store.State.LastRun;
        var src = $"Learn で確かめた事実 {s0.Facts.Count} 件・運用作業 {s0.Ops.Count}・見張るページ {s0.Pages.Count} (調査 {s0.Baseline})";
        c.TextCenter(src, 192, 190, White, FontSize.Small, true);
        var upd = last is null ? "更新の確認: まだ" : $"最後の確認 {last:yyyy-MM-dd HH:mm}  要確認 {attention} 件";
        c.TextCenter($"{upd}   F1 操作説明   総得点 {Game.Progress.TotalScore:N0}", 192, 203, attention > 0 ? Orange : Silver, FontSize.Small, true);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                _cursor = (_cursor + Items.Length - 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                _cursor = (_cursor + 1) % Items.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Enter:
            case Keys.Space:
            case Keys.Z:
                Choose();
                break;
            case Keys.S:
                Game.Go(new LibraryScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.O:
                Game.Go(new OpsScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.L:
                Game.Go(new LabScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.U:
                Game.Go(new UpdateScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.G:
                Game.Go(new GlossaryScene(Game, () => new TitleScene(Game)));
                break;
            case Keys.Escape:
                Game.Exit();
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        for (var i = 0; i < Items.Length; i++)
        {
            var iy = 75 + i * 15;
            if (x >= 116 && x <= 270 && y >= iy - 2 && y < iy + 13)
            {
                _cursor = i;
                Choose();
                return;
            }
        }
    }

    private void Choose()
    {
        Game.Sfx.Play(Sound.Confirm);
        switch (_cursor)
        {
            case 0:
                Game.Go(new MapScene(Game));
                break;
            case 1:
                Game.Go(new LibraryScene(Game, () => new TitleScene(Game)));
                break;
            case 2:
                Game.Go(new OpsScene(Game, () => new TitleScene(Game)));
                break;
            case 3:
                Game.Go(new LabScene(Game, () => new TitleScene(Game)));
                break;
            case 4:
                Game.Go(new UpdateScene(Game, () => new TitleScene(Game)));
                break;
            case 5:
                Game.Go(new GlossaryScene(Game, () => new TitleScene(Game)));
                break;
            default:
                Game.Exit();
                break;
        }
    }
}
