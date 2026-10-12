namespace SpQuest.Core.Sim;

/// <summary>容量の内訳 1 行。Counts は組織の使用量に数えるか。</summary>
public sealed record StorageLine(string Name, double Gb, bool Counts, string Ref);

/// <summary>
/// テナントの容量の模型。容量 = 1 TB + ライセンス 1 つにつき 10 GB (+ 追加購入分)。単位は 2 進 (1 GB = 2^30 バイト)。
/// 使用量に数えるもの: サイトのファイルと版・第 1 段階のごみ箱。数えないもの: 第 2 段階のごみ箱・削除済みサイト・アーカイブ。
/// </summary>
public sealed class StorageSim
{
    public const double BaseGb = 1024;
    public const double PerLicenseGb = 10;
    public const double SiteMaxGb = 25 * 1024;

    public int Licenses { get; set; } = 1000;
    public double ExtraGb { get; set; }

    public double SitesGb { get; set; } = 9_200;
    public double VersionsGb { get; set; } = 1_400;
    public double RecycleFirstGb { get; set; } = 380;
    public double RecycleSecondGb { get; set; } = 260;
    public double DeletedSitesGb { get; set; } = 150;
    public double ArchivedGb { get; set; } = 900;

    public double CapacityGb => BaseGb + PerLicenseGb * Licenses + ExtraGb;

    public IReadOnlyList<StorageLine> Lines =>
    [
        new("サイトのファイル (現行)", SitesGb, true, "LIM-014"),
        new("ファイルの版 (バージョン履歴)", VersionsGb, true, "LIM-014"),
        new("ごみ箱 第 1 段階", RecycleFirstGb, true, "LIM-054"),
        new("ごみ箱 第 2 段階", RecycleSecondGb, false, "LIM-054"),
        new("削除済みサイト (93 日)", DeletedSitesGb, false, "LIM-011"),
        new("Microsoft 365 Archive", ArchivedGb, false, "LIM-087"),
    ];

    public double UsedGb => Lines.Where(l => l.Counts).Sum(l => l.Gb);

    public double Ratio => CapacityGb <= 0 ? 0 : UsedGb / CapacityGb;

    /// <summary>判定は Learn に書いてあることだけ (超えたら読み取り専用のおそれ)。目安の % は決めない。</summary>
    public string Verdict => Ratio > 1
        ? "容量を超えた: 続けると読み取り専用になるおそれ (減らすか追加購入)"
        : $"容量内 (残り {CapacityGb - UsedGb:N0} GB)";

    /// <summary>空けられる見込み (第 1 段階のごみ箱を空にする・版を絞る)。</summary>
    public double Reclaimable(double versionCutRatio) => RecycleFirstGb + VersionsGb * Math.Clamp(versionCutRatio, 0, 1);
}

/// <summary>上限の確認 1 行。</summary>
public sealed class LimitCheck
{
    public required string Name { get; init; }
    public required string Unit { get; init; }
    public required double Limit { get; init; }

    /// <summary>推奨の値 (無ければ 0)。</summary>
    public double Recommended { get; init; }

    public required double Value { get; set; }
    public required double Step { get; init; }
    public required string Ref { get; init; }
    public string Note { get; init; } = "";

    public string Verdict => Value > Limit ? "上限超え" : Recommended > 0 && Value > Recommended ? "推奨超え" : "範囲内";
}

/// <summary>設計値を上限 (Learn の SharePoint limits) と比べる表。</summary>
public static class LimitsTable
{
    public static List<LimitCheck> Create() =>
    [
        new() { Name = "リストのアイテム数", Unit = "件", Limit = 30_000_000, Value = 120_000, Step = 50_000, Ref = "LIM-021" },
        new() { Name = "継承を切るフォルダーの件数", Unit = "件", Limit = 100_000, Value = 80_000, Step = 10_000, Ref = "LIM-022", Note = "超えると継承の解除も再継承もできない" },
        new() { Name = "固有の権限 (リスト内)", Unit = "個", Limit = 50_000, Recommended = 5_000, Value = 3_200, Step = 500, Ref = "LIM-030" },
        new() { Name = "サイトのリストとライブラリ", Unit = "個", Limit = 2_000, Value = 140, Step = 50, Ref = "LIM-023" },
        new() { Name = "サブサイト", Unit = "個", Limit = 2_000, Value = 30, Step = 50, Ref = "LIM-024", Note = "サブサイトよりハブでの整理が推奨" },
        new() { Name = "サイトの SharePoint グループ", Unit = "個", Limit = 10_000, Value = 60, Step = 500, Ref = "LIM-029" },
        new() { Name = "1 グループのユーザー", Unit = "人", Limit = 5_000, Value = 900, Step = 250, Ref = "LIM-028" },
        new() { Name = "1 ファイルの大きさ", Unit = "GB", Limit = 250, Value = 12, Step = 10, Ref = "LIM-037" },
        new() { Name = "リストの添付ファイル", Unit = "MB", Limit = 250, Value = 40, Step = 10, Ref = "LIM-038" },
        new() { Name = "パスの長さ (フォルダー+名前)", Unit = "文字", Limit = 400, Value = 180, Step = 20, Ref = "LIM-040" },
        new() { Name = "同期するファイル (1 ライブラリ)", Unit = "件", Limit = double.MaxValue, Recommended = 300_000, Value = 120_000, Step = 25_000, Ref = "LIM-041" },
        new() { Name = "サイト間の移動・コピー (1 回)", Unit = "ファイル", Limit = 30_000, Value = 8_000, Step = 2_000, Ref = "LIM-042", Note = "合計 100 GB 以下も条件" },
        new() { Name = "ナビゲーションの子リンク", Unit = "個", Limit = 500, Value = 40, Step = 20, Ref = "LIM-025" },
        new() { Name = "1 サイトの容量", Unit = "GB", Limit = 25 * 1024, Value = 800, Step = 500, Ref = "LIM-017" },
        new() { Name = "メジャーバージョン", Unit = "版", Limit = 50_000, Value = 500, Step = 500, Ref = "LIM-031" },
        new() { Name = "検索: アクセスできる主体", Unit = "人・グループ", Limit = 10_000, Value = 300, Step = 500, Ref = "LIM-072", Note = "超えるとそのアイテムは誰の検索にも出ない" },
    ];
}
