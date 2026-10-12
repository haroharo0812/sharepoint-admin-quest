namespace SpQuest.Core.Sim;

/// <summary>権限レベル (この模型で使うものだけ。大きいほど強い)。</summary>
public enum PermLevel
{
    None = 0,
    LimitedAccess = 1,
    Read = 2,
    Contribute = 3,
    Edit = 4,
    FullControl = 5,
}

/// <summary>サイト・ライブラリ・フォルダー・ファイルの 1 つ。</summary>
public sealed class PermNode
{
    public required string Name { get; init; }
    public required string Kind { get; init; }
    public PermNode? Parent { get; init; }
    public List<PermNode> Children { get; } = [];

    /// <summary>継承を切っているか (切ったら自分の割り当てを持つ)。</summary>
    public bool Unique { get; set; }

    /// <summary>割り当て (グループ名またはユーザー名 → 権限レベル)。Unique のときだけ使う。</summary>
    public Dictionary<string, PermLevel> Assignments { get; } = [];

    /// <summary>子に権限を付けたときに自動で付く「制限付きアクセス」。</summary>
    public HashSet<string> Limited { get; } = [];

    public int Depth => Parent is null ? 0 : Parent.Depth + 1;

    /// <summary>権限を決めている場所 (自分か、継承を切った一番近い親)。</summary>
    public PermNode Scope => Unique || Parent is null ? this : Parent.Scope;
}

/// <summary>1 手の操作と、その結果の説明。</summary>
public sealed record PermStep(string Title, string Explain, string Ref, Action<PermissionSim> Apply);

/// <summary>
/// 権限の継承の模型。サイト → ライブラリ → フォルダー → ファイル。
/// 既定は親から継承し、継承を切ると親の割り当てのコピーから始まる。
/// アクセス権の無い人へ共有するとそのファイルの継承が自動で切れ、親には制限付きアクセスが付く。
/// グループに人を足すと、そのグループが割り当てられた場所すべてで効く。
/// </summary>
public sealed class PermissionSim
{
    public PermNode Root { get; private set; } = null!;
    public PermNode Library { get; private set; } = null!;
    public PermNode Folder { get; private set; } = null!;
    public PermNode File { get; private set; } = null!;
    public PermNode Other { get; private set; } = null!;

    /// <summary>グループのメンバー。</summary>
    public Dictionary<string, HashSet<string>> Groups { get; } = [];

    public static readonly string[] Users = ["所有者A", "メンバーB", "閲覧者C", "ゲストD", "新人E"];

    public int StepIndex { get; private set; }

    public List<string> Log { get; } = [];

    public PermissionSim() => Reset();

    public void Reset()
    {
        Root = new PermNode { Name = "サイト 営業部", Kind = "サイト", Unique = true };
        Library = Add(Root, "ドキュメント", "ライブラリ");
        Folder = Add(Library, "2026年度", "フォルダー");
        File = Add(Folder, "見積.xlsx", "ファイル");
        Other = Add(Library, "社内規程.docx", "ファイル");
        Root.Assignments["Owners"] = PermLevel.FullControl;
        Root.Assignments["Members"] = PermLevel.Edit;
        Root.Assignments["Visitors"] = PermLevel.Read;
        Groups.Clear();
        Groups["Owners"] = ["所有者A"];
        Groups["Members"] = ["メンバーB"];
        Groups["Visitors"] = ["閲覧者C"];
        StepIndex = 0;
        Log.Clear();
    }

    private static PermNode Add(PermNode parent, string name, string kind)
    {
        var n = new PermNode { Name = name, Kind = kind, Parent = parent };
        parent.Children.Add(n);
        return n;
    }

