using SpQuest.App.Engine;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Art;

/// <summary>ステージ 9 (日々の運用) と 10 (変化に追いつく)。</summary>
public static partial class StageArt
{
    private static void RegisterS9()
    {
        Reg("op_health", OpHealth);
        Reg("op_message", OpMessage);
        Reg("op_reports", OpReports);
        Reg("op_audit", OpAudit);
        Reg("op_dag", OpDag);
        Reg("op_onedrive", OpOneDrive);
    }

    private static void RegisterS10()
    {
        Reg("up_retire", UpRetire);
        Reg("up_coming", UpComing);
        Reg("up_msdate", UpMsDate);
        Reg("up_tokens", UpTokens);
        Reg("up_toc", UpToc);
        Reg("up_review", UpReview);
    }

    private static readonly string[] M365Nav = ["Home", "Users", "Teams", "Health", "Reports", "Settings"];

    /*================================================================ ステージ 9 */

    private static void OpHealth(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var (bx, by, bw, _) = AdminCenter(c, 8, 18, 368, 124, M365Nav, 3, "Microsoft 365 admin center");
        c.Text("Health > Service health", bx, by, Navy);
        (string Svc, string State, int Color)[] rows = [("SharePoint Online", "インシデント", Red), ("OneDrive", "アドバイザリ", Orange), ("Exchange Online", "正常", Green), ("Microsoft Teams", "正常", Green)];
        for (var i = 0; i < rows.Length; i++)
        {
            if (t < 0.3 + i * 0.25) break;
            var y = by + 16 + i * 13;
            c.Fill(bx, y - 1, bw, 12, i % 2 == 0 ? White : Peach);
            c.Fill(bx + 2, y + 2, 6, 6, rows[i].Color);
            c.Text(rows[i].Svc, bx + 12, y, Black, FontSize.Small);
            c.Text(rows[i].State, bx + 150, y, rows[i].Color == Green ? Forest : rows[i].Color, FontSize.Small);
        }
        c.Text("計画メンテナンスはメッセージセンターへ", bx, by + 76, Slate, FontSize.Small);
    }

