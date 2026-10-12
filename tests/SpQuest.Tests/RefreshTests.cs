using SpQuest.Core.Kit;
using SpQuest.Core.Learn;
using SpQuest.Core.Spec;

namespace SpQuest.Tests;

/// <summary>Learn の更新確認 (取り直し・比較・確認済み・書き換え・保存)。通信しない Learn を使う。</summary>
public static class RefreshTests
{
    private static RefreshSummary Run(SpecView v, FakeLearn f, RefreshMode mode = RefreshMode.All) =>
        new RefreshRunner(f, v).RunAsync(mode, null, CancellationToken.None).GetAwaiter().GetResult();

    [Test]
    public static void 変化が無ければ全部一致()
    {
        var v = Shared.View();
        var s = Run(v, new FakeLearn(v.Snapshot));
        Assert.Equal(0, s.Updated + s.Moved + s.Gone + s.Failed);
        Assert.Equal(v.Snapshot.Facts.Count, s.FactsOk);
        Assert.Equal(0, s.TocAdded + s.TocRemoved + s.CmdletsAdded + s.CmdletsRemoved);
        Assert.True(v.Snapshot.Facts.All(f => v.Status(f) == FactStatus.Ok));
    }

    [Test]
    public static void 確認する前は未確認()
    {
        var v = Shared.View();
        Assert.True(v.Snapshot.Facts.All(f => v.Status(f) == FactStatus.NotChecked));
    }