    public IEnumerable<PermNode> All()
    {
        var stack = new Stack<PermNode>([Root]);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            yield return n;
            for (var i = n.Children.Count - 1; i >= 0; i--) stack.Push(n.Children[i]);
        }
    }

    /*================================================================ 操作 */

    /// <summary>継承を切る (親の割り当てをコピーして始まる)。</summary>
    public void BreakInheritance(PermNode n)
    {
        if (n.Unique) return;
        var from = n.Scope;
        n.Unique = true;
        n.Assignments.Clear();
        foreach (var (k, v) in from.Assignments) n.Assignments[k] = v;
    }

    /// <summary>継承に戻す (自分の割り当ては消える)。</summary>
    public void Inherit(PermNode n)
    {
        if (n.Parent is null) return;
        n.Unique = false;
        n.Assignments.Clear();
    }

    /// <summary>
    /// 人に共有する。まだその人がアクセスできない場所なら継承を切ってから付け、
    /// 親の場所すべてに制限付きアクセスを付ける。
    /// </summary>
    public void Share(PermNode n, string user, PermLevel level)
    {
        if (Effective(user, n) >= level) return;
        BreakInheritance(n);
        n.Assignments[user] = level;
        for (var p = n.Parent; p is not null; p = p.Parent)
            if (Effective(user, p) < PermLevel.Read) p.Limited.Add(user);
    }

    public void RemoveFrom(PermNode n, string principal)
    {
        BreakInheritance(n);
        n.Assignments.Remove(principal);
    }

    public void AddToGroup(string group, string user) => Groups[group].Add(user);

    /*================================================================ 計算 */

    /// <summary>その人のその場所での権限 (直接の割り当てとグループの割り当ての強い方)。</summary>
    public PermLevel Effective(string user, PermNode n)
    {
        var scope = n.Scope;
        var best = PermLevel.None;
        foreach (var (who, level) in scope.Assignments)
        {
            var hit = who == user || Groups.TryGetValue(who, out var g) && g.Contains(user);
            if (hit && level > best) best = level;
        }
        if (best == PermLevel.None && n.Limited.Contains(user)) best = PermLevel.LimitedAccess;
        return best;
    }

    /// <summary>固有の権限を持つ場所の数 (サイト自身を除く)。</summary>
    public int UniqueScopes => All().Count(n => n.Unique && n.Parent is not null);

    public static string LevelName(PermLevel l) => l switch
    {
        PermLevel.FullControl => "Full Control",
        PermLevel.Edit => "Edit",
        PermLevel.Contribute => "Contribute",
        PermLevel.Read => "Read",
        PermLevel.LimitedAccess => "Limited",
        _ => "-",
    };

    /*================================================================ 手順 */

    public static readonly IReadOnlyList<PermStep> Steps =
    [
        new("はじめ: すべて継承", "チームサイトの既定のグループは Owners=Full Control・Members=Edit・Visitors=Read。下の場所はすべてサイトから継承している。", "SHR-070", _ => { }),
        new("2026年度 の継承を切り Visitors を外す", "継承を切ると親の割り当てのコピーから始まる。そこから Visitors を外すと、閲覧者C はこのフォルダーの中を読めなくなる。", "SHR-077",
            s => s.RemoveFrom(s.Folder, "Visitors")),
        new("見積.xlsx をゲストD に共有", "アクセス権の無い人へ共有すると、そのファイルの継承が自動で切れる。親のフォルダー・ライブラリ・サイトには制限付きアクセスが付く。", "SHR-078",
            s => s.Share(s.File, "ゲストD", PermLevel.Edit)),
        new("新人E を Members グループに追加", "グループに足すと、そのグループが割り当てられた場所すべてで効く。継承を切ったフォルダーにも Members が残っているので E も編集できる。", "SHR-070",
            s => s.AddToGroup("Members", "新人E")),
        new("2026年度 を継承に戻す", "継承に戻すとフォルダーの独自の割り当ては消え、閲覧者C はまた読める。見積.xlsx は自分で継承を切っているので、そのファイルの割り当てで決まる。", "SHR-077",
            s => s.Inherit(s.Folder)),
    ];

    /// <summary>次の手を進める。最後まで来たら最初に戻す。</summary>
    public PermStep Next()
    {
        if (StepIndex + 1 >= Steps.Count)
        {
            Reset();
            return Steps[0];
        }
        StepIndex++;
        var step = Steps[StepIndex];
        step.Apply(this);
        Log.Add(step.Title);
        return step;
    }

    public PermStep Current => Steps[StepIndex];

    /*================================================================ 規模 */

    /// <summary>
    /// ファイルを 1 つずつ共有したときの固有の権限の数と、上限 (サポート 50,000・推奨 5,000) との関係。
    /// フォルダーを先に共有してからファイルを入れれば、固有の権限は 1 つで済む。
    /// </summary>
    public static (int PerFile, int PerFolder, string Verdict) Scale(int files)
    {
        var verdict = files > 50_000 ? "サポート上限 50,000 を超える" : files > 5_000 ? "推奨の 5,000 を超える" : "推奨の範囲";
        return (files, 1, verdict);
    }
}
