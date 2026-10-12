using SpQuest.App.Engine;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Art;

/// <summary>ステージ 3 (サイトの一生) と 4 (リストとライブラリ)。</summary>
public static partial class StageArt
{
    private static void RegisterS3()
    {
        Reg("lf_delete", LfDelete);
        Reg("lf_restore", LfRestore);
        Reg("lf_rename", LfRename);
        Reg("lf_redirect", LfRedirect);
        Reg("lf_lock", LfLock);
        Reg("lf_hub", LfHub);
    }

    private static void RegisterS4()
    {
        Reg("ls_limits", LsLimits);
        Reg("ls_files", LsFiles);
        Reg("ls_sync", LsSync);
        Reg("ls_meta", LsMeta);
        Reg("ls_ctype", LsCtype);
        Reg("ls_search", LsSearch);
    }

    /*================================================================ ステージ 3 */

    /// <summary>93 日の時間の帯。</summary>
    private static void Timeline(PixelCanvas c, int x, int y, int w, double p, (int Day, string Label, int Color)[] marks, int days = 93)
    {
        c.Fill(x, y, w, 6, Slate);
        c.Fill(x, y, (int)(w * Math.Clamp(p, 0, 1)), 6, Orange);
        foreach (var (d, label, col) in marks)
        {
            var mx = x + w * d / days;
            c.Fill(mx, y - 4, 1, 14, col);
            c.Text(label, mx - PixelCanvas.Measure(label, FontSize.Small) / 2, y + 12, col, FontSize.Small);
        }
    }

    private static void LfDelete(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        SiteHouse(c, 20, 26, "サイト", Sky, 2);
        var p = Ease(P(t, 0.3, 1));
        c.Arrow(52, 40, L(52, 120, p), 40, Yellow);
        c.Text("Remove-SPOSite", 52, 26, Lavender, FontSize.Small);
        c.Sprite("box", 124, 30, 2);
        c.Text("ごみ箱", 128, 52, White, FontSize.Small);
        if (t > 1.4)
        {
            c.Arrow(152, 40, 214, 40, Red);
            c.Text("Remove-SPODeletedSite", 160, 26, Lavender, FontSize.Small);
            Cross(c, 222, 34, 10);
            c.Text("完全に削除", 214, 52, Red, FontSize.Small);
        }
        Timeline(c, 30, 90, 320, P(t, 0.5, 4), [(0, "削除", White), (30, "グループ 30 日", Orange), (93, "サイト 93 日", Red)]);
    }

    private static void LfRestore(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Console(c, 8, 18, 220, 80,
        [
            ("PS> Get-SPODeletedSite", White),
            ("  https://contoso.sharepoint.com/sites/old", Silver),
            ("PS> Restore-SPODeletedSite -Identity .../sites/old", White),
            ("  (サイトが戻る)", Green),
        ], t, 0.8);
        c.Window(236, 22, 140, 76, Black, Red);
        c.Text("New-SPOSite", 244, 30, Lavender, FontSize.Small);
        c.Text("同じ URL がごみ箱に", 244, 44, White, FontSize.Small);
        c.Text("→ 作成は失敗", 244, 56, Red, FontSize.Small);
        c.Text("完全に消した URL は", 244, 72, White, FontSize.Small);
        c.Text("最大 24 時間後に再利用", 244, 84, Yellow, FontSize.Small);
        Pico(c, 20, 104, t, 2);
    }

    private static void LfRename(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var p = P(t, 0.4, 3);
        c.Label("/sites/project-x", 40, 34, Black, Silver);
        c.Arrow(140, 38, 200, 38, Yellow);
        c.Label("/sites/project-y", 206, 34, Black, Green);
        c.Text("約 10 分 (この間は読み取り専用)", 40, 60, White, FontSize.Small);
        c.Bar(40, 74, 300, 6, p, Yellow);
        if (p >= 1) c.Text("完了", 344, 72, Green, FontSize.Small);
        c.Label("/sites", 40, 100, Black, Sky);
        c.Arrow(80, 104, 130, 104, Red);
        c.Label("/teams", 136, 100, Black, Sky);
        Cross(c, 98, 92, 8);
        c.Text("一度に 100 サイトまで", 220, 100, Silver, FontSize.Small);
    }

    private static void LfRedirect(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        SiteHouse(c, 40, 36, "古い URL", Slate, 2);
        SiteHouse(c, 260, 36, "新しい URL", Sky, 2);
        c.Text("REDIRECTSITE#0", 26, 72, Orange, FontSize.Small);
        var p = Loop(t, 1.5) / 1.5;
        Packet(c, 70, 50, 260, 50, p, Yellow);
        c.Text("ブックマーク・リンクは転送される", 110, 32, Silver, FontSize.Small);
        if (t > 2)
        {
            c.Text("古い URL を再利用するには転送のサイトを消す", 40, 100, Yellow, FontSize.Small);
            c.Text("PS> Get-SPOSite -Template REDIRECTSITE", 40, 114, Lavender, FontSize.Small);
        }
    }

