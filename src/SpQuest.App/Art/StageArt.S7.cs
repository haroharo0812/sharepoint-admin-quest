using SpQuest.App.Engine;
using SpQuest.Core.Sim;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Art;

/// <summary>ステージ 7 (容量とバージョン) と 8 (アクセスの統制)。</summary>
public static partial class StageArt
{
    private static void RegisterS7()
    {
        Reg("sg_formula", SgFormula);
        Reg("sg_over", SgOver);
        Reg("sg_recycle", SgRecycle);
        Reg("vr_default", VrDefault);
        Reg("vr_auto", VrAuto);
        Reg("vr_trim", VrTrim);
    }

    private static void RegisterS8()
    {
        Reg("ac_device", AcDevice);
        Reg("ac_ip", AcIp);
        Reg("ac_idle", AcIdle);
        Reg("ac_sam", AcSam);
        Reg("ac_rac", AcRac);
        Reg("ac_rcd", AcRcd);
    }

    /*================================================================ ステージ 7 */

    private static void SgFormula(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var users = Math.Min(100, (int)(t * 40));
        c.Text("1 TB", 20, 26, Sky);
        c.Text("+ 10 GB × ライセンス", 70, 26, White);
        c.Text($"= {1024 + users * 10:N0} GB (利用者 {users} 人)", 20, 44, Yellow);
        c.Fill(20, 66, 100, 14, Sky);
        c.Text("基本 1 TB", 24, 68, Black, FontSize.Small);
        for (var i = 0; i < users; i++) c.Fill(122 + i * 2, 66, 1, 14, Green);
        c.Text("100 人で約 2 TB", 20, 88, Silver, FontSize.Small);
        c.Text("1 GB = 2^30 バイト (2 進)", 20, 104, Lavender, FontSize.Small);
        c.Text("各人の OneDrive の容量は別に数える", 20, 120, Silver, FontSize.Small);
    }

    private static void SgOver(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var ratio = Math.Min(1.15, t * 0.4);
        c.Text($"使用量 {ratio:P0}", 20, 24, ratio > 1 ? Red : White);
        c.Bar(20, 40, 300, 10, ratio / 1.15, ratio > 1 ? Red : Sky);
        c.Fill(20 + (int)(300 / 1.15), 36, 1, 18, Yellow);
        if (ratio > 1)
        {
            c.Sprite("lock", 340, 34, 2);
            c.Text("読み取り専用になるおそれ", 20, 62, Red);
        }
        if (t > 3.2)
        {
            Block(c, 20, 90, 140, 18, "購入 → Confirm purchase", Green);
            c.Text("最長 14 日だけ解除 (365 日に 1 回)", 170, 94, Yellow, FontSize.Small);
        }
    }

    private static void SgRecycle(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("file", 20, 30, 2);
        var p = P(t, 0.3, 1);
        c.Arrow(44, 40, L(44, 90, p), 40, Yellow);
        c.Window(94, 22, 120, 50, Black, Orange);
        c.Text("第 1 段階", 104, 30, Orange, FontSize.Small);
        c.Text("使用量に数える", 104, 44, White, FontSize.Small);
        if (t > 1.3)
        {
            c.Arrow(214, 46, 240, 46, Yellow);
            c.Window(244, 22, 132, 50, Black, Sky);
            c.Text("第 2 段階", 254, 30, Sky, FontSize.Small);
            c.Text("数えない", 254, 44, White, FontSize.Small);
            c.Text("容量の 200%", 254, 56, Silver, FontSize.Small);
        }
        Timeline(c, 30, 96, 320, P(t, 0.5, 3), [(0, "削除", White), (93, "93 日", Red)]);
    }

