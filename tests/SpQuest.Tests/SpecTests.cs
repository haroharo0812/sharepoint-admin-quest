using System.Text.RegularExpressions;
using SpQuest.Core.Content;
using SpQuest.Core.Learn;
using SpQuest.Core.Spec;

namespace SpQuest.Tests;

internal static class Shared
{
    public static readonly SpecSnapshot Snapshot = SpecSnapshot.LoadEmbedded();

    public static SpecView View(SpecStore? store = null) => new(Snapshot, store ?? SpecStore.InMemory());

    public static string TempDir()
    {
        var d = Path.Combine(Path.GetTempPath(), "spquest_test_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(d);
        return d;
    }
}

/// <summary>出荷する仕様の控え (spec.json) の検査。</summary>
public static class SnapshotTests
{
    [Test]
    public static void 控えが読めて件数がそろう()
    {
        var s = Shared.Snapshot;
        Assert.True(s.Facts.Count >= 500, $"事実 {s.Facts.Count}");
        Assert.True(s.Ops.Count >= 60, $"運用 {s.Ops.Count}");
        Assert.True(s.Pages.Count(p => p.Source == "toc") >= 300, "目次のページ");
        Assert.True(s.Cmdlets.Count >= 250, $"コマンドレット {s.Cmdlets.Count}");
        Assert.True(s.TenantParams.Count >= 200, $"Set-SPOTenant {s.TenantParams.Count}");
        Assert.True(s.SiteParams.Count >= 50, $"Set-SPOSite {s.SiteParams.Count}");
        Assert.Equal(6, s.Areas.Count);
        Assert.True(Regex.IsMatch(s.Baseline, @"^\d{4}-\d{2}-\d{2}$"), s.Baseline);
    }

    [Test]
    public static void 事実の_ID_は重複せず分野は決まったもの()
    {
        var s = Shared.Snapshot;
        Assert.Equal(s.Facts.Count, s.Facts.Select(f => f.Id).Distinct().Count());
        Assert.Equal(s.Ops.Count, s.Ops.Select(o => o.Id).Distinct().Count());
        var areas = s.Areas.Select(a => a.Key).ToHashSet();
        Assert.True(s.Facts.All(f => areas.Contains(f.Area)), "分野");
        Assert.True(s.Ops.All(o => areas.Contains(o.Area)), "分野 (運用)");
    }

    [Test]
    public static void 事実は_Learn_の英語版が出典で日付と照合語がある()
    {
        foreach (var f in Shared.Snapshot.Facts)
        {
            Assert.True(f.Url.StartsWith("https://learn.microsoft.com/en-us/", StringComparison.Ordinal), $"{f.Id} {f.Url}");
            Assert.True(Regex.IsMatch(f.MsDate, @"^\d{4}-\d{2}-\d{2}"), $"{f.Id} ms.date {f.MsDate}");
            Assert.True(f.Tokens.Count is >= 1 and <= 4, $"{f.Id} 照合語の数");
            Assert.True(f.Topic.Length > 0 && f.Value.Length > 0, f.Id);
        }
    }

    [Test]
    public static void 照合語に_1_桁の数字だけの語は無い()
    {
        foreach (var f in Shared.Snapshot.Facts)
            foreach (var t in f.Tokens)
                Assert.False(Regex.IsMatch(t.Trim(), @"^\d$"), $"{f.Id} の照合語「{t}」は 1 桁の数字");
    }

    [Test]
    public static void 運用作業の時期は決まったもの()
    {
        string[] whens = ["初期設定", "日次", "週次", "月次", "四半期", "随時", "障害時"];
        foreach (var o in Shared.Snapshot.Ops)
        {
            Assert.True(whens.Contains(o.When), $"{o.Id} {o.When}");
            Assert.True(o.Steps.Count > 0 || o.Ps.Length > 0 || o.Ui.Length > 0, $"{o.Id} 手順が空");
            Assert.True(o.Url.StartsWith("https://learn.microsoft.com/en-us/", StringComparison.Ordinal), o.Id);
        }
    }

