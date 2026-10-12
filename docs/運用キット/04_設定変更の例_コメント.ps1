# 設定変更の例 (すべてコメントにしてある。値と URL を直してから 1 行ずつ外す)
# 管理者クエスト SharePoint 編 が書き出したもの。Microsoft Learn で 2026-10-12 に確かめたコマンドレットだけを使う。
# 実際のテナントでは動かしていない。まず検証用のテナント・サイトで試すこと。
# 準備: Install-Module -Name Microsoft.Online.SharePoint.PowerShell -Scope CurrentUser
param([Parameter(Mandatory = $true)][string]$AdminUrl)   # 例 https://contoso-admin.sharepoint.com
Connect-SPOService -Url $AdminUrl
# ---- 初期設定: 組織の既定バージョン上限を設定 (CNT-OPS-01)
#   注意: 新しいライブラリだけに効き、反映まで最大 24 時間。既存ライブラリと既存の版は変わらない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/set-default-org-version-limits
# Set-SPOTenant -EnableAutoExpirationVersionTrim $true
# Set-SPOTenant -EnableAutoExpirationVersionTrim $false -MajorVersionLimit 500 -ExpireVersionsAfterDays 0

# ---- 初期設定: 個人リストの作成を無効化 (CNT-OPS-14)
#   注意: 無効にするとリスト作成時に保存先のサイトを必ず選ぶ。
#   出典: https://learn.microsoft.com/en-us/sharepoint/control-lists
# Set-SPOTenant -DisablePersonalListCreation $true

# ---- 初期設定: Copilot in SharePoint の範囲設定 (CNT-OPS-15)
#   注意: PowerShell 設定は 2026 年 11 月 1 日まで有効。以後は Site AI 設定と Restricted Content Discovery で管理。
#   出典: https://learn.microsoft.com/en-us/sharepoint/copilot-in-sharepoint-get-started
# Set-SPOTenant -KnowledgeAgentScope IncludeSelectedSites

# ---- 初期設定: OneDrive 既定容量の設定 (LIM-OPS-05)
#   注意: 既定値を下げると超過ユーザーは読み取り専用になる。PowerShell の値は MB(1048576 = 1 TB)。
#   出典: https://learn.microsoft.com/en-us/sharepoint/set-default-storage-space
# Set-SPOTenant -OneDriveStorageQuota 1048576

# ---- 初期設定: 同期制限の設定 (OPS-OPS-10)
#   注意: ドメイン制限は AD ドメインのみで Entra 参加端末には効かない。反映は最大 24 時間(拡張子は約 8 時間と案内)。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-spotenantsyncclientrestriction
# Set-SPOTenantSyncClientRestriction -Enable -DomainGuids "<GUID>"
# Get-SPOTenantSyncClientRestriction

# ---- 初期設定: SharePoint 管理シェルの準備 (OPS-OPS-13)
#   注意: 接続は 1 セッション 1 つ。MFA は -Credential なしで接続する。
#   出典: https://learn.microsoft.com/en-us/powershell/sharepoint/sharepoint-online/connect-sharepoint-online
# Install-Module -Name Microsoft.Online.SharePoint.PowerShell -Scope CurrentUser
# Connect-SPOService -Url https://contoso-admin.sharepoint.com

# ---- 初期設定: アンマネージドデバイスの制限 (SEC-OPS-01)
#   注意: 反映は最大 24 時間で既存サインインには効かない。サイト単位はテナント設定以上に厳しくする。Anyone リンクは対象外。
#   出典: https://learn.microsoft.com/en-us/sharepoint/control-access-from-unmanaged-devices
# Set-SPOTenant -ConditionalAccessPolicy AllowLimitedAccess
# Set-SPOSite -Identity https://contoso.sharepoint.com/sites/research -ConditionalAccessPolicy BlockAccess

# ---- 初期設定: 場所 (IP) ベースのアクセス制限 (SEC-OPS-02)
#   注意: 自分の IP を含めないと管理センターと PowerShell からも締め出される。重複範囲はエラー。反映は最大 15 分。
#   出典: https://learn.microsoft.com/en-us/sharepoint/control-access-based-on-network-location
# Set-SPOTenant -IPAddressAllowList "172.16.0.0, 192.168.1.0/27"
# Set-SPOTenant -IPAddressEnforcement $true

