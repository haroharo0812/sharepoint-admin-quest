using SpQuest.App.Engine;
using SpQuest.Core.Sim;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Art;

/// <summary>ステージ 5 (共有の 4 段階) と 6 (権限と継承)。</summary>
public static partial class StageArt
{
    private static void RegisterS5()
    {
        Reg("sh_levels", ShLevels);
        Reg("sh_clamp", ShClamp);
        Reg("sh_links", ShLinks);
        Reg("sh_expire", ShExpire);
        Reg("sh_guest", ShGuest);
        Reg("sh_b2b", ShB2b);
    }

    private static void RegisterS6()
    {
        Reg("pm_levels", PmLevels);
        Reg("pm_groups", PmGroups);
        Reg("pm_inherit", PmInherit);
        Reg("pm_limited", PmLimited);
        Reg("pm_scope", PmScope);
        Reg("pm_report", PmReport);
    }

    private static readonly int[] LevelColors = [Slate, Sky, Yellow, Orange];

    /// <summary>共有の 4 段階のはしご。cur の段を光らせる。</summary>
    private static void Ladder(PixelCanvas c, int x, int y, SharingLevel cur, string title)
    {
        c.Text(title, x, y, Silver, FontSize.Small);
        for (var i = 3; i >= 0; i--)
        {
            var by = y + 12 + (3 - i) * 18;
            var on = (int)cur >= i;
            Block(c, x, by, 150, 15, SharingSim.Name((SharingLevel)i), on ? LevelColors[i] : Black, on ? Black : Slate, (int)cur == i ? White : Slate);
        }
    }

    /*================================================================ ステージ 5 */

    private static void ShLevels(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var cur = (SharingLevel)(3 - (int)(t / 1.1) % 4);
        Ladder(c, 20, 20, cur, "組織の外部共有");
        string[] who = ["組織の人だけ", "既存のゲストまで", "新しいゲストも", "リンクを知る誰でも"];
        c.Text(who[(int)cur], 200, 40, LevelColors[(int)cur]);
        for (var i = 0; i <= (int)cur; i++) Person(c, 200 + i * 22, 64, i == 3 ? Silver : i == 0 ? Green : Yellow);
        c.Text("既定ではオン", 200, 110, Silver, FontSize.Small);
    }

    private static void ShClamp(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Ladder(c, 14, 20, SharingLevel.NewAndExistingGuests, "組織");
        var want = SharingLevel.Anyone;
        var eff = t > 1.5 ? SharingLevel.NewAndExistingGuests : want;
        Ladder(c, 214, 20, eff, t > 1.5 ? "サイト (切り下げ)" : "サイトの希望");
        if (t > 1.5)
        {
            c.Arrow(200, 38, 200, 56, Red);
            c.Text("狭い方が効く", 150, 112, Red);
        }
        c.Text("OneDrive も SharePoint より広くできない", 14, 130, Silver, FontSize.Small);
    }

