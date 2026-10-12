using SpQuest.App.Engine;
using SpQuest.Core.Game;
using SpQuest.Core.Kit;
using SpQuest.Core.Learn;
using SpQuest.Core.Spec;

namespace SpQuest.App;

internal static class Program
{
    /// <summary>
    /// 起動。引数:
    ///   --shots &lt;フォルダ&gt;                 全画面を PNG に書き出して終了 (窓は開かない・通信しない)
    ///   --refresh [sources|all] [&lt;フォルダ&gt;]  Learn を取り直して確認し、レポートを書き出して終了
    ///                                     (要確認が 1 件でもあれば終了コード 2。タスク スケジューラーから定期実行できる)
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        var shots = Array.IndexOf(args, "--shots");
        if (shots >= 0 && shots + 1 < args.Length)
        {
            ApplicationConfiguration.Initialize();
            Shots.Run(Path.GetFullPath(args[shots + 1]));
            return 0;
        }

        var kitDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "管理者クエスト");
        var refresh = Array.IndexOf(args, "--refresh");
        if (refresh >= 0)
        {
            var mode = args.Length > refresh + 1 && args[refresh + 1].Equals("all", StringComparison.OrdinalIgnoreCase) ? RefreshMode.All : RefreshMode.Sources;
            var dir = args.Skip(refresh + 1).FirstOrDefault(a => !a.StartsWith('-') && a is not ("all" or "sources")) ?? Path.Combine(kitDir, "更新レポート");
            return RunRefresh(mode, Path.GetFullPath(dir));
        }

        ApplicationConfiguration.Initialize();
        var progressPath = GameProgress.DefaultPath;
        var spec = new SpecView(SpecSnapshot.LoadEmbedded(), SpecStore.Load(SpecStore.DefaultDir));
        using var game = new Game(GameProgress.Load(progressPath), progressPath, spec, kitDir);
        Application.Run(new GameForm(game));
        return 0;
    }

    private static int RunRefresh(RefreshMode mode, string dir)
    {
        var spec = new SpecView(SpecSnapshot.LoadEmbedded(), SpecStore.Load(SpecStore.DefaultDir));
        using var client = new HttpLearnClient();
        var runner = new RefreshRunner(client, spec);
        var s = runner.RunAsync(mode, null, CancellationToken.None).GetAwaiter().GetResult();
        var files = UpdateReport.Write(dir, spec);
        File.AppendAllText(Path.Combine(dir, "refresh.log"),
            $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {mode} pages={s.Pages} updated={s.Updated} moved={s.Moved} gone={s.Gone} failed={s.Failed} attention={s.FactsAttention} toc+={s.TocAdded} toc-={s.TocRemoved} cmd+={s.CmdletsAdded} cmd-={s.CmdletsRemoved} {files[0]}{Environment.NewLine}");
        return s.FactsAttention + s.Updated + s.Moved + s.Gone + s.TocAdded + s.TocRemoved + s.CmdletsAdded + s.CmdletsRemoved > 0 ? 2 : 0;
    }
}
