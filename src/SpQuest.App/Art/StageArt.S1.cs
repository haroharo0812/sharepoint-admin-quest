using SpQuest.App.Engine;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Art;

/// <summary>ステージ 1 (管理者の地図) と 2 (サイトの種類と作成)。</summary>
public static partial class StageArt
{
    private static void RegisterS1()
    {
        Reg("map_intro", MapIntro);
        Reg("map_role", MapRole);
        Reg("map_noaccess", MapNoAccess);
        Reg("map_center", MapCenter);
        Reg("map_shell", MapShell);
        Reg("map_connect", MapConnect);
    }

    private static void RegisterS2()
    {
        Reg("st_types", StTypes);
        Reg("st_flat", StFlat);
        Reg("st_create", StCreate);
        Reg("st_restrict", StRestrict);
        Reg("st_template", StTemplate);
        Reg("st_channel", StChannel);
    }

    /*================================================================ ステージ 1 */

    private static void MapIntro(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("sp", 172, 26, 3);
        (string Name, int Color)[] jobs = [("サイト", Green), ("リスト", Pink), ("共有", Orange), ("容量", Sky), ("統制", Yellow), ("運用", Lavender)];
        for (var i = 0; i < jobs.Length; i++)
        {
            var ang = i / (double)jobs.Length * Math.PI * 2 + t * 0.4;
            var bx = 190 + (int)(Math.Cos(ang) * 120) - 26;
            var by = 78 + (int)(Math.Sin(ang) * 40) - 8;
            Block(c, bx, by, 52, 16, jobs[i].Name, jobs[i].Color);
        }
        Pico(c, 20, 96, t, 2);
        Tag(c, "仕様は Microsoft Learn で確認済み", 200, 20, true);
    }

    private static void MapRole(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Person(c, 20, 40, Yellow, "管理者");
        string[] can = ["サイトの作成と管理", "サイト管理者の指定", "共有の設定", "Microsoft 365 グループの管理"];
        for (var i = 0; i < can.Length; i++)
        {
            if (t < 0.3 + i * 0.4) break;
            Check(c, 60, 34 + i * 18, Green);
            c.Text(can[i], 74, 33 + i * 18, White);
        }
        var p = P(t, 2.2, 3);
        c.Text("ロールの変更が効くまで", 240, 40, Silver, FontSize.Small);
        c.Circle(290, 82, 22, White);
        c.Line(290, 82, 290 + (int)(Math.Sin(p * Math.PI * 2) * 18), 82 - (int)(Math.Cos(p * Math.PI * 2) * 18), Yellow);
        c.Line(290, 82, 290, 68, White);
        c.TextCenter("約 1 時間", 290, 110, Yellow);
    }

    private static void MapNoAccess(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Person(c, 30, 60, Yellow, "管理者");
        for (var i = 0; i < 3; i++)
        {
            var hx = 120 + i * 60;
            SiteHouse(c, hx, 40, $"サイト{i + 1}", i == 2 ? Green : Sky);
            if (i < 2) c.Sprite("lock", hx + 20, 30, 1);
        }
        var p = Ease(P(t, 1.2, 1.2));
        c.Arrow(50, 66, L(50, 250, p), 66, i2(p));
        if (p >= 1) c.Text("自分に権限を付ければ入れる", 120, 100, Green, FontSize.Small);
        Person(c, 320, 60, Pink, "サイト管理者");
        c.Text("管理センター", 300, 30, Silver, FontSize.Small);
        Cross(c, 320, 42, 7, Red);
        static int i2(double p) => p >= 1 ? Green : Yellow;
    }

