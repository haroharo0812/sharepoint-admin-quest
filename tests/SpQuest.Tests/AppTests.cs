using SpQuest.App.Art;
using SpQuest.App.Engine;
using SpQuest.App.Scenes;
using SpQuest.Core.Content;
using SpQuest.Core.Game;
using SpQuest.Core.Learn;
using SpQuest.Core.Spec;

namespace SpQuest.Tests;

internal static class TestGame
{
    public static Game Create(SpecView? spec = null, GameProgress? progress = null) =>
        new(progress ?? new GameProgress(), Path.Combine(Path.GetTempPath(), "spq_never.json"),
            spec ?? Shared.View(), Path.Combine(Path.GetTempPath(), "spq_kit_never"), headless: true);
}

public static class TextFitTests
{
    [Test]
    public static void すべての台詞が会話窓3行に収まる()
    {
        foreach (var s in StageCatalog.All)
            foreach (var b in s.Beats)
            {
                var n = PixelCanvas.Wrap(b.Text, Ui.DialogTextWidth).Count;
                Assert.True(n <= Ui.DialogMaxLines, $"STAGE {s.No} {b.Scene}: {n} 行「{b.Text}」");
            }
    }

    [Test]
    public static void クイズと用語が枠に収まる()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(PixelCanvas.Wrap(q.Question, 320).Count <= 2, q.Question);
            Assert.True(q.Choices.All(c => PixelCanvas.Measure(c) <= 300), q.Question);
            Assert.True(PixelCanvas.Wrap("せいかい!  " + q.Explanation, Ui.DialogTextWidth).Count <= Ui.DialogMaxLines, q.Explanation);
            Assert.Equal(3, q.Choices.Length);
        }
        foreach (var t in StageCatalog.All.SelectMany(s => s.Terms))
        {
            var wl = PixelCanvas.Wrap(t.Word, 184).Count;
            Assert.True(wl <= 2, t.Word);
            Assert.True(PixelCanvas.Wrap(t.Description, 184).Count <= 9 - wl, t.Word);
        }
        foreach (var s in StageCatalog.All)
        {
            Assert.True(PixelCanvas.Measure(s.Goal) <= 350, s.Goal);
            Assert.True(PixelCanvas.Measure($"STAGE {s.No}  {s.Title}") <= 290, s.Title);
            Assert.Equal(3, s.Quiz.Count);
        }
    }

    [Test]
    public static void ステージは_10_面で用語は重複しない()
    {
        Assert.Equal(10, StageCatalog.All.Count);
        Assert.Equal(MapScene.StageCount, StageCatalog.All.Count);
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
        Assert.True(StageCatalog.All.All(s => s.Terms.All(t => t.Stage == s.No)));
    }
}

public static class ArtTests
{
    [Test]
    public static void 台本の場面と描画関数が一対一()
    {
        var used = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToHashSet();
        foreach (var u in used) Assert.True(StageArt.Has(u), $"描画関数がない: {u}");
        foreach (var n in StageArt.SceneNames) Assert.True(used.Contains(n), $"使われていない: {n}");
    }

    [Test]
    public static void すべての場面をいろいろな時刻で描ける()
    {
        using var c = new PixelCanvas();
        var ctx = new ArtContext(Shared.View());
        foreach (var name in StageArt.SceneNames)
            foreach (var t in new[] { 0.0, 0.7, 2.3, 5.0, 30.0 })
                StageArt.Draw(name, c, t, ctx);
    }

    [Test]
    public static void 事実が書き換えられても描ける()
    {
        var v = Shared.View();
        foreach (var f in v.Snapshot.Facts.Take(50)) v.Edit(f, "とても長い値 " + new string('あ', 120), "", "");
        using var c = new PixelCanvas();
        foreach (var name in StageArt.SceneNames) StageArt.Draw(name, c, 4.5, new ArtContext(v));
    }

