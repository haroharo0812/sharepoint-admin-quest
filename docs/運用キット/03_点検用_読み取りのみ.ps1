# 点検用 (読み取りのみ・設定は変えない)
# 管理者クエスト SharePoint 編 が書き出したもの。Microsoft Learn で 2026-10-12 に確かめたコマンドレットだけを使う。
# 実際のテナントでは動かしていない。まず検証用のテナント・サイトで試すこと。
# 準備: Install-Module -Name Microsoft.Online.SharePoint.PowerShell -Scope CurrentUser
param([Parameter(Mandatory = $true)][string]$AdminUrl)   # 例 https://contoso-admin.sharepoint.com
Connect-SPOService -Url $AdminUrl
# ---- 初期設定: 同期制限の設定 (OPS-OPS-10)
Get-SPOTenantSyncClientRestriction

# ---- 初期設定: アイドルセッションのサインアウト (SEC-OPS-03)
Get-SPOBrowserIdleSignOut

# ---- 週次: テナント容量の監視 (LIM-OPS-01)
Get-SPOTenant

# ---- 月次: サイト一覧の出力 (OPS-OPS-05)
Get-SPOSite -Limit ALL | Select-Object Url, Owner, Template, StorageUsageCurrent | Export-Csv -Path .\sites.csv -NoTypeInformation -Encoding UTF8

# ---- 四半期: ゲスト(外部ユーザー)の棚卸し (OPS-OPS-04)
Get-SPOExternalUser -Position 0 -PageSize 50

# ---- 四半期: サイト権限 DAG レポート実行 (SEC-OPS-07)
Get-SPODataAccessGovernanceInsight -ReportEntity PermissionedUsers

# ---- 随時: API アクセス要求を承認 (CNT-OPS-08)
Get-SPOTenantServicePrincipalPermissionRequests

# ---- 随時: グループ接続サイトの抽出 (OPS-OPS-06)
Get-SPOSite -Limit ALL -GroupIdDefined $true

# ---- 障害時: 削除済み OneDrive の復元 (OPS-OPS-08)
Get-SPODeletedSite -IncludeOnlyPersonalSite | FT url

