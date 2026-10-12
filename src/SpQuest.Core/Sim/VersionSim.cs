namespace SpQuest.Core.Sim;

public enum VersionPolicy
{
    /// <summary>手動・件数だけ (組織の既定は 500 版・期限なし)。</summary>
    ManualCount,

    /// <summary>手動・件数と期限。</summary>
    ManualExpire,

    /// <summary>自動 (30 日までは全部、30〜60 日は毎時、60〜180 日は毎日、180 日より古いものは毎週。合計 500 版まで)。</summary>
    Automatic,
}

/// <summary>1 つのファイルの版の残り方を数える模型の結果。</summary>
public sealed record VersionResult(int Created, int Kept, int Under30, int Hourly, int Daily, int Weekly, string Note);

/// <summary>
/// ファイル 1 つを毎日同じ回数ずつ編集し続けたとき、何版残るかを数える模型。
/// 決まりは Learn の「Version history limits」による (自動の間引き・500 版の上限・期限は版ができてからの日数)。
/// 容量は扱わない (版の大きさは Learn に計算式が無いため)。
/// </summary>
public static class VersionSim
{
    public const int AutoCap = 500;

    public static VersionResult Run(VersionPolicy policy, int editsPerDay, int days, int countLimit = 500, int expireDays = 0)
    {
        editsPerDay = Math.Clamp(editsPerDay, 1, 240);
        days = Math.Clamp(days, 1, 3650);
        var created = editsPerDay * days;
        // 版ができてからの時間 (時間単位)。新しいものから並べる
        var ages = new List<double>(created);
        var step = 24.0 / editsPerDay;
        for (var i = 0; i < created; i++) ages.Add(i * step);

        switch (policy)
        {
            case VersionPolicy.ManualCount:
            {
                var kept = Math.Min(created, countLimit);
                return new VersionResult(created, kept, 0, 0, 0, 0, $"新しい {countLimit} 版だけ残る (期限なし)");
            }
            case VersionPolicy.ManualExpire:
            {
                var within = expireDays <= 0 ? created : ages.Count(a => a < expireDays * 24.0);
                var kept = Math.Min(within, countLimit);
                var note = expireDays <= 0 ? "期限なし" : $"できてから {expireDays} 日を過ぎた版は消える。しばらく編集しないと全部消えうる";
                return new VersionResult(created, kept, 0, 0, 0, 0, note);
            }
            default:
            {
                int under30 = 0, hourly = 0, daily = 0, weekly = 0;
                var hours = new HashSet<long>();
                var dayBuckets = new HashSet<long>();
                var weekBuckets = new HashSet<long>();
                var kept = 0;
                foreach (var a in ages)
                {
                    if (kept >= AutoCap) break;
                    var d = a / 24.0;
                    if (d < 30) { under30++; kept++; }
                    else if (d < 60) { if (hours.Add((long)a)) { hourly++; kept++; } }
                    else if (d < 180) { if (dayBuckets.Add((long)d)) { daily++; kept++; } }
                    else if (weekBuckets.Add((long)(d / 7))) { weekly++; kept++; }
                }
                return new VersionResult(created, kept, under30, hourly, daily, weekly, "30 日までは全部、その後は間引き。合計 500 版まで");
            }
        }
    }

    public static string Name(VersionPolicy p) => p switch
    {
        VersionPolicy.ManualCount => "手動 (件数)",
        VersionPolicy.ManualExpire => "手動 (件数+期限)",
        _ => "自動",
    };

    /// <summary>この設定を組織の既定にする PowerShell。</summary>
    public static string Script(VersionPolicy p, int countLimit, int expireDays) => p switch
    {
        VersionPolicy.Automatic => "Set-SPOTenant -EnableAutoExpirationVersionTrim $true",
        VersionPolicy.ManualExpire => $"Set-SPOTenant -EnableAutoExpirationVersionTrim $false -MajorVersionLimit {countLimit} -ExpireVersionsAfterDays {expireDays}",
        _ => $"Set-SPOTenant -EnableAutoExpirationVersionTrim $false -MajorVersionLimit {countLimit} -ExpireVersionsAfterDays 0",
    };
}
