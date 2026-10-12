using System.Text.Json;
using System.Text.RegularExpressions;

namespace SpQuest.Core.Learn;

/// <summary>目次の 1 項目 (ページへのリンクのあるものだけ)。</summary>
public sealed record TocEntry(string Title, string Url, string Path);

/// <summary>
/// Learn の目次 (toc.json) を平らにする。href は相対・「/」始まり・絶対 URL が混ざるので、
/// https://learn.microsoft.com/en-us/... の形にそろえ、? と # 以降と .md を落とす。
/// learn.microsoft.com 以外 (support.microsoft.com など) は見張れないので外す。
/// </summary>
public static partial class TocParser
{
    public const string SharePointToc = "https://learn.microsoft.com/en-us/sharepoint/toc.json";
    public const string ModulePage = "https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/";

    public static IReadOnlyList<TocEntry> Parse(string json, string tocUrl)
    {
        using var doc = JsonDocument.Parse(json);
        var list = new List<TocEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var baseUri = new Uri(tocUrl);
        if (doc.RootElement.TryGetProperty("items", out var items)) Walk(items, "", baseUri, list, seen);
        return list;
    }

    private static void Walk(JsonElement items, string parent, Uri baseUri, List<TocEntry> list, HashSet<string> seen)
    {
        foreach (var it in items.EnumerateArray())
        {
            var title = it.TryGetProperty("toc_title", out var t) ? t.GetString() ?? "" : "";
            var path = parent.Length == 0 ? title : parent + " > " + title;
            if (it.TryGetProperty("href", out var h) && Normalize(h.GetString(), baseUri) is { } url && seen.Add(url))
                list.Add(new TocEntry(title, url, path));
            if (it.TryGetProperty("children", out var ch)) Walk(ch, path, baseUri, list, seen);
        }
    }

    /// <summary>目次の href を見張れる URL にする。見張れないものは null。</summary>
    public static string? Normalize(string? href, Uri baseUri)
    {
        if (string.IsNullOrWhiteSpace(href) || href.StartsWith('#')) return null;
        href = href.Split('#')[0].Split('?')[0];
        Uri abs;
        if (href.StartsWith('/'))
            abs = new Uri("https://learn.microsoft.com/en-us" + href);
        else if (!Uri.TryCreate(href, UriKind.Absolute, out abs!))
            abs = new Uri(baseUri, href);
        if (!abs.Host.Equals("learn.microsoft.com", StringComparison.OrdinalIgnoreCase)) return null;
        var s = abs.GetLeftPart(UriPartial.Path);
        if (s.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) s = s[..^3];
        return Canonical(s);
    }

    /// <summary>比べるための正規形 (小文字・ロケールを en-us・末尾の / なし。モジュールの入口だけは / を残す)。</summary>
    public static string Canonical(string url)
    {
        var s = url.Trim();
        s = LocaleRegex().Replace(s, "learn.microsoft.com/en-us/");
        s = s.Split('#')[0].Split('?')[0];
        s = s.ToLowerInvariant();
        if (s.EndsWith('/') && !s.EndsWith(".powershell/", StringComparison.Ordinal)) s = s.TrimEnd('/');
        return s;
    }

    [GeneratedRegex(@"learn\.microsoft\.com/[a-z]{2}-[a-z]{2}/", RegexOptions.IgnoreCase)]
    private static partial Regex LocaleRegex();

    [GeneratedRegex(@"<td[^>]*>\s*<a[^>]*href=""(?<href>[^""]+)""[^>]*>(?<name>[A-Za-z]+-SPO[A-Za-z0-9]+)</a>", RegexOptions.IgnoreCase)]
    private static partial Regex CmdletRow();

    /// <summary>モジュールの入口ページの表から、コマンドレット名と URL を取る。</summary>
    public static IReadOnlyList<(string Name, string Url)> ParseModule(string html)
    {
        var result = new List<(string, string)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in CmdletRow().Matches(html))
        {
            var name = m.Groups["name"].Value;
            if (!seen.Add(name)) continue;
            var url = Normalize(System.Net.WebUtility.HtmlDecode(m.Groups["href"].Value), new Uri(ModulePage)) ?? "";
            result.Add((name, url));
        }
        return result;
    }
}