    private static void MapCenter(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var (bx, by, bw, _) = AdminCenter(c, 8, 18, 368, 124, Nav, 1);
        c.Text("Active sites", bx, by, Navy);
        string[] heads = ["Site name", "URL", "Storage"];
        for (var j = 0; j < heads.Length; j++) c.Text(heads[j], bx + j * 92, by + 14, Slate, FontSize.Small);
        string[] sites = ["営業部", "総務部", "全社ポータル", "プロジェクトA", "情報システム"];
        for (var i = 0; i < sites.Length; i++)
        {
            if (t < 0.2 + i * 0.25) break;
            var y = by + 26 + i * 12;
            c.Fill(bx, y - 1, bw, 11, i % 2 == 0 ? White : Peach);
            c.Text(sites[i], bx + 2, y, Black, FontSize.Small);
            c.Text($"/sites/s{i + 1}", bx + 92, y, Navy, FontSize.Small);
            c.Text($"{(i + 1) * 13 % 50 + 2} GB", bx + 184, y, Slate, FontSize.Small);
        }
        c.Label("https://contoso-admin.sharepoint.com", 120, 4, Black, Green);
    }

    private static void MapShell(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Console(c, 10, 20, 364, 120,
        [
            ("PS> Install-Module -Name Microsoft.Online.SharePoint.PowerShell -Scope CurrentUser", White),
            ("  (管理者権限が無ければ -Scope CurrentUser)", Slate),
            ("PS> # PowerShell 7 では", Slate),
            ("PS> Import-Module Microsoft.Online.SharePoint.PowerShell -UseWindowsPowerShell", White),
            ("PS> Update-Module Microsoft.Online.SharePoint.PowerShell", White),
            ("  (全コマンドレットを使うには最新に)", Slate),
        ], t, 0.8);
    }

    private static void MapConnect(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Console(c, 10, 20, 230, 120,
        [
            ("PS> Connect-SPOService -Url https://contoso-admin.sharepoint.com", White),
            ("(サインインの画面が開く)", Slate),
            ("PS> Get-SPOSite -Limit ALL", White),
            ("Url                         Owner", Silver),
            ("https://contoso.sharepoint.com/...", Silver),
        ], t, 1.0);
        c.Window(248, 30, 126, 80, White, Sky);
        c.Text("Microsoft", 256, 38, Navy, FontSize.Small);
        c.Text("サインイン", 256, 52, Black);
        c.Fill(256, 70, 108, 10, Silver);
        c.Text(Typed("admin@contoso.com", t - 0.6, 18), 258, 70, Black, FontSize.Small);
        c.Label("MFA", 256, 90, Black, Yellow);
        c.Text("-Credential 不要", 286, 90, Silver, FontSize.Small);
    }

    /*================================================================ ステージ 2 */

