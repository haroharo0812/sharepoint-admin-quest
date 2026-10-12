using System.Net;
using System.Text;
using SpQuest.Core.Spec;

namespace SpQuest.Core.Kit;

/// <summary>
/// 運用キットを書き出す。
/// 01 運用手順書 (HTML)・02 仕様一覧 (CSV)・03 点検用 (読み取りだけの PowerShell)・04 設定変更の例 (すべてコメントにした PowerShell)・
/// 05 コマンドレット一覧 (CSV)・06 確かめきれなかったこと (テキスト)。
/// PowerShell はコマンドレットのリファレンスで存在を確かめたものだけ。実際のテナントでは動かしていない。
/// </summary>
public static class KitWriter
{
    public static readonly string[] WhenOrder = ["初期設定", "日次", "週次", "月次", "四半期", "随時", "障害時"];

    public static IReadOnlyList<string> Write(string dir, SpecView v)
    {
        Directory.CreateDirectory(dir);
        var files = new List<(string Name, string Text, bool Bom)>
        {
            ("01_運用手順書.html", Runbook(v), false),
            ("02_仕様一覧.csv", UpdateReport.Csv(v), true),
            ("03_点検用_読み取りのみ.ps1", ReadOnlyScript(v), true),
            ("04_設定変更の例_コメント.ps1", ChangeScript(v), true),
            ("05_コマンドレット一覧.csv", Cmdlets(v), true),
            ("06_確かめきれなかったこと.txt", string.Join(Environment.NewLine, v.Snapshot.Unverified.Select(u => "・" + u)), true),
        };
        var written = new List<string>();
        foreach (var (name, text, bom) in files)
        {
            var path = Path.Combine(dir, name);
            File.WriteAllText(path, text, new UTF8Encoding(bom));
            written.Add(path);
        }
        return written;
    }

    private static string H(string s) => WebUtility.HtmlEncode(s);

    public static string Runbook(SpecView v)
    {
        var s = v.Snapshot;
        var sb = new StringBuilder();
        sb.Append("""
            <!doctype html><html lang="ja"><head><meta charset="utf-8"><title>SharePoint 運用手順書</title>
            <style>body{font-family:"Yu Gothic UI",sans-serif;margin:24px;color:#222;max-width:1100px}h1{font-size:22px}h2{font-size:18px;border-left:6px solid #0b6a3a;padding-left:8px;margin-top:32px}
            h3{font-size:15px;margin:18px 0 6px}.box{border:1px solid #ccc;border-radius:4px;padding:8px 12px;margin:6px 0 14px}pre{background:#f3f3f3;padding:8px;white-space:pre-wrap;font-family:Consolas,monospace;font-size:12px}
            .meta{color:#666;font-size:12px}.note{color:#9a4a00}table{border-collapse:collapse;font-size:13px}td,th{border:1px solid #bbb;padding:3px 6px}</style></head><body>
            """);
        sb.Append("<h1>SharePoint 運用手順書 (管理者クエスト SharePoint 編 から書き出し)</h1>");
        sb.Append($"<p class=\"meta\">Microsoft Learn (英語版) で {H(s.Baseline)} に確かめた内容。PowerShell はコマンドレットのリファレンスで存在を確かめたものだけを載せ、実際のテナントでは動かしていません。まず検証用のテナント・サイトで試してください。</p>");
        sb.Append("<p class=\"meta\">準備: <code>Install-Module -Name Microsoft.Online.SharePoint.PowerShell -Scope CurrentUser</code> → <code>Connect-SPOService -Url https://&lt;テナント&gt;-admin.sharepoint.com</code></p>");
        sb.Append("<table><tr><th>時期</th><th>作業の数</th></tr>");
        foreach (var w in WhenOrder) sb.Append($"<tr><td>{H(w)}</td><td>{s.Ops.Count(o => o.When == w)}</td></tr>");
        sb.Append("</table>");
        foreach (var w in WhenOrder)
        {
            var ops = s.Ops.Where(o => o.When == w).OrderBy(o => o.Id).ToList();
            if (ops.Count == 0) continue;
            sb.Append($"<h2>{H(w)}</h2>");
            foreach (var o in ops)
            {
                sb.Append($"<h3>{H(o.Task)} <span class=\"meta\">({H(o.Id)} / {H(s.AreaName(o.Area))})</span></h3><div class=\"box\">");
                if (o.Ui.Length > 0) sb.Append($"<p>画面: <b>{H(o.Ui)}</b></p>");
                if (o.Steps.Count > 0)
                {
                    sb.Append("<ol>");
                    foreach (var st in o.Steps) sb.Append($"<li>{H(st)}</li>");
                    sb.Append("</ol>");
                }
                if (o.Ps.Length > 0) sb.Append($"<pre>{H(o.Ps)}</pre>");
                if (o.Notes.Length > 0) sb.Append($"<p class=\"note\">注意: {H(o.Notes)}</p>");
                sb.Append($"<p class=\"meta\">出典: <a href=\"{H(o.Url)}\" target=\"_blank\" rel=\"noopener\">{H(o.Url)}</a> (ms.date {H(o.MsDate)})</p></div>");
            }
        }
        sb.Append("</body></html>");
        return sb.ToString();
    }