# ---- 初期設定: アイドルセッションのサインアウト (SEC-OPS-03)
#   注意: Entra ID P1/P2 が必要。組織全体のみ。SignOutAfter は WarnAfter より大きくする。反映約 15 分で既存セッションは対象外。
#   出典: https://learn.microsoft.com/en-us/sharepoint/sign-out-inactive-users
# Set-SPOBrowserIdleSignOut -Enabled $true -WarnAfter (New-TimeSpan -Minutes 45) -SignOutAfter (New-TimeSpan -Hours 1)
# Get-SPOBrowserIdleSignOut

# ---- 初期設定: 組織の外部共有レベル変更 (SHR-OPS-01)
#   注意: 値は Disabled/ExistingExternalUserSharingOnly/ExternalUserSharingOnly/ExternalUserAndGuestSharing(既定)。制限後ゲストは通常1時間以内にアクセス喪失。
#   出典: https://learn.microsoft.com/en-us/sharepoint/turn-external-sharing-on-or-off
# Set-SPOTenant -SharingCapability ExternalUserSharingOnly -OneDriveSharingCapability ExternalUserSharingOnly

# ---- 初期設定: 既定の共有リンク設定 (SHR-OPS-03)
#   注意: 組織既定は Set-SPOTenant -DefaultSharingLinkType (None/Direct/Internal/AnonymousAccess)。チャネルサイトは Set-SPOSite でしか変えられない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/change-default-sharing-link
# Set-SPOSite -Identity https://contoso.sharepoint.com/sites/site1 -DefaultSharingLinkType Direct -DefaultLinkPermission View

# ---- 初期設定: Anyone リンク期限と権限 (SHR-OPS-04)
#   注意: 期限は 0〜730 日 (0 で解除)。期限を短くすると既存リンクも短縮される。ファイル要求には View, edit, and upload が必要。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-spotenant
# Set-SPOTenant -RequireAnonymousLinksExpireInDays 30 -FileAnonymousLinkType View -FolderAnonymousLinkType View

# ---- 初期設定: ゲストアクセスの有効期限設定 (SHR-OPS-05)
#   注意: 日数は 30〜730。サイトの上書きは Set-SPOSite -OverrideTenantExternalUserExpirationPolicy $true -ExternalUserExpirationInDays。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-spotenant
# Set-SPOTenant -ExternalUserExpirationRequired $true -ExternalUserExpireInDays 90

# ---- 初期設定: 確認コード再認証日数設定 (SHR-OPS-06)
#   注意: 日数は 1〜365。Azure B2B collaboration が有効な場合は Entra の設定が代わりに使われる。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-spotenant
# Set-SPOTenant -EmailAttestationRequired $true -EmailAttestationReAuthDays 30

# ---- 初期設定: ドメインで外部共有を制限 (SHR-OPS-07)
#   注意: 組織とサイトが衝突すると組織が優先。OneDrive・グループ接続サイトは Set-SPOSite で設定する。Entra の許可/拒否リストも影響する。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restricted-domains-sharing
# Set-SPOTenant -SharingDomainRestrictionMode "AllowList" -SharingAllowedDomainList "contoso.com fabrikam.com"

# ---- 初期設定: 新規ファイルを機密既定に (SHR-OPS-14)
#   注意: 反映に最大60分。DLP ポリシーで確認されない場所のコンテンツは外部アクセスできなくなる。
#   出典: https://learn.microsoft.com/en-us/sharepoint/sensitive-by-default
# Set-SPOTenant -MarkNewFilesSensitiveByDefault BlockExternalSharing

# ---- 初期設定: ハブサイトを登録する (SITE-OPS-09)
#   注意: 組織あたり最大 2,000。他ハブに関連付け済みのサイトは不可。許可者を空欄にすると誰でも関連付けできる。
#   出典: https://learn.microsoft.com/en-us/sharepoint/create-hub-site
# Register-SPOHubSite https://contoso.sharepoint.com/sites/Marketing -Principals $null

# ---- 初期設定: ホームサイトを設定する (SITE-OPS-12)
#   注意: ホームサイトは 1 つのみ。2026 年 7 月から SharePoint 管理センターで設定する。解除は Remove-SPOHomeSite。
#   出典: https://learn.microsoft.com/en-us/sharepoint/home-site-plan
# Set-SPOHomeSite -HomeSiteUrl "https://contoso.sharepoint.com/sites/homesite"

