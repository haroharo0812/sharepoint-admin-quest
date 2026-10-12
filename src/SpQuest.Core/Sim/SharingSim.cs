namespace SpQuest.Core.Sim;

/// <summary>外部共有の 4 段階 (数が大きいほど広い)。</summary>
public enum SharingLevel
{
    /// <summary>Only people in your organization (Disabled)。</summary>
    OrgOnly = 0,

    /// <summary>Existing guests (ExistingExternalUserSharingOnly)。</summary>
    ExistingGuests = 1,

    /// <summary>New and existing guests (ExternalUserSharingOnly)。</summary>
    NewAndExistingGuests = 2,

    /// <summary>Anyone (ExternalUserAndGuestSharing)。</summary>
    Anyone = 3,
}

/// <summary>共有したい相手。</summary>
public enum Recipient
{
    Member,
    ExistingGuest,
    NewExternal,
    AnyoneWithLink,
}

/// <summary>共有を試した結果。</summary>
public sealed record ShareResult(bool Allowed, string Reason, string ErrorCode, IReadOnlyList<string> Refs);

/// <summary>
/// 組織 → サイト → OneDrive の共有設定から、実際に効く設定と「この相手と共有できるか」を出す模型。
/// 決まり: サイトは組織より広くできない (常に狭い方が効く)、OneDrive も SharePoint より広くできない、
/// 組織リンクは組織のメンバーだけ、Anyone はファイル・フォルダーのリンクでだけ (サイトはゲストと共有)。
/// エラー番号は Learn の「SharePoint and OneDrive error messages」による。
/// </summary>
public sealed class SharingSim
{
    public SharingLevel Org { get; set; } = SharingLevel.NewAndExistingGuests;
    public SharingLevel Site { get; set; } = SharingLevel.ExistingGuests;
    public SharingLevel OneDrive { get; set; } = SharingLevel.NewAndExistingGuests;

    /// <summary>許可ドメインの一覧で制限する (相手のドメインは載っていない、とする)。</summary>
    public bool DomainAllowListBlocksRecipient { get; set; }

    /// <summary>外部共有を特定のセキュリティグループだけにしている。</summary>
    public bool SecurityGroupLimit { get; set; }

    /// <summary>共有する人がそのグループのメンバーか。</summary>
    public bool SharerInGroup { get; set; } = true;

    public static string Name(SharingLevel l) => l switch
    {
        SharingLevel.Anyone => "Anyone",
        SharingLevel.NewAndExistingGuests => "New and existing guests",
        SharingLevel.ExistingGuests => "Existing guests",
        _ => "Only people in your organization",
    };

    public static string NameJa(SharingLevel l) => l switch
    {
        SharingLevel.Anyone => "誰でも (リンク)",
        SharingLevel.NewAndExistingGuests => "新規と既存のゲスト",
        SharingLevel.ExistingGuests => "既存のゲストだけ",
        _ => "組織の中だけ",
    };

    /// <summary>Set-SPOTenant / Set-SPOSite の -SharingCapability の値。</summary>
    public static string PsValue(SharingLevel l) => l switch
    {
        SharingLevel.Anyone => "ExternalUserAndGuestSharing",
        SharingLevel.NewAndExistingGuests => "ExternalUserSharingOnly",
        SharingLevel.ExistingGuests => "ExistingExternalUserSharingOnly",
        _ => "Disabled",
    };

    public static string RecipientName(Recipient r) => r switch
    {
        Recipient.Member => "組織のメンバー",
        Recipient.ExistingGuest => "ディレクトリにいるゲスト",
        Recipient.NewExternal => "初めての外部の人",
        _ => "リンクを知る誰でも (匿名)",
    };

    /// <summary>サイトに効く設定 (組織より広い設定は組織に切り下げられる)。</summary>
    public SharingLevel EffectiveSite => (SharingLevel)Math.Min((int)Org, (int)Site);

    public SharingLevel EffectiveOneDrive => (SharingLevel)Math.Min((int)Org, (int)OneDrive);

    /// <summary>サイトの設定が組織に切り下げられているか。</summary>
    public bool SiteClamped => Site > Org;

    /// <summary>サイトのファイルをこの相手と共有できるか。</summary>
    public ShareResult TryShare(Recipient r, SharingLevel? effective = null)
    {
        var eff = effective ?? EffectiveSite;
        if (r == Recipient.Member) return new ShareResult(true, "組織のメンバーとはいつでも共有できる (外部共有の設定は関係しない)", "", ["SHR-018"]);
        if (Org == SharingLevel.OrgOnly) return new ShareResult(false, "組織全体で外部共有がオフ", "OSE201", ["SHR-087", "SHR-001"]);
        if (eff == SharingLevel.OrgOnly) return new ShareResult(false, "このサイトの外部共有がオフ", "OSE204", ["SHR-088", "SHR-003"]);
        if (SecurityGroupLimit && !SharerInGroup)
            return new ShareResult(false, "共有する人が外部共有を許可されたグループにいない", r == Recipient.AnyoneWithLink ? "OSE303" : "OSE304", ["SHR-089", "SHR-051"]);
        if (DomainAllowListBlocksRecipient && r != Recipient.AnyoneWithLink)
            return new ShareResult(false, "相手のドメインが組織の許可リストに無い", "OSE401", ["SHR-090", "SHR-045"]);
        switch (r)
        {
            case Recipient.ExistingGuest:
                return new ShareResult(true, "既存のゲストとは Existing guests 以上で共有できる", "", ["SHR-007"]);
            case Recipient.NewExternal:
                return eff >= SharingLevel.NewAndExistingGuests
                    ? new ShareResult(true, "サインイン (または確認コード) で本人確認し、ディレクトリにゲストとして加わる", "", ["SHR-006"])
                    : new ShareResult(false, "既存のゲストとしか共有できない設定", "OSE202", ["SHR-088", "SHR-007"]);
            default:
                return eff == SharingLevel.Anyone
                    ? new ShareResult(true, "認証のいらないリンク (ファイル・フォルダーだけ。サイト自体は認証するゲストと共有)", "", ["SHR-005", "SHR-016"])
                    : new ShareResult(false, "Anyone リンクは組織とサイトの両方が Anyone のときだけ", eff >= SharingLevel.ExistingGuests ? "OSE202" : "OSE204", ["SHR-005", "SHR-003"]);
        }
    }

    /// <summary>このサイトで作れるリンクの種類。</summary>
    public IReadOnlyList<string> LinkTypes()
    {
        var list = new List<string>();
        if (EffectiveSite == SharingLevel.Anyone && (!SecurityGroupLimit || SharerInGroup)) list.Add("Anyone");
        list.Add("People in your organization");
        list.Add("People with existing access");
        list.Add("Specific people");
        return list;
    }

    /// <summary>既定のリンクを Anyone にしていても、サイトが Anyone を許さなければ組織内リンクに落ちる。</summary>
    public string DefaultLink(string configured) =>
        configured == "Anyone" && EffectiveSite != SharingLevel.Anyone ? "People in your organization" : configured;

    /// <summary>この設定を PowerShell にした例 (SharePoint Online 管理シェル)。</summary>
    public IReadOnlyList<string> Script(string siteUrl) =>
    [
        $"Set-SPOTenant -SharingCapability {PsValue(Org)} -OneDriveSharingCapability {PsValue(EffectiveOneDrive)}",
        $"Set-SPOSite -Identity {siteUrl} -SharingCapability {PsValue(EffectiveSite)}",
    ];
}
