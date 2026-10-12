using SpQuest.App.Engine;
using SpQuest.Core.Spec;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Art;

/// <summary>アニメーションが参照するもの (Learn で確かめた仕様)。</summary>
public sealed record ArtContext(SpecView Spec)
{
    /// <summary>事実の値 (管理者が書き換えていればその値)。無ければ「(未登録)」。</summary>
    public string V(string id) => Spec.Snapshot.Fact(id) is { } f ? Spec.Value(f) : "(未登録 " + id + ")";
}

/// <summary>
/// ステージの各コマのアニメーション。Scene 名ごとに 1 つの描画関数を持ち、
/// t (その場面に入ってからの秒数) だけで絵が決まる。描いてよい範囲は y = Top〜Bottom。
/// 実測値が無いときは「(未取得)」を描き、例外にしない。
/// </summary>
public static partial class StageArt
{
    public const int Top = 14;
    public const int Bottom = 146;
    public const int AreaH = Bottom - Top;

    /// <summary>案内役ピコ (空色のロボット)。</summary>
    private const string PicoRemap = "6c51";

    private delegate void Painter(PixelCanvas c, double t, ArtContext x);

    private static readonly Dictionary<string, Painter> Painters = new();

    /// <summary>ステージごとの部分 (StageArt.S*.cs) が静的コンストラクターで登録する。</summary>
    private static void Reg(string name, Painter p) => Painters[name] = p;

    static StageArt()
    {
        RegisterS1();
        RegisterS2();
        RegisterS3();
        RegisterS4();
        RegisterS5();
        RegisterS6();
        RegisterS7();
        RegisterS8();
        RegisterS9();
        RegisterS10();
    }

    public static bool Has(string scene) => Painters.ContainsKey(scene);

    public static IEnumerable<string> SceneNames => Painters.Keys;

    public static void Draw(string scene, PixelCanvas c, double t, ArtContext x)
    {
        if (Painters.TryGetValue(scene, out var p)) p(c, t, x);
        else
        {
            Bg(c, Black);
            c.TextCenter($"(未定義の場面 {scene})", 192, 70, Red);
        }
    }

    /*================================================================ 共通の小道具 */

    private static double P(double t, double start, double dur) => Math.Clamp((t - start) / dur, 0, 1);

    private static int L(int a, int b, double p) => a + (int)Math.Round((b - a) * p);

    private static double Ease(double p) => p < 0.5 ? 2 * p * p : 1 - Math.Pow(-2 * p + 2, 2) / 2;

    private static bool Blink(double t, double hz = 2) => (int)(t * hz * 2) % 2 == 0;

    private static double Loop(double t, double period) => t % period;

    private static void Bg(PixelCanvas c, int color) => c.Fill(0, Top, PixelCanvas.W, AreaH, color);

    private static void Grid(PixelCanvas c, int bg, int line, int step = 16)
    {
        Bg(c, bg);
        for (var x = 0; x < PixelCanvas.W; x += step) c.Fill(x, Top, 1, AreaH, line);
        for (var y = Top; y < Bottom; y += step) c.Fill(0, y, PixelCanvas.W, 1, line);
    }

    /// <summary>基板の背景 (緑の基板と配線)。</summary>
    private static void Board(PixelCanvas c, double t)
    {
        Bg(c, Forest);
        c.Dither(0, Top, PixelCanvas.W, AreaH, Black, 1);
        for (var i = 0; i < 12; i++)
        {
            var y = Top + 8 + i * 11;
            c.Fill(0, y, PixelCanvas.W, 1, (i % 3 == 0) ? Green : Forest);
        }
    }

    private static int Bob(double t, double speed = 3) => (int)(Math.Sin(t * speed * Math.PI) * 1.5);

    private static void Pico(PixelCanvas c, int x, int y, double t, int scale = 2) =>
        c.Sprite("robot", x, y + Bob(t, 1.2), scale, false, PicoRemap);

