using SpQuest.App.Engine;
using SpQuest.Core.Kit;
using SpQuest.Core.Sim;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Scenes;

/// <summary>
/// 工房 (シミュレーター)。共有・権限・容量・版・上限を、Learn で確かめた決まりで動く模型で試す。
/// どれも模型で、実際のテナントにはつながない。キットのタブで運用キットを書き出す。
/// 操作: ←→ タブ、↑↓ 項目、Z / Enter 値を進める、X 値を戻す。
/// </summary>
public sealed class LabScene : Scene
{
    public static readonly string[] Tabs = ["共有", "権限", "容量", "版", "上限", "キット"];

    private readonly Func<Scene> _back;
    private readonly int[] _sel = new int[Tabs.Length];
    private string _status = "←→ タブ  ↑↓ 項目  Z/Enter 値を進める  X 戻す  Esc もどる";
    private IReadOnlyList<string> _written = [];

    public SharingSim Sharing { get; } = new();
    public Recipient Recipient { get; set; } = Recipient.NewExternal;
    public PermissionSim Perm { get; } = new();
    public StorageSim Storage { get; } = new();
    public List<LimitCheck> Limits { get; } = LimitsTable.Create();

    public VersionPolicy Policy { get; set; } = VersionPolicy.Automatic;
    public static readonly int[] EditsChoices = [1, 2, 5, 10, 24];
    public static readonly int[] DaysChoices = [30, 90, 180, 365, 730, 1095];
    public static readonly int[] CountChoices = [100, 300, 500, 1000];
    public static readonly int[] ExpireChoices = [0, 30, 90, 180, 365];
    public int Edits { get; set; } = 2;
    public int Days { get; set; } = 3;
    public int Count { get; set; } = 2;
    public int Expire { get; set; } = 3;

    public int Tab { get; set; }

    public LabScene(Game game, Func<Scene> back) : base(game) => _back = back;

    private int Rows => Tab switch
    {
        0 => 7,
        1 => PermissionSim.Steps.Count,
        2 => 8,
        3 => 5,
        4 => Limits.Count,
        _ => 6,
    };

    public int Selected => _sel[Tab];

