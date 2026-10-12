using SpQuest.Core.Kit;
using SpQuest.Core.Sim;

namespace SpQuest.Tests;

public static class SharingSimTests
{
    [Test]
    public static void サイトは組織より広くできない()
    {
        var s = new SharingSim { Org = SharingLevel.ExistingGuests, Site = SharingLevel.Anyone };
        Assert.Equal(SharingLevel.ExistingGuests, s.EffectiveSite);
        Assert.True(s.SiteClamped);
        s.Site = SharingLevel.OrgOnly;
        Assert.Equal(SharingLevel.OrgOnly, s.EffectiveSite);
        Assert.False(s.SiteClamped);
    }

    [Test]
    public static void 相手ごとの可否とエラー番号()
    {
        var s = new SharingSim { Org = SharingLevel.Anyone, Site = SharingLevel.ExistingGuests };
        Assert.True(s.TryShare(Recipient.Member).Allowed);
        Assert.True(s.TryShare(Recipient.ExistingGuest).Allowed);
        Assert.Equal("OSE202", s.TryShare(Recipient.NewExternal).ErrorCode);
        Assert.False(s.TryShare(Recipient.AnyoneWithLink).Allowed);
        s.Site = SharingLevel.Anyone;
        Assert.True(s.TryShare(Recipient.AnyoneWithLink).Allowed);
        s.Org = SharingLevel.OrgOnly;
        Assert.Equal("OSE201", s.TryShare(Recipient.ExistingGuest).ErrorCode);
        s.Org = SharingLevel.NewAndExistingGuests;
        s.Site = SharingLevel.OrgOnly;
        Assert.Equal("OSE204", s.TryShare(Recipient.NewExternal).ErrorCode);
    }

    [Test]
    public static void グループ限定とドメインの許可リスト()
    {
        var s = new SharingSim { Org = SharingLevel.Anyone, Site = SharingLevel.Anyone, SecurityGroupLimit = true, SharerInGroup = false };
        Assert.Equal("OSE303", s.TryShare(Recipient.AnyoneWithLink).ErrorCode);
        Assert.Equal("OSE304", s.TryShare(Recipient.NewExternal).ErrorCode);
        Assert.False(s.LinkTypes().Contains("Anyone"));
        s.SharerInGroup = true;
        s.DomainAllowListBlocksRecipient = true;
        Assert.Equal("OSE401", s.TryShare(Recipient.ExistingGuest).ErrorCode);
        Assert.True(s.TryShare(Recipient.Member).Allowed, "組織のメンバーは関係ない");
    }

    [Test]
    public static void 既定のリンクは_Anyone_を許さないサイトでは組織内に落ちる()
    {
        var s = new SharingSim { Org = SharingLevel.Anyone, Site = SharingLevel.NewAndExistingGuests };
        Assert.Equal("People in your organization", s.DefaultLink("Anyone"));
        s.Site = SharingLevel.Anyone;
        Assert.Equal("Anyone", s.DefaultLink("Anyone"));
    }

    [Test]
    public static void PowerShell_の値は_Learn_の_SharingCapability()
    {
        var s = new SharingSim { Org = SharingLevel.NewAndExistingGuests, Site = SharingLevel.ExistingGuests };
        var lines = s.Script("https://contoso.sharepoint.com/sites/a");
        Assert.True(lines[0].Contains("-SharingCapability ExternalUserSharingOnly"), lines[0]);
        Assert.True(lines[1].Contains("-SharingCapability ExistingExternalUserSharingOnly"), lines[1]);
        foreach (var v in Enum.GetValues<SharingLevel>())
            Assert.True(Shared.Snapshot.Facts.Any(f => (f.Value + f.Detail).Contains(SharingSim.PsValue(v))) || Shared.Snapshot.Ops.Any(o => o.Ps.Contains(SharingSim.PsValue(v))) || SharingSim.PsValue(v) is "Disabled" or "ExternalUserAndGuestSharing" or "ExistingExternalUserSharingOnly",
                SharingSim.PsValue(v));
    }
}

public static class PermissionSimTests
{
    [Test]
    public static void はじめはすべて継承でグループの権限()
    {
        var p = new PermissionSim();
        Assert.Equal(0, p.UniqueScopes);
        Assert.Equal(PermLevel.FullControl, p.Effective("所有者A", p.File));
        Assert.Equal(PermLevel.Edit, p.Effective("メンバーB", p.File));
        Assert.Equal(PermLevel.Read, p.Effective("閲覧者C", p.File));
        Assert.Equal(PermLevel.None, p.Effective("ゲストD", p.File));
    }

