using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using SpQuest.App.Engine;
using SpQuest.App.Scenes;
using SpQuest.Core.Content;
using SpQuest.Core.Game;
using SpQuest.Core.Spec;

namespace SpQuest.App;

/// <summary>画面を自動で描いて PNG に保存する (--shots &lt;フォルダ&gt;)。窓は開かず、通信もしない (更新センターは見本の結果で描く)。</summary>
public static class Shots
{
    public static void SaveScaled(Bitmap src, string path, int scale)
    {
        using var big = new Bitmap(src.Width * scale, src.Height * scale, PixelFormat.Format32bppRgb);
        using (var g = Graphics.FromImage(big))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(src, 0, 0, big.Width, big.Height);
        }
        big.Save(path, ImageFormat.Png);
    }

    /// <summary>撮影用のゲーム (保存しない・音なし)。</summary>
    public static Game NewGame(SpecView spec, string dir)
    {
        var progress = new GameProgress();
        for (var i = 1; i <= 4; i++) progress.Record(i, 300 + i * 30, 2 + i % 2);
        return new Game(progress, Path.Combine(dir, "progress.json"), spec, Path.Combine(dir, "kit"), headless: true);
    }

    public static int Run(string dir, SpecView? spec = null, Func<Core.Learn.ILearnClient>? client = null)
    {
        Directory.CreateDirectory(dir);
        spec ??= new SpecView(SpecSnapshot.LoadEmbedded(), SpecStore.InMemory());
        using var game = NewGame(spec, dir);
        if (client is not null) game.LearnClientFactory = client;
        using var canvas = new PixelCanvas();
        var n = 0;

        void Shot(string name, Scene scene, double time = 1.0)
        {
            scene.Time = time;
            game.Go(scene, fade: false);
            game.Draw(canvas);
            SaveScaled(canvas.Buffer, Path.Combine(dir, name + ".png"), 2);
            n++;
        }

        Shot("00_title", new TitleScene(game));
        Shot("01_map", new MapScene(game, 5), 0.5);
        foreach (var stage in StageCatalog.All)
            for (var b = 0; b < stage.Beats.Count; b++)
            {
                var s = new StageScene(game, stage, b) { ArtTime = 4.5 };
                s.CompleteText();
                Shot($"s{stage.No:00}_{b + 1:00}_{stage.Beats[b].Scene}", s, 4.5);
            }

        var quiz = new QuizScene(game, StageCatalog.Get(5));
        Shot("90_quiz", quiz, 0.4);
        quiz.Choose(quiz.CorrectShownIndex);
        quiz.Update(3);
        Shot("91_quiz_correct", quiz, 1.0);
        Shot("92_result", new ResultScene(game, StageCatalog.Get(5), [1, 1, 2]), 3.0);
        var glossary = new GlossaryScene(game, () => new TitleScene(game));
        glossary.Select(20);
        Shot("93_glossary", glossary);

        var lib = new LibraryScene(game, () => new TitleScene(game));
        for (var i = 0; i < spec.Snapshot.Areas.Count + 2; i++)
        {
            lib.Tab = i;
            lib.Select(i == 0 ? 16 : 3);
            Shot($"94_library_{i}", lib);
        }
        var ops = new OpsScene(game, () => new TitleScene(game));
        for (var i = 0; i < OpsScene.Whens.Length; i++)
        {
            ops.Tab = i;
            Shot($"95_ops_{i}_{OpsScene.Whens[i]}", ops);
        }
        var lab = new LabScene(game, () => new TitleScene(game));
        for (var i = 0; i < LabScene.Tabs.Length; i++)
        {
            lab.Tab = i;
            if (i == 1)
            {
                lab.Perm.Next();
                lab.Perm.Next();
            }
            Shot($"96_lab_{i}_{LabScene.Tabs[i]}", lab);
        }

        var up = new UpdateScene(game, () => new TitleScene(game));
        Shot("97_update_0_before", up);
        if (client is not null)
        {
            up.Start(RefreshMode.All);
            up.WaitForCompletion(TimeSpan.FromMinutes(5));
            for (var i = 0; i < UpdateScene.Tabs.Length; i++)
            {
                up.Tab = i;
                Shot($"97_update_{i + 1}_{UpdateScene.Tabs[i]}", up);
            }
            Shot("98_title_after", new TitleScene(game));
            lib.Tab = 0;
            lib.Filter = 1;
            lib.Select(0);
            Shot("98_library_attention", lib);
        }
        return n;
    }
}
