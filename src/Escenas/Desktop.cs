using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;

// The screensaver covering the monitors, until there is a key press, a click or a mouse movement.
// A desktop full of windows. Every window is a grid of cells; only the rows that change are drawn again.
public abstract class Desktop : Scene
{
    protected enum Tool { Editor, Unlock, Sweep, Traffic, Memory, Signal, Unpack, Chat, Preview, Plan, Console }

    protected class Window
    {
        public Tool Tool;
        public string Title;
        public int X, Y, Width, Height, Size; // Size: 0 letters of the editor, 1 smaller ones
        public int Left, Top, Rows, Columns, Age, Next;
        public int[] Backs, BacksDrawn;       // background of each row
        public int[] Cells, Drawn;            // letter | ink << 16
        public readonly List<int[]> Log = new List<int[]>();
        public int Logged;                    // lines since it was opened
        public readonly List<float> Wave = new List<float>();
    }

    // Colors of the text. The rainbow uses the ones after Rainbow.
    protected const int Plain = 0, Keyword = 1, Quote = 2, Comment = 3, Number = 4, Call = 5, Good = 6, Bad = 7, Dim = 8, Warn = 9, Bright = 10, Faint = 11, Busy = 12, Rainbow = 32, Hues = 24;
    // Cells that are not letters.
    protected const char Block = '\u0001', Full = '\u0002', Empty = '\u0003', Unticked = '\u0004', Ticked = '\u0005', Bar = '\u0010', Dots = '\uF100'; // Dots: 2 x 4 of them, one in each bit
    protected const int Opening = 8, CycleStep = 3, CycleTicks = 8, Dimming = 6;

    protected readonly Random rnd;
    protected readonly Settings settings;
    protected readonly string face, characters;
    protected readonly bool light;
    protected readonly int[] letter = new int[2], cell = new int[2], pitch = new int[2];
    protected readonly byte[][][] glyphs = { new byte[65536][], new byte[65536][] };
    protected readonly int[] ink = new int[Rainbow + Hues];
    protected readonly float rate, unit;
    protected readonly int line;                    // thickness of the borders
    protected readonly List<Window> windows = new List<Window>();
    protected int panel, title, desktop, grid, border, active;
    protected int phase, clock, tick, cycle;
    protected readonly int[] backs = new int[6];    // plain, line being typed, request, line added, line removed, input box


    protected Desktop(int width, int height, Settings s, int size, int seed) : base(width, height, s.Background)
    {
        rnd = new Random(seed);
        settings = s;
        face = s.Face();
        characters = s.Characters();
        light = s.Background.GetBrightness() > 0.6f;
        rate = s.Speed / 5f;
        unit = height / 1080f;
        line = Math.Max(1, (int)Math.Round(unit));
        // In small windows the letters grow more slowly, so that some code still fits.
        float limit = Math.Max(7, Math.Min(width / 28f, height / 14f));
        for (int i = 0; i < 2; i++)
        {
            float wanted = (size <= limit ? size : limit + (size - limit) * 0.3f) * (i == 0 ? 1 : 0.87f);
            letter[i] = Math.Max(5, (int)Math.Round(wanted));
            int[] wide = Fonts.LetterEnds(face, "M", letter[i], s.Bold, s.Italic), narrow = Fonts.LetterEnds(face, "i", letter[i], s.Bold, s.Italic);
            cell[i] = wide[0] == narrow[0] ? wide[0] : Fonts.LetterEnds(face, "etaoinsrhl", letter[i], s.Bold, s.Italic)[9] * 11 / 100;
            cell[i] = Math.Max(3, cell[i]);
            pitch[i] = Math.Max(letter[i] + 1, (int)Math.Round(letter[i] * (1.55f - 0.045f * s.Density)));
        }
    }

    // ---- Colors ----