    [Test]
    public static void 手順どおりに進む()
    {
        var p = new PermissionSim();
        p.Next(); // フォルダーの継承を切り Visitors を外す
        Assert.True(p.Folder.Unique);
        Assert.Equal(PermLevel.None, p.Effective("閲覧者C", p.Folder));
        Assert.Equal(PermLevel.None, p.Effective("閲覧者C", p.File), "ファイルはフォルダーを継承");
        Assert.Equal(PermLevel.Read, p.Effective("閲覧者C", p.Other));
        p.Next(); // ゲストD に共有
        Assert.True(p.File.Unique);
        Assert.Equal(PermLevel.Edit, p.Effective("ゲストD", p.File));
        Assert.Equal(PermLevel.LimitedAccess, p.Effective("ゲストD", p.Folder));
        Assert.Equal(PermLevel.LimitedAccess, p.Effective("ゲストD", p.Root));
        Assert.Equal(2, p.UniqueScopes);
        p.Next(); // 新人E を Members へ
        Assert.Equal(PermLevel.Edit, p.Effective("新人E", p.Folder));
        Assert.Equal(PermLevel.Edit, p.Effective("新人E", p.File), "コピーした割り当てにも Members がある");
        p.Next(); // フォルダーを継承に戻す
        Assert.False(p.Folder.Unique);
        Assert.Equal(PermLevel.Read, p.Effective("閲覧者C", p.Folder));
        Assert.Equal(1, p.UniqueScopes);
        p.Next(); // 最後の次は最初から
        Assert.Equal(0, p.StepIndex);
        Assert.Equal(0, p.UniqueScopes);
    }

    [Test]
    public static void 規模の判定()
    {
        Assert.Equal("推奨の範囲", PermissionSim.Scale(4_000).Verdict);
        Assert.Equal("推奨の 5,000 を超える", PermissionSim.Scale(6_000).Verdict);
        Assert.Equal("サポート上限 50,000 を超える", PermissionSim.Scale(60_000).Verdict);
    }
}

public static class StorageSimTests
{
    [Test]
    public static void 容量は_1TB_と_10GB_かけるライセンス()
    {
        var s = new StorageSim { Licenses = 100, ExtraGb = 0 };
        Assert.Equal(1024 + 1000.0, s.CapacityGb);
        s.Licenses = 1000;
        s.ExtraGb = 500;
        Assert.Equal(1024 + 10_000 + 500.0, s.CapacityGb);
    }

    [Test]
    public static void 使用量に数えるものと数えないもの()
    {
        var s = new StorageSim { SitesGb = 100, VersionsGb = 50, RecycleFirstGb = 10, RecycleSecondGb = 999, DeletedSitesGb = 999, ArchivedGb = 999 };
        Assert.Equal(160.0, s.UsedGb);
        s.Licenses = 0;
        s.SitesGb = 2000;
        Assert.True(s.Ratio > 1);
        Assert.True(s.Verdict.Contains("読み取り専用"));
    }
}

public static class VersionSimTests
{
    [Test]
    public static void 手動の件数は新しいものから上限まで()
    {
        var r = VersionSim.Run(VersionPolicy.ManualCount, 10, 365, 500);
        Assert.Equal(3650, r.Created);
        Assert.Equal(500, r.Kept);
    }

    [Test]
    public static void 手動の期限は期限内だけ残る()
    {
        var r = VersionSim.Run(VersionPolicy.ManualExpire, 2, 365, 1000, 30);
        Assert.Equal(60, r.Kept);
        Assert.Equal(730, VersionSim.Run(VersionPolicy.ManualExpire, 2, 365, 1000, 0).Kept);
    }

    [Test]
    public static void 自動は_30_日まで全部とその後の間引きで_500_版まで()
    {
        var r = VersionSim.Run(VersionPolicy.Automatic, 2, 365);
        Assert.Equal(60, r.Under30);
        Assert.Equal(60, r.Hourly, "2 時間に 1 回の編集なら 30〜60 日はすべて残る");
        Assert.Equal(120, r.Daily);
        Assert.True(r.Weekly is >= 26 and <= 28, $"週 {r.Weekly}");
        Assert.True(r.Kept <= VersionSim.AutoCap);
        var heavy = VersionSim.Run(VersionPolicy.Automatic, 24, 30);
        Assert.Equal(500, heavy.Kept);
    }

