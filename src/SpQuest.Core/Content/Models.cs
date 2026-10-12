namespace SpQuest.Core.Content;

/// <summary>
/// 1 コマ分の解説。画面上のアニメーション (Scene) と、下の会話窓に出す台詞の組。
/// Refs はこの台詞の根拠にした事実の ID (仕様書庫の ID)。Learn の確認で根拠が変わったら、そのコマに印を出す。
/// </summary>
public sealed record Beat(string Scene, string Speaker, string Text, params string[] Refs);

/// <summary>ステージ終わりのクイズ 1 問。Answer は Choices の添字。Ref は根拠の事実の ID。</summary>
public sealed record QuizQuestion(string Question, string[] Choices, int Answer, string Explanation, string Ref = "");

/// <summary>図鑑に載る用語。クリアしたステージの用語だけ読める。</summary>
public sealed record Term(string Word, string Description, int Stage);

public sealed class Stage
{
    public required int No { get; init; }
    public required string Title { get; init; }
    public required string MapName { get; init; }
    public required Phase Phase { get; init; }
    public required string Goal { get; init; }
    public required IReadOnlyList<Beat> Beats { get; init; }
    public required IReadOnlyList<QuizQuestion> Quiz { get; init; }
    public required IReadOnlyList<Term> Terms { get; init; }
}

/// <summary>旅の地方。</summary>
public enum Phase
{
    Basics,
    Sites,
    Content,
    Sharing,
    Storage,
    Security,
    Ops,
    Update,
}

public static class PhaseText
{
    public static string Name(Phase p) => p switch
    {
        Phase.Basics => "地図",
        Phase.Sites => "サイト",
        Phase.Content => "リスト",
        Phase.Sharing => "共有",
        Phase.Storage => "容量",
        Phase.Security => "統制",
        Phase.Ops => "運用",
        _ => "更新",
    };
}