    private static void VrDefault(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var (bx, by, _, _) = AdminCenter(c, 8, 18, 368, 124, Nav, 3);
        c.Text("Settings > Version history limits", bx, by, Navy);
        c.Text("● 手動  ○ 自動", bx, by + 16, Black, FontSize.Small);
        c.Text("メジャーバージョン 500", bx, by + 30, Black, FontSize.Small);
        c.Text("期限 なし (Never)", bx, by + 42, Black, FontSize.Small);
        if (t > 1.2)
        {
            c.Text("新しいライブラリ・OneDrive に効く", bx, by + 64, Forest, FontSize.Small);
            c.Text("既存のライブラリは変わらない", bx, by + 76, Red, FontSize.Small);
            c.Text("反映は最大 24 時間", bx, by + 88, Slate, FontSize.Small);
        }
    }

    private static void VrAuto(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var r = VersionSim.Run(VersionPolicy.Automatic, 2, 365);
        (string Name, int N, int Color)[] parts = [("〜30 日 全部", r.Under30, Green), ("30〜60 日 毎時", r.Hourly, Sky), ("60〜180 日 毎日", r.Daily, Lavender), ("180 日〜 毎週", r.Weekly, Pink)];
        c.Text("1 日 2 回の編集を 1 年 (模型)", 20, 20, Silver, FontSize.Small);
        var p = Ease(P(t, 0.3, 2));
        var x0 = 20;
        foreach (var (name, n, col) in parts)
        {
            var w = (int)(340.0 * n / Math.Max(1, r.Kept) * p);
            c.Fill(x0, 36, w, 14, col);
            x0 += w;
        }
        for (var i = 0; i < parts.Length; i++)
        {
            c.Fill(20, 62 + i * 14, 8, 8, parts[i].Color);
            c.Text($"{parts[i].Name} {parts[i].N} 版", 34, 61 + i * 14, White, FontSize.Small);
        }
        c.Text($"できた {r.Created:N0} 版 → 残る {r.Kept} 版 (上限 500)", 20, 122, Yellow, FontSize.Small);
    }

    private static void VrTrim(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Console(c, 8, 18, 368, 62,
        [
            ("PS> New-SPOSiteFileVersionExpirationReportJob -Identity $siteUrl -ReportUrl $reportUrl", White),
            ("  (What-If: 何版消えるかを先に数える)", Slate),
            ("PS> New-SPOSiteFileVersionBatchDeleteJob -Identity $siteUrl -Automatic", White),
        ], t, 1.0);
        for (var i = 0; i < 8; i++)
        {
            var gone = t > 3 + i * 0.1;
            c.Sprite("file", 30 + i * 30, 96, 1, false, gone ? "1576" : null);
            if (gone) Cross(c, 30 + i * 30, 98, 7);
        }
        if (t > 3.5) c.Text("ごみ箱を通らない = 戻せない", 30, 124, Red);
    }

    /*================================================================ ステージ 8 */

    private static void AcDevice(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("pc", 20, 30, 2);
        c.Text("管理された端末", 14, 60, Green, FontSize.Small);
        c.Sprite("pc", 20, 80, 2, false, "b8");
        c.Text("管理されていない", 10, 110, Orange, FontSize.Small);
        Packet(c, 56, 42, 200, 42, Loop(t, 1.2) / 1.2, Green);
        c.Text("フルアクセス", 210, 36, Green, FontSize.Small);
        var mode = (int)(t / 1.6) % 2;
        if (mode == 0)
        {
            c.Line(56, 92, 140, 92, Orange, 2, (int)(t * 8));
            c.Text("ブラウザーだけ: 保存・印刷・同期できない", 150, 88, Orange, FontSize.Small);
        }
        else
        {
            c.Line(56, 92, 110, 92, Red);
            Cross(c, 114, 88, 8);
            c.Text("ブロック", 150, 88, Red, FontSize.Small);
        }
        c.Text("効くまで最大 24 時間", 150, 116, Silver, FontSize.Small);
    }

