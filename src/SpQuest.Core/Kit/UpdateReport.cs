using System.Net;
using System.Text;
using SpQuest.Core.Spec;

namespace SpQuest.Core.Kit;

/// <summary>
/// 更新の確認結果を HTML と CSV に書き出す (管理者が読んで、値を直すか確認済みにする材料)。
/// 外部リンクは新しいタブで開く。
/// </summary>
public static class UpdateReport
{
    private static string H(string s) => WebUtility.HtmlEncode(s);

    private static string A(string url, string text) => $"<a href=\"{H(url)}\" target=\"_blank\" rel=\"noopener\">{H(text)}</a>";

    public static IReadOnlyList<string> Write(string dir, SpecView v, DateTime? now = null)
    {
        Directory.CreateDirectory(dir);
        var stamp = (now ?? DateTime.Now).ToString("yyyyMMdd_HHmm");
        var html = Path.Combine(dir, $"Learn更新レポート_{stamp}.html");
        var csv = Path.Combine(dir, $"Learn更新レポート_{stamp}_事実.csv");
        File.WriteAllText(html, Html(v), new UTF8Encoding(false));
        File.WriteAllText(csv, Csv(v), new UTF8Encoding(true));
        return [html, csv];
    }

    public static string Html(SpecView v)
    {
        var s = v.Snapshot;
        var st = v.Store.State;
        var sb = new StringBuilder();
        sb.Append("""
            <!doctype html><html lang="ja"><head><meta charset="utf-8"><title>Learn 更新レポート (SharePoint)</title>
            <style>body{font-family:"Yu Gothic UI",sans-serif;margin:24px;color:#222}h1{font-size:22px}h2{font-size:18px;border-left:6px solid #0b6a3a;padding-left:8px;margin-top:28px}
            table{border-collapse:collapse;width:100%;font-size:13px}th,td{border:1px solid #bbb;padding:4px 6px;vertical-align:top}th{background:#eef5f0}
            .ng{color:#b00020;font-weight:bold}.up{color:#b85c00;font-weight:bold}.ok{color:#0b6a3a}.mut{color:#777}code{font-family:Consolas,monospace}</style></head><body>
            """);
        sb.Append("<h1>Microsoft Learn 更新レポート (SharePoint 管理)</h1>");
        sb.Append($"<p>控え (事前調査) の日付: {H(s.Baseline)}　/　最後の確認: {(st.LastRun is { } r ? r.ToString("yyyy-MM-dd HH:mm") : "まだ")}　({H(st.LastMode)}・{st.LastSeconds:0} 秒)</p>");
        sb.Append("<p class=\"mut\">値は自動では書き換えません。「ページ更新あり」「語が見当たらない」の事実は、リンク先を読んで、アプリの仕様書庫で「確認済み」にするか値を書き換えてください。</p>");

        var groups = s.Facts.GroupBy(v.Status).ToDictionary(g => g.Key, g => g.Count());
        sb.Append("<h2>まとめ</h2><table><tr><th>状態</th><th>事実の件数</th></tr>");
        foreach (FactStatus fs in Enum.GetValues<FactStatus>())
            sb.Append($"<tr><td>{H(SpecView.StatusText(fs))}</td><td>{groups.GetValueOrDefault(fs)}</td></tr>");
        sb.Append("</table>");

        sb.Append("<h2>要確認の事実</h2><table><tr><th>ID</th><th>見出し</th><th>状態</th><th>今の値</th><th>無い照合語</th><th>ms.date (基準→今)</th><th>出典</th></tr>");
        foreach (var f in s.Facts.Where(f => SpecView.NeedsAttention(v.Status(f))))
        {
            var c = v.FactResult(f);
            var p = v.Check(f.Url);
            var css = v.Status(f) == FactStatus.PageUpdated ? "up" : "ng";
            sb.Append($"<tr><td>{H(f.Id)}</td><td>{H(f.Topic)}</td><td class=\"{css}\">{H(SpecView.StatusText(v.Status(f)))}</td><td>{H(v.Value(f))}</td>");
            sb.Append($"<td><code>{H(string.Join(" / ", c?.Missing ?? []))}</code></td><td>{H(v.BaselineMsDate(f.Url))} → {H(p?.MsDate ?? "")}</td><td>{A(f.Url, p?.Title is { Length: > 0 } t ? t : f.Url)}</td></tr>");
        }
        sb.Append("</table>");

        var pages = v.WatchList(RefreshMode.All).Select(p => (Page: p, State: v.PageState(p.Url))).Where(x => x.State is not (PageStatus.Same or PageStatus.NotChecked)).ToList();
        sb.Append($"<h2>変化のあったページ ({pages.Count})</h2><table><tr><th>状態</th><th>ページ</th><th>目次の場所</th><th>ms.date (基準→今)</th><th>備考</th></tr>");
        foreach (var (p, state) in pages.OrderBy(x => x.State))
        {
            var c = v.Check(p.Url);
            var note = state == PageStatus.Moved ? "転送先: " + (c?.FinalUrl ?? "") : c?.Error ?? "";
            sb.Append($"<tr><td class=\"{(state == PageStatus.Updated ? "up" : "ng")}\">{H(PageText(state))}</td><td>{A(p.Url, c?.Title is { Length: > 0 } t ? t : p.Title)}</td><td>{H(p.Path)}</td><td>{H(v.BaselineMsDate(p.Url))} → {H(c?.MsDate ?? "")}</td><td>{H(note)}</td></tr>");
        }
        sb.Append("</table>");

        Diff(sb, "目次 (toc.json) の差分", st.Toc);
        Diff(sb, "コマンドレット一覧の差分", st.Cmdlets);

        var edits = v.Store.Review.Edits;
        sb.Append($"<h2>管理者が書き換えた値 ({edits.Count})</h2><table><tr><th>ID</th><th>控えの値</th><th>書き換えた値</th><th>理由・根拠</th><th>日時</th></tr>");
        foreach (var (id, e) in edits.OrderBy(x => x.Key))
            sb.Append($"<tr><td>{H(id)}</td><td>{H(s.Fact(id)?.Value ?? "")}</td><td>{H(e.Value)}</td><td>{H(e.Note)}</td><td>{e.EditedAt:yyyy-MM-dd HH:mm}</td></tr>");
        sb.Append("</table></body></html>");
        return sb.ToString();
    }

