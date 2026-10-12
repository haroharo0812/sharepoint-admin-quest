using SpQuest.Core.Content;
using SpQuest.Core.Pixel;
using static SpQuest.Core.Pixel.Palette;

namespace SpQuest.App.Engine;

/// <summary>画面をまたいで使う部品 (会話窓・見出し帯など)。</summary>
public static class Ui
{
    public const int DialogY = 150;
    public const int DialogTextWidth = 356;
    public const int DialogMaxLines = 3;

    public static int SpeakerColor(string speaker) => speaker switch
    {
        "ピコ" => White,
        "SharePoint" => Green,
        "管理センター" => Sky,
        "PowerShell" => Lavender,
        "Learn" => Yellow,
        _ => Silver,
    };

    public static int PhaseColor(Phase p) => p switch
    {
        Phase.Basics => Peach,
        Phase.Sites => Green,
        Phase.Content => Pink,
        Phase.Sharing => Orange,
        Phase.Storage => Sky,
        Phase.Security => Yellow,
        Phase.Ops => Lavender,
        _ => White,
    };

    /// <summary>下の会話窓。typed 文字まで表示する。全部出たら ▼ を点滅させる。</summary>
    public static void Dialog(PixelCanvas c, string speaker, string text, int typed, double time, bool showArrow = true, int frame = White)
    {
        c.Window(4, DialogY, 376, 64, Navy, frame);
        if (speaker.Length > 0)
        {
            var w = PixelCanvas.Measure(speaker) + 12;
            c.Fill(12, DialogY - 8, w, 14, Black);
            c.Rect(12, DialogY - 8, w, 14, frame);
            c.Text(speaker, 18, DialogY - 7, SpeakerColor(speaker));
        }
        var lines = PixelCanvas.Wrap(text, DialogTextWidth);
        var left = typed;
        for (var i = 0; i < lines.Count && i < DialogMaxLines; i++)
        {
            if (left <= 0) break;
            var s = lines[i].Length <= left ? lines[i] : lines[i][..left];
            left -= lines[i].Length;
            c.Text(s, 14, DialogY + 9 + i * 15, White);
        }
        if (showArrow && typed >= text.Length && (int)(time * 3) % 2 == 0)
        {
            c.Fill(364, DialogY + 52, 7, 1, Yellow);
            c.Fill(365, DialogY + 53, 5, 1, Yellow);
            c.Fill(366, DialogY + 54, 3, 1, Yellow);
            c.Fill(367, DialogY + 55, 1, 1, Yellow);
        }
    }

    /// <summary>上の見出し帯。</summary>
    public static void Hud(PixelCanvas c, string left, string right, int accent = Yellow)
    {
        c.Fill(0, 0, PixelCanvas.W, 13, Black);
        c.Fill(0, 13, PixelCanvas.W, 1, accent);
        c.Text(left, 4, 1, White);
        if (right.Length > 0) c.Text(right, PixelCanvas.W - 4 - PixelCanvas.Measure(right), 1, accent);
    }

    /// <summary>メニューの ▶ カーソル。</summary>
    public static void Pointer(PixelCanvas c, int x, int y, double time, int color = Yellow)
    {
        var dx = (int)(time * 4) % 2;
        for (var i = 0; i < 4; i++) c.Fill(x + dx + i, y + i, 1, 9 - i * 2, color);
    }

    public static void Stars(PixelCanvas c, int x, int y, int count, int max = 3)
    {
        for (var i = 0; i < max; i++)
            c.Sprite("star", x + i * 9, y, 1, false, i < count ? null : "a5");
    }

    /// <summary>操作説明 (F1)。</summary>
    public static void Help(PixelCanvas c)
    {
        c.Dither(0, 0, PixelCanvas.W, PixelCanvas.H, Black, 3);
        c.Window(30, 16, 324, 184, Navy, Yellow);
        c.TextCenter("操作説明", 192, 24, Yellow);
        string[] rows =
        [
            "Enter / Space / クリック … すすむ・決定",
            "← / Backspace / 右クリック … 1 コマもどる",
            "↑ ↓ … 選ぶ (メニュー・クイズ)",
            "A … 自動再生 ON / OFF",
            "Esc … マップ・タイトルへもどる",
            "S … 仕様書庫  O … 運用手順  L … 工房  U … 更新",
            "G … 用語ずかん  I … 台詞の根拠を書庫で見る  M … 音",
            "+ / - … 文字の速さ",
            "F11 … 全画面   F12 … 画面を保存",
            "F1 … この説明を閉じる",
        ];
        for (var i = 0; i < rows.Length; i++) c.Text(rows[i], 46, 44 + i * 15, White);
    }
}

