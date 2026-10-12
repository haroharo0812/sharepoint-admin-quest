using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpQuest.Core.Spec;

/// <summary>
/// Microsoft Learn で確かめた 1 つの事実。Tokens は「そのページの本文にその綴りで出てくる語」で、
/// 更新の確認のときに本文にまだ残っているかを調べるのに使う。
/// </summary>
public sealed class SpecFact
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";

    /// <summary>分野の中の小分類 (調べたときの区分)。</summary>
    public string Group { get; set; } = "";
    public string Topic { get; set; } = "";
    public string Value { get; set; } = "";
    public string Detail { get; set; } = "";
    public List<string> Tokens { get; set; } = [];
    public string Url { get; set; } = "";
    public string MsDate { get; set; } = "";
    public string Evidence { get; set; } = "";
}

/// <summary>運用作業 1 つ (いつ・どこで・PowerShell・手順)。</summary>
public sealed class OpsTask
{
    public string Id { get; set; } = "";
    public string Area { get; set; } = "";
    public string Task { get; set; } = "";
    public string When { get; set; } = "";
    public string Ui { get; set; } = "";
    public string Ps { get; set; } = "";
    public List<string> Steps { get; set; } = [];
    public string Notes { get; set; } = "";
    public string Url { get; set; } = "";
    public string MsDate { get; set; } = "";
}

/// <summary>見張る Learn のページ。Source は fact (事実の出典)・toc (目次)・cmdlet (コマンドレット)。</summary>
public sealed class WatchedPage
{
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public string MsDate { get; set; } = "";
    public string Source { get; set; } = "";

    /// <summary>目次の中の場所 (例「Sharing &gt; External sharing overview」)。</summary>
    public string Path { get; set; } = "";

    /// <summary>調べたときに既に別の URL へ転送されていたら、その転送先 (それ以外の転送を「移動」とみなす)。</summary>
    public string Final { get; set; } = "";
}

/// <summary>SharePoint Online 管理シェルのコマンドレット 1 つ。</summary>
public sealed class CmdletInfo
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";

    /// <summary>名詞の分類 (日本語)。</summary>
    public string Group { get; set; } = "";

    /// <summary>この中の事実・運用作業で使っているか。</summary>
    public bool Used { get; set; }
}

public sealed class SpecArea
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
}

/// <summary>出荷時に入れておく仕様の控え (data/research から tools/build_spec.py で作る)。</summary>
public sealed class SpecSnapshot
{
    /// <summary>調べた日 (yyyy-MM-dd)。</summary>
    public string Baseline { get; set; } = "";
    public List<SpecArea> Areas { get; set; } = [];
    public List<SpecFact> Facts { get; set; } = [];
    public List<OpsTask> Ops { get; set; } = [];
    public List<WatchedPage> Pages { get; set; } = [];
    public List<CmdletInfo> Cmdlets { get; set; } = [];

    /// <summary>Set-SPOTenant のパラメーター名 (リファレンスにある全部)。</summary>
    public List<string> TenantParams { get; set; } = [];

    /// <summary>Set-SPOSite のパラメーター名。</summary>
    public List<string> SiteParams { get; set; } = [];

    /// <summary>目次にあるが開けなかった (404 など) ページ。目次の差分では既知として扱う。</summary>
    public List<string> TocSkipped { get; set; } = [];

    /// <summary>調べたが確かめきれなかったこと (アプリでは事実として扱わない)。</summary>
    public List<string> Unverified { get; set; } = [];

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static SpecSnapshot Parse(string json) =>
        JsonSerializer.Deserialize<SpecSnapshot>(json, Json) ?? throw new InvalidDataException("仕様の控えが空です。");

    /// <summary>Core に埋め込んだ控えを読む。</summary>
    public static SpecSnapshot LoadEmbedded()
    {
        using var s = typeof(SpecSnapshot).Assembly.GetManifestResourceStream("SpQuest.spec.json")
            ?? throw new InvalidDataException("埋め込みの spec.json がありません。");
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    public string AreaName(string key) => Areas.FirstOrDefault(a => a.Key == key)?.Name ?? key;

    public SpecFact? Fact(string id) => Facts.FirstOrDefault(f => f.Id == id);
}
