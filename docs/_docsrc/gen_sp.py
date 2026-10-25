import collections
import json
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from common import chap, flow_svg, img, items, sec, table, write

HERE = os.path.dirname(os.path.abspath(__file__))
P = r"C:\Users\HideoA\Desktop\Calude\sharepoint-admin-quest"
SRC = os.path.join(P, "docs", "_docsrc")
stages = json.load(open(os.path.join(HERE, "sp_stages.json"), encoding="utf-8"))
spec = json.load(open(os.path.join(P, "src", "SpQuest.Core", "Data", "spec.json"), encoding="utf-8"))
areas = {a["key"]: a["name"] for a in spec["areas"]}
PHASE = {"Basics": "地図", "Sites": "サイト", "Content": "リスト", "Sharing": "共有", "Storage": "容量", "Security": "統制", "Ops": "運用", "Update": "更新"}
NB = sum(len(s["beats"]) for s in stages)
NQ = sum(len(s["quiz"]) for s in stages)
NT = sum(len(s["terms"]) for s in stages)
NF = len(spec["facts"])
NO = len(spec["ops"])
NPS = sum(1 for o in spec["ops"] if o["ps"])
SYSTEM = "管理者クエスト SharePoint 編 ～仕様を確かめて運用する～"
SUB = "Microsoft Learn で確かめた SharePoint 管理の事実を、ドット絵の物語・仕様書庫・運用手順・工房で学び、Learn の更新に追いつく"
COVER = [["版数", "第 1.0 版"], ["発行日", "2026-10-25"], ["対象", "管理者クエスト SharePoint 編 1.0.0 (SpQuest.exe)"], ["動作環境", "Windows 10/11・.NET 10 (net10.0-windows)"]]
HIST = [["第 1.0 版", "2026-10-25", "初版"]]
fact_by_area = collections.Counter(f["area"] for f in spec["facts"])
ops_by_when = collections.Counter(o["when"] for o in spec["ops"])
WHENS = ["初期設定", "日次", "週次", "月次", "四半期", "随時", "障害時"]

NODES = {
    "title": (290, 10, 130, 44, "タイトル", "TitleScene"),
    "map": (20, 100, 120, 44, "マップ", "MapScene"),
    "stage": (20, 190, 120, 44, "ステージ", "StageScene"),
    "quiz": (20, 280, 120, 44, "クイズ", "QuizScene"),
    "result": (20, 370, 120, 44, "結果", "ResultScene"),
    "lib": (200, 190, 130, 44, "仕様書庫", "LibraryScene (S)"),
    "ops": (360, 110, 130, 44, "運用手順", "OpsScene (O)"),
    "lab": (520, 110, 150, 44, "工房", "LabScene (L)"),
    "upd": (360, 230, 150, 44, "Learn 更新センター", "UpdateScene (U)"),
    "glo": (200, 300, 130, 44, "用語ずかん", "GlossaryScene (G)"),
    "dlg": (540, 230, 140, 44, "入力ダイアログ", "InputDialog (E)", "#fff8e1"),
    "web": (380, 330, 200, 44, "既定のブラウザー", "Learn のページ・レポート", "#f4f6f8"),
}
EDGES = [("title", "map", "Enter"), ("title", "ops", "O"), ("title", "lab", "L"), ("title", "upd", "U"), ("title", "lib", "S"),
         ("map", "stage", "Enter"), ("stage", "quiz", ""), ("quiz", "result", ""), ("result", "map", ""), ("stage", "lib", "I"),
         ("map", "glo", "G"), ("upd", "dlg", "E"), ("upd", "web", "Enter / W")]
TRANSITION = flow_svg(NODES, EDGES, w=700, h=430)

KEYS = [["Enter / Space / Z / クリック", "すすむ・決定"], ["← / Backspace / 右クリック", "1 コマもどる (ステージ)・前の画面へ"], ["↑ ↓", "選ぶ"],
        ["←→ / Tab", "タブ (分野・時期・道具) の切り替え (書庫・運用手順・工房・更新センター)"], ["A", "自動再生 ON/OFF (ステージ)"], ["Esc", "マップ・タイトルへもどる (タイトルでは終了)"],
        ["S / O / L / U / G", "仕様書庫 / 運用手順 / 工房 / Learn 更新センター / 用語ずかん (タイトル・マップから)"], ["I", "ステージ中、台詞の根拠の事実を仕様書庫で開く"],
        ["M", "音 ON/OFF"], ["+ / -", "文字の速さ (10〜120 文字/秒)"], ["F11", "全画面"], ["F12", "今の画面を「ピクチャ\\SpQuest」へ保存"], ["F1", "操作説明"]]


def stage_sections():
    out = []
    for s in stages:
        blocks = [{"p": f"地方: {PHASE[s['phase']]}　マップ上の名前: {s['map']}　目標: {s['goal']}"},
                  {"p": f"{len(s['beats'])} 場面とクイズ {len(s['quiz'])} 問、用語 {len(s['terms'])} 語。台詞ごとに根拠の事実 ID が右下に出て、I キーで仕様書庫のその事実を開ける。"}]
        for i, b in enumerate(s["beats"]):
            name = f"s{s['no']:02d}_{i + 1:02d}_{b['scene']}.png"
            blocks.append(img("img/" + name, f"STAGE {s['no']} 場面 {i + 1}/{len(s['beats'])} 「{b['scene']}」",
                              f"{b['speaker']}: {b['text']} (根拠: {', '.join(b['refs'])})", "64%"))
        out.append(sec(f"STAGE {s['no']}  {s['title']}", blocks, brk=True))
    return out


def quiz_appendix():
    out = []
    for s in stages:
        rows = [[str(i + 1), q["q"], " / ".join(f"{'◎' if k == q['answer'] else '・'}{c}" for k, c in enumerate(q["choices"])), q["exp"], ", ".join(q["refs"])] for i, q in enumerate(s["quiz"])]
        out.append(sec(f"STAGE {s['no']}  {s['title']}", [table(["No", "問題", "選択肢 (◎ が正解)", "解説", "根拠"], rows, ["9mm", "44mm", "52mm", "55mm", "20mm"])]))
    return out


def term_appendix():
    rows = [[str(s["no"]), t["word"], t["desc"]] for s in stages for t in s["terms"]]
    return [sec("用語一覧", [{"p": f"全 {len(rows)} 語。"}, table(["STAGE", "用語", "説明"], rows, ["14mm", "44mm", "122mm"])])]


def ops_appendix():
    out = []
    for w in WHENS:
        rows = [[o["id"], o["task"], o["ui"] or "-", "あり" if o["ps"] else "-"] for o in spec["ops"] if o["when"] == w]
        out.append(sec(f"{w} ({len(rows)} 作業)", [table(["ID", "作業", "管理センターの場所", "PS"], rows, ["30mm", "70mm", "68mm", "12mm"])]))
    return out