    private static void OpMessage(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Black);
        var (bx, by, bw, _) = AdminCenter(c, 8, 18, 368, 124, M365Nav, 3, "Microsoft 365 admin center");
        c.Text("Health > Message center", bx, by, Navy);
        (string Tag, string Title)[] msgs = [("Major update", "SharePoint: 新しい既定の変更"), ("Plan for change", "OneDrive: 機能の廃止"), ("Stay informed", "Lists: 新しい機能")];
        for (var i = 0; i < msgs.Length; i++)
        {
            if (t < 0.3 + i * 0.3) break;
            var y = by + 16 + i * 18;
            c.Fill(bx, y - 2, bw, 16, i % 2 == 0 ? White : Peach);
            c.Label(msgs[i].Tag, bx + 2, y + 1, Black, i == 0 ? Orange : Sky);
            c.Text(msgs[i].Title, bx + 92, y + 1, Black, FontSize.Small);
        }
        c.Text("Major update は 30 日以上前に知らされる", bx, by + 76, Forest, FontSize.Small);
    }

    private static void OpReports(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        int[] periods = [7, 30, 90, 180];
        var sel = (int)(t / 1) % periods.Length;
        for (var i = 0; i < periods.Length; i++) c.Label($"{periods[i]} 日", 20 + i * 50, 22, Black, i == sel ? Yellow : Slate);
        for (var i = 0; i < 24; i++)
        {
            var h = 10 + (int)((Math.Sin(i * 0.7 + sel) + 1.3) * 18);
            c.Fill(20 + i * 10, 100 - h, 8, h, Sky);
        }
        c.Window(270, 40, 104, 60, Black, Orange);
        c.Text("既定では", 278, 48, White, FontSize.Small);
        c.Text("名前を隠す", 278, 60, Orange, FontSize.Small);
        c.Text("ユーザー・グループ", 278, 74, Silver, FontSize.Small);
        c.Text("・サイト", 278, 84, Silver, FontSize.Small);
        c.Text("データは通常 24〜72 時間で揃う", 20, 116, Silver, FontSize.Small);
    }

    private static void OpAudit(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(10, 20, 250, 100, Black, Green);
        c.Text("監査ログ (Audit Standard)", 18, 26, Green, FontSize.Small);
        string[] ev = ["09:00 FileAccessed 見積.xlsx", "09:02 (5 分間は記録しない)", "09:06 FileAccessed 見積.xlsx", "09:10 SharingInvitationCreated", "09:12 AnonymousLinkCreated"];
        for (var i = 0; i < ev.Length; i++)
            if (t > 0.3 + i * 0.3) c.Text(ev[i], 18, 42 + i * 13, i == 1 ? Slate : White, FontSize.Small);
        c.Window(268, 20, 106, 100, Black, Yellow);
        c.Text("保持", 276, 28, Yellow, FontSize.Small);
        c.Text("Standard", 276, 44, White, FontSize.Small);
        c.Text("180 日", 276, 56, Yellow);
        c.Text("Premium 1 年", 276, 76, Silver, FontSize.Small);
        c.Text("最大 10 年", 276, 90, Silver, FontSize.Small);
        c.Text("(アドオン)", 276, 102, Slate, FontSize.Small);
    }

    private static void OpDag(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        string[] months = ["1月", "2月", "3月", "4月", "5月", "6月", "7月", "8月", "9月", "10月", "11月", "12月"];
        for (var i = 0; i < months.Length; i++)
        {
            var mx = 20 + i * 29;
            c.Text(months[i], mx, 30, Silver, FontSize.Small);
            if (t > 0.2 + i * 0.12)
            {
                c.Label("活動", mx, 46, Black, Sky);
                if (i % 3 == 0) c.Label("スナ", mx, 62, Black, Orange);
            }
        }
        c.Fill(20, 80, 10, 8, Sky);
        c.Text("アクティビティ (共有リンク・EEEU) を毎月", 34, 79, White, FontSize.Small);
        c.Fill(20, 94, 10, 8, Orange);
        c.Text("スナップショット (サイトの権限) を四半期ごと", 34, 93, White, FontSize.Small);
        c.Text("Reports > Data access governance", 20, 116, Lavender, FontSize.Small);
    }

    private static void OpOneDrive(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Person(c, 20, 30, Silver, "退職者");
        (string Act, bool Starts)[] acts = [("ライセンスを外す", false), ("サインインを止める", false), ("Entra ID から削除", true)];
        for (var i = 0; i < acts.Length; i++)
        {
            if (t < 0.3 + i * 0.5) break;
            var y = 24 + i * 18;
            c.Text(acts[i].Act, 60, y, White, FontSize.Small);
            if (acts[i].Starts) c.Label("削除の処理が始まる", 180, y, Black, Orange);
            else c.Text("→ 始まらない", 180, y, Slate, FontSize.Small);
        }
        Timeline(c, 30, 90, 320, P(t, 1.8, 3), [(0, "削除", White), (23, "7 日前に通知", Yellow), (30, "既定 30 日", Orange)], 30);
        c.Text("30〜3650 日 (OrphanedPersonalSitesRetentionPeriod)", 30, 122, Lavender, FontSize.Small);
    }

    /*================================================================ ステージ 10 */

    private static void UpRetire(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Label("2026-04-02", 20, 22, Black, Red);
        string[] gone = ["SharePoint アドイン", "Azure ACS", "SharePoint 2013 ワークフロー"];
        for (var i = 0; i < gone.Length; i++)
        {
            if (t < 0.3 + i * 0.4) break;
            var y = 42 + i * 20;
            Block(c, 20, y, 180, 16, gone[i], Slate, White);
            Cross(c, 206, y + 4, 7);
        }
        c.Text("→ 移行先", 240, 42, Silver, FontSize.Small);
        string[] to = ["SPFx", "Microsoft Entra ID", "Power Automate"];
        for (var i = 0; i < to.Length; i++)
            if (t > 1.6 + i * 0.3) c.Label(to[i], 240, 58 + i * 16, Black, Green);
    }

    private static void UpComing(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Fill(20, 70, 344, 2, Silver);
        (int X, string Date, string What, int Color)[] ev = [(40, "2026-04-02", "アドイン等の終了", Red), (180, "2027-03-01", "クラシック発行サイト作成不可", Orange), (310, "2028-10-01", "クラシックページ読み取り専用", Yellow)];
        for (var i = 0; i < ev.Length; i++)
        {
            if (t < 0.3 + i * 0.5) break;
            c.Circle(ev[i].X, 71, 4, ev[i].Color, true);
            c.TextCenter(ev[i].Date, ev[i].X, 50, ev[i].Color, FontSize.Small);
            var lines = PixelCanvas.Wrap(ev[i].What, 100, FontSize.Small);
            for (var j = 0; j < lines.Count; j++) c.TextCenter(lines[j], ev[i].X, 84 + j * 10, White, FontSize.Small);
        }
        var px = 20 + (int)(Loop(t, 6) / 6 * 344);
        c.Sprite("robot", px - 12, 22, 1, false, PicoRemap);
    }

    private static void UpMsDate(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(14, 22, 170, 92, White, Green);
        c.Text("控え (事前の調査)", 22, 30, Forest, FontSize.Small);
        c.Text("sharepoint-online-limits", 22, 44, Navy, FontSize.Small);
        var baseline = x.Spec.BaselineMsDate("https://learn.microsoft.com/en-us/office365/servicedescriptions/sharepoint-online-service-description/sharepoint-online-limits");
        c.Text($"ms.date {baseline}", 22, 58, Black, FontSize.Small);
        c.Window(200, 22, 170, 92, White, Sky);
        c.Text("今の Learn", 208, 30, Navy, FontSize.Small);
        c.Text("<meta name=\"ms.date\">", 208, 44, Slate, FontSize.Small);
        var now = t > 1.5 ? "2026-11-20 (例)" : Typed("2026-11-20 (例)", t, 10);
        c.Text($"ms.date {now}", 208, 58, Black, FontSize.Small);
        if (t > 1.8)
        {
            c.Label("新しい → ページ更新あり", 208, 80, Black, Orange);
            c.Arrow(184, 66, 198, 66, Orange);
        }
        c.Text("(例の日付は説明用。実際の確認は更新センターで)", 14, 124, Slate, FontSize.Small);
    }

    private static void UpTokens(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        // 控えた抜粋 (evidence) に照合語がそのまま入っている事実を例にする
        var fact = x.Spec.Snapshot.Facts.FirstOrDefault(f => f.Area == "limits" && f.Tokens.Count > 0 && f.Evidence.Contains(f.Tokens[0], StringComparison.OrdinalIgnoreCase))
                   ?? x.Spec.Snapshot.Facts[0];
        FactCard(c, x, fact.Id, 14, 22, 170, 2);
        var tokens = fact.Tokens.Take(2).ToList();
        c.Text("照合語:", 14, 64, Lavender, FontSize.Small);
        var tx = 60;
        foreach (var tk in tokens)
        {
            c.Label(PixelCanvas.Ellipsis(tk, 120, FontSize.Small), tx, 64, Black, Lavender);
            tx += Math.Min(120, PixelCanvas.Measure(tk, FontSize.Small)) + 8;
        }
        c.Window(196, 22, 178, 92, White, Sky);
        c.Text("取り直した本文", 204, 28, Navy, FontSize.Small);
        // 本文の例として、調べたときに控えた抜粋 (evidence) を出す
        var evidence = fact.Evidence;
        var body = PixelCanvas.Wrap(evidence, 162, FontSize.Small);
        for (var i = 0; i < body.Count && i < 4; i++) c.Text(body[i], 204, 44 + i * 11, Black, FontSize.Small);
        var found = t > 1.5;
        c.Label(found ? "ある → 一致" : "探し中…", 204, 96, Black, found ? Green : Silver);
        c.Text("無ければ「語が見当たらない」= 要確認", 14, 126, Orange, FontSize.Small);
    }

    private static void UpToc(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var toc = x.Spec.Snapshot.Pages.Where(p => p.Source == "toc").Take(8).ToList();
        c.Window(14, 20, 220, 108, Black, Yellow);
        c.Text($"toc.json (目次 {x.Spec.Snapshot.Pages.Count(p => p.Source == "toc")} ページ)", 20, 24, Yellow, FontSize.Small);
        for (var i = 0; i < toc.Count; i++)
            c.Text(PixelCanvas.Ellipsis(toc[i].Title.Replace(" - SharePoint in Microsoft 365", ""), 206, FontSize.Small), 20, 38 + i * 10, White, FontSize.Small);
        if (t > 1.2)
        {
            c.Label("+ 増えたページ", 246, 40, Black, Orange);
            c.Label("- 消えたページ", 246, 58, Black, Red);
            c.Text("→ 見張りに足す", 246, 78, Green, FontSize.Small);
            c.Text($"コマンドレット {x.Spec.Snapshot.Cmdlets.Count} 個も", 246, 96, Lavender, FontSize.Small);
            c.Text("一覧の増減を見る", 246, 108, Lavender, FontSize.Small);
        }
    }

    private static void UpReview(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Block(c, 20, 30, 100, 18, "要確認の事実", Orange);
        c.Arrow(120, 39, 150, 30, Yellow);
        c.Arrow(120, 39, 150, 62, Yellow);
        Block(c, 154, 22, 120, 18, "R 確認済み", Sky);
        Block(c, 154, 54, 120, 18, "E 値を書き換え", Green);
        c.Text("新しい ms.date が基準", 280, 26, Silver, FontSize.Small);
        c.Text("理由も残る", 280, 58, Silver, FontSize.Small);
        c.Window(20, 84, 344, 40, Black, Lavender);
        c.Text("控え (アプリに入っている仕様) はそのまま残る", 30, 92, White, FontSize.Small);
        c.Text("X で控えの値に戻せる / W でレポートを書き出す", 30, 106, Lavender, FontSize.Small);
    }
}
