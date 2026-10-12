namespace SpQuest.Core.Content;

/// <summary>
/// ステージ 1〜10 の台本 (SharePoint 管理者編)。Scene はアニメーションの種類 (App 側の StageArt が描く)。
/// 台詞は 1 コマ 3 行 (全角 29 文字 × 3 行) に収まる長さ。
/// 事実はすべて 2026-10-12 に Microsoft Learn (英語版) で確かめたもので、Refs にその事実の ID (仕様書庫の ID) を書く。
/// Learn の確認で根拠が変わると、そのコマに「Learn 更新あり」の印が出る。
/// </summary>
public static class StageCatalog
{
    public const string Pico = "ピコ";
    public const string Sp = "SharePoint";
    public const string Center = "管理センター";
    public const string Shell = "PowerShell";
    public const string Learn = "Learn";

    public static IReadOnlyList<Stage> All { get; } = Build();

    public static Stage Get(int no) => All.First(s => s.No == no);

    private static List<Stage> Build() =>
    [
        new Stage
        {
            No = 1, Title = "管理者の地図", MapName = "管理者の詰所", Phase = Phase.Basics,
            Goal = "SharePoint 管理者のロールでできること・できないことを知る",
            Beats =
            [
                new("map_intro", Pico, "ようこそ。君は今日から SharePoint 管理者だ。仕事はサイト・リスト・共有・容量・統制・運用。仕様はぜんぶ Microsoft Learn で確かめてある。", "SITE-001"),
                new("map_role", Center, "SharePoint Administrator はサイトの作成と管理、サイト管理者の指定、共有の設定、Microsoft 365 グループの管理ができる。ロールの変更が効くまで約 1 時間。", "SITE-001", "SITE-002"),
                new("map_noaccess", Pico, "ただし管理者でも、全サイトや各人の OneDrive に自動では入れない。必要なら自分に権限を付ける。逆にサイト管理者は管理ロールなしで、管理センターには入れない。", "SITE-003", "SITE-004"),
                new("map_center", Center, "私が SharePoint 管理センター。URL は https://<テナント>-admin.sharepoint.com の形。Active sites に全サイトが並ぶ。", "OPS-005", "SITE-098"),
                new("map_shell", Shell, "私は SharePoint Online 管理シェル。モジュールは Microsoft.Online.SharePoint.PowerShell。PowerShell 7 では -UseWindowsPowerShell を付けて読み込む。", "OPS-001", "OPS-004"),
                new("map_connect", Shell, "Connect-SPOService で管理センターにつなぐ。接続はセッションごとに 1 つ。MFA のアカウントは -Credential を付けずに、出てくる画面でサインインする。", "OPS-010", "OPS-006"),
            ],
            Quiz =
            [
                new("SharePoint 管理者は全サイトに自動でアクセスできる？", ["できない (必要なら自分に付与)", "できる", "OneDrive だけできる"], 0, "自動では入れない。必要なときに自分へ権限を付ける。", "SITE-003"),
                new("PowerShell 7 で管理シェルを使うときに付けるのは？", ["-UseWindowsPowerShell", "-ModernOnly", "-Force7"], 0, "Import-Module に -UseWindowsPowerShell を付ける。", "OPS-004"),
                new("Get-SPOSite の -Limit の既定は？", ["200 件", "全件", "50 件"], 0, "全件は -Limit ALL。", "OPS-018"),
            ],
            Terms =
            [
                new("SharePoint 管理者", "Microsoft 365 の管理ロール。サイト・共有・グループを管理できるが、各サイトの中身に自動で入れるわけではない。", 1),
                new("SharePoint 管理センター", "https://<テナント>-admin.sharepoint.com。サイトの一覧・共有・アクセス制御・設定を扱う画面。", 1),
                new("サイト管理者", "1 つのサイトの全体を管理する人。Microsoft 365 の管理ロールは要らず、管理センターには入れない。", 1),
                new("SharePoint Online 管理シェル", "PowerShell のモジュール Microsoft.Online.SharePoint.PowerShell。テナントとサイトの設定をコマンドで扱う。", 1),
                new("Connect-SPOService", "管理シェルを管理センターにつなぐコマンド。接続は 1 セッションに 1 つ。", 1),
            ],
        },
        new Stage
        {
            No = 2, Title = "サイトの種類と作成", MapName = "サイトの村", Phase = Phase.Sites,
            Goal = "チーム・コミュニケーション・ハブの違いと、作成の制御を知る",
            Beats =
            [
                new("st_types", Sp, "サイトの基本は 3 つ。共同作業のチームサイト、発信のコミュニケーションサイト、つなぐハブサイト。Microsoft 365 グループが付くのはチームサイトだけ。", "SITE-012", "SITE-013"),
                new("st_flat", Sp, "今の SharePoint ではサブサイトは勧めない。話題や仕事ごとに 1 サイトを作って、ハブでまとめる平らな形にする。サブサイトは 1 サイトに 2,000 まで。", "SITE-014", "LIM-024"),
                new("st_create", Center, "既定では利用者がコミュニケーションサイトとグループ付きチームサイトを作れる。Settings > Site creation の設定は、グループの作成には効かない。", "SITE-017", "SITE-018"),
                new("st_restrict", Center, "セキュリティグループで作れる人を絞るには SAM Plan 1 が要る。拒否と許可の 2 つの形があり、サイトの種類ごとにグループは 10 個まで。", "SITE-021", "SITE-022", "SITE-023"),
                new("st_template", Shell, "テンプレートの番号は 64 がチームサイト、68 がコミュニケーションサイト、69 がチャネルサイト。サイトテンプレートとサイトスクリプトはそれぞれ 100 個まで。", "SITE-011", "SITE-027"),
                new("st_channel", Sp, "Teams でプライベートや共有のチャネルを作ると専用のチャネルサイトができる。権限はチャネルから受け継ぎ、SharePoint では見るだけで管理できない。", "SITE-092", "SITE-093"),
            ],
            Quiz =
            [
                new("Microsoft 365 グループが付くサイトは？", ["チームサイト", "コミュニケーションサイト", "どちらにも付く"], 0, "グループはチームサイトだけで使える。", "SITE-013"),
                new("テンプレート番号 68 はどのサイト？", ["コミュニケーションサイト", "チームサイト", "チャネルサイト"], 0, "64 がチーム、69 がチャネル。", "SITE-011"),
                new("グループで作れる人を絞る機能に要るのは？", ["SAM Plan 1", "Entra ID P2", "追加の容量"], 0, "制限付きサイト作成は SharePoint Advanced Management Plan 1 が要る。", "SITE-021"),
            ],
            Terms =
            [
                new("チームサイト", "共同作業のサイト。既定で Microsoft 365 グループにつながり、Teams や Planner も使える。", 2),
                new("コミュニケーションサイト", "多くの人に発信するサイト。ホームサイトやルートサイトに使う。", 2),
                new("ハブサイト", "関連するサイトをナビゲーション・検索・見た目でつなぐサイト。組織に 2,000 個まで。", 2),
                new("チャネルサイト", "Teams のプライベート・共有チャネルごとに作られるサイト。権限はチャネル側で管理する。", 2),
                new("制限付きサイト作成", "セキュリティグループ単位でサイトを作れる人を絞る機能。SAM Plan 1 が要る。", 2),
            ],
        },
        new Stage
        {
            No = 3, Title = "サイトの一生", MapName = "サイトの港", Phase = Phase.Sites,
            Goal = "削除・復元・アドレス変更・ロック・ハブの決まりを知る",
            Beats =
            [
                new("lf_delete", Center, "消したサイトは 93 日残る。グループ付きなら、グループのほうは 30 日だけ。Remove-SPOSite はごみ箱へ移すだけで、完全に消すのは Remove-SPODeletedSite。", "SITE-030", "SITE-031", "SITE-039"),
                new("lf_restore", Shell, "戻すときは Restore-SPODeletedSite。ごみ箱に同じ URL のサイトがあると New-SPOSite は失敗する。完全に消した URL がまた使えるまで最大 24 時間。", "OPS-032", "SITE-038", "SITE-034"),
                new("lf_rename", Center, "サイトのアドレスは変えられる。かかるのは約 10 分で、その間は読み取り専用。一度に 100 サイトまで。/sites から /teams へは動かせない。", "SITE-045", "SITE-046", "SITE-044"),
                new("lf_redirect", Sp, "アドレスを変えると、古いアドレスに転送用のサイト (REDIRECTSITE#0) ができる。古い URL をまた使うには、これを消す。", "SITE-047"),
                new("lf_lock", Shell, "ロックは Set-SPOSite -LockState で Unlock・ReadOnly・NoAccess の 3 つ。NoAccess は転送先が無ければ 403 になる。ルートサイトはロックできない。", "SITE-052", "SITE-053", "SITE-054"),
                new("lf_hub", Sp, "ハブは組織に 2,000 個まで。ハブにつないでも権限は変わらない。ハブどうしは 3 階層までつないで検索・表示できる。", "SITE-080", "SITE-083", "SITE-086"),
            ],
            Quiz =
            [
                new("削除したサイトが残る日数は？", ["93 日", "30 日", "14 日"], 0, "グループのほうは 30 日だけ。", "SITE-030"),
                new("NoAccess のサイトに転送先が無いと？", ["403 エラー", "ホームサイトへ", "読み取り専用で開く"], 0, "NoAccessRedirectUrl があればそこへ転送。", "SITE-053"),
                new("サイトをハブにつなぐと権限は？", ["変わらない", "ハブの権限になる", "読み取りが付く"], 0, "表示はセキュリティトリミングされる。", "SITE-083"),
            ],
            Terms =
            [
                new("削除済みサイト", "消したサイトが 93 日置かれる場所。ここにある間は組織の使用量に数えない。", 3),
                new("サイトのリダイレクト", "アドレス変更で古い URL に作られる転送用のサイト (REDIRECTSITE#0)。", 3),
                new("ロック状態", "Unlock・ReadOnly・NoAccess の 3 つ。Set-SPOSite -LockState で変える。", 3),
                new("ハブの関連付け", "サイトをハブにつなぐこと。見た目とナビをそろえるが権限は変えない。", 3),
                new("ルートサイト", "https://<テナント>.sharepoint.com のサイト。削除もロックもできず、置き換えはできる。", 3),
            ],
        },
        new Stage
        {
            No = 4, Title = "リストとライブラリ", MapName = "リストの倉庫", Phase = Phase.Content,
            Goal = "リスト・ファイル・同期・メタデータ・検索の上限を知る",
            Beats =
            [
                new("ls_limits", Sp, "リストには 3,000 万件、ライブラリには 3,000 万のファイルとフォルダーが入る。リストとライブラリは 1 サイトに合わせて 2,000 個まで。", "LIM-021", "LIM-023"),
                new("ls_files", Sp, "1 ファイルのアップロードは 250 GB まで。リストの添付は 250 MB まで。フォルダーとファイル名を合わせたパスは 400 文字まで。", "LIM-037", "LIM-038", "LIM-040"),
                new("ls_sync", Pico, "同期は 1 つのライブラリで 30 万ファイル以下が目安。サイト間の移動やコピーは 1 回で 100 GB・3 万ファイル以下だ。", "LIM-041", "LIM-042"),
                new("ls_meta", Center, "用語ストアは Content services > Term store。用語を作れる役割は用語ストア管理者・グループマネージャー・投稿者の 3 つ。", "CNT-045", "CNT-046"),
                new("ls_ctype", Center, "管理センターで作ったコンテンツタイプは /sites/ContentTypeHub に置かれる。発行を取り消すと、使っていたサイトのコピーはそのサイトのものに変わる。", "CNT-051", "CNT-052"),
                new("ls_search", Sp, "検索にも上限がある。1 つのアイテムに入れる人とグループが 10,000 を超えると、そのアイテムは誰の検索にも出ない。", "LIM-072"),
            ],
            Quiz =
            [
                new("1 ファイルのアップロードの上限は？", ["250 GB", "15 GB", "2 GB"], 0, "Teams のファイル・ライブラリ・OneDrive で同じ。", "LIM-037"),
                new("フォルダーとファイル名を合わせたパスの上限は？", ["400 文字", "260 文字", "1,024 文字"], 0, "デコードした後の長さで数える。", "LIM-040"),
                new("用語を作れる役割に入らないのは？", ["サイトの閲覧者", "グループマネージャー", "用語ストア管理者"], 0, "作れるのは用語ストア管理者・グループマネージャー・投稿者。", "CNT-046"),
            ],
            Terms =
            [
                new("リストの上限", "リストは 3,000 万件まで。1 サイトのリストとライブラリは合わせて 2,000 個まで。", 4),
                new("用語ストア", "管理されたメタデータ (用語) を置く所。管理センターの Content services > Term store。", 4),
                new("コンテンツタイプハブ", "管理センターで作ったコンテンツタイプを置くサイト (/sites/ContentTypeHub)。", 4),
                new("パスの長さ", "フォルダーのパスとファイル名を合わせて 400 文字まで。", 4),
                new("同期の目安", "1 つのライブラリで同期するファイルは 30 万以下が推奨。", 4),
            ],
        },
        new Stage
        {
            No = 5, Title = "共有の 4 段階", MapName = "共有の関所", Phase = Phase.Sharing,
            Goal = "外部共有の段階・リンクの種類・ゲストの期限を知る",
            Beats =
            [
                new("sh_levels", Center, "外部共有は 4 段階。Anyone・New and existing guests・Existing guests・Only people in your organization。全体の外部共有は既定でオンだ。", "SHR-001", "SHR-002"),
                new("sh_clamp", Pico, "サイトの設定は組織と同じか、それより狭くしかできない。食い違えば一番狭いものが効く。OneDrive も SharePoint より広くはできない。", "SHR-003", "SHR-004"),
                new("sh_links", Sp, "リンクは主に 3 種類。Anyone、組織の人、特定の人。Anyone は認証がいらず、転送でき、誰が使ったかを監査できない。", "SHR-014", "SHR-016"),
                new("sh_expire", Shell, "Anyone リンクの期限は RequireAnonymousLinksExpireInDays で 0〜730 日 (0 は期限なし)。権限はファイルが閲覧・編集、フォルダーはアップロードも。", "SHR-024", "SHR-026"),
                new("sh_guest", Shell, "ゲストのアクセスの期限は 30〜730 日 (ExternalUserExpireInDays)。確認コードで入る人の再認証は 1〜365 日 (EmailAttestationReAuthDays)。", "SHR-035", "SHR-038"),
                new("sh_b2b", Learn, "2026 年 5〜7 月に商用テナントで新しい外部共有の Entra B2B 統合がオンになり、切れない。10 月には SharePoint のワンタイムパスコードが廃止される。", "SHR-053", "SHR-054"),
            ],
            Quiz =
            [
                new("サイトの共有を組織より広くできる？", ["できない (狭い方が効く)", "できる", "所有者ならできる"], 0, "サイトの設定は組織と同じか狭くだけ。", "SHR-003"),
                new("Anyone リンクの期限に指定できる最大の日数は？", ["730 日", "365 日", "90 日"], 0, "0 は期限の決まりを外す。", "SHR-024"),
                new("SharePoint のワンタイムパスコード廃止の影響を受けないのは？", ["Anyone リンク", "特定の人のリンク", "既存のゲスト招待"], 0, "Anyone リンクには影響しない。", "SHR-056"),
            ],
            Terms =
            [
                new("外部共有の 4 段階", "Anyone・新規と既存のゲスト・既存のゲスト・組織内だけ。サイトは組織より広くできない。", 5),
                new("Anyone リンク", "認証のいらないリンク。転送でき、使った人を監査できない。期限や閲覧だけに絞れる。", 5),
                new("特定の人のリンク", "指定した人だけが使えるリンク。受け取った人は本人として認証する。", 5),
                new("ゲストの有効期限", "サイトや OneDrive へのゲストのアクセスを日数で切る設定。30〜730 日。", 5),
                new("Entra B2B 統合", "外部の人をゲストアカウントとして扱う仕組み。2026 年に商用テナントで必須になる。", 5),
            ],
        },
        new Stage
        {
            No = 6, Title = "権限と継承", MapName = "権限の塔", Phase = Phase.Sharing,
            Goal = "権限レベル・既定のグループ・継承と固有の権限を知る",
            Beats =
            [
                new("pm_levels", Sp, "既定の権限レベルは Full Control・Design・Edit・Contribute・Read・Limited Access など。Full Control と Limited Access は変えることも消すこともできない。", "SHR-062", "SHR-063"),
                new("pm_groups", Sp, "チームサイトには Owners (Full Control)・Members (Edit)・Visitors (Read) ができる。グループ付きのサイトでは、この 3 つの権限は変えられない。", "SHR-070", "SHR-071"),
                new("pm_inherit", Pico, "下の場所は親の権限を受け継ぐ。継承を切ると親のコピーから始まる。アクセス権の無い人へ共有すると、その文書の継承は自動で切れる。", "SHR-077", "SHR-078"),
                new("pm_limited", Sp, "1 つのアイテムに権限を付けると、親の場所に制限付きアクセスが自動で付く。画面を正しく出すためのもので、ほかの中身は見えない。", "SHR-065"),
                new("pm_scope", Pico, "ライブラリの固有の権限は最大 50,000、性能のため 5,000 未満がおすすめ。10 万件を超えたフォルダーは継承を切れない。", "SHR-080", "SHR-081"),
                new("pm_report", Center, "共有レポートでサイトの全ファイルの権限とリンクを CSV にできる。ゲストを消しても各サイトの利用者一覧には残るので、Remove-SPOUser で消す。", "SHR-083", "SHR-042"),
            ],
            Quiz =
            [
                new("直接は割り当てられない権限レベルは？", ["Limited Access", "Read", "Edit"], 0, "子に権限を付けたときに親へ自動で付く。", "SHR-065"),
                new("アクセス権の無い人へファイルを共有すると？", ["そのファイルの継承が切れる", "サイト全体に権限が付く", "共有できない"], 0, "SharePoint が自動で継承を止める。", "SHR-078"),
                new("固有の権限の推奨の上限は？", ["5,000 未満", "500 未満", "50 未満"], 0, "サポートの上限は 50,000。", "SHR-080"),
            ],
            Terms =
            [
                new("権限レベル", "できる操作のまとまり。Full Control・Edit・Read など。複数を付けると和になる。", 6),
                new("継承", "下の場所が親の権限をそのまま使うこと。切ると親のコピーから始まる。", 6),
                new("制限付きアクセス", "子に権限を付けたとき親に自動で付く権限。直接は付けられない。", 6),
                new("固有の権限", "継承を切った場所の権限。ライブラリで 50,000 まで、5,000 未満を推奨。", 6),
                new("Everyone except external users", "組織に加わった全員が自動で入るグループ。共有しすぎの原因になりやすい。", 6),
            ],
        },
        new Stage
        {
            No = 7, Title = "容量とバージョン", MapName = "容量の谷", Phase = Phase.Storage,
            Goal = "テナントの容量・ごみ箱・バージョン履歴の決まりを知る",
            Beats =
            [
                new("sg_formula", Pico, "テナントの容量は 1 TB とライセンス 1 つにつき 10 GB。計算は 2 進で 1 GB は 2 の 30 乗バイト。利用者 100 人なら 2 TB だ。", "LIM-001", "LIM-002", "LIM-003"),
                new("sg_over", Center, "容量を超えたまま使い続けると読み取り専用になるおそれがある。購入後に確認すると最長 14 日だけ解除でき、これは 365 日に 1 回。", "LIM-007", "LIM-008"),
                new("sg_recycle", Sp, "消したものは 93 日ごみ箱に残る。第 1 段階は使用量に数え、第 2 段階は数えない。第 2 段階の大きさはサイトの容量の 200%。", "LIM-053", "LIM-054", "LIM-055"),
                new("vr_default", Center, "版の組織の既定は「手動・メジャー 500 版・期限なし」。変えても効くのは、その後にできた新しいライブラリと OneDrive だけだ。", "CNT-002", "CNT-003"),
                new("vr_auto", Sp, "自動にすると 30 日までの版は全部残し、30〜60 日は 1 時間に 1 つ、60〜180 日は 1 日に 1 つ、それより古いと週に 1 つ。合計 500 版まで。", "CNT-010", "CNT-011"),
                new("vr_trim", Shell, "既にある版は削減ジョブで減らす。消えた版はごみ箱を通らず戻せないので、先に What-If で数を確かめる。", "CNT-033", "CNT-015"),
            ],
            Quiz =
            [
                new("ライセンス 1,000 のテナントの容量は？", ["1 TB + 10,000 GB", "1 TB だけ", "1,000 TB"], 0, "1 TB + 10 GB × ライセンスの数。", "LIM-001"),
                new("版の組織の既定のメジャーの上限は？", ["500 版", "100 版", "50,000 版"], 0, "既定は手動・500 版・期限なし。", "CNT-002"),
                new("ごみ箱で使用量に数えるのは？", ["第 1 段階", "第 2 段階", "どちらも数えない"], 0, "第 2 段階は数えない。", "LIM-054"),
            ],
            Terms =
            [
                new("テナントの容量", "1 TB + ライセンス 1 つにつき 10 GB (+ 追加購入)。各人の OneDrive の容量は別。", 7),
                new("ごみ箱の 2 段階", "消したものは 93 日残る。第 1 段階は使用量に数え、第 2 段階は数えない。", 7),
                new("バージョン履歴の上限", "組織・サイト・ライブラリで決める版の数と期限。組織の既定は 500 版・期限なし。", 7),
                new("自動の版の上限", "30 日まで全部、その後は毎時・毎日・毎週に間引き、500 版まで残す設定。", 7),
                new("削減ジョブ", "既にある版をまとめて消すジョブ。消した版はごみ箱を通らず戻せない。", 7),
            ],
        },
        new Stage
        {
            No = 8, Title = "アクセスの統制", MapName = "統制の砦", Phase = Phase.Security,
            Goal = "端末・場所・時間でアクセスを絞り、共有しすぎを防ぐ",
            Beats =
            [
                new("ac_device", Center, "管理されていない端末からのアクセスはブロックか、ブラウザーだけの制限付きにできる。制限付きでは保存・印刷・同期ができない。効くまで最大 24 時間。", "SEC-011", "SEC-013", "SEC-014"),
                new("ac_ip", Pico, "IP アドレスの範囲で絞ると、管理センターと PowerShell も同じく止まる。自分の IP を入れ忘れると締め出されて、サポートに頼むしかない。", "SEC-026"),
                new("ac_idle", Shell, "操作の無いブラウザーをサインアウトさせられる。組織全体だけで、サイトごとには決められない。例は 45 分で警告、60 分でサインアウト。", "SEC-030", "SEC-033"),
                new("ac_sam", Learn, "高度な統制は SharePoint Advanced Management (SAM)。組織の誰か 1 人に Copilot のライセンスがあれば、管理者は SAM の機能を使える。", "SEC-002", "SEC-006"),
                new("ac_rac", Sp, "制限付きサイトアクセス (RAC) は、決めたグループの人以外を、権限やリンクがあってもサイトに入れない。1 サイトにグループは 10 個まで。", "SEC-041", "SEC-042"),
                new("ac_rcd", Sp, "RCD はサイトの中身を組織全体の検索と Copilot に出さない。権限は変えない。OneDrive には使えない。", "SEC-051", "SEC-052"),
            ],
            Quiz =
            [
                new("IP の範囲に自分の IP を入れ忘れると？", ["管理センターと PowerShell も止まる", "管理者だけは入れる", "15 分で自動で戻る"], 0, "締め出されたらサポートに連絡する。", "SEC-026"),
                new("RAC に指定できるグループは 1 サイトに何個まで？", ["10 個", "1 個", "100 個"], 0, "グループに入れても権限は付かない。両方が要る。", "SEC-042"),
                new("RCD を有効にすると権限は？", ["変わらない", "閲覧だけになる", "所有者だけになる"], 0, "検索と Copilot に出さないだけ。", "SEC-051"),
            ],
            Terms =
            [
                new("アンマネージドデバイス", "ハイブリッド AD 参加でも Intune 準拠でもない端末。ブロックか Web だけに絞れる。", 8),
                new("場所ベースのポリシー", "許可した IP の範囲の外からのアクセスを止める。管理センターも対象。", 8),
                new("SAM", "SharePoint Advanced Management。RAC・RCD・DAG・ライフサイクルなど高度な統制の機能群。", 8),
                new("RAC", "制限付きサイトアクセス。指定グループ以外をサイトに入れない。1 サイト 10 グループまで。", 8),
                new("RCD", "Restricted Content Discovery。サイトの中身を組織全体の検索と Copilot から外す。", 8),
            ],
        },
        new Stage
        {
            No = 9, Title = "日々の運用", MapName = "運用の町", Phase = Phase.Ops,
            Goal = "正常性・予告・レポート・監査・OneDrive の後始末を回す",
            Beats =
            [
                new("op_health", Center, "毎日まず Microsoft 365 管理センターの Health > Service health。計画メンテナンスはここには出ず、メッセージセンターに載る。", "OPS-051", "OPS-054"),
                new("op_message", Center, "メッセージセンターは Health > Message center。対応が要る Major update は 30 日以上前に知らされる。", "OPS-055"),
                new("op_reports", Pico, "使用状況レポートは 7・30・90・180 日の期間で見る。既定ではユーザー名・グループ・サイトが隠されている。", "OPS-042", "OPS-044"),
                new("op_audit", Pico, "監査ログの Audit (Standard) は既定で 180 日残る。FileAccessed は同じ人・同じファイルなら 5 分間は記録しない。", "OPS-058", "OPS-063"),
                new("op_dag", Center, "データアクセスガバナンスのレポートは、スナップショットを四半期ごと、アクティビティを毎月実行するのがおすすめと書かれている。", "SEC-063"),
                new("op_onedrive", Shell, "退職者の OneDrive は既定で 30 日残す (30〜3650 日)。消す処理は Entra ID から利用者を消したときだけ始まり、ライセンスを外しただけでは始まらない。", "OPS-036", "OPS-083"),
            ],
            Quiz =
            [
                new("Audit (Standard) の監査ログの既定の保持は？", ["180 日", "30 日", "10 年"], 0, "10 年はアドオンが要る。", "OPS-058"),
                new("計画メンテナンスを確かめる場所は？", ["メッセージセンター", "サービス正常性", "監査ログ"], 0, "サービス正常性には出ない。", "OPS-054"),
                new("OneDrive の削除の処理が始まるのは？", ["Entra ID から消したとき", "ライセンスを外したとき", "サインインを止めたとき"], 0, "ライセンスを外すだけでは始まらない。", "OPS-083"),
            ],
            Terms =
            [
                new("サービス正常性", "Microsoft 365 管理センターの Health > Service health。障害 (インシデント) と注意 (アドバイザリ) が載る。", 9),
                new("メッセージセンター", "変更の予告が載る所。Major update は 30 日以上前に知らされる。", 9),
                new("使用状況レポート", "7・30・90・180 日の利用の傾向。既定で名前を隠している。", 9),
                new("監査ログ", "操作の記録。Audit (Standard) は既定 180 日残る。", 9),
                new("DAG", "データアクセスガバナンス。権限や共有リンクの多いサイトを見つけるレポート。", 9),
            ],
        },
        new Stage
        {
            No = 10, Title = "変化に追いつく", MapName = "Learn の灯台", Phase = Phase.Update,
            Goal = "仕様の変化を Learn の更新から見つけて、確かめ直す",
            Beats =
            [
                new("up_retire", Learn, "SharePoint アドインと Azure ACS は全テナントで 2026 年 4 月 2 日に動かなくなる、と Learn にある。SharePoint 2013 ワークフローの完全な廃止も同じ日。", "CNT-086", "CNT-089", "CNT-091"),
                new("up_coming", Learn, "この先も変わる。2027 年 3 月 1 日にクラシック発行サイトが作れなくなり、2028 年 10 月 1 日にクラシックのページが読み取り専用になる。", "SITE-101", "SITE-102"),
                new("up_msdate", Pico, "仕様は都度変わる。Learn のページには ms.date (内容の日付) があって、控えの日付より新しければページが更新されたとわかる。"),
                new("up_tokens", Pico, "事実ごとに「照合語」を持っている。取り直した本文にその語が無ければ、値が変わったかもしれない合図だ。"),
                new("up_toc", Pico, "SharePoint の目次 (toc.json) も取り直す。増えたページ・消えたページが出るので、見張りに足せる。コマンドレットの一覧も同じ。"),
                new("up_review", Pico, "値は自動では書き換えない。抜粋とページを読んで「確認済み」にするか、値を書き換える。控えはそのまま残り、いつでも戻せる。"),
            ],
            Quiz =
            [
                new("SharePoint アドインが全テナントで動かなくなる日は？", ["2026 年 4 月 2 日", "2024 年 11 月 1 日", "2027 年 3 月 1 日"], 0, "2024 年 11 月 1 日は新しいテナントの日付。", "CNT-086"),
                new("更新の確認で値は自動で書き換わる？", ["書き換えない (人が決める)", "自動で書き換わる", "控えが消える"], 0, "抜粋を読んで確認済みか書き換えを選ぶ。"),
                new("新しいページを見つける手がかりは？", ["目次 (toc.json) の増えたページ", "検索の順位", "ページの色"], 0, "コマンドレットの一覧の増減も見る。"),
            ],
            Terms =
            [
                new("ms.date", "Learn のページの内容の日付。控えの日付より新しければ更新あり。", 10),
                new("照合語", "事実ごとに持つ、本文にそのまま出てくる語。取り直した本文に無ければ要確認。", 10),
                new("目次 (toc.json)", "Learn の SharePoint 管理の目次。全ページの一覧として増減を調べる。", 10),
                new("確認済み", "更新を読んで値はそのままでよいと決めた印。新しい ms.date が基準になる。", 10),
                new("控え", "事前に Learn で確かめた仕様。アプリに入っていて、書き換えても残る。", 10),
            ],
        },
    ];
}