    /// <summary>運用作業の PowerShell に出てくる SPO のコマンドレットは、モジュールの一覧に実在する。</summary>
    [Test]
    public static void 運用の_PowerShell_のコマンドレットは一覧に実在する()
    {
        var known = Shared.Snapshot.Cmdlets.Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var o in Shared.Snapshot.Ops)
            foreach (Match m in Regex.Matches(o.Ps, @"\b[A-Z][a-z]+-SPO[A-Za-z0-9]+\b"))
                Assert.True(known.Contains(m.Value), $"{o.Id}: {m.Value} がモジュールの一覧に無い");
    }

    /// <summary>Set-SPOTenant / Set-SPOSite のパラメーターは、リファレンスの構文にあるものだけを使っている。</summary>
    [Test]
    public static void 運用の_Set_SPOTenant_と_Set_SPOSite_の引数は実在する()
    {
        var s = Shared.Snapshot;
        foreach (var o in s.Ops)
            foreach (var line in o.Ps.Split('\n'))
            {
                var t = line.Trim();
                var set = t.StartsWith("Set-SPOTenant ", StringComparison.Ordinal) ? s.TenantParams
                    : t.StartsWith("Set-SPOSite ", StringComparison.Ordinal) ? s.SiteParams : null;
                if (set is null) continue;
                foreach (Match m in Regex.Matches(t, @"\s-([A-Za-z][A-Za-z0-9]+)"))
                    Assert.True(set.Contains(m.Groups[1].Value, StringComparer.OrdinalIgnoreCase), $"{o.Id}: -{m.Groups[1].Value} が {t.Split(' ')[0]} に無い");
            }
    }

    [Test]
    public static void 目次のページは_learn_microsoft_com_だけで重複しない()
    {
        var urls = Shared.Snapshot.Pages.Select(p => TocParser.Canonical(p.Url)).ToList();
        Assert.Equal(urls.Count, urls.Distinct().Count());
        Assert.True(urls.All(u => u.StartsWith("https://learn.microsoft.com/en-us/", StringComparison.Ordinal)));
    }

    [Test]
    public static void 台本の根拠_ID_はすべて控えにある()
    {
        var s = Shared.Snapshot;
        foreach (var st in StageCatalog.All)
        {
            foreach (var b in st.Beats)
                foreach (var r in b.Refs)
                    Assert.NotNull(s.Fact(r), $"STAGE {st.No} {b.Scene}: {r} が無い");
            foreach (var q in st.Quiz.Where(q => q.Ref.Length > 0))
                Assert.NotNull(s.Fact(q.Ref), $"STAGE {st.No} クイズ: {q.Ref} が無い");
        }
    }

    [Test]
    public static void 根拠を持つコマが十分にある()
    {
        var beats = StageCatalog.All.SelectMany(s => s.Beats).ToList();
        Assert.True(beats.Count(b => b.Refs.Length > 0) >= beats.Count - 6, "根拠の無いコマが多すぎる");
    }

    [Test]
    public static void 工房とステージが使う事実の_ID_が実在する()
    {
        var s = Shared.Snapshot;
        foreach (var id in Core.Sim.LimitsTable.Create().Select(l => l.Ref)
                     .Concat(Core.Sim.PermissionSim.Steps.Select(p => p.Ref))
                     .Concat(new Core.Sim.StorageSim().Lines.Select(l => l.Ref))
                     .Concat(new Core.Sim.SharingSim().TryShare(Core.Sim.Recipient.NewExternal).Refs)
                     .Concat(["LIM-017", "SHR-024"]))
            Assert.NotNull(s.Fact(id), id);
    }
}