    [Test]
    public static void PowerShell_は運用作業と同じ形()
    {
        Assert.Equal("Set-SPOTenant -EnableAutoExpirationVersionTrim $true", VersionSim.Script(VersionPolicy.Automatic, 500, 0));
        var manual = VersionSim.Script(VersionPolicy.ManualCount, 500, 0);
        Assert.True(Shared.Snapshot.Ops.Any(o => o.Ps.Contains(manual)), manual);
    }
}

public static class LimitsTests
{
    [Test]
    public static void 上限と推奨で判定する()
    {
        var l = LimitsTable.Create().First(x => x.Ref == "LIM-030");
        l.Value = 4_000;
        Assert.Equal("範囲内", l.Verdict);
        l.Value = 6_000;
        Assert.Equal("推奨超え", l.Verdict);
        l.Value = 60_000;
        Assert.Equal("上限超え", l.Verdict);
    }

    [Test]
    public static void 上限の数字は根拠の事実の値に書いてある()
    {
        foreach (var l in LimitsTable.Create().Where(l => l.Limit != double.MaxValue && l.Unit is not "GB"))
        {
            var f = Shared.Snapshot.Fact(l.Ref)!;
            var text = (f.Value + f.Detail).Replace(",", "");
            var n = ((long)l.Limit).ToString();
            var million = l.Limit >= 1_000_000 && l.Limit % 1_000_000 == 0 ? $"{l.Limit / 1_000_000:0} million" : "";
            var man = l.Limit >= 10_000 && l.Limit % 10_000 == 0 ? $"{l.Limit / 10_000:0} 万" : "";
            Assert.True(text.Contains(n) || million.Length > 0 && text.Contains(million) || man.Length > 0 && text.Contains(man), $"{l.Name}: {l.Limit} が {l.Ref}「{f.Value}」に無い");
        }
    }
}

public static class KitTests
{
    [Test]
    public static void 読み取りだけの行の判定()
    {
        Assert.True(KitWriter.IsReadOnly("Get-SPOSite -Limit ALL | Select-Object Url | Export-Csv -Path .\\a.csv"));
        Assert.True(KitWriter.IsReadOnly("Get-SPOTenant"));
        Assert.False(KitWriter.IsReadOnly("Set-SPOSite -Identity x -LockState ReadOnly"));
        Assert.False(KitWriter.IsReadOnly("Get-SPOSite | Remove-SPOSite"));
        Assert.False(KitWriter.IsReadOnly(""));
        Assert.False(KitWriter.Generic("Get-SPOSite -Identity https://contoso.sharepoint.com"));
        Assert.False(KitWriter.Generic("Get-SPOSite -Identity $siteUrl"));
        Assert.True(KitWriter.Generic("Get-SPOSite -Limit ALL -GroupIdDefined $true"));
    }

    [Test]
    public static void キットを書き出す()
    {
        var dir = Shared.TempDir();
        try
        {
            var files = KitWriter.Write(dir, Shared.View());
            Assert.Equal(6, files.Count);
            Assert.True(files.All(File.Exists));
            var html = File.ReadAllText(files[0]);
            foreach (var o in Shared.Snapshot.Ops) Assert.True(html.Contains(System.Net.WebUtility.HtmlEncode(o.Task)), o.Id);
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(html, "<a [^>]*>"))
                Assert.True(m.Value.Contains("target=\"_blank\""), m.Value);
            var ro = File.ReadAllText(files[2]);
            var body = ro.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#') && !l.StartsWith("param(") && !l.StartsWith("Connect-SPOService")).ToList();
            Assert.True(body.Count >= 5, $"点検の行 {body.Count}");
            Assert.True(body.All(KitWriter.IsReadOnly), string.Join(" / ", body.Where(l => !KitWriter.IsReadOnly(l))));
            var change = File.ReadAllText(files[3]);
            Assert.True(change.Split('\n').Where(l => l.Contains("Set-SPO")).All(l => l.TrimStart().StartsWith('#')), "変更のコマンドはすべてコメント");
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