# ---- 初期設定: ユーザーのサイト作成を制限 (SITE-OPS-14)
#   注意: グループ作成は別途制限が必要。制限付き作成は SAM Plan 1 が必要で種別ごと最大 10 グループ。モード切替で既存構成は消える。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restricted-site-creation
# Set-SPORestrictedSiteCreation -SiteType SharePoint -RestrictedSiteCreationGroups "00aa00aa-bb11-cc22-dd33-44ee44ee44ee"

# ---- 週次: テナント容量の監視 (LIM-OPS-01)
#   注意: Get-SPOTenant は StorageQuota と StorageQuotaAllocated 等の組織レベルの値を返す。容量超過時は読み取り専用化のおそれがある。
#   出典: https://learn.microsoft.com/en-us/sharepoint/manage-site-collection-storage-limits
# Get-SPOTenant

# ---- 月次: サイト一覧の出力 (OPS-OPS-05)
#   注意: 既定は 200 件。Limit を付けると SharingCapability など一部プロパティは既定値になる。ごみ箱のサイトは出ない。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/get-sposite
# Get-SPOSite -Limit ALL | Select-Object Url, Owner, Template, StorageUsageCurrent | Export-Csv -Path .\sites.csv -NoTypeInformation -Encoding UTF8

# ---- 月次: 共有リンク・EEEU レポート実行 (SEC-OPS-08)
#   注意: 過去 28 日が対象。完了まで最大 24 時間、再実行は 24 時間ごと。EEEU レポートは最大 10 個。
#   出典: https://learn.microsoft.com/en-us/sharepoint/data-access-governance-everyone-except-external-user-report
# Start-SPODataAccessGovernanceInsight -ReportEntity EveryoneExceptExternalUsers -ReportType Snapshot

# ---- 月次: RAC の保護状況レポート (SEC-OPS-15)
#   注意: 生成に数時間。21Vianet では不可。拒否は過去 28 日、表示は上位 100 件。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restricted-access-control
# Start-SPORestrictedAccessForSitesInsights -RACProtectedSites
# Get-SPORestrictedAccessForSitesInsights -RACProtectedSites -ReportId <Report GUID> -Action Download

# ---- 四半期: バージョン使用量レポートを作成 (CNT-OPS-04)
#   注意: 小さなサイトでも 24 時間超、大きいと数日かかる。作成中に CSV を更新するとジョブが失敗する。
#   出典: https://learn.microsoft.com/en-us/sharepoint/version-storage-report-site
# New-SPOSiteFileVersionExpirationReportJob -Identity $siteUrl -ReportUrl $reportUrl
# Get-SPOSiteFileVersionExpirationReportJobProgress -Identity $siteUrl -ReportUrl $reportUrl

# ---- 四半期: ゲスト(外部ユーザー)の棚卸し (OPS-OPS-04)
#   注意: PageSize は 50 以下。Remove-SPOExternalUser は恒久削除で全テナント資源へのアクセスを失う。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/get-spoexternaluser
# Get-SPOExternalUser -Position 0 -PageSize 50
# Get-SPOExternalUser -Position 0 -PageSize 50 -SiteUrl https://contoso.sharepoint.com

# ---- 四半期: サイト権限 DAG レポート実行 (SEC-OPS-07)
#   注意: 初回は最大 5 日、再実行は 30 日ごと。NoAccess ロックとアーカイブ済みサイトは含まれない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/data-access-governance-site-permissions-report
# Start-SPODataAccessGovernanceInsight -ReportEntity PermissionedUsers -Workload SharePoint -ReportType Snapshot -Name "OversharingBaselineReport" -CountOfUsersMoreThan 0
# Get-SPODataAccessGovernanceInsight -ReportEntity PermissionedUsers

# ---- 随時: サイトのバージョン上限を設定 (CNT-OPS-02)
#   注意: サイトの上限は PowerShell だけで設定でき、既存ライブラリへの反映は最大 24 時間。既存の版は削減されない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/site-version-limits
# Set-SPOSite -Identity $siteUrl -EnableAutoExpirationVersionTrim $true -ApplyToExistingDocumentLibraries