/// <summary>左の一覧 (10 行) と、選んだ行が見えるようにする上端の計算。</summary>
public static class ListPane
{
    public const int RowH = 11;

    public static int Top(int selected, int rows) => Math.Max(0, selected - rows + 1);

    public static void Draw(PixelCanvas c, int x, int y, int w, int rows, IReadOnlyList<(string Text, int Color)> items, int selected, int frame = Palette.Silver)
    {
        c.Window(x, y, w, rows * RowH + 8, Palette.Black, frame);
        var top = Top(selected, rows);
        for (var i = 0; i < rows && top + i < items.Count; i++)
        {
            var idx = top + i;
            var ry = y + 4 + i * RowH;
            if (idx == selected) c.Fill(x + 2, ry - 1, w - 4, RowH, Palette.Plum);
            c.Text(PixelCanvas.Ellipsis(items[idx].Text, w - 12, FontSize.Small), x + 5, ry, idx == selected ? Palette.Yellow : items[idx].Color, FontSize.Small);
        }
        if (items.Count > rows)
        {
            var h = rows * RowH;
            c.Fill(x + w - 4, y + 4, 2, h, Palette.Slate);
            var bar = Math.Max(6, h * rows / items.Count);
            c.Fill(x + w - 5, y + 4 + (h - bar) * top / Math.Max(1, items.Count - rows), 4, bar, Palette.Silver);
        }
        if (items.Count == 0) c.Text("(該当なし)", x + 8, y + 6, Palette.Slate, FontSize.Small);
    }

    /// <summary>一覧の中のクリック位置 → 行番号 (外なら -1)。</summary>
    public static int Hit(int px, int py, int x, int y, int w, int rows, int selected, int count)
    {
        if (px < x || px >= x + w || py < y + 4 || py >= y + 4 + rows * RowH) return -1;
        var i = Top(selected, rows) + (py - y - 4) / RowH;
        return i < count ? i : -1;
    }

    /// <summary>折り返して最大 max 行まで描く。描いた行数を返す。</summary>
    public static int Paragraph(PixelCanvas c, string text, int x, int y, int width, int max, int color, FontSize size = FontSize.Small)
    {
        var lines = PixelCanvas.Wrap(text, width, size);
        var lh = size == FontSize.Small ? 10 : 13;
        for (var i = 0; i < lines.Count && i < max; i++)
        {
            var s = i == max - 1 && lines.Count > max ? PixelCanvas.Ellipsis(lines[i] + "…", width, size) : lines[i];
            c.Text(s, x, y + i * lh, color, size);
        }
        return Math.Min(lines.Count, max);
    }

    /// <summary>上のタブの帯。幅を返す。</summary>
    public static void Tabs(PixelCanvas c, IReadOnlyList<string> tabs, int current, int y = 16)
    {
        var tx = 4;
        for (var i = 0; i < tabs.Count; i++)
        {
            var w = PixelCanvas.Measure(tabs[i], FontSize.Small) + 10;
            c.Fill(tx, y, w, 12, i == current ? Palette.Yellow : Palette.Slate);
            c.Text(tabs[i], tx + 5, y + 1, Palette.Black, FontSize.Small);
            tx += w + 2;
        }
    }

    public static int TabHit(IReadOnlyList<string> tabs, int px, int py, int y = 16)
    {
        if (py < y || py >= y + 12) return -1;
        var tx = 4;
        for (var i = 0; i < tabs.Count; i++)
        {
            var w = PixelCanvas.Measure(tabs[i], FontSize.Small) + 10;
            if (px >= tx && px < tx + w) return i;
            tx += w + 2;
        }
        return -1;
    }
}