    private static void StTypes(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Forest);
        c.Dither(0, Top, PixelCanvas.W, AreaH, Black, 2);
        SiteHouse(c, 40, 40, "チーム", Sky, 3);
        SiteHouse(c, 160, 40, "コミュニケーション", Orange, 3);
        SiteHouse(c, 290, 40, "ハブ", Yellow, 3);
        c.Text("共同作業", 46, 98, Silver, FontSize.Small);
        c.Text("発信", 176, 98, Silver, FontSize.Small);
        c.Text("つなぐ", 302, 98, Silver, FontSize.Small);
        if (t > 1)
        {
            Block(c, 30, 116, 100, 16, "M365 グループ", Green);
            c.Line(80, 116, 80, 108, Green);
        }
    }

    private static void StFlat(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("サブサイトの木 (勧めない)", 10, 18, Red, FontSize.Small);
        SiteHouse(c, 50, 30, "親", Slate, 1);
        for (var i = 0; i < 3; i++)
        {
            c.Line(57, 46, 20 + i * 40, 66, Slate);
            SiteHouse(c, 14 + i * 40, 66, "子", Slate, 1);
        }
        Cross(c, 140, 30, 8);
        c.Text("平らな形 + ハブ", 200, 18, Green, FontSize.Small);
        SiteHouse(c, 268, 30, "ハブ", Yellow, 2);
        var p = P(t, 0.5, 1.5);
        for (var i = 0; i < 4; i++)
        {
            var hx = 190 + i * 46;
            SiteHouse(c, hx, 90, "サイト", Sky, 1);
            if (p > i * 0.25) c.Line(hx + 7, 90, 282, 56, Yellow, 2, (int)(t * 8));
        }
        c.Text("サブサイトは 1 サイトに 2,000 まで", 10, 128, Silver, FontSize.Small);
    }

    private static void StCreate(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var (bx, by, _, _) = AdminCenter(c, 8, 18, 368, 124, Nav, 3);
        c.Text("Settings > Site creation", bx, by, Navy);
        c.Fill(bx, by + 18, 10, 10, Green);
        Check(c, bx + 1, by + 19, White);
        c.Text("Users can create SharePoint sites", bx + 14, by + 18, Black, FontSize.Small);
        c.Text("(コミュニケーションサイト・グループ付きチームサイト)", bx + 14, by + 30, Slate, FontSize.Small);
        if (t > 1.2)
        {
            Block(c, bx, by + 52, 130, 18, "M365 グループの作成", Peach);
            c.Text("← この設定は効かない", bx + 136, by + 56, Red, FontSize.Small);
            c.Text("グループは別の所 (作成者の管理) で絞る", bx, by + 78, Slate, FontSize.Small);
        }
    }

    private static void StRestrict(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Label("SAM Plan 1", 10, 20, Black, Yellow);
        Block(c, 20, 44, 120, 18, "拒否モード (既定)", Red);
        Block(c, 20, 74, 120, 18, "許可モード", Green);
        c.Text("指定グループは作れない", 146, 48, Silver, FontSize.Small);
        c.Text("指定グループだけ作れる", 146, 78, Silver, FontSize.Small);
        for (var i = 0; i < 10; i++)
        {
            if (t < 0.5 + i * 0.15) break;
            Person(c, 20 + i * 18, 104, i % 2 == 0 ? Sky : Lavender);
        }
        c.Text("種類ごとに 10 グループまで", 220, 104, Yellow, FontSize.Small);
    }

    private static void StTemplate(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Id, string Name, int Color)[] tpl = [("64", "チームサイト", Sky), ("68", "コミュニケーション", Orange), ("69", "チャネルサイト", Lavender), ("1", "グループ作成なしのチーム", Silver)];
        for (var i = 0; i < tpl.Length; i++)
        {
            if (t < i * 0.35) break;
            var y = 22 + i * 24;
            c.Label(tpl[i].Id, 20, y + 4, Black, tpl[i].Color);
            c.Text(tpl[i].Name, 50, y + 3, White);
        }
        c.Window(220, 26, 154, 90, Black, Yellow);
        c.Text("テナントごとに", 230, 36, Silver, FontSize.Small);
        c.Text("サイトテンプレート 100", 230, 54, Yellow, FontSize.Small);
        c.Text("サイトスクリプト   100", 230, 68, Yellow, FontSize.Small);
        c.Text("同期の適用は 30 アクション", 230, 88, Silver, FontSize.Small);
        c.Text("非同期は 300 アクション", 230, 100, Silver, FontSize.Small);
    }

    private static void StChannel(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("app", 30, 40, 3);
        c.Text("Teams のチーム", 20, 82, White, FontSize.Small);
        string[] ch = ["標準チャネル", "プライベート", "共有"];
        for (var i = 0; i < ch.Length; i++)
        {
            var y = 30 + i * 30;
            c.Arrow(80, 56, 120, y + 8, Silver);
            Block(c, 122, y, 76, 16, ch[i], i == 0 ? Sky : Lavender);
            var p = P(t, 0.6 + i * 0.4, 0.6);
            if (i == 0)
                c.Text("→ 親サイトのフォルダー", 204, y + 4, Silver, FontSize.Small);
            else if (p > 0)
            {
                c.Arrow(198, y + 8, L(198, 240, p), y + 8, Yellow);
                if (p >= 1) SiteHouse(c, 244, y - 6, "", Lavender, 1);
                if (p >= 1) c.Text("専用のチャネルサイト", 264, y + 2, Yellow, FontSize.Small);
            }
        }
        c.Text("権限はチャネルから。SharePoint では見るだけ", 20, 126, Orange, FontSize.Small);
    }
}
