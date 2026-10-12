using System.Text;

namespace SpQuest.Core.Learn;

/// <summary>照合語 1 つの結果。Excerpt は本文の中でその語が出てきたあたり。</summary>
public sealed record TokenHit(string Token, bool Found, string Excerpt);

/// <summary>
/// 事実の照合語が、取り直したページの本文にまだあるかを調べる。
/// 大文字小文字・空白の数・ハイフンと空白の違い・ノーブレークスペースは同じとみなす。
/// (表記を広げすぎると「ある」の判定が嘘になるので、これ以上は緩めない)
/// </summary>
public static class TokenMatcher
{
    public static string Normalize(string s)
    {
        var sb = new StringBuilder(s.Length);
        var space = false;
        foreach (var raw in s)
        {
            var c = raw switch
            {
                ' ' or ' ' or ' ' or '\t' or '\r' or '\n' => ' ',
                '‐' or '‑' or '‒' or '–' or '—' or '-' => ' ',
                '’' or '‘' => '\'',
                '“' or '”' => '"',
                _ => char.ToLowerInvariant(raw),
            };
            if (c == ' ')
            {
                if (!space && sb.Length > 0) sb.Append(' ');
                space = true;
                continue;
            }
            space = false;
            sb.Append(c);
        }
        return sb.ToString().TrimEnd();
    }

    public static IReadOnlyList<TokenHit> Match(IEnumerable<string> tokens, string text)
    {
        var norm = Normalize(text);
        var list = new List<TokenHit>();
        foreach (var t in tokens.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            var nt = Normalize(t);
            var i = norm.IndexOf(nt, StringComparison.Ordinal);
            list.Add(new TokenHit(t, i >= 0, i >= 0 ? Excerpt(norm, i, nt.Length) : ""));
        }
        return list;
    }

    /// <summary>見つかった位置の前後 70 文字ほど。</summary>
    public static string Excerpt(string norm, int index, int length, int around = 70)
    {
        var s = Math.Max(0, index - around);
        var e = Math.Min(norm.Length, index + length + around);
        return (s > 0 ? "…" : "") + norm[s..e] + (e < norm.Length ? "…" : "");
    }
}