    private static void AcIp(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(130, 22, 130, 70, Black, Green);
        c.Text("許可した IP", 140, 30, Green, FontSize.Small);
        c.Text("172.16.0.0/16", 140, 44, White, FontSize.Small);
        c.Text("192.168.1.0/27", 140, 56, White, FontSize.Small);
        Person(c, 30, 40, Yellow, "社内");
        Packet(c, 46, 46, 130, 50, Loop(t, 1.0), Green);
        Person(c, 320, 40, Silver, "社外");
        c.Line(316, 46, 270, 50, Red);
        Cross(c, 278, 44, 7);
        if (t > 1.5)
        {
            Person(c, 30, 104, Pink, "管理者");
            c.Text("自分の IP を入れ忘れると管理センターも PowerShell も止まる", 46, 104, Red, FontSize.Small);
        }
    }

    private static void AcIdle(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Console(c, 8, 18, 368, 44,
        [
            ("PS> Set-SPOBrowserIdleSignOut -Enabled $true -WarnAfter (New-TimeSpan -Minutes 45) -SignOutAfter (New-TimeSpan -Hours 1)", White),
        ], t, 1.0);
        var m = Math.Min(60, (int)(t * 18));
        c.Text($"操作なし {m} 分", 20, 72, m >= 60 ? Red : m >= 45 ? Orange : White);
        c.Bar(20, 88, 340, 8, m / 60.0, m >= 45 ? Orange : Sky);
        if (m >= 45) c.Label("もうすぐサインアウト", 120, 102, Black, Orange);
        if (m >= 60) c.Label("サインアウト", 260, 102, Black, Red);
        c.Text("組織全体だけ (サイトごとは不可)", 20, 124, Silver, FontSize.Small);
    }

    private static void AcSam(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("shield", 20, 30, 3);
        c.Text("SharePoint Advanced Management", 64, 30, Yellow);
        string[] feats = ["RAC", "RCD", "ダウンロード禁止", "DAG レポート", "非アクティブサイト", "所有権・証明", "変更履歴"];
        int fx = 64, fy = 52;
        for (var i = 0; i < feats.Length; i++)
        {
            if (t < 0.3 + i * 0.2) break;
            var w = PixelCanvas.Measure(feats[i], FontSize.Small) + 8;
            if (fx + w > 376) { fx = 64; fy += 16; }
            c.Label(feats[i], fx, fy, Black, Lavender);
            fx += w;
        }
        c.Text("組織の誰か 1 人に Copilot のライセンス", 64, 100, Green, FontSize.Small);
        c.Text("→ 管理者は SAM の機能を使える (Plan 1 アドオンでも可)", 64, 112, Green, FontSize.Small);
    }

    private static void AcRac(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        SiteHouse(c, 170, 30, "人事サイト", Orange, 2);
        c.Rect(150, 24, 74, 60, Yellow);
        for (var i = 0; i < 4; i++)
        {
            var inGroup = i < 2;
            var px = 30 + i * 24;
            Person(c, i < 2 ? px : 260 + (i - 2) * 30, 60, inGroup ? Green : Silver);
        }
        c.Text("指定グループ", 26, 80, Green, FontSize.Small);
        c.Arrow(80, 66, 148, 56, Green);
        c.Line(258, 66, 226, 56, Red);
        Cross(c, 232, 52, 7);
        c.Text("権限やリンクがあっても入れない", 230, 80, Red, FontSize.Small);
        c.Text("1 サイトにグループ 10 個まで (権限とメンバーの両方が要る)", 20, 120, Yellow, FontSize.Small);
    }

    private static void AcRcd(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        SiteHouse(c, 40, 30, "機密サイト", Orange, 2);
        c.Window(150, 24, 220, 70, White, Sky);
        c.Text("組織全体の検索 / Copilot", 158, 30, Navy, FontSize.Small);
        string[] hits = ["全社ポータル", "営業部 週報", "(機密サイトは出ない)"];
        for (var i = 0; i < hits.Length; i++)
            if (t > 0.4 + i * 0.4) c.Text(hits[i], 160, 46 + i * 12, i == 2 ? Red : Black, FontSize.Small);
        c.Text("権限は変えない (開ける人は開ける)", 20, 106, Green, FontSize.Small);
        c.Text("OneDrive には使えない", 20, 120, Silver, FontSize.Small);
    }
}