    protected void SetColors()
    {
        Color white = light ? Color.Black : Color.White, back = settings.Background;
        Color main = settings.ColorMode == 0 ? settings.Color : settings.ColorMode == 1 ? FromHue(cycle) : FromHue(140);
        Color[] all;
        if (settings.VariedColors)
        {
            all = Palette(main);
            if (settings.ColorMode == 1)
                for (int i = 0; i < all.Length; i++) if (i != Good) all[i] = Turn(all[i], cycle);
        }
        else
        {
            // One color in several tones.
            float[] tone = { 0.78f, 1.3f, 1.12f, 0.42f, 1.12f, 1, 1, 1.35f, 0.4f, 1.2f, 1.4f, 0.26f, 0.8f };
            all = Array.ConvertAll(tone, t => t <= 1 ? Blend(back, main, t) : Blend(main, white, t - 1));
        }
        for (int i = 0; i < all.Length; i++) ink[i] = (light && settings.VariedColors ? Blend(all[i], Color.Black, 0.45f) : all[i]).ToArgb();
        for (int i = 0; i < Hues; i++) ink[Rainbow + i] = FromHue(i * 360 / Hues).ToArgb();
        desktop = back.ToArgb();
        grid = Blend(back, white, 0.018f).ToArgb();
        Color inside = Blend(back, white, 0.026f);
        panel = inside.ToArgb();
        backs[0] = panel;
        backs[1] = Blend(inside, main, 0.045f).ToArgb();
        backs[2] = Blend(inside, main, 0.13f).ToArgb();
        backs[3] = Blend(inside, Color.FromArgb(ink[Busy]), 0.15f).ToArgb();
        backs[4] = Blend(inside, Color.FromArgb(ink[Bad]), 0.17f).ToArgb();
        backs[5] = Blend(inside, white, 0.06f).ToArgb();
        title = Blend(inside, main, 0.06f).ToArgb();
        border = Blend(back, main, 0.17f).ToArgb();
        active = Blend(back, main, 0.6f).ToArgb();
    }

    protected abstract Color[] Palette(Color main);