def func_doc():
    C = []
    C.append(chap("はじめに", [
        sec("本書の目的", [{"p": f"本書は「{SYSTEM}」(以下、本アプリ) の全画面と機能を、画面イメージとともに説明する。全ステージの全場面・クイズ・用語・仕様書庫・運用手順・工房・Learn 更新センターの操作を網羅する。"}]),
        sec("システムの概要", [{"p": "Microsoft 365 の SharePoint 管理者が、SharePoint (サイト・リスト・ライブラリ・共有・権限・容量・バージョン・セキュリティ・検索・アプリ・PowerShell・運用) の仕様を確かめながら運用管理を進められるようにする、384×216 ドットのゲーム風アプリケーションである。"},
                             items([["ぼうけん", f"10 ステージ・{NB} 場面の物語と各ステージ末のクイズ (計 {NQ} 問)。台詞ごとに根拠の事実 ID を表示"],
                                    ["仕様書庫 (S)", f"Learn で確かめた事実 {NF} 件を 6 分野で読む。管理シェルの全コマンドレット {len(spec['cmdlets'])} 個と Set-SPOTenant {len(spec['tenantParams'])}・Set-SPOSite {len(spec['siteParams'])} のパラメーター"],
                                    ["運用手順 (O)", f"管理者の作業 {NO} 個を時期別に。PowerShell の例 {NPS} 個 (クリップボードへ写せる)"],
                                    ["工房 (L)", "Learn の決まりで動く模型: 共有・権限・容量・版・上限、運用キットの書き出し"],
                                    ["Learn 更新センター (U)", "目次・コマンドレット一覧・最大 450 ページを取り直して控えと比べ、事実ごとに照合語を調べる。値は人が確かめて確認済み・書き換えを選ぶ"],
                                    ["用語ずかん (G)", f"クリアしたステージの用語 (全 {NT} 語)"],
                                    ["コマンドライン", "--refresh で Learn の確認とレポートの書き出し (定期実行用)、--shots で全画面の撮影"]], "機能"),
                             {"note": "仕様はすべて Microsoft Learn (英語版) で 2026-10-12 に確かめた事実で、1 件ずつ出典 URL・ms.date・照合語を持つ。PowerShell はコマンドレットのリファレンスで存在を確かめたものだけで、実際のテナントでは動かしていない。"}]),
        sec("動作環境", [table(["項目", "内容"], [["OS", "Windows 10 / 11"], ["ランタイム", ".NET 10 (net10.0-windows)。外部 NuGet パッケージなし"],
                                              ["画面", "384×216 を整数倍で拡大 (初期 3 倍)"], ["通信", "Learn 更新センター (U)・--refresh のときだけ learn.microsoft.com へ HTTPS。Enter で Learn のページを既定のブラウザーで開く"]], ["35mm", "145mm"])]),
        sec("起動と終了", [{"ul": ["デスクトップの「管理者クエスト SharePoint 編」、または 起動.cmd で起動する (dist が無ければ発行してから起動)。インストーラー・初回設定は無い。",
                                   "進み具合は %APPDATA%\\SpQuest\\progress.json、Learn の確認結果と管理者の確認は %APPDATA%\\SpQuest\\ に保存される。",
                                   "終了はタイトルの「おわる」・タイトルで Esc・窓を閉じる。"]},
                         img("img/w00_window.png", "起動直後の窓", "タイトル画面が窓いっぱいに表示される。下に事実・運用作業・見張るページの数と、最後の確認の状態が出る。", "70%")]),
        sec("用語", [items([["事実 (SpecFact)", "Learn で確かめた 1 つの仕様。ID (例 LIM-001)・値・補足・照合語・出典 URL・ms.date を持つ"],
                            ["照合語", "出典の本文にその綴りで出てくる語。取り直した本文にあるかで値の変化を疑う"], ["ms.date", "Learn のページの更新日 (meta)。無いページは updated_at を使う"],
                            ["控え", "出荷時に埋め込んだ仕様 (spec.json)。書き換えず、確認結果と管理者の確認を重ねて見せる"], ["要確認", "ページ更新あり・語が見当たらない・ページに問題 のいずれか"],
                            ["運用キット", "運用手順書 HTML・仕様一覧 CSV・PowerShell 2 本・コマンドレット一覧・確かめきれなかったことの 6 ファイル"]], "用語")]),
    ]))
    screens = [["SC-01", "タイトル", "TitleScene", "起動時", "メニュー 7 項目"], ["SC-02", "マップ", "MapScene", "ぼうけん", "10 ステージ"], ["SC-03", "ステージ", "StageScene", "マップで Enter", f"物語 {NB} 場面"],
               ["SC-04", "クイズ", "QuizScene", "ステージの後", "3 択 × 3 問"], ["SC-05", "結果", "ResultScene", "クイズの後", "得点・★"], ["SC-06", "用語ずかん", "GlossaryScene", "G", "用語"],
               ["SC-07", "仕様書庫", "LibraryScene", "S・ステージで I", "6 分野 + コマンド + 引数の 8 タブ"], ["SC-08", "運用手順", "OpsScene", "O", "時期 8 タブ"],
               ["SC-09", "工房", "LabScene", "L", "共有・権限・容量・版・上限・キット"], ["SC-10", "Learn 更新センター", "UpdateScene", "U", "概要・ページ・事実・目次の差分・コマンドの差分"],
               ["SC-11", "入力ダイアログ", "InputDialog", "書庫・更新センターで E", "値と理由の入力"], ["SC-12", "操作説明", "Ui.Help", "F1", "キー一覧"]]
    C.append(chap("画面構成", [sec("画面一覧", [table(["ID", "画面", "クラス", "入り方", "内容"], screens, ["14mm", "30mm", "30mm", "40mm", "66mm"])]),
                               sec("画面遷移", [{"diagram": TRANSITION, "cap": "画面遷移", "desc": "タイトルからマップ→ステージ→クイズ→結果と進む。仕様書庫・運用手順・工房・更新センター・用語ずかんはタイトルとマップからキー 1 つで開き、Esc で元の画面へもどる。ステージ中の I は台詞の根拠を書庫で開き、もどるとそのコマへ帰る。"}]),
                               sec("共通の操作", [table(["キー・操作", "動作"], KEYS, ["50mm", "130mm"]),
                                                 img("img/w01_help.png", "操作説明 (F1)", "どの画面でも F1 で操作説明を重ねて表示する。F1・Esc・Enter・クリックで閉じる。", "70%")])]))
    C.append(chap("タイトル画面", [sec("概要", [img("img/00_title.png", "タイトル画面", "中央のメニュー 7 項目から各機能へ進む。下に控えの件数と、Learn の確認の状態・総得点が出る。"),
                                              img("img/98_title_after.png", "Learn の確認後のタイトル", "確認後は最後の確認日時と要確認の件数を橙色で表示する (画面は通信しない見本の Learn で確認した結果)。"),
                                              items([["ぼうけんを はじめる", "マップへ"], ["仕様書庫", "S"], ["運用手順", "O"], ["工房 (シミュレーター)", "L"], ["Learn 更新センター", "U"], ["用語ずかん", "G"], ["おわる", "終了 (Esc)"],
                                                     ["下の 2 行", "事実・運用作業・見張るページの数と調査日 / 最後の確認・要確認件数 (未確認なら「更新の確認: まだ」)・F1・総得点"]], "表示・メニュー")])]))
    C.append(chap("マップ", [sec("概要", [img("img/01_map.png", "マップ", "10 のステージが 8 つの地方 (地図・サイト・リスト・共有・容量・統制・運用・更新) に並ぶ。下の窓に選んだステージの題・目標・最高点が出る。"),
                                        {"p": "←→ (↑↓) で選び Enter で出発。ステージ 1 は最初から、それ以外は前のステージをクリアすると選べる。S・O・U・G・L で各画面へ、Esc でタイトルへ。クリア済みは黄色で ★ (0〜3) が付く。"}])]))
    C.append(chap("ステージ画面", [sec("画面の見かた", [img("img/s05_01_" + stages[4]["beats"][0]["scene"] + ".png", "ステージ画面 (例: STAGE 5)", "上にアニメーション、下の会話窓に話し手と台詞が 1 文字ずつ出る。絵の右下に台詞の根拠の事実 ID (最大 3 つ) と「(I)」が出る。"),
                                                       items([["上の帯", "STAGE 番号と題・進み具合・場面番号 (自動再生中は AUTO)"], ["根拠の札", "通常は「根拠 ID… (I)」。根拠の事実が要確認になると橙色の「Learn 更新あり (I で確認)」"],
                                                              ["会話窓", "話し手 (ピコ・SharePoint・管理センター・PowerShell・Learn) と台詞"]], "表示"),
                                                       table(["操作", "動作"], [["Enter / Space / Z / → / クリック", "台詞を出しきる → 次の場面。最後の次はクイズ"], ["← / Backspace / 右クリック", "1 場面もどる"],
                                                                              ["A", "自動再生"], ["I", "根拠の 1 つ目の事実を仕様書庫で開く (もどるとこの場面へ)"], ["Esc", "マップへ"]], ["60mm", "120mm"])])]))
    C.append(chap("ステージの全場面", [sec("ステージ一覧", [table(["STAGE", "題", "地方", "目標", "場面", "問"], [[str(s["no"]), s["title"], PHASE[s["phase"]], s["goal"], str(len(s["beats"])), str(len(s["quiz"]))] for s in stages],
                                                                ["13mm", "36mm", "16mm", "95mm", "10mm", "10mm"]), {"p": f"計 {NB} 場面・{NQ} 問・{NT} 語。以下、ステージごとに全場面の画面と台詞を載せる。"}])] + stage_sections()))
    C.append(chap("クイズと結果", [sec("クイズ画面", [img("img/90_quiz.png", "クイズ画面 (STAGE 5)", "問題と 3 つの選択肢。選択肢の並びは問題ごとに入れ替わる。"),
                                                  img("img/91_quiz_correct.png", "正解したところ", "正解は緑の枠、会話窓に解説。まちがえた選択肢は赤の取り消し線になり選び直せる。"),
                                                  {"p": "↑↓ と Enter、数字キー 1〜3、クリックで答える。正解後 Enter で次へ。Esc でマップへ (記録しない)。"}]),
                                   sec("結果画面", [img("img/92_result.png", "結果画面 (STAGE 5)", "得点・★・図鑑に追加された用語。Enter・Esc でマップへ。"),
                                                   {"p": "得点は 1 回目の正解 150 点 (100 + 一発正解 50)・2 回目 50 点・3 回目 0 点。★ = 一発正解数 × 3 ÷ 問題数。最高点は高い方を残す。"}])]))
    C.append(chap("用語ずかん", [sec("概要", [img("img/93_glossary.png", "用語ずかん", "左に用語の一覧、右に説明。クリアしていないステージの用語は伏せる。"), {"p": "↑↓・PageUp/PageDown で選び、Esc・Backspace・G でもどる。"}])]))

    tabs = [("制限", "limits"), ("サイト", "sites"), ("共有", "sharing"), ("統制", "security"), ("リスト", "content"), ("運用", "ops")]
    lib = [sec("画面の見かた", [{"p": f"上に 8 つのタブ (6 分野・コマンド・引数) が並び、右上に絞り込み (全部・要確認だけ・書き換え済み) が出る。左の一覧で事実を選ぶと、右に見出し・状態・小分類・値・照合語・ms.date・出典 URL、下に補足が出る。右上の帯に全件数 ({NF} 件) と要確認件数が出る。"},
                                table(["キー", "動作"], [["←→ / Tab", "タブ"], ["↑↓ / PageUp / PageDown / Home / End", "選ぶ (1 / 10 件 / 先頭 / 末尾)"], ["F", "絞り込みの切り替え"], ["Enter", "出典の Learn ページ (コマンド・引数ではリファレンス) をブラウザーで開く"],
                                                         ["R", "確認済みにする (ページの今の ms.date を基準にする)"], ["E", "値を書き換える (入力ダイアログで値と理由を入れる。控えは残る)"], ["X", "書き換えを取り消して控えの値に戻す"], ["Esc / Backspace / 右クリック", "もどる"]], ["60mm", "120mm"])])]
    for i, (t, k) in enumerate(tabs):
        lib.append(sec(f"{t} ({areas[k]} {fact_by_area[k]} 件)", [img(f"img/94_library_{i}.png", f"仕様書庫: {areas[k]}", f"{areas[k]}の事実 {fact_by_area[k]} 件の一覧と、選んだ事実の値・照合語・ms.date・出典。状態は色で表し、未確認は灰色の札。", "70%")]))
    lib.append(sec("コマンド・引数", [img("img/94_library_6.png", "仕様書庫: コマンド", f"管理シェルの全コマンドレット {len(spec['cmdlets'])} 個と名詞の分類。緑はこのアプリの運用作業で使う {sum(c['used'] for c in spec['cmdlets'])} 個。", "70%"),
                                    img("img/94_library_7.png", "仕様書庫: 引数", f"Set-SPOTenant {len(spec['tenantParams'])} 個・Set-SPOSite {len(spec['siteParams'])} 個の全パラメーター。緑はアプリの事実・運用作業で扱うもので、右に関係する事実 ID が出る。", "70%")]))
    lib.append(sec("要確認だけの表示と書き換え", [img("img/98_library_attention.png", "要確認だけに絞った書庫", "Learn の確認で要確認になった事実だけを表示した例 (通信しない見本の Learn の結果)。ms.date が「基準 → 今」で表示される。", "70%"),
                                            img("img/w02_input_dialog.png", "入力ダイアログ (E)", "事実の値を書き換えるときの入力欄。OK で次に理由を聞かれ、保存される。キャンセルでは何も変わらない (撮影ではキャンセルで閉じた)。", "70%")]))
    C.append(chap("仕様書庫", lib))

    ops = [sec("画面の見かた", [{"p": f"上に時期のタブ 8 つ (全部・{'・'.join(f'{w}{ops_by_when[w]}' for w in WHENS)})。左で作業を選ぶと、右に作業名・時期・ID・分野・管理センターの場所・手順、下に PowerShell の例と注意が出る。上の帯に作業 {NO}・PowerShell あり {NPS}。"},
                                table(["キー", "動作"], [["←→ / Tab", "時期"], ["↑↓ / PageUp / PageDown", "選ぶ"], ["C", "PowerShell をクリップボードへ写す (例が無ければその旨)"], ["Enter", "出典の Learn ページを開く"], ["Esc", "もどる"]], ["50mm", "130mm"])])]
    for i, w in enumerate(["全部"] + WHENS):
        n = NO if w == "全部" else ops_by_when[w]
        ops.append(sec(f"{w} ({n} 作業)", [img(f"img/95_ops_{i}_{w}.png", f"運用手順: {w}", f"{w}の作業 {n} 個の一覧と、選んだ作業の場所・手順・PowerShell・注意。", "66%")]))
    C.append(chap("運用手順", ops))

    lab = [sec("画面の見かた", [{"p": "上に 6 つの道具のタブ。左で項目を選び Z / Enter で値を進め、X で戻す。右に結果、下に説明と根拠の事実 ID・PowerShell の例が出る。←→ / Tab でタブ、Esc でもどる。"}]),
           sec("共有", [img("img/96_lab_0_共有.png", "工房: 共有", "組織・サイト・OneDrive の共有設定と相手・ドメイン許可・グループ限定から、サイトに効く設定 (狭い方が効く) と相手ごとの可否、OSE のエラー番号、作れるリンク、PowerShell を出す。"),
                       items([["組織 / このサイト / OneDrive", "4 段階 (組織の中だけ・既存のゲストだけ・新規と既存のゲスト・誰でも)"], ["共有する相手", "組織のメンバー・ディレクトリにいるゲスト・初めての外部の人・リンクを知る誰でも"],
                              ["ドメイン許可", "相手のドメインが許可リストに無いとする"], ["グループ限定 / 共有する人", "外部共有を特定のグループに限定し、共有する人がそこにいるか"]], "項目")]),
           sec("権限", [img("img/96_lab_1_権限.png", "工房: 権限 (手順 3/5)", "サイト→ライブラリ→フォルダー→ファイルの継承と、5 人の実効権限の表。Z / Enter で 5 つの手順を順に進める (最後の次は最初から)。"),
                       table(["手順", "内容"], [["1", "はじめ: すべて継承"], ["2", "2026年度 の継承を切り Visitors を外す"], ["3", "見積.xlsx をゲストD に共有 (継承が自動で切れ、親に制限付きアクセス)"],
                                              ["4", "新人E を Members グループに追加"], ["5", "2026年度 を継承に戻す"]], ["16mm", "164mm"])]),
           sec("容量", [img("img/96_lab_2_容量.png", "工房: 容量", "ライセンス数・追加購入・サイト・版・ごみ箱 2 段階・削除済みサイト・アーカイブから、容量 (1 TB + 10 GB × ライセンス) と使用量・判定を計算する。")]),
           sec("版", [img("img/96_lab_3_版.png", "工房: 版", "方式 (手動 (件数)・手動 (件数+期限)・自動)・1 日の編集回数・経った日数・件数の上限・期限から、残る版の数と内訳を数える。"),
                     {"p": "選べる値: 1 日の編集 1/2/5/10/24 回、経った日数 30/90/180/365/730/1095 日、件数の上限 100/300/500/1000、期限 0/30/90/180/365 日。"}]),
           sec("上限", [img("img/96_lab_4_上限.png", "工房: 上限", "16 項目の設計値を Learn の上限・推奨と比べ、範囲内・推奨超え・上限超えを表示する。Z / X で設計値を項目ごとの刻みで変える。")]),
           sec("キット", [img("img/96_lab_5_キット.png", "工房: キット", "運用キット 6 ファイルの一覧。Enter で「マイ ドキュメント\\管理者クエスト\\運用キット」へ書き出し、運用手順書を開く。"),
                         img("img/r03_kit_runbook.png", "運用キット: 01_運用手順書.html", "時期ごとの作業・画面・手順・PowerShell・注意・出典をまとめた HTML (docs\\運用キット にある同じもの)。", "88%")])]
    C.append(chap("工房", lab))

    upd = [sec("画面の見かた", [img("img/97_update_0_before.png", "Learn 更新センター (確認前)", "控えの件数 (事実・運用作業・見張るページ・コマンドレット、出典ページ数と全部の数) と、事実の状態別の件数が出る。未確認では全件が「未確認」。"),
                                table(["キー", "動作"], [["1", "出典だけ確認 (事実と運用作業の出典のページ)"], ["2", "全部確認 (目次の全ページ + 使っているコマンドレット、計 450 ページ)"], ["Esc (確認中)", "中止 (それまでの結果は保存しない)"],
                                                         ["←→ / Tab", "タブ"], ["↑↓ / PageUp / PageDown", "選ぶ"], ["F", "要確認だけ / 全部 (ページ・事実タブ)"], ["Enter", "選んだページを開く"],
                                                         ["A", "ページタブ: この版を基準にする / 目次の差分: 見張りに追加"], ["D", "目次の差分: 見張りから外す"], ["R", "事実タブ: 確認済み"], ["E", "事実タブ: 値を書き換え (入力ダイアログ)"],
                                                         ["W", "レポート (HTML・CSV) を「マイ ドキュメント\\管理者クエスト\\更新レポート」へ書き出して開く"], ["Esc", "もどる"]], ["44mm", "136mm"])]),
           sec("確認結果のタブ", [{"note": "以下の 5 枚は自動撮影のもので、通信しない見本の Learn (FakeLearn) で変化を仕込んで確認した結果である。実際の Learn の結果ではない。"},
                                 img("img/97_update_1_概要.png", "概要タブ", "状態別の件数 (一致・ページ更新あり・語が見当たらない・ページに問題・確認済み・未確認) のバーと、目次・コマンドレットの今の件数と増減。"),
                                 img("img/97_update_2_ページ.png", "ページタブ", "変化のあったページ (更新あり・移動・無くなった・取得失敗) と、基準と今の ms.date・エラー・そのページの事実の数。"),
                                 img("img/97_update_3_事実.png", "事実タブ", "要確認の事実と状態・無い照合語・ms.date の新旧・今の本文の抜粋。R で確認済み、E で書き換え。"),
                                 img("img/97_update_4_目次の差分.png", "目次の差分タブ", "toc.json の今の件数と、増えた・消えたページ。増えたページは A で見張りに足せる。"),
                                 img("img/97_update_5_コマンドの差分.png", "コマンドの差分タブ", "管理シェルのモジュールのページの今のコマンドレット数と増減。Enter でリファレンスを開く (増えたものは書庫には載っていない)。")]),
           sec("更新レポート", [img("img/r01_update_report.png", "Learn 更新レポート (2026-10-25 に実際の Learn で全部を確認した結果)", "まとめ (状態別の事実の件数) と要確認の事実 (ID・見出し・状態・今の値・無い照合語・ms.date の新旧・出典)。", "88%"),
                               img("img/r02_update_report_2.png", "更新レポートの続き", "変化のあったページ・管理者が書き換えた値・目次とコマンドレットの差分が続く。リンクは新しいタブで開く。", "88%"),
                               {"p": "上の 2 枚は、利用者の保存データを変えないよう保存先を持たない状態で 2026-10-25 に実行したもの (450 ページ・約 36 秒・更新 14・移動 0・無くなった 0・失敗 0・事実の一致 576・要確認 31・目次 +2・コマンドレット +12)。CSV (…_事実.csv) は ID・分野・小分類・見出し・状態・値・控えの値・照合語・無い照合語・基準の ms.date・今の ms.date・出典 URL の 12 列。"}])]
    C.append(chap("Learn 更新センター", upd))

    C.append(chap("コマンドライン機能と出力物", [
        sec("コマンドライン引数", [table(["引数", "動作", "終了コード"], [["(なし)", "ゲームの窓を開く", "0"],
                                                                 ["--refresh [sources|all] [フォルダ]", "Learn を取り直して確認結果を保存し、レポート (HTML・CSV) と refresh.log の 1 行を書き出す。既定は sources・マイ ドキュメント\\管理者クエスト\\更新レポート", "更新・移動・無くなった・要確認・目次やコマンドの増減が 1 件でもあれば 2、無ければ 0"],
                                                                 ["--shots <フォルダ>", "窓を開かず通信もせずに全画面を PNG で書き出す (更新センターの結果は撮らない。テストの --shots では見本の Learn で撮る)", "0"]], ["50mm", "94mm", "36mm"])]),
        sec("出力物", [table(["出力", "場所", "内容"], [["進み具合", "%APPDATA%\\SpQuest\\progress.json", "クリア・最高点・音・文字の速さ"], ["確認結果", "%APPDATA%\\SpQuest\\refresh.json・pages\\", "ページと事実の照合結果・本文の控え"],
                                                     ["管理者の確認", "%APPDATA%\\SpQuest\\review.json", "確認済み・書き換え・基準にした ms.date・見張りの追加と除外"],
                                                     ["更新レポート", "マイ ドキュメント\\管理者クエスト\\更新レポート\\", "Learn更新レポート_yyyyMMdd_HHmm.html / _事実.csv、refresh.log (--refresh)"],
                                                     ["運用キット", "マイ ドキュメント\\管理者クエスト\\運用キット\\", "6 ファイル"], ["画面の保存", "ピクチャ\\SpQuest\\", "F12 の PNG"]], ["30mm", "70mm", "80mm"]),
                       table(["キットのファイル", "内容"], [["01_運用手順書.html", "時期ごとの作業・画面・手順・PowerShell・注意・出典"], ["02_仕様一覧.csv", f"事実 {NF} 件 (今の値・照合の状態・照合語・ms.date・出典)"],
                                                       ["03_点検用_読み取りのみ.ps1", "Get- だけの点検。例の URL・置き換える所・未定義の変数を含む行は入れない"], ["04_設定変更の例_コメント.ps1", "設定を変えるコマンドを全部コメントにしたもの"],
                                                       ["05_コマンドレット一覧.csv", "全コマンドレットと分類"], ["06_確かめきれなかったこと.txt", f"確かめきれなかったこと・ページ同士の食い違い ({len(spec['unverified'])} 件)"]], ["60mm", "120mm"])]),
    ]))
    C.append(chap("メッセージと対処", [sec("主なメッセージ", [table(["メッセージ", "意味・対処"], [
        ["出典ページを確認中… / 目次の全ページを確認中… (Esc で中止)", "確認中。Esc で中止できる"], ["確認しました (n 秒): ページ n のうち更新 n・移動 n・無くなった n・失敗 n。要確認の事実 n 件", "確認の完了。要確認は事実タブで読む"],
        ["中止しました (それまでの結果は保存していません)", "Esc で中止した"], ["確認に失敗しました: (理由)", "通信環境を確かめて取り直す"],
        ["(ID) を確認済みにしました (ページの今の ms.date を基準にします)", "R を押した"], ["(ID) を書き換えました (控えは残っていて、仕様書庫の X で戻せます)", "E で書き換えた"],
        ["(ID) を控えの値に戻しました", "書庫で X を押した"], ["このページの今の ms.date を基準にしました", "ページタブで A"], ["見張るページに追加しました (次の「全部確認」から取り直します)", "目次の差分で A"],
        ["このページを見張りから外しました", "目次の差分で D"], ["PowerShell をクリップボードに写しました (先に Connect-SPOService で接続)", "運用手順で C"], ["この作業には PowerShell の例がありません", "例の無い作業で C"],
        ["クリップボードに写せませんでした", "クリップボードが使えなかった。もう一度押す"], ["書き出しました: (場所) / 書き出せませんでした: (理由)", "キット・レポートの書き出しの結果"],
        ["この画面ではファイルを書きません (自動撮影・テスト中)", "自動撮影・テスト中の表示"]], ["95mm", "85mm"])])]))
    C.append(chap("クイズ一覧", quiz_appendix(), appendix=True))
    C.append(chap("用語一覧", term_appendix(), appendix=True))
    C.append(chap("運用作業一覧", ops_appendix(), appendix=True))
    return {"system": SYSTEM, "doc": "機能説明書", "subtitle": SUB, "out": "../機能説明書.pdf", "cover": COVER, "history": HIST, "chapters": C}