# ---- 随時: ライブラリのバージョン上限を設定 (CNT-OPS-03)
#   注意: 期限の変更は新しい版だけに効く。件数を下げると更新のたびに約 20 版ずつ削られる。
#   出典: https://learn.microsoft.com/en-us/sharepoint/library-version-limits
# Set-SPOListVersionPolicy -Site $siteUrl -List $libName -EnableAutoExpirationVersionTrim $true

# ---- 随時: 既存バージョンを削減 (CNT-OPS-05)
#   注意: 削除はごみ箱を通らない完全削除で戻せない。期限モードは直近 30 日の版を消さない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/trim-versions
# New-SPOSiteFileVersionBatchDeleteJob -Identity $siteUrl -Automatic

# ---- 随時: サイトコレクションアプリカタログ作成 (CNT-OPS-06)
#   注意: テナントアプリカタログのサイトコレクション管理者であることも必要。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/add-spositecollectionappcatalog
# Add-SPOSiteCollectionAppCatalog -Site "https://contoso.sharepoint.com/sites/FinanceTeamsite"

# ---- 随時: API アクセス要求を承認 (CNT-OPS-08)
#   注意: Microsoft Graph など Microsoft の API は全体管理者が必要。却下してもアプリは Apps サイトに残る。
#   出典: https://learn.microsoft.com/en-us/sharepoint/api-access
# Get-SPOTenantServicePrincipalPermissionRequests
# Approve-SPOTenantServicePrincipalPermissionRequest -RequestId <Guid>

# ---- 随時: カスタムスクリプトを一時許可 (CNT-OPS-10)
#   注意: 24 時間以内に Not allowed に戻る。OneDrive では許可できない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/allow-or-prevent-custom-script
# Set-SPOSite <SiteURL> -DenyAddAndCustomizePages 0

# ---- 随時: サイト個別の容量上限設定 (LIM-OPS-03)
#   注意: PowerShell の -StorageQuota と -StorageQuotaWarningLevel は MB 指定。Automatic 管理中は PowerShell で設定できずエラーになる。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-sposite
# Set-SPOSite -Identity https://contoso.sharepoint.com/sites/site1 -StorageQuota 1500 -StorageQuotaWarningLevel 1400

# ---- 随時: 特定ユーザーの OneDrive 容量変更 (LIM-OPS-06)
#   注意: ライセンスの権利を超える値は読み取り専用化の原因になる(2026年7月から強制)。超える場合は追加パックか従量課金を使う。
#   出典: https://learn.microsoft.com/en-us/sharepoint/change-user-storage
# Set-SPOSite -Identity <OneDrive URL> -StorageQuota <MB> -StorageQuotaWarningLevel <MB>

# ---- 随時: 削除済みサイトの完全削除 (LIM-OPS-10)
#   注意: 完全に削除され復元できない。ハードデリート時は暗号化キーも削除される。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/remove-spodeletedsite
# Remove-SPODeletedSite -Identity https://contoso.sharepoint.com/sites/sitetoremove

# ---- 随時: アーカイブ済み OneDrive の再開 (LIM-OPS-12)
#   注意: 再アクティブ化は 30 日で自動再アーカイブ。$0.60/GB の手数料。ライセンス再付与なら手数料なし。
#   出典: https://learn.microsoft.com/en-us/sharepoint/unlicensed-onedrive-accounts
# Set-SPOSiteArchiveState https://contoso-my.sharepoint.com/personal/user_contoso_com -ArchiveState Active

# ---- 随時: サイトのアーカイブ/再開 (LIM-OPS-13)
#   注意: アーカイブ後 7 日以内の再開は無料・即時、それ以降は課金され時間がかかる。発行サイト・チャネルサイトは不可。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/set-spositearchivestate
# Set-SPOSiteArchiveState https://contoso.sharepoint.com/sites/Marketing -ArchiveState Archived

# ---- 随時: グループ接続サイトの抽出 (OPS-OPS-06)
#   注意: -Filter の演算子は大文字小文字を区別し -or は使えない。
#   出典: https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/get-sposite
# Get-SPOSite -Limit ALL -GroupIdDefined $true

# ---- 随時: OneDrive の事前作成 (OPS-OPS-09)
#   注意: 作成はタイマージョブで後から行われ、大量だと数日かかる。Multi-Geo 非対応のため地域ごとに実行。
#   出典: https://learn.microsoft.com/en-us/sharepoint/pre-provision-accounts
# Request-SPOPersonalSite -UserEmails $users -NoWait

