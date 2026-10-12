# 仕様の控え (src/SpQuest.Core/Data/spec.json) を作る。
#   python -I tools/build_spec.py            … data/research/*.json と Learn の目次・モジュールのページから作り直す
#   python -I tools/build_spec.py --offline  … 通信せず data/learn_cache.json の控えだけで作る
# 目次の全ページを取り直して ms.date を記録するので、数分かかる (同時 8 本)。
import json, os, re, sys, html, glob, urllib.request, concurrent.futures, datetime

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RESEARCH = os.path.join(ROOT, "data", "research")
CACHE = os.path.join(ROOT, "data", "learn_cache.json")
OUT = os.path.join(ROOT, "src", "SpQuest.Core", "Data", "spec.json")
UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) SpQuest/1.0 (SharePoint spec refresh; local tool)"
TOC = "https://learn.microsoft.com/en-us/sharepoint/toc.json"
MODULE = "https://learn.microsoft.com/en-us/powershell/module/microsoft.online.sharepoint.powershell/"
CMD = MODULE + "%s"

AREAS = [
    ("limits", "制限とストレージ"),
    ("sites", "サイトと管理センター"),
    ("sharing", "共有と権限"),
    ("security", "セキュリティと統制"),
    ("content", "リスト・版・アプリ"),
    ("ops", "運用とツール"),
]

# コマンドレットの名詞 → 分類 (上から順に最初に当たったもの)
GROUPS = [
    ("DataAccessGovernance", "データアクセスガバナンス"), ("RestrictedAccess", "アクセス制限"), ("RestrictedSearch", "検索の制限"),
    ("Container", "SharePoint Embedded"), ("Geo", "Multi-Geo"), ("Migration", "移行"), ("Hub", "ハブサイト"),
    ("DeletedSite", "削除済みサイト"), ("SiteDesign", "サイトデザイン"), ("SiteScript", "サイトスクリプト"),
    ("SiteFileVersion", "バージョン"), ("FileVersion", "バージョン"), ("Version", "バージョン"),
    ("SiteGroup", "サイトのグループ"), ("SiteCollectionAppCatalog", "アプリカタログ"), ("App", "アプリ"),
    ("SiteArchive", "アーカイブ"), ("Archive", "アーカイブ"), ("Site", "サイト"),
    ("ExternalUser", "外部ユーザー"), ("User", "ユーザー"), ("Theme", "テーマとブランド"), ("Brand", "テーマとブランド"), ("Font", "テーマとブランド"),
    ("OrgAssets", "組織の資産"), ("OrgNews", "組織のニュース"), ("HomeSite", "ホームサイト"),
    ("TenantCdn", "CDN"), ("Cdn", "CDN"), ("TenantSyncClient", "同期"), ("Sync", "同期"),
    ("ServicePrincipal", "API アクセス"), ("Tenant", "テナント"), ("Copilot", "Copilot とエージェント"), ("Agent", "Copilot とエージェント"),
    ("Browser", "アクセス制御"), ("Policy", "ポリシー"), ("Label", "ラベル"),
]


def fetch(url, timeout=60):
    req = urllib.request.Request(url, headers={"User-Agent": UA, "Accept-Language": "en-US"})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        return r.read().decode("utf-8", "replace"), r.geturl()


def meta(h, name):
    m = re.search(r'<meta\s+[^>]*name="%s"[^>]*content="([^"]*)"' % re.escape(name), h, re.I)
    if not m:
        m = re.search(r'<meta\s+[^>]*content="([^"]*)"[^>]*name="%s"' % re.escape(name), h, re.I)
    return m.group(1) if m else ""


def canonical(url):
    s = re.sub(r"learn\.microsoft\.com/[a-z]{2}-[a-z]{2}/", "learn.microsoft.com/en-us/", url.strip(), flags=re.I)
    s = s.split("#")[0].split("?")[0].lower()
    if s.endswith("/") and not s.endswith(".powershell/"):
        s = s.rstrip("/")
    return s