    /// <summary>設定を変えないコマンド (Get- と、その結果の書き出し) だけの行か。</summary>
    public static bool IsReadOnly(string line)
    {
        var t = line.Trim();
        if (t.Length == 0) return false;
        var first = t.Split(' ', 2)[0];
        if (!first.StartsWith("Get-", StringComparison.OrdinalIgnoreCase)) return false;
        var allowedAfterPipe = new[] { "Select-Object", "Select", "Export-Csv", "FT", "Format-Table", "Where-Object", "Sort-Object" };
        foreach (var seg in t.Split('|').Skip(1))
        {
            var cmd = seg.Trim().Split(' ', 2)[0];
            if (!allowedAfterPipe.Contains(cmd, StringComparer.OrdinalIgnoreCase) && !cmd.StartsWith("Get-", StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    /// <summary>そのまま動かせる行か (例の URL・&lt;置き換える所&gt;・未定義の変数を含まない)。</summary>
    public static bool Generic(string line) =>
        !line.Contains('<') && !line.Contains("contoso", StringComparison.OrdinalIgnoreCase) && !line.Contains("fabrikam", StringComparison.OrdinalIgnoreCase)
        && !System.Text.RegularExpressions.Regex.IsMatch(line, @"\$(?!true\b|false\b|null\b)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static string Header(string title, string baseline) =>
        $"""
        # {title}
        # 管理者クエスト SharePoint 編 が書き出したもの。Microsoft Learn で {baseline} に確かめたコマンドレットだけを使う。
        # 実際のテナントでは動かしていない。まず検証用のテナント・サイトで試すこと。
        # 準備: Install-Module -Name Microsoft.Online.SharePoint.PowerShell -Scope CurrentUser
        param([Parameter(Mandatory = $true)][string]$AdminUrl)   # 例 https://contoso-admin.sharepoint.com
        Connect-SPOService -Url $AdminUrl

        """;

    public static string ReadOnlyScript(SpecView v)
    {
        var sb = new StringBuilder(Header("点検用 (読み取りのみ・設定は変えない)", v.Snapshot.Baseline));
        foreach (var o in v.Snapshot.Ops.OrderBy(o => Array.IndexOf(WhenOrder, o.When)).ThenBy(o => o.Id))
        {
            var lines = o.Ps.Split('\n').Select(l => l.TrimEnd('\r')).Where(IsReadOnly).Where(Generic).ToList();
            if (lines.Count == 0) continue;
            sb.AppendLine($"# ---- {o.When}: {o.Task} ({o.Id})");
            foreach (var l in lines) sb.AppendLine(l);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static string ChangeScript(SpecView v)
    {
        var sb = new StringBuilder(Header("設定変更の例 (すべてコメントにしてある。値と URL を直してから 1 行ずつ外す)", v.Snapshot.Baseline));
        foreach (var o in v.Snapshot.Ops.Where(o => o.Ps.Length > 0).OrderBy(o => Array.IndexOf(WhenOrder, o.When)).ThenBy(o => o.Id))
        {
            sb.AppendLine($"# ---- {o.When}: {o.Task} ({o.Id})");
            if (o.Notes.Length > 0) sb.AppendLine($"#   注意: {o.Notes}");
            sb.AppendLine($"#   出典: {o.Url}");
            foreach (var l in o.Ps.Split('\n')) sb.AppendLine("# " + l.TrimEnd('\r'));
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static string Cmdlets(SpecView v)
    {
        var sb = new StringBuilder("名前,分類,このアプリの運用作業で使う,リファレンス\n");
        foreach (var c in v.Snapshot.Cmdlets) sb.AppendLine($"\"{c.Name}\",\"{c.Group}\",{(c.Used ? "はい" : "")},\"{c.Url}\"");
        return sb.ToString();
    }
}