    // Moves a color around the color wheel, keeping its brightness.
    protected static Color Turn(Color color, int degrees)
    {
        double a = degrees * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a) * 0.57735, k = (1 - c) / 3;
        Func<double, int> clip = v => (int)Math.Max(0, Math.Min(255, v));
        return Color.FromArgb(clip(color.R * (c + k) + color.G * (k - s) + color.B * (k + s)),
                              clip(color.R * (k + s) + color.G * (c + k) + color.B * (k - s)),
                              clip(color.R * (k - s) + color.G * (k + s) + color.B * (c + k)));
    }

    // ---- Windows ----

    protected void Open(Tool tool, int x, int y, int w, int h, int delay)
    {
        var window = new Window { X = x, Y = y, Width = Math.Max(1, w), Height = Math.Max(1, h), Size = tool == Tool.Editor || tool == Tool.Chat ? 0 : 1 };
        int size = window.Size, pad = Math.Max(2, cell[size] * 5 / 4), bar = TitleHeight;
        window.Left = x + pad;
        window.Rows = Math.Max(1, (h - bar - pad) / pitch[size]);
        window.Top = y + bar + Math.Max(line, (h - bar - window.Rows * pitch[size]) / 2);
        window.Columns = Math.Max(1, (w - 2 * pad) / cell[size]);
        window.Cells = new int[window.Rows * window.Columns];
        window.Drawn = new int[window.Cells.Length];
        window.Backs = new int[window.Rows];
        window.BacksDrawn = new int[window.Rows];
        windows.Add(window);
        Assign(window, tool, delay);
    }

    protected int TitleHeight { get { return pitch[1] + 2 * line; } }

    protected abstract string Name(Tool tool);

    protected void Assign(Window window, Tool tool, int delay)
    {
        window.Tool = tool;
        window.Title = Name(tool);
        window.Age = -delay;
        window.Next = window.Logged = 0;
        window.Log.Clear();
        window.Wave.Clear();
        Array.Clear(window.Cells, 0, window.Cells.Length);
        Forget(window);
    }

    protected static void Forget(Window window)
    {
        for (int i = 0; i < window.Drawn.Length; i++) window.Drawn[i] = -1;
    }

    // Adds a text to a row of cells, written with the letters that the font has.
    protected void Add(List<int> cells, string part, int kind, int number)
    {
        string middle = part.Trim(' ');
        int before = part.Length - part.TrimStart(' ').Length;
        for (int i = 0; i < before; i++) cells.Add(' ');
        if (middle == "") return;
        foreach (char c in Shown(middle)) cells.Add(Ink(c, kind, number * 97 + cells.Count));
        for (int i = part.Length - before - middle.Length; i > 0; i--) cells.Add(' ');
    }

    protected string Shown(string words)
    {
        if (face == Fonts.Runes || face == Fonts.Artano || face == Fonts.Elvish) return Write(face, words);
        // These two keep other signs on the lowercase letters.
        return face == Fonts.Film || face == Fonts.Aurebesh ? words.ToUpperInvariant() : words;
    }

    protected int Ink(char c, int kind, int place)
    {
        if (settings.ColorMode == 2) kind = Rainbow + (int)((uint)(place * 7919 + c * 31) % Hues);
        return c | kind << 16;
    }

    protected int Pause(int ticks) { return Math.Max(1, (int)(ticks / rate)); }

    protected void Put(Window w, int at, int value)
    {
        w.Cells[at] = value;
        Need((char)(value & 0xFFFF), w.Size);
    }

    // ---- Drawing ----

    protected int SpriteWidth(int size) { return cell[size] + 2 * SpriteMargin(size); }
    protected int SpriteMargin(int size) { return Math.Max(1, letter[size] / 3); }

    // The letter with its glow, as tall as a line. The glow vanishes at the top and the bottom, so lines never touch.
    protected void Need(char c, int size)
    {
        if (c <= ' ' || (c >= Dots && c < Dots + 256) || glyphs[size][c] != null) return;
        int points = letter[size], wide = SpriteWidth(size), margin = SpriteMargin(size), tall = points * 2, high = pitch[size];
        int advance = Fonts.LetterEnds(face, c.ToString(), points, settings.Bold, settings.Italic)[0];
        int fitted = advance > cell[size] * 5 / 4 ? Math.Max(3, points * cell[size] * 5 / 4 / advance) : points; // too wide for the cell
        if (fitted != points) advance = Fonts.LetterEnds(face, c.ToString(), fitted, settings.Bold, settings.Italic)[0];
        int room = Math.Max(0, margin + (cell[size] - advance) / 2);
        int[] core = Fonts.Raster(face, c.ToString(), fitted, settings.Bold, settings.Italic, wide, tall, room), glow = (int[])core.Clone();
        Fonts.BlurAll(glow, wide, tall, Math.Max(1, points / 7));
        var sprite = new byte[wide * high];
        int shift = tall / 2 + fitted * 2 / 5 - (high / 2 + points * 34 / 100); // from the baseline of Raster to ours
        for (int y = 0; y < high; y++)
        {
            int from = y + shift;
            if (from < 0 || from >= tall) continue;
            float fade = Math.Min(1, Math.Min(y, high - 1 - y) / (points * 0.2f));
            for (int x = 0; x < wide; x++)
            {
                float side = Math.Min(1, Math.Min(x, wide - 1 - x) / (float)margin);
                sprite[y * wide + x] = (byte)Math.Max(core[from * wide + x], glow[from * wide + x] * 0.42f * fade * side);
            }
        }
        glyphs[size][c] = sprite;
    }

    protected static int Mix(int under, int over, int alpha)
    {
        int keep = 255 - alpha;
        return unchecked((int)0xFF000000) | ((under >> 16 & 255) * keep + (over >> 16 & 255) * alpha) / 255 << 16
            | ((under >> 8 & 255) * keep + (over >> 8 & 255) * alpha) / 255 << 8 | ((under & 255) * keep + (over & 255) * alpha) / 255;
    }

    protected void Fill(int x, int y, int w, int h, int color)
    {
        int x1 = Math.Min(width, x + w), y1 = Math.Min(height, y + h);
        x = Math.Max(0, x);
        for (y = Math.Max(0, y); y < y1; y++)
            for (int i = y * width + x, end = y * width + x1; i < end; i++) pixels[i] = color;
    }

    protected void Outline(int x, int y, int w, int h, int color, int thick)
    {
        Fill(x, y, w, thick, color);
        Fill(x, y + h - thick, w, thick, color);
        Fill(x, y, thick, h, color);
        Fill(x + w - thick, y, thick, h, color);
    }

    protected void FillDesktop(int x, int y, int w, int h)
    {
        int step = Math.Max(8, (int)(60 * unit)), x1 = Math.Min(width, x + w), y1 = Math.Min(height, y + h);
        for (y = Math.Max(0, y); y < y1; y++)
            for (int i = Math.Max(0, x); i < x1; i++) pixels[y * width + i] = i % step == 0 || y % step == 0 ? grid : desktop;
    }

    protected void DrawSprite(char c, int size, int color, int x, int y, int from, int to)
    {
        byte[] sprite = glyphs[size][c];
        if (sprite == null) return;
        int wide = SpriteWidth(size), high = pitch[size];
        x -= SpriteMargin(size);
        int x0 = Math.Max(from, x), x1 = Math.Min(to, x + wide);
        for (int row = Math.Max(0, -y); row < high && y + row < height; row++)
            for (int px = x0, s = row * wide + x0 - x, p = (y + row) * width + x0; px < x1; px++, s++, p++)
                if (sprite[s] != 0) pixels[p] = Mix(pixels[p], color, sprite[s]);
    }

    protected void DrawFrame(Window w)
    {
        bool main = w == windows[0];
        int bar = TitleHeight, right = Math.Min(width, w.X + w.Width) - line, box = Math.Max(3, letter[1] / 2);
        Fill(w.X, w.Y, w.Width, bar, title);
        int limit = right;
        if (w.Width > cell[1] * 14)
        {
            for (int i = 0; i < 3; i++) Outline(right - (i + 1) * box * 2, w.Y + (bar - box) / 2, box, box, ink[Dim], line);
            limit = right - 7 * box;
        }
        var name = new List<int>();
        Add(name, w.Title, main ? Good : Dim, 3);
        for (int i = 0; i < name.Count; i++)
        {
            char c = (char)(name[i] & 0xFFFF);
            Need(c, 1);
            int x = w.X + cell[1] + i * cell[1];
            if (x + cell[1] < limit) DrawSprite(c, 1, ink[name[i] >> 16], x, w.Y + line, w.X, limit);
        }
        Outline(w.X, w.Y, w.Width, w.Height, main ? active : border, line);
    }

    protected void DrawRow(Window w, int r)
    {
        int size = w.Size, y = w.Top + r * pitch[size], from = w.X + line, to = Math.Min(width, w.X + w.Width - line);
        int bottom = Math.Min(height, w.Y + w.Height - line);
        if (y + pitch[size] > bottom) return; // no room, only in tiny windows
        Fill(from, y, to - from, pitch[size], backs[w.Backs[r]]);
        for (int c = 0; c < w.Columns; c++)
        {
            int value = w.Cells[r * w.Columns + c], x = w.Left + c * cell[size];
            char letterOf = (char)(value & 0xFFFF);
            if (letterOf == 0 || letterOf == ' ') continue;
            int color = ink[value >> 16];
            if (letterOf >= Dots && letterOf < Dots + 256) { DrawDots(letterOf - Dots, x, y, cell[size], pitch[size], to, color); continue; }
            if (letterOf > ' ') { DrawSprite(letterOf, size, color, x, y, from, to); continue; }
            int high = pitch[size], wide = Math.Min(cell[size], to - x);
            if (letterOf == Block) Fill(x, y + high / 8, wide, high * 3 / 4, color);
            else if (letterOf == Ticked || letterOf == Unticked) DrawTick(letterOf == Ticked, x, y, high, to, color);
            else if (letterOf >= Bar) { int tall = Math.Max(1, high * (letterOf - Bar) / 8); Fill(x, y + high - tall, Math.Max(1, wide - Math.Max(1, cell[size] / 5)), tall, Mix(panel, color, 205)); }
            else Fill(x, y + high * 3 / 10, Math.Max(1, wide - Math.Max(1, cell[size] / 4)), Math.Max(1, high * 2 / 5), letterOf == Full ? color : Mix(panel, color, 110));
        }
    }

    protected void DrawDots(int bits, int x, int y, int wide, int high, int to, int color)
    {
        for (int i = 0; i < 8; i++)
        {
            if ((bits >> i & 1) == 0) continue;
            int x0 = x + i % 2 * wide / 2, x1 = Math.Min(to, x + (i % 2 + 1) * wide / 2), y0 = y + i / 2 * high / 4;
            Fill(x0, y0, x1 - x0, y + (i / 2 + 1) * high / 4 - y0, color);
        }
    }

    // A box to tick, wider than its cell.
    protected void DrawTick(bool ticked, int x, int y, int high, int to, int color)
    {
        int side = Math.Min(Math.Max(3, high * 7 / 10), to - x), top = y + (high - side) / 2;
        if (!ticked) { Outline(x, top, side, side, color, line); return; }
        Fill(x, top, side, side, color);
        for (int i = 0; i < side * 3 / 5; i++) // down a little and then up
        {
            int down = i < side / 5 ? i : 2 * (side / 5) - i;
            Fill(x + side / 5 + i, top + side / 2 + down, 1, Math.Max(1, side / 7), panel);
        }
    }

    protected void Draw(Window w)
    {
        var rows = new List<int>();
        for (int r = 0; r < w.Rows; r++)
        {
            bool same = w.Backs[r] == w.BacksDrawn[r];
            for (int i = r * w.Columns, end = i + w.Columns; same && i < end; i++) same = w.Cells[i] == w.Drawn[i];
            if (!same) rows.Add(r);
        }
        if (rows.Count > 4) Parallel.ForEach(rows, r => DrawRow(w, r));
        else foreach (int r in rows) DrawRow(w, r);
        Array.Copy(w.Cells, w.Drawn, w.Cells.Length);
        Array.Copy(w.Backs, w.BacksDrawn, w.Backs.Length);
    }

    // Opens from its center; returns true once it can be used.
    protected bool Unfold(Window w)
    {
        if (w.Age >= Opening) return true;
        if (w.Age++ < 0) return false;
        FillDesktop(w.X, w.Y, w.Width, w.Height);
        float left = 1 - w.Age / (float)Opening, open = 1 - left * left * left;
        int wide = Math.Max(1, (int)(w.Width * open)), high = Math.Max(1, (int)(w.Height * open)), x = w.X + (w.Width - wide) / 2, y = w.Y + (w.Height - high) / 2;
        Fill(x, y, wide, high, panel);
        Outline(x, y, wide, high, active, line);
        if (w.Age < Opening) return false;
        DrawFrame(w);
        return true;
    }

    // Moves the whole picture towards a color.
    protected void Fade(int color, int alpha)
    {
        Parallel.For(0, height, y => { for (int i = y * width, end = i + width; i < end; i++) pixels[i] = Mix(pixels[i], color, alpha); });
    }

    // True when everything has to be painted again because the colors have moved.
    protected bool Cycle()
    {
        if (settings.ColorMode != 1 || tick % CycleTicks != 0) return false;
        cycle = (cycle + CycleStep) % 360;
        SetColors();
        return true;
    }

    protected void Repaint(Window w) // the gaps between the windows wait for the next session
    {
        Fill(w.X, w.Y, w.Width, w.Height, panel);
        DrawFrame(w);
        Forget(w);
    }
}