def spec_doc():
    C = []
    C.append(chap("システム概要", [
        sec("目的", [{"p": "SharePoint 管理者が、Microsoft Learn で確かめた仕様に基づいて運用管理業務を進められるようにする。仕様の学習 (物語・クイズ)、参照 (仕様書庫・運用手順)、試行 (工房の模型)、更新への追従 (Learn 更新センター) を 1 つのアプリで提供する。"}]),
        sec("対象業務と利用者", [items([["対象業務", "SharePoint Online の管理 (サイト・リスト・共有・権限・容量・版・統制・運用・PowerShell)"], ["利用者", "SharePoint 管理者 (1 台の Windows PC で 1 人)"]], "項目")]),
        sec("範囲", [{"h3": "対象"}, {"ul": [f"10 ステージ・{NB} 場面・クイズ {NQ}・用語 {NT}", f"事実 {NF}・運用作業 {NO}・コマンドレット {len(spec['cmdlets'])}・パラメーター {len(spec['tenantParams']) + len(spec['siteParams'])} の参照",
                                             "共有・権限・容量・版・上限の模型、運用キットの書き出し", "Learn の目次・コマンドレット一覧・ページの取り直しと照合、確認済み・書き換え、レポート", "コマンドライン (--refresh・--shots)、控えの生成ツール (tools/build_spec.py)"]},
                     {"h3": "対象外"}, {"ul": ["実際のテナントへの接続・PowerShell の実行 (コマンドはクリップボードへ写すだけ)", "値の自動書き換え (人が確かめて決める)", "データベースの利用", "複数人での共有・認証"]}]),
        sec("前提", [{"ul": ["事実は 2026-10-12 の Learn (英語版) の記述。", "Learn のページは <main> に本文、<meta name=\"ms.date\"> に更新日を持つ。目次は toc.json、コマンドレット一覧はモジュールのページの表にある。"]}]),
    ]))
    arch = flow_svg({"user": (20, 20, 120, 44, "利用者", "キー・マウス"), "form": (190, 20, 170, 44, "GameForm", "窓・約 60fps"), "scenes": (190, 100, 170, 50, "Scenes / Engine / Art", "10 画面・InputDialog"),
                     "core": (420, 100, 260, 50, "SpQuest.Core", "Content・Spec・Learn・Sim・Kit"), "res": (420, 190, 260, 50, "埋め込み spec.json", "事実・運用・ページ・コマンドレット"),
                     "files": (190, 190, 170, 50, "%APPDATA%\\SpQuest", "progress・refresh・review・pages"), "learn": (420, 280, 260, 50, "Microsoft Learn", "toc.json・モジュール・各ページ", "#f4f6f8"),
                     "out": (190, 280, 170, 50, "マイ ドキュメント", "運用キット・更新レポート", "#f4f6f8"), "tool": (20, 190, 130, 50, "tools/build_spec.py", "控えの生成", "#fff8e1")},
                    [("user", "form", ""), ("form", "scenes", ""), ("scenes", "core", ""), ("core", "res", "読む"), ("core", "files", "保存"), ("core", "learn", "HTTPS GET"), ("core", "out", "書き出し"), ("tool", "res", "生成")], w=700, h=350)
    C.append(chap("システム構成", [
        sec("構成図", [{"diagram": arch, "cap": "システム構成", "desc": "WinForms の窓が画面を回し、SpQuest.Core が控え・確認結果・模型・書き出しを受け持つ。Learn へは確認のときだけ HTTPS で GET する。控えは Python のツールで作って埋め込む。"}]),
        sec("技術スタック", [table(["区分", "内容"], [["言語・UI", "C# / Windows Forms (.NET 10)"], ["Core", ".NET 10 クラスライブラリ"], ["外部パッケージ", "なし"], ["描画・音", "384×216・16 色のキャンバスを整数倍で拡大、矩形波の効果音"],
                                                   ["控えの生成", "Python 3 (標準ライブラリのみ、tools/build_spec.py)"], ["版", "SpQuest.App: Version 1.0.0、AssemblyName SpQuest、AssemblyTitle「管理者クエスト SharePoint 編」"]], ["35mm", "145mm"])]),
        sec("ソリューション構成", [table(["プロジェクト", "種類", "役割"], [["src/SpQuest.Core", "クラスライブラリ (net10.0)", "台本・仕様の控えと確認結果 (Spec)・Learn の取得と解析 (Learn)・模型 (Sim)・運用キットとレポート (Kit)・ドット絵"],
                                                                      ["src/SpQuest.App", "WinExe (net10.0-windows)", "窓・画面・入力ダイアログ・自動撮影・コマンドライン"],
                                                                      ["tests/SpQuest.Tests", "Exe (net10.0-windows)", "自前のテストランナー 68 件・通信しない FakeLearn・--kit・--shots・--make-icon"],
                                                                      ["tools/build_spec.py", "Python", "data/research/*.json と Learn から spec.json を作る"]], ["40mm", "38mm", "102mm"]),
                                    {"p": "そのほか data/research (6 分野の調査結果 JSON)・data/learn_cache.json (目次・コマンドレット・パラメーター・ms.date の控え)・docs/調査メモ.md・docs/運用キット・docs/screenshots・起動.cmd。ソリューションは SpQuest.slnx。"}]),
    ]))
    funcs = [["F-01", "タイトル・マップ", "メニュー・ステージの解放と選択"], ["F-02", "ステージ再生", "場面と台詞・根拠の札・自動再生・I で書庫へ"], ["F-03", "クイズ・採点", "3 択・選び直し・得点と★・記録"],
             ["F-04", "用語ずかん", "クリア済みの用語"], ["F-05", "仕様書庫", "事実の閲覧・絞り込み・確認済み・書き換え・取消・Learn を開く"], ["F-06", "コマンドと引数", "全コマンドレットと全パラメーターの一覧"],
             ["F-07", "運用手順", "時期別の作業・PowerShell のコピー"], ["F-08", "共有の模型", "効く設定と可否・エラー番号"], ["F-09", "権限の模型", "継承と実効権限の 5 手順"], ["F-10", "容量の模型", "容量と使用量"],
             ["F-11", "版の模型", "残る版の数"], ["F-12", "上限の確認", "設計値と上限・推奨"], ["F-13", "運用キット", "6 ファイルの書き出し"], ["F-14", "Learn の確認", "目次・コマンドレット・ページの取得と照合"],
             ["F-15", "確認結果の扱い", "基準の受け入れ・見張りの追加と除外・確認済み・書き換え"], ["F-16", "更新レポート", "HTML・CSV"], ["F-17", "定期実行", "--refresh"], ["F-18", "自動撮影", "--shots"], ["F-19", "控えの生成", "build_spec.py"], ["F-20", "共通操作", "全画面・保存・音・速さ・操作説明"]]
    proc = [["F-05 書庫", "事実・状態", "SpecView が控えに確認結果 (refresh.json) と管理者の確認 (review.json) を重ねて値と状態を出す。R: Reviewed に日時、ページの今の ms.date を AcceptedMsDate に。E: Edits に値・補足・理由・日時", "review.json", "入力のキャンセルは何もしない"],
            ["F-14 確認", "モード (Sources/All)", "目次とコマンドレット一覧の差分 → 見張るページを同時 6 本で取得 → ms.date・転送・404 を判定 → 本文を pages\\ に保存 → 事実ごとに照合語を調べる", "refresh.json・pages\\", "HTTP 5xx・例外は 1.2 秒待って 1 回だけ再試行。404/410 は無くなった、他は取得失敗"],
            ["F-13 キット", "SpecView", "KitWriter が 6 ファイルを書く (CSV と PS1 は BOM 付き UTF-8)", "マイ ドキュメント", "書けなければ理由を表示"],
            ["F-16 レポート", "SpecView", "UpdateReport が HTML (まとめ・要確認の事実・変化のあったページ・書き換えた値・目次とコマンドの差分) と CSV を書く", "更新レポート\\", "—"],
            ["F-17 定期実行", "--refresh", "F-14 と F-16 を行い refresh.log に 1 行追記", "終了コード 0 / 2", "—"],
            ["F-19 控えの生成", "data/research・Learn", "目次の全ページを同時 8 本で取り直して ms.date を記録し、コマンドレットとパラメーターを読み、spec.json を書く (--offline は learn_cache.json だけ)", "spec.json", "—"]]
    C.append(chap("機能仕様", [sec("機能一覧", [table(["ID", "機能", "概要"], funcs, ["14mm", "40mm", "126mm"])]),
                               sec("機能ごとの処理概要", [table(["機能", "入力", "処理", "出力", "例外"], proc, ["24mm", "24mm", "74mm", "28mm", "30mm"])])]))
    scr = [["SC-01", "TitleScene.cs"], ["SC-02", "MapScene.cs"], ["SC-03", "StageScene.cs"], ["SC-04", "QuizScene.cs"], ["SC-05", "ResultScene.cs"], ["SC-06", "GlossaryScene.cs"],
           ["SC-07", "LibraryScene.cs"], ["SC-08", "OpsScene.cs"], ["SC-09", "LabScene.cs"], ["SC-10", "UpdateScene.cs"], ["SC-11", "Engine/InputDialog.cs"], ["SC-12", "Engine/Ui.cs (Help)・GameForm.cs"]]
    C.append(chap("画面仕様", [sec("画面一覧", [table(["ID", "クラス / ファイル"], scr, ["20mm", "160mm"]), {"p": "役割は機能説明書の画面一覧と同じ。InputDialog は日本語入力のため普通の TextBox を使う WinForms のダイアログ (640×110、OK / キャンセル)。自動撮影・テスト中は入力を求めず null を返す。"}]),
                               sec("画面遷移", [{"diagram": TRANSITION, "cap": "画面遷移", "desc": "機能説明書と同じ。"}]),
                               sec("入力の検証規則", [table(["項目", "規則"], [["文字の速さ", "10〜120"], ["工房の値", "列挙は循環、数値は 0 以上 (刻みは項目ごと)、版の値は選択肢から"], ["確認中", "Esc 以外を受け付けない"],
                                                                            ["書き換え", "値は前後の空白を除いて保存。キャンセルで中止"], ["ステージ", "前のステージをクリアしないと選べない"]], ["40mm", "140mm"])])]))
    data = [sec("データベース", [{"p": "データベースは使わない。控えは spec.json を Core に埋め込み、利用者の状態は %APPDATA%\\SpQuest の JSON とテキストに保存する。"}]),
            sec("spec.json (SpecSnapshot)", [{"p": f"baseline = {spec['baseline']}。areas {len(spec['areas'])}・facts {NF}・ops {NO}・pages {len(spec['pages'])} (toc 345・fact 84・cmdlet 21)・cmdlets {len(spec['cmdlets'])}・tenantParams {len(spec['tenantParams'])}・siteParams {len(spec['siteParams'])}・tocSkipped {len(spec['tocSkipped'])}・unverified {len(spec['unverified'])}。"},
                                             table(["要素", "項目", "説明"], [["SpecArea", "key, name", "分野 (limits・sites・sharing・security・content・ops)"],
                                                                             ["SpecFact", "id, area, group, topic, value, detail, tokens[], url, msDate, evidence", "事実。evidence は根拠の英文の抜粋"],
                                                                             ["OpsTask", "id, area, task, when, ui, ps, steps[], notes, url, msDate", "運用作業。ps は改行区切りの PowerShell"],
                                                                             ["WatchedPage", "url, title, msDate, source, path, final", "見張るページ。source は toc / fact / cmdlet (利用者が足すと extra)。final は調べた時点の転送先"],
                                                                             ["CmdletInfo", "name, url, group, used", "コマンドレットと名詞の分類、運用作業で使うか"],
                                                                             ["tenantParams / siteParams", "string[]", "パラメーター名"], ["tocSkipped", "string[]", "目次にあるが開けなかったページ (差分では既知扱い)"], ["unverified", "string[]", "確かめきれなかったこと"]], ["30mm", "70mm", "80mm"]),
                                             table(["分野", "事実数"], [[areas[k], str(fact_by_area[k])] for k in areas], ["90mm", "90mm"])]),
            sec("refresh.json (RefreshState)", [table(["項目", "型", "説明"], [["LastRun / LastMode / LastSeconds", "DateTime? / string / double", "最後の確認"],
                                                                         ["Pages", "Dictionary<URL, PageCheck>", "Status (NotChecked/Same/Updated/Moved/Gone/Failed)・MsDate・Title・FinalUrl・Error・CheckedAt・BaselineMsDate"],
                                                                         ["Facts", "Dictionary<ID, FactCheck>", "Found[]・Missing[] (照合語)・Excerpt・CheckedAt"],
                                                                         ["Toc / Cmdlets", "CatalogDiff", "Added[]・Removed[] (WatchedPage)・CheckedAt・Error・Total"]], ["44mm", "50mm", "86mm"])]),
            sec("review.json (UserReview)", [table(["項目", "型", "説明"], [["AcceptedMsDate", "Dictionary<URL, string>", "基準にした ms.date"], ["Edits", "Dictionary<ID, FactEdit>", "Value・Detail・Note・EditedAt"],
                                                                      ["Reviewed", "Dictionary<ID, DateTime>", "確認済みにした日時"], ["ExtraPages", "List<WatchedPage>", "見張りに足したページ"], ["DroppedPages", "List<string>", "見張りから外したページ"]], ["40mm", "54mm", "86mm"])]),
            sec("その他のファイル", [table(["ファイル", "内容"], [["progress.json", "Stages (Cleared・BestScore・BestCorrect)・Muted・TextSpeed (既定 40)"], ["pages\\<URL の SHA-256 先頭 16 桁>.txt", "1 行目に URL、2 行目以降に取り直した本文"],
                                                            ["data/research/<分野>.json", "facts・ops・pages・unverified (調査結果)"], ["data/learn_cache.json", "toc・cmdlets・tenantParams・siteParams・dates の控え"]], ["60mm", "120mm"])]),
            sec("台本のデータ (コード内)", [table(["型", "項目"], [["Stage", "No, Title, MapName, Phase (Basics/Sites/Content/Sharing/Storage/Security/Ops/Update), Goal, Beats, Quiz, Terms"],
                                                           ["Beat", "Scene, Speaker, Text, Refs[] (事実 ID)"], ["QuizQuestion", "Question, Choices[], Answer, Explanation, Ref"], ["Term", "Word, Description, Stage"]], ["30mm", "150mm"])])]
    C.append(chap("データ仕様", data))
    C.append(chap("外部インターフェース", [sec("Microsoft Learn", [table(["取得するもの", "URL"], [["目次", "https://learn.microsoft.com/en-us/sharepoint/toc.json"], ["コマンドレット一覧", "https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/"],
                                                                                         ["各ページ", "事実・運用作業の出典、目次の全ページ、使っているコマンドレットのページ"]], ["40mm", "140mm"]),
                                                                  {"p": "HttpClient はリダイレクト追従・gzip/deflate/brotli、タイムアウト 45 秒、User-Agent「Mozilla/5.0 (Windows NT 10.0; Win64; x64) SpQuest/1.0 (SharePoint spec refresh; local tool)」、Accept-Language en-US。認証は扱わない。"}]),
                                          sec("コマンドライン", [table(["引数", "内容"], [["--shots <フォルダ>", "全画面の PNG"], ["--refresh [sources|all] [フォルダ]", "確認とレポート。終了コード 0 / 2"]], ["60mm", "120mm"]),
                                                               {"p": "tests: --filter・--kit <フォルダ>・--shots <フォルダ> (見本の Learn で更新センターも撮る)・--make-icon。tools: python -I tools/build_spec.py [--offline]。"}])]))
    C.append(chap("処理仕様", [
        sec("ページの判定", [{"ul": ["取得に失敗: 404 / 410 は「無くなった」、それ以外は「取得失敗」。", "ms.date (無ければ updated_at) を yyyy-MM-dd にそろえる。",
                                     "最終 URL が期待する URL (調べたときの転送先、無ければ元の URL) と正規形で違えば「移動」。", "ms.date が基準 (管理者が受け入れた値 → 控えのページ → 事実 → 運用作業) より新しければ「更新あり」、それ以外は「同じ」。",
                                     "URL の正規形: ロケールを en-us、? と # 以降を除き、小文字、末尾の / を除く (モジュールの入口は残す)。"]}]),
        sec("事実の状態", [{"ul": ["ページが未確認、または照合結果が無い → 未確認。", "ページが無くなった・失敗・移動 → ページに問題。照合語が欠けている → 語が見当たらない。ページ更新 → ページ更新あり。それ以外 → 一致。",
                                   "一致以外でも、ページの確認日時以降に確認済みにしていれば「確認済み」。"]}]),
        sec("照合語の照合 (TokenMatcher)", [{"p": "大文字小文字・空白の数・ハイフン類と空白・ノーブレークスペース・曲がった引用符を同じとみなして部分一致を調べる。見つかった位置の前後約 70 文字を抜粋にする。本文は <main> の中から script・style・nav・svg・noscript・template とコメントを除いてタグを外し、1 行にしたもの。"}]),
        sec("目次とコマンドレットの差分", [{"p": "toc.json の items を再帰でたどり、href を learn.microsoft.com の正規形 URL にする (他のホスト・# だけは除く、.md を落とす)。控えの toc ページ・見張りに足したページ・tocSkipped にない URL を「増えた」、控えにあって今に無いものを「消えた」とする。コマンドレットはモジュールのページの <td><a>…-SPO…</a> を名前で比べる。"}]),
        sec("模型の決まり", [{"ul": ["共有: サイト・OneDrive に効く設定は組織との狭い方。メンバーは常に可。組織オフ OSE201、サイトオフ OSE204、グループ外 OSE303/304、ドメイン許可外 OSE401、新規の外部は新規と既存のゲスト以上、Anyone は組織とサイトが Anyone のときだけ (不可は OSE202/204)。",
                                     "権限: 継承を切ると親の割り当てのコピーから始まる。アクセスの無い人へ共有するとそのファイルの継承が切れ、親に制限付きアクセス。実効権限は直接とグループの強い方。",
                                     "容量: 1,024 GB + 10 GB × ライセンス + 追加購入。使用量はファイル・版・ごみ箱第 1 段階 (第 2 段階・削除済みサイト・アーカイブは数えない)。超えたら読み取り専用のおそれ。",
                                     "版: 手動 (件数) は新しい N 版。手動 (期限) は期限内で N 版まで。自動は 30 日まで全部・30〜60 日は 1 時間に 1 版・60〜180 日は 1 日に 1 版・それより古いものは 1 週に 1 版で、合計 500 版まで。",
                                     "上限: 設計値 > 上限で上限超え、推奨 > 0 かつ設計値 > 推奨で推奨超え。"]}]),
        sec("採点と解放", [{"p": "得点 = Σ (1 回目 150・2 回目 50・以降 0)。★ = 一発正解数 × 3 ÷ 問題数。ステージ n は n = 1 または n-1 がクリア済みなら解放。"}]),
    ]))
    C.append(chap("非機能要件", [sec("性能", [{"p": "約 60 fps。Learn の全部確認は同時 6 本で、2026-10-25 の実測で 450 ページ約 36 秒。"}]),
                                 sec("セキュリティ", [{"ul": ["テナントへの接続・資格情報の扱いは無い。PowerShell は表示とクリップボードへのコピーだけで実行しない。", "点検用スクリプトは Get- 系の読み取りの行だけ、設定変更の例は全部コメントにする。",
                                                              "取得した本文は表示と照合に使うだけで実行しない。レポートは値をエスケープし、外部リンクは新しいタブで開く。"]}]),
                                 sec("エラー処理・ログ", [{"ul": ["保存データが壊れていたら空から始める。", "確認中の中止はそれまでの結果を保存しない。", "ログは --refresh の refresh.log の 1 行だけ。"]}])]))
    C.append(chap("設定", [sec("設定ファイル", [{"p": "利用者が編集する設定ファイルは無い。音・文字の速さは progress.json。接続文字列・秘密情報は無い。"}]),
                           sec("主な定数", [table(["項目", "値"], [["同時取得", "6 本 (build_spec.py は 8 本)"], ["HTTP タイムアウト", "45 秒・再試行 1 回 (1.2 秒待つ)"], ["文字の速さの既定", "40 文字/秒"],
                                                              ["工房の初期値 (容量)", "ライセンス 1,000・サイト 9,200 GB・版 1,400 GB・ごみ箱 380/260 GB・削除済み 150 GB・アーカイブ 900 GB"], ["キット・レポートの場所", "マイ ドキュメント\\管理者クエスト\\"]], ["50mm", "130mm"])])]))
    C.append(chap("ビルド・配置・運用", [sec("ビルド", [{"code": "dotnet publish src\\SpQuest.App -c Release -o dist   (起動.cmd が dist の無いときに実行)\ndotnet run --project tests\\SpQuest.Tests\ndotnet run --project tests\\SpQuest.Tests -- --shots docs\\screenshots\npython -I tools\\build_spec.py"}]),
                                         sec("運用", [{"ul": ["タスク スケジューラーで「SpQuest.exe --refresh all」を定期実行し、終了コード 2 ならレポートを読んで更新センターで確かめる。", "バックアップは %APPDATA%\\SpQuest を複写する。", "控えの作り直しは build_spec.py → テスト → 発行。"]}])]))
    tests = [["TextFitTests / ArtTests / SceneTests (AppTests.cs)", "15", "台詞が窓に収まる・全場面を描ける・画面の遷移と操作"], ["RefreshTests", "17", "FakeLearn で更新・移動・404・目次とコマンドの増減・確認済み・書き換え・レポート"],
             ["SharingSim / PermissionSim / StorageSim / VersionSim / Limits (SimTests.cs)", "18", "模型の決まり"], ["Kit / Snapshot / TokenMatcher / TocParser (SpecTests.cs)", "18", "キット・控えの整合・照合・目次の解析"]]
    C.append(chap("テスト", [sec("テストの構成", [{"p": "自前のテストランナー。2026-10-25 に実行して 68 件中 68 件成功 (121 秒)。Learn には通信せず FakeLearn を使う。"}, table(["クラス", "件数", "内容"], tests, ["70mm", "14mm", "96mm"])])]))
    C.append(chap("制約事項・既知の課題", [sec("制約事項", [{"ul": [
        "仕様は 2026-10-12 の控え。2026-10-25 に実際の Learn と比べると、更新 14 ページ・要確認の事実 31 件・目次 +2・コマンドレット +12 があり、管理者が確かめるまで画面の値は控えのままである。",
        "照合語が残っていても値が変わっている可能性はある (照合語は値そのものではない)。", "増えたコマンドレットは書庫には載らない (控えを作り直すまで)。",
        "リストビューのしきい値 5,000 と参照列の上限は SharePoint limits のページに無く、Learn では確かめられなかった (調査メモの記録)。",
        "PowerShell は実際のテナントで動かしていない。", f"確かめきれなかったこと {len(spec['unverified'])} 件は事実として扱わない。"]}])]))
    files = [["src/SpQuest.App/Program.cs", "起動・--shots・--refresh"], ["src/SpQuest.App/GameForm.cs", "窓・共通キー"], ["src/SpQuest.App/Shots.cs", "自動撮影"],
             ["src/SpQuest.App/Engine/*.cs (5)", "Game・PixelCanvas・Sfx・Ui・InputDialog"], ["src/SpQuest.App/Art/StageArt*.cs (6)", "60 場面の絵"], ["src/SpQuest.App/Scenes/*.cs (10)", "10 画面"],
             ["src/SpQuest.Core/Content/*.cs", "台本の型と 10 ステージ"], ["src/SpQuest.Core/Game/GameProgress.cs", "進み具合"], ["src/SpQuest.Core/Spec/SpecModels.cs", "控えの型"],
             ["src/SpQuest.Core/Spec/SpecStore.cs", "確認結果・管理者の確認の保存"], ["src/SpQuest.Core/Spec/SpecView.cs", "控えと確認の重ね合わせ・状態"], ["src/SpQuest.Core/Learn/LearnClient.cs", "HTTP 取得"],
             ["src/SpQuest.Core/Learn/LearnHtml.cs", "本文・meta の解析"], ["src/SpQuest.Core/Learn/TocParser.cs", "目次・モジュールのページ・URL の正規形"], ["src/SpQuest.Core/Learn/TokenMatcher.cs", "照合語"],
             ["src/SpQuest.Core/Learn/RefreshRunner.cs", "確認の流れ"], ["src/SpQuest.Core/Sim/*.cs (4)", "共有・権限・容量と上限・版の模型"], ["src/SpQuest.Core/Kit/KitWriter.cs", "運用キット"],
             ["src/SpQuest.Core/Kit/UpdateReport.cs", "更新レポート"], ["src/SpQuest.Core/Pixel/Sprites.cs", "パレットとドット絵"], ["src/SpQuest.Core/Data/spec.json", "控え"],
             ["tests/SpQuest.Tests/*.cs", "テスト・FakeLearn・アイコン"], ["tools/build_spec.py", "控えの生成"], ["data/research/*.json・data/learn_cache.json", "調査結果と Learn の控え"], ["起動.cmd", "発行と起動"]]
    C.append(chap("ソースファイル一覧", [sec("ファイルと役割", [{"p": "C# のソースは約 7,800 行 (本体)。"}, table(["ファイル", "役割"], files, ["80mm", "100mm"])])], appendix=True))
    return {"system": SYSTEM, "doc": "システム仕様書", "subtitle": SUB, "out": "../システム仕様書.pdf", "cover": COVER, "history": HIST, "chapters": C}


write(os.path.join(SRC, "機能説明書.json"), func_doc())
write(os.path.join(SRC, "システム仕様書.json"), spec_doc())