# ---- 随時: 認証コンテキストのサイト適用 (SEC-OPS-04)
#   注意: ルートサイトには適用不可。同期アプリ、モバイルアプリ、Viva Engage、Outlook 連携などは動かない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/authentication-context-example
# Set-SPOSite -Identity https://contoso.sharepoint.com/sites/research -ConditionalAccessPolicy AuthenticationContext -AuthenticationContextName "Sensitive information - guest terms of use"

# ---- 随時: 制限付きサイトアクセス適用 (SEC-OPS-10)
#   注意: 組織の有効化は最大 1 時間。グループに入れても権限は付与されない。チャネルサイトは個別設定。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restricted-access-control
# Set-SPOTenant -EnableRestrictedAccessControl $true
# Set-SPOSite -Identity <siteurl> -RestrictedAccessControl $true
# Set-SPOSite -Identity <siteurl> -AddRestrictedAccessControlGroups <comma separated group GUIDS>

# ---- 随時: Copilot からのサイト除外 (SEC-OPS-11)
#   注意: SharePoint サイトのみ。権限は変わらない。50 万項目超のサイトは反映に 1 週間以上かかることがある。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restricted-content-discovery
# Set-SPOSite -Identity <site-url> -RestrictContentOrgWideSearch $true
# Get-SPOSite -Identity <site-url> | Select RestrictContentOrgWideSearch

# ---- 随時: ダウンロード禁止ポリシー (SEC-OPS-12)
#   注意: 組織レベルでは設定不可。アプリカタログのサイトでは .sppkg 更新が失敗することがある。
#   出典: https://learn.microsoft.com/en-us/sharepoint/block-download-from-sites
# Set-SPOSite -Identity <SiteURL> -BlockDownloadPolicy $true -ExcludeBlockDownloadPolicySiteOwners $true

# ---- 随時: サイトの外部共有変更 (SHR-OPS-02)
#   注意: 少なくとも SharePoint Administrator が必要でサイト所有者は変更できない。チャネルサイトは Channel sites 列のリンクから選ぶ。
#   出典: https://learn.microsoft.com/en-us/sharepoint/change-external-sharing-site
# Set-SPOSite -Identity https://contoso.sharepoint.com/sites/site1 -SharingCapability ExternalUserSharingOnly

# ---- 随時: ゲストの削除 (SHR-OPS-11)
#   注意: 削除しても UserInfo リストには残る。people.aspx 方式はサイトを閲覧した人だけ表示される。
#   出典: https://learn.microsoft.com/en-us/sharepoint/remove-users
# Remove-SPOUser -Site https://fabrikam.sharepoint.com/sites/sc1 -LoginName jondoe@fabrikam.com

# ---- 随時: サイトを作成する (SITE-OPS-01)
#   注意: 同名の既存サイトやリダイレクトがあると URL は自動で変わる。ごみ箱に同 URL の削除済みサイトがあると New-SPOSite は失敗する。
#   出典: https://learn.microsoft.com/en-us/sharepoint/create-site-collection
# New-SPOSite -Url https://contoso.sharepoint.com/sites/mynewsite -Owner joe.healy@contoso.com -StorageQuota 1000 -Title "My new site collection"

# ---- 随時: サイトを削除する (SITE-OPS-02)
#   注意: グループ接続サイトの削除はグループと全リソース (メールボックス、Teams チャネル等) も削除する。削除サイトは 93 日保持。
#   出典: https://learn.microsoft.com/en-us/sharepoint/delete-site-collection
# Remove-SPOSite -Identity https://contoso.sharepoint.com/sites/site1 -NoWait

# ---- 随時: 削除サイトを完全削除する (SITE-OPS-04)
#   注意: URL の再利用は完全削除後、最大 24 時間かかる。
#   出典: https://learn.microsoft.com/en-us/sharepoint/delete-site-collection
# Remove-SPODeletedSite -Identity https://contoso.sharepoint.com/sites/sitetoremove

# ---- 随時: サイト管理者を追加する (SITE-OPS-05)
#   注意: チャネルサイトは対象外。主管理者から外した人は追加の管理者として残る。Set-SPOUser は GDAP では使えない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/manage-sites-in-new-admin-center
# Set-SPOUser -Site https://contoso.sharepoint.com/sites/marketing -LoginName melissa.kerr@contoso.com -IsSiteCollectionAdmin $true