    private static void LfLock(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Desc, int Color)[] st = [("Unlock", "ふつう", Green), ("ReadOnly", "読み取り専用", Yellow), ("NoAccess", "403 か転送先へ", Red)];
        var sel = (int)(t / 1.2) % st.Length;
        for (var i = 0; i < st.Length; i++)
        {
            var bx = 20 + i * 120;
            Block(c, bx, 30, 104, 20, st[i].Name, i == sel ? st[i].Color : Slate, Black);
            c.TextCenter(st[i].Desc, bx + 52, 56, i == sel ? White : Slate, FontSize.Small);
        }
        SiteHouse(c, 170, 76, "", Sky, 2);
        if (sel > 0) c.Sprite("lock", 182, 98, 1, false, sel == 2 ? "a8" : null);
        c.Text("Set-SPOSite -LockState " + st[sel].Name, 20, 112, Lavender, FontSize.Small);
        c.Text("ルートサイトはロックできない", 20, 124, Orange, FontSize.Small);
    }

    private static void LfHub(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Forest);
        c.Dither(0, Top, PixelCanvas.W, AreaH, Black, 2);
        SiteHouse(c, 176, 22, "ハブ", Yellow, 2);
        for (var i = 0; i < 5; i++)
        {
            var hx = 30 + i * 70;
            var p = P(t, 0.3 + i * 0.25, 0.5);
            if (p <= 0) continue;
            c.Line(hx + 7, 90, 190, 46, Yellow, 2, (int)(t * 8));
            SiteHouse(c, hx, 90, "サイト", Sky, 1);
        }
        c.Text("つないでも権限は変わらない", 10, 114, White, FontSize.Small);
        c.Text("組織に 2,000 個・3 階層まで", 10, 125, Yellow, FontSize.Small);
    }

    /*================================================================ ステージ 4 */

    private static void LsLimits(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("db", 30, 30, 3);
        c.Text("リスト", 40, 82, White, FontSize.Small);
        var n = (int)(30_000_000 * Ease(P(t, 0.2, 2)));
        c.Text($"{n:N0} 件", 100, 40, Yellow);
        c.Text("まで入る (ライブラリはファイルとフォルダー)", 100, 56, Silver, FontSize.Small);
        for (var i = 0; i < 20; i++)
        {
            var bx = 100 + i % 10 * 22;
            var by = 80 + i / 10 * 20;
            if (t < 0.5 + i * 0.08) break;
            c.Sprite("file", bx, by, 1);
        }
        c.Text("リスト+ライブラリ: 1 サイトに 2,000", 100, 122, Pink, FontSize.Small);
    }

    private static void LsFiles(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        (string Name, string Limit, int Color)[] rows = [("1 ファイルのアップロード", "250 GB", Sky), ("リストの添付", "250 MB", Pink), ("パス (フォルダー+名前)", "400 文字", Orange)];
        for (var i = 0; i < rows.Length; i++)
        {
            if (t < i * 0.4) break;
            var y = 26 + i * 30;
            c.Sprite("file", 20, y, 2);
            c.Text(rows[i].Name, 50, y + 2, White);
            c.Label(rows[i].Limit, 270, y + 3, Black, rows[i].Color);
        }
        var path = "/sites/sales/Shared Documents/2026/見積/顧客A/提案書_最終版.docx";
        c.Text(Typed(path, t - 1.2, 25), 20, 122, Silver, FontSize.Small);
    }

    private static void LsSync(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("pc", 20, 40, 2);
        c.Sprite("cloud", 150, 30, 3);
        var p = Loop(t, 1.2) / 1.2;
        Packet(c, 56, 52, 150, 44, p, Sky);
        Packet(c, 150, 50, 56, 58, (p + 0.5) % 1, Green);
        c.Text("同期: 1 ライブラリ 30 万ファイル以下が目安", 20, 92, White, FontSize.Small);
        c.Text("サイト間の移動・コピー: 1 回 100 GB・3 万ファイル以下", 20, 108, Yellow, FontSize.Small);
        Pico(c, 320, 40, t, 2);
    }

    private static void LsMeta(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var (bx, by, _, _) = AdminCenter(c, 8, 18, 368, 124, Nav, 4);
        c.Text("Content services > Term store", bx, by, Navy);
        string[] tree = ["用語グループ: 全社", "  用語セット: 部署", "    営業部", "    総務部", "  用語セット: 製品"];
        for (var i = 0; i < tree.Length; i++)
        {
            if (t < 0.3 + i * 0.25) break;
            c.Text(tree[i], bx, by + 16 + i * 11, i == 0 ? Forest : Black, FontSize.Small);
        }
        string[] roles = ["用語ストア管理者", "グループマネージャー", "投稿者"];
        for (var i = 0; i < roles.Length; i++) c.Label(roles[i], bx + 160, by + 18 + i * 16, Black, Green);
    }

    private static void LsCtype(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        SiteHouse(c, 160, 22, "ContentTypeHub", Lavender, 2);
        Block(c, 150, 62, 80, 14, "契約書", Lavender);
        var p = Ease(P(t, 0.4, 1.2));
        for (var i = 0; i < 3; i++)
        {
            var hx = 40 + i * 120;
            SiteHouse(c, hx, 96, "サイト", Sky, 1);
            Packet(c, 190, 76, hx + 7, 96, p, Lavender);
        }
        c.Text("Publish で配る", 20, 30, Green, FontSize.Small);
        if (t > 2.5) c.Text("Unpublish → 各サイトのローカルなコピーになる", 20, 122, Orange, FontSize.Small);
    }

    private static void LsSearch(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Sprite("file", 30, 50, 3);
        var n = Math.Min(10_500, (int)(t * 3000));
        c.Text($"アクセスできる人・グループ {n:N0}", 80, 40, n > 10_000 ? Red : White);
        c.Bar(80, 58, 260, 6, n / 10_500.0, n > 10_000 ? Red : Green);
        c.Fill(80 + 260 * 10_000 / 10_500, 54, 1, 14, Yellow);
        c.Text("10,000", 80 + 260 * 10_000 / 10_500 - 14, 70, Yellow, FontSize.Small);
        if (n > 10_000)
        {
            c.Text("このアイテムは誰の検索にも出ない", 80, 96, Red);
            c.Text("(eDiscovery の検索でだけ返る)", 80, 112, Silver, FontSize.Small);
        }
    }
}
