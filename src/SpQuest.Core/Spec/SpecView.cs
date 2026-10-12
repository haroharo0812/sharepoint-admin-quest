using SpQuest.Core.Learn;

namespace SpQuest.Core.Spec;

public enum FactStatus
{
    /// <summary>まだ Learn と照らし合わせていない (出荷時の控えのまま)。</summary>
    NotChecked,

    /// <summary>ページは更新されておらず、照合語もすべて本文にある。</summary>
    Ok,

    /// <summary>ページの ms.date が新しくなった。中身を読んで確かめる。</summary>
    PageUpdated,

    /// <summary>照合語の一部または全部が本文に無い。値が変わった可能性。</summary>
    TokenMissing,

    /// <summary>ページが移動・削除された、または取れなかった。</summary>
    PageProblem,

    /// <summary>管理者が確かめて「確認済み」にした。</summary>
    Reviewed,
}

/// <summary>確認の取り方。</summary>
public enum RefreshMode
{
    /// <summary>事実・運用作業の出典ページだけ (約 100 ページ)。</summary>
    Sources,

    /// <summary>出典＋目次の全ページ＋使っているコマンドレット。</summary>
    All,
}

/// <summary>
/// 出荷時の控え (SpecSnapshot) に、確認結果と管理者の確認 (SpecStore) を重ねて見せる。
/// 控えそのものは書き換えない。
/// </summary>
public sealed class SpecView
{
    public SpecSnapshot Snapshot { get; }
    public SpecStore Store { get; }

    public SpecView(SpecSnapshot snapshot, SpecStore store)
    {
        Snapshot = snapshot;
        Store = store;
    }

    public IReadOnlyList<SpecFact> Facts => Snapshot.Facts;

    /*================================================================ 値 */

    public string Value(SpecFact f) => Store.Review.Edits.TryGetValue(f.Id, out var e) && e.Value.Length > 0 ? e.Value : f.Value;

    public string Detail(SpecFact f) => Store.Review.Edits.TryGetValue(f.Id, out var e) && e.Detail.Length > 0 ? e.Detail : f.Detail;

    public bool Edited(SpecFact f) => Store.Review.Edits.ContainsKey(f.Id);

    /*================================================================ ページ */

    /// <summary>このページの基準の ms.date (管理者が新しい版を確かめていればそれ)。</summary>
    public string BaselineMsDate(string url)
    {
        var key = TocParser.Canonical(url);
        if (Store.Review.AcceptedMsDate.TryGetValue(key, out var accepted)) return accepted;
        var page = Snapshot.Pages.FirstOrDefault(p => TocParser.Canonical(p.Url) == key);
        if (page is not null && page.MsDate.Length > 0) return page.MsDate;
        var fact = Snapshot.Facts.FirstOrDefault(f => TocParser.Canonical(f.Url) == key && f.MsDate.Length > 0);
        if (fact is not null) return fact.MsDate;
        return Snapshot.Ops.FirstOrDefault(o => TocParser.Canonical(o.Url) == key)?.MsDate ?? "";
    }

    /// <summary>調べたときの転送先 (無ければ空)。</summary>
    public string FinalOf(string url)
    {
        var key = TocParser.Canonical(url);
        return Snapshot.Pages.FirstOrDefault(p => TocParser.Canonical(p.Url) == key)?.Final ?? "";
    }

    public PageCheck? Check(string url) =>
        Store.State.Pages.TryGetValue(TocParser.Canonical(url), out var c) ? c : null;

    /// <summary>ページの状態 (基準を受け入れた後は、取り直した ms.date と比べ直す)。</summary>
    public PageStatus PageState(string url)
    {
        var c = Check(url);
        if (c is null) return PageStatus.NotChecked;
        if (c.Status is PageStatus.Same or PageStatus.Updated)
            return string.CompareOrdinal(c.MsDate, BaselineMsDate(url)) > 0 ? PageStatus.Updated : PageStatus.Same;
        return c.Status;
    }