    [Test]
    public static void 画面をすべて描ける()
    {
        using var game = TestGame.Create();
        using var c = new PixelCanvas();
        Scene[] scenes =
        [
            new TitleScene(game), new MapScene(game), new GlossaryScene(game, () => new TitleScene(game)),
            new LibraryScene(game, () => new TitleScene(game)), new OpsScene(game, () => new TitleScene(game)),
            new LabScene(game, () => new TitleScene(game)), new UpdateScene(game, () => new TitleScene(game)),
            new QuizScene(game, StageCatalog.Get(3)),
        ];
        foreach (var s in scenes)
        {
            game.Go(s, fade: false);
            game.Draw(c);
        }
    }
}

public static class SceneTests
{
    [Test]
    public static void 書庫は全タブを描けて根拠からその事実を開く()
    {
        using var game = TestGame.Create();
        using var c = new PixelCanvas();
        var lib = new LibraryScene(game, () => new TitleScene(game), "SHR-024");
        Assert.Equal("SHR-024", lib.Current!.Id);
        for (var i = 0; i < game.Spec.Snapshot.Areas.Count + 2; i++)
        {
            lib.Tab = i;
            for (var k = 0; k < 15; k++) lib.Key(Keys.Down);
            lib.Draw(c);
        }
        lib.Tab = 0;
        lib.Key(Keys.Enter);
        Assert.True(game.LastOpenedUrl!.StartsWith("https://learn.microsoft.com/"));
    }