/// <summary>照合語の比べ方。</summary>
public static class TokenMatcherTests
{
    [Test]
    public static void 大文字小文字と空白とハイフンを同じとみなす()
    {
        var hits = TokenMatcher.Match(["List View Threshold", "long-term", "25 TB"], "the list   view threshold and Long Term servicing up to 25 TB");
        Assert.True(hits.All(h => h.Found), string.Join(",", hits.Where(h => !h.Found).Select(h => h.Token)));
    }

    [Test]
    public static void 無い語は見つからないと言う()
    {
        var hits = TokenMatcher.Match(["5,000", "93 days"], "the limit is 5000 items and 30 days");
        Assert.False(hits[0].Found, "桁区切りの違いは別の語");
        Assert.False(hits[1].Found);
    }

    [Test]
    public static void 抜粋は見つかったあたりを返す()
    {
        var text = new string('a', 300) + " recycle bin 93 days " + new string('b', 300);
        var h = TokenMatcher.Match(["93 days"], text)[0];
        Assert.True(h.Excerpt.Contains("93 days") && h.Excerpt.StartsWith('…') && h.Excerpt.EndsWith('…'), h.Excerpt);
    }
}

/// <summary>目次とモジュールのページの読み方。</summary>
public static class TocParserTests
{
    [Test]
    public static void 相対_スラッシュ始まり_外部_md_クエリを正規化する()
    {
        var b = new Uri(TocParser.SharePointToc);
        Assert.Equal("https://learn.microsoft.com/en-us/sharepoint/manage-lock-status", TocParser.Normalize("manage-lock-status", b));
        Assert.Equal("https://learn.microsoft.com/en-us/sharepoint/homesites/create-dashboard", TocParser.Normalize("homesites/create-dashboard", b));
        Assert.Equal("https://learn.microsoft.com/en-us/microsoft-365/copilot/get-ready", TocParser.Normalize("/microsoft-365/copilot/get-ready?bc=%2FSharePoint%2Ftoc.json&toc=x", b));
        Assert.Equal("https://learn.microsoft.com/en-us/sharepoint/sites-pages/use-template", TocParser.Normalize("/SharePoint/sites-pages/use-template.md", b));
        Assert.Null(TocParser.Normalize("https://support.microsoft.com/sharepoint/resources-web-part", b));
        Assert.Null(TocParser.Normalize("#top", b));
        Assert.Null(TocParser.Normalize("", b));
    }

    [Test]
    public static void 正規形はロケールと末尾と大文字をそろえる()
    {
        Assert.Equal("https://learn.microsoft.com/en-us/sharepoint/x", TocParser.Canonical("https://learn.microsoft.com/ja-JP/SharePoint/X/?view=a#b"));
        Assert.Equal(TocParser.ModulePage, TocParser.Canonical(TocParser.ModulePage));
    }

    [Test]
    public static void 目次を平らにして場所を付ける()
    {
        var json = """{"items":[{"toc_title":"SharePoint","children":[{"toc_title":"Sharing","children":[{"toc_title":"Overview","href":"external-sharing-overview"},{"toc_title":"Dup","href":"external-sharing-overview"}]},{"toc_title":"Ext","href":"https://support.microsoft.com/x"}]}]}""";
        var list = TocParser.Parse(json, TocParser.SharePointToc);
        Assert.Equal(1, list.Count);
        Assert.Equal("SharePoint > Sharing > Overview", list[0].Path);
    }

    [Test]
    public static void モジュールのページからコマンドレットを取る()
    {
        var html = """<table><tr><td><a href="get-sposite?view=sharepoint-ps" data-linktype="relative-path">Get-SPOSite</a></td><td>x</td></tr><tr><td><a href="set-spotenant?view=sharepoint-ps">Set-SPOTenant</a></td></tr></table>""";
        var list = TocParser.ParseModule(html);
        Assert.Equal(2, list.Count);
        Assert.Equal("https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/get-sposite", list[0].Url);
    }
}