# ---- 随時: サイトアドレスを変更する (SITE-OPS-06)
#   注意: 変更中 (約 10 分) は読み取り専用。同時に最大 100 サイト。ハブサイト、ロック中・保留中サイトは変更不可。
#   出典: https://learn.microsoft.com/en-us/sharepoint/change-site-address
# Start-SPOSiteRename -Identity https://contoso.sharepoint.com/sites/project-x -NewSiteUrl https://contoso.sharepoint.com/sites/project-y -ValidationOnly

# ---- 随時: 旧アドレスのリダイレクト削除 (SITE-OPS-07)
#   注意: 削除後は旧 URL のブックマークやリンクは転送されない。保持ポリシーがあるとエラーになる場合がある。
#   出典: https://learn.microsoft.com/en-us/sharepoint/manage-site-redirects
# Remove-SPOSite -Identity https://contoso.sharepoint.com/sites/OldSiteName

# ---- 随時: サイトをハブに関連付ける (SITE-OPS-10)
#   注意: 1 サイトが関連付けられるハブは 1 つ。関連付けで権限は変わらない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/manage-sites-in-new-admin-center
# Add-SPOHubSiteAssociation https://contoso.sharepoint.com/sites/Research -HubSite https://contoso.sharepoint.com/sites/Marketing

# ---- 随時: ハブサイトの登録を解除する (SITE-OPS-11)
#   注意: 関連サイトの関連付けは自動解除されない。ハブサイトを削除する前に必ず解除する。
#   出典: https://learn.microsoft.com/en-us/sharepoint/remove-hub-site
# Unregister-SPOHubSite -Identity https://contoso.sharepoint.com/sites/Marketing

# ---- 随時: ルートサイトを置き換える (SITE-OPS-13)
#   注意: 対象はコミュニケーションサイトかグループなしモダンチームサイト。ハブ・ハブ関連は不可。置換後は検索の再クロールが必要。
#   出典: https://learn.microsoft.com/en-us/sharepoint/modern-root-site
# Invoke-SPOSiteSwap -SourceUrl https://contoso.sharepoint.com/sites/CommunicationSite -TargetUrl https://contoso.sharepoint.com -ArchiveUrl https://contoso.sharepoint.com/sites/Archive

# ---- 随時: SharePoint ドメインを変更 (SITE-OPS-15)
#   注意: 生涯 2 回まで、元の名前には戻せない。Multi-Geo や特別クラウドでは不可。旧ドメインのリダイレクトは 1 年で失効。
#   出典: https://learn.microsoft.com/en-us/sharepoint/change-your-sharepoint-domain-name
# Start-SPOTenantRename -DomainName "fabrikam" -ScheduledDateTime "2021-12-31T10:25:00"

# ---- 障害時: 削除済みサイトの復元 (LIM-OPS-08)
#   注意: 削除済みサイトは 93 日保持。他のグループリソースは 30 日のみ。Get-SPODeletedSite で一覧取得できる。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restore-deleted-site-collection
# Restore-SPODeletedSite -Identity https://contoso.sharepoint.com/sites/arecycledsite

# ---- 障害時: 削除済み OneDrive の復元 (OPS-OPS-08)
#   注意: 復元した OneDrive は明示的に削除するまで残る。完全削除すると戻せない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restore-deleted-onedrive
# Get-SPODeletedSite -IncludeOnlyPersonalSite | FT url
# Restore-SPODeletedSite -Identity <URL>
# Set-SPOUser -Site <URL> -LoginName <UPN> -IsSiteCollectionAdmin $True

# ---- 障害時: 削除したサイトを復元する (SITE-OPS-03)
#   注意: 保持期間は 93 日。グループの他リソースは 30 日しか保持されない。ドメイン変更後は変更前に削除したサイトを復元できない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/restore-deleted-site-collection
# Restore-SPODeletedSite -Identity https://contoso.sharepoint.com/sites/arecycledsite

# ---- 障害時: サイトをロックする (SITE-OPS-08)
#   注意: ルートサイトは不可。サイト閉鎖ポリシーで読み取り専用になったサイトは Unlock で解除できない。
#   出典: https://learn.microsoft.com/en-us/sharepoint/manage-lock-status
# Set-SPOSite -Identity https://contoso.sharepoint.com/sites/site1 -LockState ReadOnly