    [Test]
    public static void 書庫の絞り込み_要確認だけ()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        fake.Bumped[v.Snapshot.Fact("LIM-017")!.Url] = "2099-01-01";
        new RefreshRunner(fake, v).RunAsync(RefreshMode.Sources, null, CancellationToken.None).GetAwaiter().GetResult();
        using var game = TestGame.Create(v);
        var lib = new LibraryScene(game, () => new TitleScene(game)) { Tab = 0, Filter = 1 };
        Assert.True(lib.Facts().Count > 0);
        Assert.True(lib.Facts().All(f => SpecView.NeedsAttention(v.Status(f))));
        lib.Select(0);
        lib.MarkReviewed();
        Assert.Equal(FactStatus.Ok, v.Status(lib.Facts().Count > 0 ? v.Snapshot.Fact("LIM-017")! : v.Snapshot.Fact("LIM-017")!));
    }

    [Test]
    public static void 台詞の根拠に要確認があるとコマが知らせる()
    {
        var v = Shared.View();
        var fake = new FakeLearn(v.Snapshot);
        fake.Bumped[v.Snapshot.Fact("LIM-001")!.Url] = "2099-01-01";
        new RefreshRunner(fake, v).RunAsync(RefreshMode.Sources, null, CancellationToken.None).GetAwaiter().GetResult();
        using var game = TestGame.Create(v);
        var stage = StageCatalog.Get(7);
        var scene = new StageScene(game, stage, 0);
        Assert.True(scene.RefsNeedAttention);
        var other = new StageScene(game, StageCatalog.Get(2), 4);
        Assert.False(other.RefsNeedAttention);
        scene.Key(Keys.I);
        Assert.True(game.Current is LibraryScene);
    }

    [Test]
    public static void 運用手順は時期で絞れて_PowerShell_を写せる()
    {
        using var game = TestGame.Create();
        var ops = new OpsScene(game, () => new TitleScene(game));
        Assert.Equal(game.Spec.Snapshot.Ops.Count, ops.Items().Count);
        for (var i = 1; i < OpsScene.Whens.Length; i++)
        {
            ops.Tab = i;
            Assert.True(ops.Items().All(o => o.When == OpsScene.Whens[i]));
        }
        ops.Tab = 0;
        var idx = ops.Items().FindIndex(o => o.Ps.Length > 0);
        ops.Select(idx);
        Assert.True(ops.CopyPs());
        var labels = ops.TabLabels();
        var w = labels.Sum(l => PixelCanvas.Measure(l, FontSize.Small) + 12);
        Assert.True(w <= PixelCanvas.W - 4, $"タブの幅 {w}");
    }

    [Test]
    public static void 工房の値を動かせる()
    {
        using var game = TestGame.Create();
        using var c = new PixelCanvas();
        var lab = new LabScene(game, () => new TitleScene(game));
        lab.Tab = 0;
        lab.Select(0);
        lab.Change(1);
        lab.Draw(c);
        lab.Tab = 1;
        lab.Key(Keys.Enter);
        Assert.Equal(1, lab.Perm.StepIndex);
        lab.Tab = 2;
        lab.Select(0);
        var before = lab.Storage.CapacityGb;
        lab.Key(Keys.Z);
        Assert.Equal(before + 1000, lab.Storage.CapacityGb);
        lab.Tab = 3;
        lab.Select(0);
        lab.Key(Keys.Z);
        lab.Draw(c);
        lab.Tab = 4;
        lab.Select(2);
        lab.Key(Keys.Z);
        lab.Draw(c);
        lab.Tab = 5;
        Assert.Equal(0, lab.WriteKit().Count);
    }

    [Test]
    public static void 更新センターで確認して結果のタブを描ける()
    {
        var v = Shared.View();
        using var game = TestGame.Create(v);
        game.LearnClientFactory = () => FakeLearn.Changed(v.Snapshot);
        using var c = new PixelCanvas();
        var up = new UpdateScene(game, () => new TitleScene(game));
        up.Draw(c);
        up.Key(Keys.D2);
        Assert.True(up.Running || up.LastSummary is not null);
        up.Draw(c);
        up.WaitForCompletion(TimeSpan.FromMinutes(1));
        Assert.NotNull(up.LastSummary);
        Assert.True(up.LastSummary!.FactsAttention > 0);
        Assert.Equal(1, up.LastSummary.TocAdded);
        Assert.Equal(1, up.LastSummary.Gone);
        for (var i = 0; i < UpdateScene.Tabs.Length; i++)
        {
            up.Tab = i;
            up.Draw(c);
        }
        up.Tab = 2;
        Assert.True(up.FactItems().Count > 0);
        up.Select(0);
        up.Review();
        up.Tab = 3;
        up.Select(0);
        up.Accept();
        Assert.Equal(1, v.Store.Review.ExtraPages.Count);
        up.Tab = 1;
        Assert.True(up.Pages().Count > 0);
        up.Select(0);
        up.Accept();
    }

    [Test]
    public static void タイトルとマップのキー操作()
    {
        using var game = TestGame.Create();
        var title = new TitleScene(game);
        game.Go(title, fade: false);
        title.Key(Keys.S);
        Assert.True(game.Current is LibraryScene);
        game.Go(new TitleScene(game), fade: false);
        game.Current.Key(Keys.U);
        Assert.True(game.Current is UpdateScene);
        game.Go(new MapScene(game), fade: false);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is StageScene);
        game.Go(new MapScene(game, 3), fade: false);
        game.Current.Key(Keys.Enter);
        Assert.True(game.Current is MapScene, "鍵のかかった面には入れない");
    }

    [Test]
    public static void ステージを最後まで進めてクイズと結果へ()
    {
        using var game = TestGame.Create();
        var stage = StageCatalog.Get(1);
        var s = new StageScene(game, stage);
        game.Go(s, fade: false);
        for (var i = 0; i < stage.Beats.Count * 2 + 2 && game.Current is StageScene; i++) game.Current.Key(Keys.Enter);
        var quiz = Assert.Cast<QuizScene>(game.Current);
        for (var q = 0; q < stage.Quiz.Count; q++)
        {
            quiz.Choose(quiz.CorrectShownIndex);
            quiz.NextQuestion();
        }
        Assert.True(game.Current is ResultScene);
        Assert.True(game.Progress.Of(1).Cleared);
        Assert.Equal(450, game.Progress.Of(1).BestScore);
        Assert.True(game.Progress.IsUnlocked(2));
    }
}