def normalize(href):
    if not href or href.startswith("#"):
        return None
    href = href.split("#")[0].split("?")[0]
    if href.startswith("/"):
        url = "https://learn.microsoft.com/en-us" + href
    elif href.startswith("http"):
        url = href
    else:
        url = "https://learn.microsoft.com/en-us/sharepoint/" + href
    if "learn.microsoft.com" not in url:
        return None
    if url.endswith(".md"):
        url = url[:-3]
    return canonical(url)


def flatten(items, parent, out, seen):
    for it in items:
        title = it.get("toc_title", "")
        path = title if not parent else parent + " > " + title
        u = normalize(it.get("href"))
        if u and u not in seen:
            seen.add(u)
            out.append({"title": title, "url": u, "path": path})
        flatten(it.get("children", []), path, out, seen)


def page_date(url):
    try:
        h, final = fetch(url)
        d = meta(h, "ms.date")[:10] or meta(h, "updated_at")[:10]
        t = re.search(r"<title[^>]*>(.*?)</title>", h, re.S)
        title = html.unescape(t.group(1)).split(" | Microsoft Learn")[0].strip() if t else ""
        return url, {"msDate": d, "title": title, "final": canonical(final), "status": 200}
    except urllib.error.HTTPError as e:
        return url, {"msDate": "", "title": "", "final": "", "status": e.code}
    except Exception as e:
        return url, {"msDate": "", "title": "", "final": "", "status": 0, "error": str(e)}


def params_of(cmdlet_html, cmdlet):
    names = []
    for p in re.findall(r"<pre[^>]*>(.*?)</pre>", cmdlet_html, re.S):
        t = html.unescape(re.sub("<[^>]+>", "", p))
        if not t.strip().startswith(cmdlet):
            continue
        for n in re.findall(r"\[+-([A-Za-z0-9]+)", t):
            if n not in names:
                names.append(n)
    return names


def group_of(name):
    noun = name.split("-", 1)[1][3:] if "-SPO" in name else name
    for key, label in GROUPS:
        if key.lower() in noun.lower():
            return label
    return "その他"


