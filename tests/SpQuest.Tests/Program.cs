using System.Text;
using SpQuest.Core.Kit;
using SpQuest.Core.Spec;

namespace SpQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                        … 全テストを実行
    /// dotnet run -- --filter Spec       … 名前に Spec を含むものだけ
    /// dotnet run -- --kit &lt;フォルダ&gt;    … 運用キットを書き出す
    /// dotnet run -- --shots &lt;フォルダ&gt;  … 全画面を撮る (更新センターは通信しない見本の Learn で確認した結果)
    /// dotnet run -- --make-icon &lt;パス&gt;
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        string? Arg(string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        if (Arg("--kit") is { } kit)
        {
            var view = new SpecView(SpecSnapshot.LoadEmbedded(), SpecStore.InMemory());
            foreach (var f in KitWriter.Write(kit, view)) Console.WriteLine(f);
            return 0;
        }
        if (Arg("--shots") is { } shots)
        {
            ApplicationConfiguration.Initialize();
            var view = new SpecView(SpecSnapshot.LoadEmbedded(), SpecStore.InMemory());
            var n = App.Shots.Run(Path.GetFullPath(shots), view, () => FakeLearn.Changed(view.Snapshot));
            Console.WriteLine($"{n} 枚を書き出しました: {shots}");
            return 0;
        }
        if (Arg("--make-icon") is { } icon)
        {
            IconMaker.Write(icon);
            Console.WriteLine($"アイコンを書き出しました: {icon}");
            return 0;
        }
        return TestRunner.Run(Arg("--filter"));
    }
}
