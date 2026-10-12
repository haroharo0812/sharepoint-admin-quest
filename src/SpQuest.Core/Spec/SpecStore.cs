using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SpQuest.Core.Spec;

public enum PageStatus
{
    /// <summary>まだ取りに行っていない。</summary>
    NotChecked,

    /// <summary>ms.date が控えと同じ。</summary>
    Same,

    /// <summary>ms.date が控えより新しい (Learn 側が更新された)。</summary>
    Updated,

    /// <summary>別の URL へ転送された (ページの移動・統合)。</summary>
    Moved,

    /// <summary>404 など。ページが無くなった。</summary>
    Gone,

    /// <summary>通信の失敗。</summary>
    Failed,
}

/// <summary>1 ページを取り直した結果。</summary>
public sealed class PageCheck
{
    public PageStatus Status { get; set; }
    public string MsDate { get; set; } = "";
    public string Title { get; set; } = "";
    public string FinalUrl { get; set; } = "";
    public string Error { get; set; } = "";
    public DateTime CheckedAt { get; set; }

    /// <summary>取ったときの控えの ms.date (比べた相手)。</summary>
    public string BaselineMsDate { get; set; } = "";
}

/// <summary>1 つの事実の照合結果。</summary>
public sealed class FactCheck
{
    public List<string> Found { get; set; } = [];
    public List<string> Missing { get; set; } = [];
    public string Excerpt { get; set; } = "";
    public DateTime CheckedAt { get; set; }
}

/// <summary>目次・コマンドレット一覧の差分。</summary>
public sealed class CatalogDiff
{
    public List<WatchedPage> Added { get; set; } = [];
    public List<WatchedPage> Removed { get; set; } = [];
    public DateTime CheckedAt { get; set; }
    public string Error { get; set; } = "";
    public int Total { get; set; }
}

/// <summary>最新の確認結果 (%APPDATA%\SpQuest\refresh.json)。</summary>
public sealed class RefreshState
{
    public DateTime? LastRun { get; set; }
    public string LastMode { get; set; } = "";
    public double LastSeconds { get; set; }
    public Dictionary<string, PageCheck> Pages { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, FactCheck> Facts { get; set; } = [];
    public CatalogDiff? Toc { get; set; }
    public CatalogDiff? Cmdlets { get; set; }
}

/// <summary>管理者が書き換えた値。</summary>
public sealed class FactEdit
{
    public string Value { get; set; } = "";
    public string Detail { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTime EditedAt { get; set; }
}

/// <summary>
/// 管理者が確かめた結果 (%APPDATA%\SpQuest\review.json)。出荷時の控えは書き換えず、ここに重ねる。
/// </summary>
public sealed class UserReview
{
    /// <summary>ページの更新を読んで確かめた → 新しい ms.date を基準にする。</summary>
    public Dictionary<string, string> AcceptedMsDate { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>事実の書き換え。</summary>
    public Dictionary<string, FactEdit> Edits { get; set; } = [];

    /// <summary>事実を「確認済み」にした日時。</summary>
    public Dictionary<string, DateTime> Reviewed { get; set; } = [];

    /// <summary>目次の新しいページから見張りに足したもの。</summary>
    public List<WatchedPage> ExtraPages { get; set; } = [];

    /// <summary>目次から消えたことを確かめたページ (以後は見張らない)。</summary>
    public List<string> DroppedPages { get; set; } = [];
}

/// <summary>確認結果と管理者の確認を保存する。ページ本文は pages\ に置き、以後は通信せずに抜粋を出せる。</summary>
public sealed class SpecStore
{
    public string Dir { get; }

    public RefreshState State { get; private set; } = new();
    public UserReview Review { get; private set; } = new();

    public SpecStore(string dir)
    {
        Dir = dir;
    }

    public static string DefaultDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpQuest");

    private string StatePath => Path.Combine(Dir, "refresh.json");
    private string ReviewPath => Path.Combine(Dir, "review.json");
    public string PagesDir => Path.Combine(Dir, "pages");

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static SpecStore Load(string dir)
    {
        var s = new SpecStore(dir);
        s.State = Read<RefreshState>(s.StatePath) ?? new RefreshState();
        s.Review = Read<UserReview>(s.ReviewPath) ?? new UserReview();
        // 辞書の比較子は JSON から戻すと既定に戻るので付け直す
        s.State.Pages = new Dictionary<string, PageCheck>(s.State.Pages, StringComparer.OrdinalIgnoreCase);
        s.Review.AcceptedMsDate = new Dictionary<string, string>(s.Review.AcceptedMsDate, StringComparer.OrdinalIgnoreCase);
        return s;
    }

    /// <summary>保存しない (テスト・自動撮影用)。</summary>
    public static SpecStore InMemory() => new("");

    public bool Persistent => Dir.Length > 0;

    private static T? Read<T>(string path) where T : class
    {
        try
        {
            if (File.Exists(path)) return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json);
        }
        catch
        {
            /* 壊れていたら空から */
        }
        return null;
    }

    public void SaveState()
    {
        if (!Persistent) return;
        Directory.CreateDirectory(Dir);
        File.WriteAllText(StatePath, JsonSerializer.Serialize(State, Json));
    }

    public void SaveReview()
    {
        if (!Persistent) return;
        Directory.CreateDirectory(Dir);
        File.WriteAllText(ReviewPath, JsonSerializer.Serialize(Review, Json));
    }

    public void ReplaceState(RefreshState state)
    {
        State = state;
        SaveState();
    }

    private readonly Dictionary<string, string> _memPages = new(StringComparer.OrdinalIgnoreCase);

    private static string Key(string url) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url.ToLowerInvariant())))[..16];

    public void SavePageText(string url, string text)
    {
        if (!Persistent)
        {
            _memPages[url] = text;
            return;
        }
        Directory.CreateDirectory(PagesDir);
        File.WriteAllText(Path.Combine(PagesDir, Key(url) + ".txt"), url + "\n" + text);
    }

    public string? PageText(string url)
    {
        if (!Persistent) return _memPages.GetValueOrDefault(url);
        var p = Path.Combine(PagesDir, Key(url) + ".txt");
        if (!File.Exists(p)) return null;
        var s = File.ReadAllText(p);
        var nl = s.IndexOf('\n');
        return nl >= 0 ? s[(nl + 1)..] : s;
    }
}