    private static void ShLinks(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Who, int Color)[] links = [("Anyone", "認証なし・転送可", Orange), ("組織の人", "組織のメンバーだけ", Green), ("特定の人", "指定した人だけ", Sky)];
        for (var i = 0; i < links.Length; i++)
        {
            if (t < i * 0.4) break;
            var y = 24 + i * 34;
            c.Sprite("link", 20, y + 4, 2, false, $"3{links[i].Color:x}");
            c.Text(links[i].Name, 50, y + 2, links[i].Color);
            c.Text(links[i].Who, 50, y + 16, Silver, FontSize.Small);
        }
        if (t > 1.5)
        {
            c.Window(220, 30, 150, 70, Black, Orange);
            c.Text("Anyone リンクは", 228, 38, White, FontSize.Small);
            c.Text("誰が使ったか", 228, 52, White, FontSize.Small);
            c.Text("監査できない", 228, 66, Orange);
        }
    }

    private static void ShExpire(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Console(c, 8, 18, 368, 52,
        [
            ("PS> Set-SPOTenant -RequireAnonymousLinksExpireInDays 30", White),
            ("PS> Set-SPOTenant -FileAnonymousLinkType View -FolderAnonymousLinkType View", White),
        ], t, 0.8);
        var days = (int)(730 * Ease(P(t, 1.2, 1.5)));
        c.Text($"0〜730 日 (0 は期限なし)  {days} 日", 20, 80, Yellow);
        c.Bar(20, 96, 344, 6, days / 730.0, Orange);
        c.Text("ファイル: View / Edit   フォルダー: View / ViewUpload / Edit", 20, 112, Silver, FontSize.Small);
    }

    private static void ShGuest(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Person(c, 20, 40, Yellow, "ゲスト");
        c.Text("ゲストのアクセスの期限", 60, 30, White, FontSize.Small);
        c.Text("ExternalUserExpireInDays 30〜730", 60, 44, Lavender, FontSize.Small);
        Timeline(c, 60, 62, 290, P(t, 0.4, 3), [(0, "参加", White), (730, "730 日", Orange)], 730);
        c.Text("確認コードの再認証", 60, 92, White, FontSize.Small);
        c.Text("EmailAttestationReAuthDays 1〜365", 60, 106, Lavender, FontSize.Small);
        c.Label("期限の後はアクセスを失う", 60, 124, Black, Orange);
    }

    private static void ShB2b(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("2026 年", 20, 20, Yellow);
        (string When, string What, int Color)[] ev = [("5〜7 月", "Entra B2B 統合が必須に (切れない)", Sky), ("10 月", "SharePoint のワンタイムパスコード廃止", Orange)];
        for (var i = 0; i < ev.Length; i++)
        {
            if (t < 0.4 + i * 0.8) break;
            var y = 40 + i * 30;
            c.Label(ev[i].When, 20, y, Black, ev[i].Color);
            c.Text(ev[i].What, 80, y, White, FontSize.Small);
        }
        if (t > 2)
        {
            Person(c, 30, 96, Yellow, "外部");
            c.Arrow(46, 102, 120, 102, Green);
            c.Text("ゲストアカウント (#EXT#)", 126, 98, Green, FontSize.Small);
            c.Text("Anyone リンクは影響なし", 20, 124, Silver, FontSize.Small);
        }
    }

    /*================================================================ ステージ 6 */

    private static void PmLevels(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, bool Fixed, int Color)[] lv = [("Full Control", true, Pink), ("Design", false, Lavender), ("Edit", false, Green), ("Contribute", false, Green), ("Read", false, Sky), ("Limited Access", true, Slate)];
        for (var i = 0; i < lv.Length; i++)
        {
            if (t < i * 0.25) break;
            var y = 20 + i * 18;
            Block(c, 30, y, 130, 15, lv[i].Name, lv[i].Color);
            if (lv[i].Fixed)
            {
                c.Sprite("lock", 166, y + 2, 1);
                c.Text("変更も削除もできない", 180, y + 3, Orange, FontSize.Small);
            }
        }
    }

    private static void PmGroups(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        SiteHouse(c, 170, 20, "チームサイト", Sky, 2);
        (string G, string L, int Color)[] gs = [("Owners", "Full Control", Pink), ("Members", "Edit", Green), ("Visitors", "Read", Sky)];
        for (var i = 0; i < gs.Length; i++)
        {
            var gx = 30 + i * 120;
            var p = P(t, 0.3 + i * 0.3, 0.4);
            if (p <= 0) continue;
            Block(c, gx, 76, 100, 16, gs[i].G, gs[i].Color);
            c.TextCenter(gs[i].L, gx + 50, 96, White, FontSize.Small);
            c.Line(gx + 50, 76, 184, 54, gs[i].Color);
        }
        c.Text("グループ付きのサイトでは 3 つの権限は変えられない", 30, 124, Orange, FontSize.Small);
    }

    private static void PmInherit(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] tree = ["サイト", "ライブラリ", "フォルダー", "見積.xlsx"];
        var broken = t > 1.6;
        for (var i = 0; i < tree.Length; i++)
        {
            var y = 22 + i * 26;
            var bx = 30 + i * 22;
            var isFile = i == 3;
            Block(c, bx, y, 96, 16, tree[i], isFile && broken ? Orange : Sky);
            if (i > 0)
            {
                var cut = isFile && broken;
                c.Line(bx - 12, y - 10, bx - 12, y + 8, cut ? Red : Green, cut ? 2 : 0);
                if (cut) Cross(c, bx - 16, y - 4, 6);
            }
        }
        Person(c, 260, 60, Yellow, "外部の人");
        if (broken)
        {
            c.Arrow(254, 66, 196, 104, Yellow);
            c.Text("共有したら継承が自動で切れた", 200, 30, Orange, FontSize.Small);
        }
    }

    private static void PmLimited(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] tree = ["サイト", "ライブラリ", "フォルダー", "見積.xlsx"];
        for (var i = 0; i < tree.Length; i++)
        {
            var y = 22 + i * 26;
            Block(c, 30 + i * 22, y, 96, 16, tree[i], i == 3 ? Orange : Sky);
            if (i < 3 && t > 0.8 + (2 - i) * 0.3) c.Label("Limited", 132 + i * 22, y + 3, Black, Lavender);
        }
        c.Label("Edit", 198, 103, Black, Green);
        c.Window(240, 24, 136, 70, Black, Lavender);
        c.Text("制限付きアクセス", 248, 32, Lavender, FontSize.Small);
        c.Text("画面を出すための権限", 248, 46, White, FontSize.Small);
        c.Text("ほかの中身は見えない", 248, 58, White, FontSize.Small);
        c.Text("直接は付けられない", 248, 74, Orange, FontSize.Small);
    }

    private static void PmScope(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var n = (int)Math.Min(60_000, t * 15_000);
        c.Text($"固有の権限 {n:N0}", 20, 24, n > 50_000 ? Red : n > 5_000 ? Orange : White);
        c.Bar(20, 42, 340, 8, n / 60_000.0, n > 50_000 ? Red : n > 5_000 ? Orange : Green);
        c.Fill(20 + 340 * 5_000 / 60_000, 38, 1, 16, Yellow);
        c.Fill(20 + 340 * 50_000 / 60_000, 38, 1, 16, Red);
        c.Text("推奨 5,000", 20 + 340 * 5_000 / 60_000 - 10, 56, Yellow, FontSize.Small);
        c.Text("上限 50,000", 20 + 340 * 50_000 / 60_000 - 30, 56, Red, FontSize.Small);
        c.Text("1 つずつ共有するとスコープが増える", 20, 82, White, FontSize.Small);
        c.Text("フォルダーを共有してから入れれば 1 つで済む", 20, 96, Green, FontSize.Small);
        c.Text("10 万件を超えたフォルダーは継承を切れない", 20, 118, Orange, FontSize.Small);
    }

    private static void PmReport(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(10, 20, 220, 96, White, Green);
        c.Text("共有レポート.csv", 18, 26, Forest, FontSize.Small);
        string[] cols = ["Path", "Permission", "E-mail", "Link Type"];
        string[] rows = ["/見積.xlsx  Edit  guest@  Specific", "/規程.docx  Read  (組織)  Organization", "/2026/     Edit  b@     -"];
        c.Text(string.Join(" | ", cols), 18, 40, Slate, FontSize.Small);
        for (var i = 0; i < rows.Length; i++)
            if (t > 0.4 + i * 0.3) c.Text(rows[i], 18, 56 + i * 12, Black, FontSize.Small);
        c.Text("Anyone リンクと未使用のリンクは載らない", 18, 100, Red, FontSize.Small);
        c.Window(240, 20, 136, 96, Black, Orange);
        c.Text("ゲストを消しても", 248, 30, White, FontSize.Small);
        c.Text("サイトの利用者一覧に残る", 248, 44, White, FontSize.Small);
        c.Text("Remove-SPOUser", 248, 62, Lavender, FontSize.Small);
        c.Text("-Site <URL>", 248, 74, Lavender, FontSize.Small);
        c.Text("-LoginName <UPN>", 248, 86, Lavender, FontSize.Small);
    }
}