    /// <summary>見張るページの一覧 (重複なし・正規形の URL)。</summary>
    public IReadOnlyList<WatchedPage> WatchList(RefreshMode mode)
    {
        var map = new Dictionary<string, WatchedPage>(StringComparer.OrdinalIgnoreCase);
        void Add(string url, string title, string source, string path = "", string final = "")
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            var key = TocParser.Canonical(url);
            if (Store.Review.DroppedPages.Contains(key, StringComparer.OrdinalIgnoreCase)) return;
            if (!map.ContainsKey(key)) map[key] = new WatchedPage { Url = key, Title = title, Source = source, Path = path, MsDate = BaselineMsDate(key), Final = final.Length > 0 ? final : FinalOf(key) };
        }
        foreach (var f in Snapshot.Facts) Add(f.Url, f.Topic, "fact");
        foreach (var o in Snapshot.Ops) Add(o.Url, o.Task, "ops");
        if (mode == RefreshMode.All)
        {
            foreach (var p in Snapshot.Pages) Add(p.Url, p.Title, p.Source, p.Path, p.Final);
            foreach (var p in Store.Review.ExtraPages) Add(p.Url, p.Title, "extra", p.Path);
        }
        return [.. map.Values];
    }

    /*================================================================ 事実 */

    public FactCheck? FactResult(SpecFact f) => Store.State.Facts.GetValueOrDefault(f.Id);

    public FactStatus Status(SpecFact f)
    {
        var page = PageState(f.Url);
        var check = FactResult(f);
        if (page == PageStatus.NotChecked || check is null && page is PageStatus.Same or PageStatus.Updated) return FactStatus.NotChecked;
        FactStatus raw;
        if (page is PageStatus.Gone or PageStatus.Failed or PageStatus.Moved) raw = FactStatus.PageProblem;
        else if (check is not null && check.Missing.Count > 0) raw = FactStatus.TokenMissing;
        else if (page == PageStatus.Updated) raw = FactStatus.PageUpdated;
        else raw = FactStatus.Ok;
        if (raw is FactStatus.Ok) return raw;
        var checkedAt = Check(f.Url)?.CheckedAt ?? DateTime.MinValue;
        return Store.Review.Reviewed.TryGetValue(f.Id, out var at) && at >= checkedAt ? FactStatus.Reviewed : raw;
    }

    public static string StatusText(FactStatus s) => s switch
    {
        FactStatus.Ok => "一致",
        FactStatus.PageUpdated => "ページ更新あり",
        FactStatus.TokenMissing => "語が見当たらない",
        FactStatus.PageProblem => "ページに問題",
        FactStatus.Reviewed => "確認済み",
        _ => "未確認",
    };

    public static bool NeedsAttention(FactStatus s) => s is FactStatus.PageUpdated or FactStatus.TokenMissing or FactStatus.PageProblem;

    public int Count(FactStatus s) => Snapshot.Facts.Count(f => Status(f) == s);

    /*================================================================ 管理者の操作 */

    /// <summary>事実を確かめた (更新を読んだ・値はそのままでよい)。ページの新しい ms.date も基準にする。</summary>
    public void MarkReviewed(SpecFact f)
    {
        Store.Review.Reviewed[f.Id] = DateTime.Now;
        AcceptPage(f.Url, save: false);
        Store.SaveReview();
    }

    /// <summary>ページの今の ms.date を基準にする (更新を読んだ)。</summary>
    public void AcceptPage(string url, bool save = true)
    {
        var c = Check(url);
        if (c is not null && c.MsDate.Length > 0) Store.Review.AcceptedMsDate[TocParser.Canonical(url)] = c.MsDate;
        if (save) Store.SaveReview();
    }

    public void Edit(SpecFact f, string value, string detail, string note)
    {
        Store.Review.Edits[f.Id] = new FactEdit { Value = value, Detail = detail, Note = note, EditedAt = DateTime.Now };
        Store.Review.Reviewed[f.Id] = DateTime.Now;
        AcceptPage(f.Url, save: false);
        Store.SaveReview();
    }

    /// <summary>書き換えを取り消して控えの値に戻す。</summary>
    public void Revert(SpecFact f)
    {
        Store.Review.Edits.Remove(f.Id);
        Store.SaveReview();
    }

    public void Watch(WatchedPage p)
    {
        var key = TocParser.Canonical(p.Url);
        if (Store.Review.ExtraPages.Any(x => TocParser.Canonical(x.Url) == key)) return;
        Store.Review.ExtraPages.Add(new WatchedPage { Url = key, Title = p.Title, Path = p.Path, Source = "extra" });
        Store.Review.DroppedPages.RemoveAll(d => d.Equals(key, StringComparison.OrdinalIgnoreCase));
        Store.SaveReview();
    }

    public void Drop(string url)
    {
        var key = TocParser.Canonical(url);
        if (!Store.Review.DroppedPages.Contains(key, StringComparer.OrdinalIgnoreCase)) Store.Review.DroppedPages.Add(key);
        Store.Review.ExtraPages.RemoveAll(p => TocParser.Canonical(p.Url) == key);
        Store.SaveReview();
    }

    /// <summary>事実の照合語の抜粋 (取り直した本文から)。</summary>
    public IReadOnlyList<TokenHit> Hits(SpecFact f)
    {
        var text = Store.PageText(TocParser.Canonical(f.Url));
        return text is null ? [] : TokenMatcher.Match(f.Tokens, text);
    }
}