    private static void Gear(PixelCanvas c, int x, int y, double t, int scale = 2, string? remap = null) =>
        c.Sprite("gear", x, y, scale, (int)(t * 6) % 2 == 1, remap);

    private static void Packet(PixelCanvas c, int x0, int y0, int x1, int y1, double p, int color, int size = 4)
    {
        var x = L(x0, x1, p);
        var y = L(y0, y1, p);
        c.Fill(x - size / 2, y - size / 2, size, size, color);
        c.Rect(x - size / 2 - 1, y - size / 2 - 1, size + 2, size + 2, Black);
    }

    private static void Check(PixelCanvas c, int x, int y, int color = Green)
    {
        c.Line(x, y + 3, x + 2, y + 5, color);
        c.Line(x + 2, y + 5, x + 7, y, color);
        c.Line(x, y + 4, x + 2, y + 6, color);
        c.Line(x + 2, y + 6, x + 7, y + 1, color);
    }

    private static void Cross(PixelCanvas c, int x, int y, int size = 7, int color = Red)
    {
        c.Line(x, y, x + size, y + size, color);
        c.Line(x + 1, y, x + size + 1, y + size, color);
        c.Line(x + size, y, x, y + size, color);
        c.Line(x + size + 1, y, x + 1, y + size, color);
    }

    private static void Block(PixelCanvas c, int x, int y, int w, int h, string text, int bg, int fg = Black, int border = Black, FontSize size = FontSize.Small)
    {
        c.Fill(x, y, w, h, bg);
        c.Rect(x, y, w, h, border);
        if (text.Length > 0)
            c.TextCenter(PixelCanvas.Ellipsis(text, w - 4, size), x + w / 2, y + (h - PixelCanvas.LineHeight(size)) / 2 + 1, fg, size);
    }

    /// <summary>「実測」「イメージ」の札。</summary>
    private static void Tag(PixelCanvas c, string text, int x, int y, bool measured) =>
        c.Label(text, x, y, Black, measured ? Green : Lavender);

    private static void Bubble(PixelCanvas c, int x, int y, string text, int tailX, int tailY, FontSize size = FontSize.Small)
    {
        var lines = text.Split('\n');
        var w = lines.Max(l => PixelCanvas.Measure(l, size)) + 8;
        var lh = PixelCanvas.LineHeight(size);
        var h = lines.Length * lh + 6;
        c.Line(tailX, tailY, x + w / 2 - 3, y + h - 1, Black);
        c.Line(tailX + 1, tailY, x + w / 2 + 3, y + h - 1, Black);
        c.Fill(x, y, w, h, White);
        c.Rect(x, y, w, h, Black);
        for (var i = 0; i < lines.Length; i++) c.Text(lines[i], x + 4, y + 3 + i * lh, Black, size);
    }