    [Test]
    public static void ms_date_が新しくなるとページ更新あり()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var fact = v.Snapshot.Fact("SHR-024")!;
        fake.Bumped[fact.Url] = "2099-01-01";
        var s = Run(v, fake);
        Assert.Equal(1, s.Updated);
        Assert.Equal(FactStatus.PageUpdated, v.Status(fact));
        Assert.Equal(PageStatus.Updated, v.PageState(fact.Url));
        // 同じページの事実はすべて「ページ更新あり」
        foreach (var f in v.Snapshot.Facts.Where(x => TocParser.Canonical(x.Url) == TocParser.Canonical(fact.Url)))
            Assert.Equal(FactStatus.PageUpdated, v.Status(f));
    }

    [Test]
    public static void 照合語が消えると語が見当たらない()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var fact = v.Snapshot.Fact("LIM-017")!;
        fake.Removed[fact.Url] = [.. fact.Tokens];
        Run(v, fake);
        Assert.Equal(FactStatus.TokenMissing, v.Status(fact));
        Assert.Equal(fact.Tokens.Count, v.FactResult(fact)!.Missing.Count);
    }

    [Test]
    public static void ナビゲーションの文字は本文に数えない()
    {
        // FakeLearn は <nav> に「25 TB」を入れている。本文から消したら見当たらないになる
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var fact = v.Snapshot.Facts.First(f => f.Tokens.Contains("25 TB"));
        fake.Removed[fact.Url] = ["25 TB"];
        Run(v, fake);
        Assert.True(v.FactResult(fact)!.Missing.Contains("25 TB"));
    }

    [Test]
    public static void 消えたページと転送されたページ()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var gone = v.Snapshot.Fact("SITE-030")!.Url;
        var moved = v.Snapshot.Fact("CNT-002")!.Url;
        fake.GonePages.Add(gone);
        fake.Moved[moved] = "https://learn.microsoft.com/en-us/sharepoint/somewhere-else";
        var s = Run(v, fake);
        Assert.Equal(1, s.Gone);
        Assert.Equal(1, s.Moved);
        Assert.Equal(FactStatus.PageProblem, v.Status(v.Snapshot.Fact("SITE-030")!));
        Assert.Equal(FactStatus.PageProblem, v.Status(v.Snapshot.Fact("CNT-002")!));
        Assert.True(v.Check(moved)!.FinalUrl.Contains("somewhere-else"));
    }

    [Test]
    public static void 調べたときから転送されていたページは移動とみなさない()
    {
        var v = Shared.View();
        var p = v.Snapshot.Pages.FirstOrDefault(x => x.Final.Length > 0);
        Assert.NotNull(p, "控えに転送のあるページがある前提");
        Run(v, new FakeLearn(v.Snapshot));
        Assert.Equal(PageStatus.Same, v.PageState(p!.Url));
    }

    [Test]
    public static void 目次とコマンドレットの増減を出す()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        fake.ExtraToc.Add(("New page", "brand-new-page"));
        var dropped = v.Snapshot.Pages.First(p => p.Source == "toc");
        fake.DroppedToc.Add(TocParser.Canonical(dropped.Url));
        fake.ExtraCmdlets.Add("Get-SPONewThing");
        fake.DroppedCmdlets.Add(v.Snapshot.Cmdlets[0].Name);
        var s = Run(v, fake);
        Assert.Equal(1, s.TocAdded);
        Assert.Equal(1, s.TocRemoved);
        Assert.Equal(1, s.CmdletsAdded);
        Assert.Equal(1, s.CmdletsRemoved);
        Assert.Equal("https://learn.microsoft.com/en-us/sharepoint/brand-new-page", v.Store.State.Toc!.Added[0].Url);
        Assert.Equal("Get-SPONewThing", v.Store.State.Cmdlets!.Added[0].Title);
    }

    [Test]
    public static void 見張りに足したページは次から取り直し差分から消える()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        fake.ExtraToc.Add(("New page", "brand-new-page"));
        Run(v, fake);
        var before = v.WatchList(RefreshMode.All).Count;
        v.Watch(v.Store.State.Toc!.Added[0]);
        Assert.Equal(before + 1, v.WatchList(RefreshMode.All).Count);
        var s = Run(v, fake);
        Assert.Equal(0, s.TocAdded);
        Assert.NotNull(v.Check("https://learn.microsoft.com/en-us/sharepoint/brand-new-page"));
    }

    [Test]
    public static void 出典だけの確認は目次のページを取らない()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var s = Run(v, fake, RefreshMode.Sources);
        Assert.True(s.Pages < v.WatchList(RefreshMode.All).Count);
        Assert.Equal(v.WatchList(RefreshMode.Sources).Count + 2, fake.Calls);
    }

    [Test]
    public static void 確認済みにすると次の確認でも更新ありに戻らない()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var fact = v.Snapshot.Fact("SHR-024")!;
        fake.Bumped[fact.Url] = "2099-01-01";
        Run(v, fake);
        v.MarkReviewed(fact);
        Assert.Equal(FactStatus.Ok, v.Status(fact), "新しい ms.date が基準になる");
        Assert.Equal("2099-01-01", v.BaselineMsDate(fact.Url));
        Run(v, fake);
        Assert.Equal(FactStatus.Ok, v.Status(fact));
    }

    [Test]
    public static void 語が無いまま確認済みにすると確認済み_次の確認で再び要確認()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        var fact = v.Snapshot.Fact("LIM-017")!;
        fake.Removed[fact.Url] = [.. fact.Tokens];
        Run(v, fake);
        v.MarkReviewed(fact);
        Assert.Equal(FactStatus.Reviewed, v.Status(fact));
        Thread.Sleep(20);
        Run(v, fake);
        Assert.Equal(FactStatus.TokenMissing, v.Status(fact), "確認した後に取り直したら、また知らせる");
    }

    [Test]
    public static void 書き換えと控えへの戻し()
    {
        var v = Shared.View();
        var fact = v.Snapshot.Fact("LIM-017")!;
        v.Edit(fact, "新しい値", "", "Learn の表が変わった");
        Assert.Equal("新しい値", v.Value(fact));
        Assert.True(v.Edited(fact));
        Assert.Equal(fact.Value, v.Snapshot.Fact("LIM-017")!.Value, "控えは変わらない");
        v.Revert(fact);
        Assert.Equal(fact.Value, v.Value(fact));
    }

    [Test]
    public static void 確認結果と管理者の確認は保存して読み戻せる()
    {
        var dir = Shared.TempDir();
        try
        {
            var v = Shared.View(SpecStore.Load(dir));
            var fake = new FakeLearn(v.Snapshot);
            var fact = v.Snapshot.Fact("SHR-024")!;
            fake.Bumped[fact.Url] = "2099-01-01";
            Run(v, fake);
            v.Edit(v.Snapshot.Fact("LIM-017")!, "書き換え", "", "理由");
            var again = Shared.View(SpecStore.Load(dir));
            Assert.Equal(FactStatus.PageUpdated, again.Status(fact), "書き換えで新しい日付を基準にしたのは LIM-017 のページだけ");
            Assert.Equal("書き換え", again.Value(again.Snapshot.Fact("LIM-017")!));
            Assert.NotNull(again.Store.State.LastRun);
            Assert.True(again.Store.PageText(TocParser.Canonical(fact.Url))!.Length > 0, "本文の控え");
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Test]
    public static void 壊れた保存ファイルは空から始める()
    {
        var dir = Shared.TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "refresh.json"), "{ broken");
            File.WriteAllText(Path.Combine(dir, "review.json"), "[]]");
            var s = SpecStore.Load(dir);
            Assert.Null(s.State.LastRun);
            Assert.Equal(0, s.Review.Edits.Count);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Test]
    public static void 取れなかった目次は誤りとして記録する()
    {
        var v = Shared.View();
        var runner = new RefreshRunner(new BrokenLearn(), v);
        var d = runner.CheckTocAsync(CancellationToken.None).GetAwaiter().GetResult();
        Assert.True(d.Error.Length > 0);
        var m = runner.CheckCmdletsAsync(CancellationToken.None).GetAwaiter().GetResult();
        Assert.True(m.Error.Length > 0);
    }

    private sealed class BrokenLearn : ILearnClient
    {
        public Task<LearnResponse> GetAsync(string url, CancellationToken cancel) =>
            Task.FromResult(new LearnResponse(200, "<html>not json, no table</html>", null, url));
    }

    [Test]
    public static void レポートは要確認と差分と書き換えを載せ外部リンクは新しいタブ()
    {
        var v = Shared.View();
        var fake = FakeLearn.Changed(v.Snapshot);
        Run(v, fake);
        v.Edit(v.Snapshot.Fact("SHR-001")!, "書き換えた値", "", "理由のメモ");
        var html = UpdateReport.Html(v);
        Assert.True(html.Contains("LIM-017") && html.Contains("語が見当たらない"), "要確認");
        Assert.True(html.Contains("Manage SharePoint agents at scale"), "目次の増加");
        Assert.True(html.Contains("Set-SPOAgentPolicy"), "コマンドレットの増加");
        Assert.True(html.Contains("理由のメモ"), "書き換え");
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(html, "<a [^>]*>"))
            Assert.True(m.Value.Contains("target=\"_blank\"") && m.Value.Contains("rel=\"noopener\""), m.Value);
        var csv = UpdateReport.Csv(v);
        Assert.Equal(v.Snapshot.Facts.Count + 1, csv.TrimEnd().Split('\n').Length);
    }
}