    private static void Diff(StringBuilder sb, string title, CatalogDiff? d)
    {
        sb.Append($"<h2>{H(title)}</h2>");
        if (d is null)
        {
            sb.Append("<p class=\"mut\">まだ確認していません。</p>");
            return;
        }
        if (d.Error.Length > 0) sb.Append($"<p class=\"ng\">{H(d.Error)}</p>");
        sb.Append($"<p>今の件数 {d.Total}　増えた {d.Added.Count}　消えた {d.Removed.Count}</p><table><tr><th>増減</th><th>名前</th><th>場所</th></tr>");
        foreach (var p in d.Added) sb.Append($"<tr><td class=\"up\">増えた</td><td>{A(p.Url, p.Title)}</td><td>{H(p.Path)}</td></tr>");
        foreach (var p in d.Removed) sb.Append($"<tr><td class=\"ng\">消えた</td><td>{A(p.Url, p.Title)}</td><td>{H(p.Path)}</td></tr>");
        sb.Append("</table>");
    }

    public static string PageText(PageStatus s) => s switch
    {
        PageStatus.Same => "変化なし",
        PageStatus.Updated => "更新あり",
        PageStatus.Moved => "移動",
        PageStatus.Gone => "無くなった",
        PageStatus.Failed => "取得失敗",
        _ => "未確認",
    };

    private static string Q(string s) => "\"" + s.Replace("\"", "\"\"").Replace("\r\n", " ").Replace('\n', ' ') + "\"";

    public static string Csv(SpecView v)
    {
        var sb = new StringBuilder();
        sb.AppendLine("ID,分野,小分類,見出し,状態,値,控えの値,照合語,無い照合語,基準のms.date,今のms.date,出典URL");
        foreach (var f in v.Snapshot.Facts)
        {
            var c = v.FactResult(f);
            sb.AppendLine(string.Join(",", Q(f.Id), Q(v.Snapshot.AreaName(f.Area)), Q(f.Group), Q(f.Topic), Q(SpecView.StatusText(v.Status(f))),
                Q(v.Value(f)), Q(f.Value), Q(string.Join(" / ", f.Tokens)), Q(string.Join(" / ", c?.Missing ?? [])),
                Q(v.BaselineMsDate(f.Url)), Q(v.Check(f.Url)?.MsDate ?? ""), Q(f.Url)));
        }
        return sb.ToString();
    }
}