    /// <summary>左から右へ箱を並べ、矢印でつなぐ (順に光る)。</summary>
    private static void Chain(PixelCanvas c, IReadOnlyList<(string Text, int Color)> items, int x0, int y, int w, int gap, double t, double step = 0.5, int h = 18)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var bx = x0 + i * (w + gap);
            var lit = t > 0.2 + i * step;
            Block(c, bx, y, w, h, items[i].Text, lit ? items[i].Color : Slate, lit ? Black : Silver);
            if (i < items.Count - 1) c.Arrow(bx + w, y + h / 2, bx + w + gap - 1, y + h / 2, lit ? Yellow : Slate);
        }
    }

    /// <summary>下から上へ (または上から下へ) 層を並べる。</summary>
    private static void Stack(PixelCanvas c, IReadOnlyList<(string Text, int Color)> layers, int x, int y0, int w, int h, int gap)
    {
        for (var i = 0; i < layers.Count; i++)
            Block(c, x, y0 + i * (h + gap), w, h, layers[i].Text, layers[i].Color);
    }

    private static string Short(string s, int max) => s.Length <= max ? s : s[..max] + "…";

    /*================================================================ SharePoint 用の小道具 */

    /// <summary>文字を cps 文字/秒で打ち出した分だけ返す。</summary>
    private static string Typed(string s, double t, double cps = 30) => s[..Math.Clamp((int)(t * cps), 0, s.Length)];

    /// <summary>SharePoint 管理センター風の窓。左にメニュー、右が本文。本文の領域 (x, y, w, h) を返す。</summary>
    private static (int X, int Y, int W, int H) AdminCenter(PixelCanvas c, int x, int y, int w, int h, IReadOnlyList<string> nav, int current, string title = "SharePoint admin center")
    {
        c.AppWindow(x, y, w, h, title, Forest, White);
        var navW = 70;
        c.Fill(x + 1, y + 12, navW, h - 13, Silver);
        for (var i = 0; i < nav.Count; i++)
        {
            var ny = y + 15 + i * 11;
            if (i == current) c.Fill(x + 1, ny - 1, navW, 11, Green);
            c.Text(PixelCanvas.Ellipsis(nav[i], navW - 6, FontSize.Small), x + 4, ny, i == current ? Black : Navy, FontSize.Small);
        }
        return (x + navW + 4, y + 15, w - navW - 8, h - 18);
    }

    private static readonly string[] Nav = ["Home", "Sites", "Policies", "Settings", "Content svc", "Reports", "Advanced"];

    /// <summary>PowerShell の窓。lines を順に打ち出す (1 行 lps 秒)。</summary>
    private static void Console(PixelCanvas c, int x, int y, int w, int h, IReadOnlyList<(string Text, int Color)> lines, double t, double secPerLine = 0.9)
    {
        c.AppWindow(x, y, w, h, "Windows PowerShell", Navy, Black);
        var max = (h - 16) / 10;
        var shown = Math.Min(lines.Count, (int)(t / secPerLine) + 1);
        var first = Math.Max(0, shown - max);
        for (var i = first; i < shown; i++)
        {
            var text = lines[i].Text;
            if (i == shown - 1) text = Typed(text, t - i * secPerLine, 45);
            c.Text(PixelCanvas.Ellipsis(text, w - 8, FontSize.Small), x + 4, y + 14 + (i - first) * 10, lines[i].Color, FontSize.Small);
        }
        if (Blink(t, 2)) c.Fill(x + 4, y + 14 + Math.Min(max - 1, shown - first) * 10, 5, 8, Silver);
    }

    /// <summary>事実の値を枠に入れて描く (書き換えられていればその値)。</summary>
    private static void FactCard(PixelCanvas c, ArtContext x, string id, int px, int py, int w, int lines = 3, int frame = Green)
    {
        var text = x.V(id);
        var wrapped = PixelCanvas.Wrap(text, w - 10, FontSize.Small);
        var n = Math.Min(lines, wrapped.Count);
        c.Fill(px, py, w, n * 10 + 14, Black);
        c.Rect(px, py, w, n * 10 + 14, frame);
        c.Label(id, px + 4, py + 2, Black, frame);
        for (var i = 0; i < n; i++) c.Text(i == n - 1 && wrapped.Count > n ? PixelCanvas.Ellipsis(wrapped[i] + "…", w - 10, FontSize.Small) : wrapped[i], px + 5, py + 13 + i * 10, White, FontSize.Small);
    }

    /// <summary>サイトの家 (色違い)。</summary>
    private static void SiteHouse(PixelCanvas c, int x, int y, string label, int color, int scale = 2)
    {
        c.Sprite("house", x, y, scale, false, color == Orange ? null : $"9{color:x}");
        c.TextCenter(label, x + 6 * scale, y + 13 * scale, White, FontSize.Small);
    }

    /// <summary>人 (色違い)。</summary>
    private static void Person(PixelCanvas c, int x, int y, int color, string label = "")
    {
        c.Sprite("person", x, y, 1, false, color == Red ? null : $"8{color:x}");
        if (label.Length > 0) c.TextCenter(label, x + 5, y + 14, White, FontSize.Small);
    }
}