    public void Select(int i) => _sel[Tab] = Math.Clamp(i, 0, Rows - 1);

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "工房 (シミュレーター)", "Learn の決まりで動く模型", Pink);
        ListPane.Tabs(c, Tabs, Tab);
        switch (Tab)
        {
            case 0: DrawSharing(c); break;
            case 1: DrawPerm(c); break;
            case 2: DrawStorage(c); break;
            case 3: DrawVersion(c); break;
            case 4: DrawLimits(c); break;
            default: DrawKit(c); break;
        }
    }

    private void Bottom(PixelCanvas c, string text, int color = White)
    {
        c.Window(2, 150, 380, 64, Navy, Pink);
        ListPane.Paragraph(c, text, 10, 155, 362, 4, color);
        c.Text(_status, 10, 200, Slate, FontSize.Small);
    }

    private void Rows2(PixelCanvas c, IReadOnlyList<(string Name, string Value)> rows, int width)
    {
        c.Window(2, 30, width, 118, Black, Silver);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = 35 + i * 14;
            if (i == Selected) c.Fill(4, y - 2, width - 4, 13, Plum);
            c.Text(rows[i].Name, 8, y, i == Selected ? Yellow : Silver, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(rows[i].Value, width - 92, FontSize.Small), 86, y, White, FontSize.Small);
        }
    }

    private void DrawSharing(PixelCanvas c)
    {
        var s = Sharing;
        Rows2(c,
        [
            ("組織 (全体)", SharingSim.NameJa(s.Org)),
            ("このサイト", SharingSim.NameJa(s.Site)),
            ("OneDrive", SharingSim.NameJa(s.OneDrive)),
            ("共有する相手", SharingSim.RecipientName(Recipient)),
            ("ドメイン許可", s.DomainAllowListBlocksRecipient ? "相手のドメインは無い" : "使わない"),
            ("グループ限定", s.SecurityGroupLimit ? "する" : "しない"),
            ("共有する人", s.SharerInGroup ? "許可グループにいる" : "グループにいない"),
        ], 200);
        c.Window(204, 30, 178, 118, Black, Orange);
        c.Text("サイトに効く設定", 210, 34, Silver, FontSize.Small);
        c.Label(SharingSim.NameJa(s.EffectiveSite), 210, 46, Black, Orange);
        if (s.SiteClamped) c.Text("組織より広くできない→切り下げ", 210, 59, Red, FontSize.Small);
        var r = s.TryShare(Recipient);
        c.Text(r.Allowed ? "共有できる" : "共有できない", 210, 72, r.Allowed ? Green : Red);
        if (r.ErrorCode.Length > 0) c.Label(r.ErrorCode, 300, 73, Black, Red);
        var y = 88;
        foreach (var rc in Enum.GetValues<Recipient>())
        {
            var ok = s.TryShare(rc).Allowed;
            c.Text((ok ? "○ " : "× ") + SharingSim.RecipientName(rc), 210, y, ok ? Green : Red, FontSize.Small);
            y += 10;
        }
        c.Text("リンク: " + string.Join("/", s.LinkTypes().Select(ShortLink)), 210, 132, Sky, FontSize.Small);
        var script = string.Join("\n", s.Script("<サイトURL>"));
        Bottom(c, r.Reason + "  (根拠 " + string.Join(" ", r.Refs) + ")\nPS> " + script.Replace("\n", "\nPS> "), White);
    }

    private static string ShortLink(string l) => l switch
    {
        "Anyone" => "誰でも",
        "People in your organization" => "組織",
        "People with existing access" => "既存",
        _ => "特定の人",
    };

    private static string Abbr(PermLevel l) => l switch
    {
        PermLevel.FullControl => "Full",
        PermLevel.Edit => "Edit",
        PermLevel.Contribute => "Cont",
        PermLevel.Read => "Read",
        PermLevel.LimitedAccess => "Lim",
        _ => "-",
    };

    private static int LevelColor(PermLevel l) => l switch
    {
        PermLevel.FullControl => Pink,
        PermLevel.Edit => Green,
        PermLevel.Read => Sky,
        PermLevel.LimitedAccess => Lavender,
        _ => Slate,
    };

    private void DrawPerm(PixelCanvas c)
    {
        var p = Perm;
        var nodes = p.All().ToList();
        c.Window(2, 30, 120, 118, Black, Silver);
        for (var i = 0; i < nodes.Count; i++)
        {
            var n = nodes[i];
            var y = 36 + i * 14;
            var x = 8 + n.Depth * 8;
            c.Sprite(n.Kind is "ファイル" ? "file" : n.Kind == "サイト" ? "house" : "box", x, y - 1, 1);
            c.Text(PixelCanvas.Ellipsis(n.Name, 100 - n.Depth * 8, FontSize.Small), x + 12, y, n.Unique && n.Parent is not null ? Orange : White, FontSize.Small);
        }
        c.Text("橙 = 継承を切った場所", 8, 112, Orange, FontSize.Small);
        c.Text($"固有の権限 {p.UniqueScopes} 個", 8, 124, Yellow, FontSize.Small);
        c.Text($"手順 {p.StepIndex + 1}/{PermissionSim.Steps.Count}", 8, 135, Silver, FontSize.Small);

        c.Window(124, 30, 258, 118, Black, Orange);
        string[] heads = ["サイト", "ライブ", "2026", "見積", "規程"];
        for (var j = 0; j < heads.Length; j++) c.Text(heads[j], 186 + j * 38, 34, nodes[j].Unique && nodes[j].Parent is not null ? Orange : Silver, FontSize.Small);
        for (var i = 0; i < PermissionSim.Users.Length; i++)
        {
            var u = PermissionSim.Users[i];
            var y = 48 + i * 16;
            c.Text(u, 130, y, White, FontSize.Small);
            for (var j = 0; j < nodes.Count; j++)
            {
                var lv = p.Effective(u, nodes[j]);
                c.Fill(184 + j * 38, y - 1, 34, 11, lv == PermLevel.None ? Black : Navy);
                c.Text(Abbr(lv), 188 + j * 38, y, LevelColor(lv), FontSize.Small);
            }
        }
        var groups = string.Join("  ", p.Groups.Select(g => $"{g.Key}: {string.Join(",", g.Value.Select(x => x[^1..]))}"));
        c.Text(PixelCanvas.Ellipsis(groups, 246, FontSize.Small), 130, 132, Lavender, FontSize.Small);
        var st = p.Current;
        Bottom(c, $"{st.Title}: {st.Explain} (根拠 {st.Ref})  Enter で次の手 / 最後の次は最初から", White);
    }

    private static readonly (string Name, double Step)[] StorageRows =
    [
        ("ライセンス数", 100), ("追加購入 (GB)", 500), ("サイト (GB)", 500), ("版 (GB)", 200),
        ("ごみ箱 第1 (GB)", 50), ("ごみ箱 第2 (GB)", 50), ("削除済みサイト", 50), ("アーカイブ (GB)", 100),
    ];

    private double StorageValue(int i) => i switch
    {
        0 => Storage.Licenses,
        1 => Storage.ExtraGb,
        2 => Storage.SitesGb,
        3 => Storage.VersionsGb,
        4 => Storage.RecycleFirstGb,
        5 => Storage.RecycleSecondGb,
        6 => Storage.DeletedSitesGb,
        _ => Storage.ArchivedGb,
    };

    private void SetStorage(int i, double v)
    {
        v = Math.Max(0, v);
        switch (i)
        {
            case 0: Storage.Licenses = (int)v; break;
            case 1: Storage.ExtraGb = v; break;
            case 2: Storage.SitesGb = v; break;
            case 3: Storage.VersionsGb = v; break;
            case 4: Storage.RecycleFirstGb = v; break;
            case 5: Storage.RecycleSecondGb = v; break;
            case 6: Storage.DeletedSitesGb = v; break;
            default: Storage.ArchivedGb = v; break;
        }
    }

    private void DrawStorage(PixelCanvas c)
    {
        var s = Storage;
        Rows2(c, StorageRows.Select((r, i) => (r.Name, $"{StorageValue(i):N0}")).ToList(), 170);
        c.Window(174, 30, 208, 118, Black, Sky);
        c.Text("容量 = 1 TB + 10 GB × ライセンス", 180, 34, Silver, FontSize.Small);
        c.Text($"= 1,024 + 10 × {s.Licenses:N0} + {s.ExtraGb:N0}", 180, 45, Silver, FontSize.Small);
        c.Text($"= {s.CapacityGb:N0} GB", 180, 56, Yellow);
        c.Text($"使用量 {s.UsedGb:N0} GB ({s.Ratio:P0})", 180, 72, s.Ratio > 1 ? Red : White, FontSize.Small);
        c.Bar(180, 84, 196, 6, s.Ratio, s.Ratio > 1 ? Red : Sky, Slate);
        for (var i = 0; i < s.Lines.Count; i++)
        {
            var l = s.Lines[i];
            var name = l.Name.Replace(" (現行)", "").Replace(" (バージョン履歴)", "").Replace(" (93 日)", "").Replace("Microsoft 365 ", "");
            c.Text((l.Counts ? "○" : "×") + PixelCanvas.Ellipsis(name, 92, FontSize.Small), 180 + i / 3 * 100, 96 + i % 3 * 11, l.Counts ? White : Slate, FontSize.Small);
        }
        c.Text("○ 使用量に数える  × 数えない", 180, 132, Silver, FontSize.Small);
        Bottom(c, s.Verdict + "。第 1 段階のごみ箱は使用量に数え、第 2 段階は数えない。削除済みサイト・アーカイブも数えない。使用量の表示には 24〜48 時間の遅れがある。(根拠 LIM-001 LIM-054 LIM-011 LIM-087 LIM-012)", s.Ratio > 1 ? Orange : White);
    }

    public VersionResult VersionResult() =>
        VersionSim.Run(Policy, EditsChoices[Edits], DaysChoices[Days], CountChoices[Count], ExpireChoices[Expire]);

    private void DrawVersion(PixelCanvas c)
    {
        Rows2(c,
        [
            ("方式", VersionSim.Name(Policy)),
            ("1 日の編集", $"{EditsChoices[Edits]} 回"),
            ("経った日数", $"{DaysChoices[Days]} 日"),
            ("件数の上限", Policy == VersionPolicy.Automatic ? "(自動は 500)" : $"{CountChoices[Count]} 版"),
            ("期限", Policy == VersionPolicy.ManualExpire ? ExpireChoices[Expire] == 0 ? "なし" : $"{ExpireChoices[Expire]} 日" : "-"),
        ], 170);
        var r = VersionResult();
        c.Window(174, 30, 208, 118, Black, Green);
        c.Text($"できた版 {r.Created:N0}", 180, 34, Silver, FontSize.Small);
        c.Text($"残る版 {r.Kept:N0}", 180, 46, Yellow);
        c.Bar(180, 62, 196, 6, r.Created == 0 ? 0 : r.Kept / (double)r.Created, Green, Slate);
        if (Policy == VersionPolicy.Automatic)
        {
            (string, int, int)[] parts = [("30 日まで 全部", r.Under30, Green), ("30〜60 日 毎時", r.Hourly, Sky), ("60〜180 日 毎日", r.Daily, Lavender), ("180 日超 毎週", r.Weekly, Pink)];
            for (var i = 0; i < parts.Length; i++)
            {
                c.Text(parts[i].Item1, 180, 74 + i * 11, parts[i].Item3, FontSize.Small);
                c.Text($"{parts[i].Item2:N0}", 330, 74 + i * 11, White, FontSize.Small);
            }
        }
        ListPane.Paragraph(c, r.Note, 180, 120, 196, 2, Silver);
        var script = VersionSim.Script(Policy, CountChoices[Count], ExpireChoices[Expire]);
        Bottom(c, "組織の設定は変更後にできた新しいライブラリにだけ効く (既存は変わらない)。上限を超えて消えた版はごみ箱を通らない。(根拠 CNT-003 CNT-011 CNT-015)\nPS> " + script);
    }

    private void DrawLimits(PixelCanvas c)
    {
        var items = Limits.Select(l => ($"{l.Name}", l.Verdict == "範囲内" ? Green : l.Verdict == "推奨超え" ? Orange : Red)).ToList();
        ListPane.Draw(c, 2, 30, 190, 10, items, Selected);
        var l = Limits[Selected];
        c.Window(194, 30, 188, 118, Black, Yellow);
        ListPane.Paragraph(c, l.Name, 200, 34, 176, 2, Yellow);
        c.Text($"設計値  {l.Value:N0} {l.Unit}", 200, 60, White, FontSize.Small);
        c.Text(l.Limit == double.MaxValue ? "上限    (定めなし)" : $"上限    {l.Limit:N0} {l.Unit}", 200, 72, Silver, FontSize.Small);
        if (l.Recommended > 0) c.Text($"推奨    {l.Recommended:N0} {l.Unit}", 200, 84, Silver, FontSize.Small);
        c.Label(l.Verdict, 200, 98, Black, l.Verdict == "範囲内" ? Green : l.Verdict == "推奨超え" ? Orange : Red);
        if (l.Note.Length > 0) ListPane.Paragraph(c, l.Note, 200, 112, 176, 3, Silver);
        var fact = Game.Spec.Snapshot.Fact(l.Ref);
        Bottom(c, $"{l.Ref}: {(fact is null ? "(未登録)" : Game.Spec.Value(fact))}  Z/X で設計値を {l.Step:N0} ずつ変える");
    }

    private static readonly string[] KitFiles =
    [
        "01_運用手順書.html  時期ごとの作業・画面・手順・PowerShell・出典",
        "02_仕様一覧.csv  事実すべて (今の値・照合の状態・出典)",
        "03_点検用_読み取りのみ.ps1  Get- だけの点検 (設定は変えない)",
        "04_設定変更の例_コメント.ps1  変更のコマンドを全部コメントで",
        "05_コマンドレット一覧.csv  管理シェルの全コマンドレット",
        "06_確かめきれなかったこと.txt  ページ同士の食い違いなど",
    ];

    private void DrawKit(PixelCanvas c)
    {
        ListPane.Draw(c, 2, 30, 380, 10, KitFiles.Select(f => (f, White)).ToList(), Selected);
        var ops = Game.Spec.Snapshot.Ops;
        var ro = ops.Sum(o => o.Ps.Split('\n').Count(l => KitWriter.IsReadOnly(l) && KitWriter.Generic(l)));
        Bottom(c, $"運用作業 {ops.Count} 個 (PowerShell あり {ops.Count(o => o.Ps.Length > 0)})・点検用に使える読み取りだけの行 {ro} 行。Enter で「マイ ドキュメント\\管理者クエスト\\運用キット」へ書き出す。" +
                  (_written.Count > 0 ? $" 書き出し済み {_written.Count} 個。" : ""));
    }

    /*================================================================ 操作 */

    public IReadOnlyList<string> WriteKit()
    {
        if (Game.Headless)
        {
            _status = "この画面ではファイルを書きません (自動撮影・テスト中)";
            return [];
        }
        try
        {
            var dir = Path.Combine(Game.KitDir, "運用キット");
            _written = KitWriter.Write(dir, Game.Spec);
            _status = "書き出しました: " + dir;
            Game.Sfx.Play(Sound.Correct);
            Game.OpenUrl(_written[0]);
        }
        catch (Exception ex)
        {
            _status = "書き出せませんでした: " + ex.Message;
        }
        return _written;
    }

    private static T Cycle<T>(T v, int d) where T : struct, Enum
    {
        var all = Enum.GetValues<T>();
        return all[(Array.IndexOf(all, v) + d + all.Length) % all.Length];
    }

    private static int CycleIdx(int v, int d, int n) => (v + d + n) % n;

    /// <summary>今の項目の値を d (+1 / -1) だけ動かす。</summary>
    public void Change(int d)
    {
        switch (Tab)
        {
            case 0:
                switch (Selected)
                {
                    case 0: Sharing.Org = Cycle(Sharing.Org, d); break;
                    case 1: Sharing.Site = Cycle(Sharing.Site, d); break;
                    case 2: Sharing.OneDrive = Cycle(Sharing.OneDrive, d); break;
                    case 3: Recipient = Cycle(Recipient, d); break;
                    case 4: Sharing.DomainAllowListBlocksRecipient = !Sharing.DomainAllowListBlocksRecipient; break;
                    case 5: Sharing.SecurityGroupLimit = !Sharing.SecurityGroupLimit; break;
                    default: Sharing.SharerInGroup = !Sharing.SharerInGroup; break;
                }
                break;
            case 1:
                Perm.Next();
                break;
            case 2:
                SetStorage(Selected, StorageValue(Selected) + d * StorageRows[Selected].Step);
                break;
            case 3:
                switch (Selected)
                {
                    case 0: Policy = Cycle(Policy, d); break;
                    case 1: Edits = CycleIdx(Edits, d, EditsChoices.Length); break;
                    case 2: Days = CycleIdx(Days, d, DaysChoices.Length); break;
                    case 3: Count = CycleIdx(Count, d, CountChoices.Length); break;
                    default: Expire = CycleIdx(Expire, d, ExpireChoices.Length); break;
                }
                break;
            case 4:
                var l = Limits[Selected];
                l.Value = Math.Max(0, l.Value + d * l.Step);
                break;
        }
        Game.Sfx.Play(Sound.Select);
    }

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Up:
                Select(Selected - 1);
                break;
            case Keys.Down:
                Select(Selected + 1);
                break;
            case Keys.Enter or Keys.Space when Tab == 5:
                WriteKit();
                break;
            case Keys.Enter or Keys.Space or Keys.Z:
                Change(1);
                break;
            case Keys.X:
                Change(-1);
                break;
            case Keys.Escape:
            case Keys.Back:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (button == MouseButtons.Right)
        {
            Game.Go(_back());
            return;
        }
        var t = ListPane.TabHit(Tabs, x, y);
        if (t >= 0)
        {
            Tab = t;
            return;
        }
        if (Tab is 0 or 2 or 3 && x < 200 && y >= 33 && y < 33 + Rows * 14)
        {
            var row = (y - 33) / 14;
            if (row == Selected) Change(1);
            else Select(row);
        }
        else if (Tab == 1) Change(1);
        else if (Tab == 4 && ListPane.Hit(x, y, 2, 30, 190, 10, Selected, Limits.Count) is >= 0 and var r) Select(r);
    }
}