def main():
    offline = "--offline" in sys.argv
    cache = json.load(open(CACHE, encoding="utf-8")) if os.path.exists(CACHE) else {}

    facts, ops, pages, unverified = [], [], {}, []
    for path in sorted(glob.glob(os.path.join(RESEARCH, "*.json"))):
        area = os.path.splitext(os.path.basename(path))[0]
        d = json.load(open(path, encoding="utf-8"))
        for f in d.get("facts", []):
            f["group"] = f.get("area", "")
            f["area"] = area
            f["url"] = canonical(f["url"])
            facts.append(f)
        for o in d.get("ops", []):
            o["group"] = o.get("area", "")
            o["area"] = area
            o["url"] = canonical(o["url"])
            ops.append(o)
        for p in d.get("pages", []):
            pages.setdefault(canonical(p["url"]), {"title": p.get("title", ""), "msDate": p.get("msDate", "")[:10]})
        unverified += ["[%s] %s" % (dict(AREAS).get(area, area), u) for u in d.get("unverified", [])]

    ids = [f["id"] for f in facts]
    dup = {i for i in ids if ids.count(i) > 1}
    if dup:
        raise SystemExit("事実の ID が重複: %s" % sorted(dup))

    if offline:
        toc, cmdlets, tparams, sparams, dates = cache["toc"], cache["cmdlets"], cache["tenantParams"], cache["siteParams"], cache["dates"]
    else:
        toc = []
        flatten(json.loads(fetch(TOC)[0])["items"], "", toc, set())
        mod, _ = fetch(MODULE)
        cmdlets = []
        for m in re.finditer(r'<td[^>]*>\s*<a[^>]*href="([^"]+)"[^>]*>([A-Za-z]+-SPO[A-Za-z0-9]+)</a>', mod):
            if all(c["name"] != m.group(2) for c in cmdlets):
                cmdlets.append({"name": m.group(2), "url": canonical(MODULE + html.unescape(m.group(1)))})
        tparams = params_of(fetch(CMD % "set-spotenant")[0], "Set-SPOTenant")
        sparams = params_of(fetch(CMD % "set-sposite")[0], "Set-SPOSite")
        used_now = set(re.findall(r"\b([A-Z][a-z]+-SPO[A-Za-z0-9]+)", json.dumps(ops + facts, ensure_ascii=False)))
        cmd_urls = {c["url"] for c in cmdlets if c["name"] in used_now}
        urls = sorted({t["url"] for t in toc} | {f["url"] for f in facts} | {o["url"] for o in ops} | set(pages) | cmd_urls)
        dates = {}
        with concurrent.futures.ThreadPoolExecutor(8) as ex:
            for url, r in ex.map(page_date, urls):
                dates[url] = r
        json.dump({"toc": toc, "cmdlets": cmdlets, "tenantParams": tparams, "siteParams": sparams, "dates": dates,
                   "fetched": datetime.date.today().isoformat()}, open(CACHE, "w", encoding="utf-8"), ensure_ascii=False, indent=1)

    # 調べたときに日付を書き漏らした事実・運用作業は、取り直した日付 (ms.date が無ければ updated_at) で埋める
    for f in facts + ops:
        if not f.get("msDate"):
            f["msDate"] = dates.get(f["url"], {}).get("msDate", "")
    # 事実の ms.date は調べたときのものを正とする (目次の取り直しより古ければ、それも記録)
    watched = {}
    for t in toc:
        r = dates.get(t["url"], {})
        if r.get("status") != 200:
            continue  # 目次にあるが開けないページ (転送先が別のサイトなど) は見張らない
        watched[t["url"]] = {"url": t["url"], "title": r.get("title") or t["title"], "msDate": r.get("msDate", ""), "source": "toc", "path": t["path"],
                             "final": r["final"] if r.get("final") and r["final"] != t["url"] else ""}
    cited = {f["url"] for f in facts + ops}
    for u, p in pages.items():
        if u not in watched:
            r = dates.get(u, {})
            if r and r.get("status") != 200 and u not in cited:
                continue  # 調べたが開けなかったページ (404 など) は見張らない
            watched[u] = {"url": u, "title": p["title"] or r.get("title", ""), "msDate": p["msDate"] or r.get("msDate", ""), "source": "fact", "path": "",
                          "final": r["final"] if r.get("final") and r["final"] != u else ""}
        elif p["msDate"]:
            watched[u]["msDate"] = p["msDate"]
    for f in facts + ops:
        if f["url"] in watched and f.get("msDate"):
            watched[f["url"]]["msDate"] = f["msDate"][:10]

    used = set(re.findall(r"\b([A-Z][a-z]+-SPO[A-Za-z0-9]+)", json.dumps(ops + facts, ensure_ascii=False)))
    cm = [{"name": c["name"], "url": c["url"], "group": group_of(c["name"]), "used": c["name"] in used} for c in cmdlets]
    for c in cm:
        if c["used"] and c["url"] not in watched:
            r = dates.get(c["url"], {})
            watched[c["url"]] = {"url": c["url"], "title": c["name"], "msDate": r.get("msDate", ""), "source": "cmdlet", "path": "", "final": ""}

    spec = {
        "baseline": cache.get("fetched") if offline else datetime.date.today().isoformat(),
        "areas": [{"key": k, "name": n} for k, n in AREAS],
        "facts": facts,
        "ops": ops,
        "pages": sorted(watched.values(), key=lambda p: (p["source"], p["path"], p["url"])),
        "cmdlets": cm,
        "tenantParams": tparams,
        "siteParams": sparams,
        "unverified": unverified,
        # 目次にあるが開けない (404 など) ページ。目次の差分で「増えた」と出さないために控える
        "tocSkipped": sorted(t["url"] for t in toc if dates.get(t["url"], {}).get("status") != 200),
    }
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    json.dump(spec, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("事実 %d / 運用 %d / ページ %d (目次 %d) / コマンドレット %d (使用 %d) / Set-SPOTenant %d / Set-SPOSite %d" % (
        len(facts), len(ops), len(watched), len(toc), len(cm), sum(c["used"] for c in cm), len(tparams), len(sparams)))


if __name__ == "__main__":
    main()
