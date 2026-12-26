using System;
using System.Collections.Generic;
using System.Drawing;

// Lines of information projected in the air: typed letter by letter, with flicker, torn strips and a sweeping band.
// The screen is split into side-by-side panels and only the rows of each that changed are drawn again.
public class Hologram : Scene
{
    class Line
    {
        public int X, Y, Width, Height, Size;
        public byte[] Core, Glow;
        public int[] Ends;      // where each letter ends, from the left margin
        public byte[] Hue;      // per column, only for the rainbow
        public float Typed, Base = 1, Flicker = 1;
        public int Margin, FlickerTicks;
        public bool Done { get { return Typed >= Ends.Length; } }
    }

    class Panel
    {
        public int Left, Right;  // the panels cover the whole width between them
        public int TextLeft, TextRight, Letter;
        public bool Small;
        public readonly List<Line> Lines = new List<Line>();
        public readonly Queue<string> Pending = new Queue<string>(); // rest of a paragraph that did not fit in one line
        public Line[] Rows;      // the line on each row, if any
        public bool[] Dirty;
        public int[] Shift;      // sideways displacement of torn rows
        public int NextX, NextY, Source, Wait, Glitch;
        public float Light = 1;
        public bool Closing;
    }

    const int CycleStep = 3, CycleTicks = 8, Hues = 24;
    static readonly byte[] Bayer = MakeBayer();

    readonly Random rnd;
    readonly Settings settings;
    readonly string face, characters;
    readonly string[] source;    // paragraphs, null when random; ">" marks a heading
    readonly bool ambient;
    readonly float typing, pitch;
    readonly int scan, grid;
    readonly int[] across, down; // the glow of the backdrop is the product of both, 0..256
    readonly Color back, highlight;
    readonly Color[] rainbow = new Color[Hues], rainbowHot = new Color[Hues];
    readonly List<Panel> panels = new List<Panel>();
    readonly float[] sweep;      // light of the band on each row
    float sweepY;
    int sweepWait, refreshed, tick, gridShift;
    float breath = 1;
    Color tint, hot, deep;

    public Hologram(int width, int height, Settings s, int letter, int seed) : base(width, height, s.Background)
    {
        rnd = new Random(seed);
        settings = s;
        letter = Math.Max(5, letter);
        ambient = s.Effect == 3;
        back = s.Background;
        highlight = back.GetBrightness() > 0.6f ? Color.Black : Color.White;
        face = s.Face();
        characters = s.Characters();
        source = s.Paragraphs();
        typing = 0.15f + s.Speed * 0.12f;    // letters per tick
        pitch = 3.1f - s.Density * 0.11f;    // line spacing, in letters
        scan = Math.Max(2, (int)Math.Round(letter / 10.0));
        grid = Math.Max(24, Math.Max(width, height) / 20);
        for (int i = 0; i < Hues; i++)
        {
            rainbow[i] = FromHue(i * 360 / Hues);
            rainbowHot[i] = Blend(rainbow[i], highlight, 0.18f);
        }
        SetTint(s.ColorMode == 0 ? s.Color : FromHue(s.ColorMode == 2 ? 210 : 0)); // blue backdrop for the rainbow

        across = new int[width];
        down = new int[height];
        for (int x = 0; x < width; x++) across[x] = (int)(256 * Math.Exp(-5 * Math.Pow((x - width / 2.0) / width, 2)));
        for (int y = 0; y < height; y++) down[y] = (int)(256 * Math.Exp(-6 * Math.Pow((y - height / 2.0) / height, 2)));
        sweep = new float[height];
        sweepY = height * 0.1f;

        // A wide panel and a narrow one with smaller letters, repeated on wide screens.
        bool narrow = width < letter * 26;
        int groups = narrow ? 1 : Math.Max(1, (int)Math.Round(width / (letter * 56.0)));
        for (int g = 0; g < groups; g++)
        {
            int left = width * g / groups, right = width * (g + 1) / groups;
            bool side = !narrow && s.Density >= 4;
            int split = side ? left + (right - left) * 69 / 100 : right;
            AddPanel(left, split, letter, false);
            if (side) AddPanel(split, right, Math.Max(5, letter * 55 / 100), true);
        }
    }

    void AddPanel(int left, int right, int letter, bool small)
    {
        var p = new Panel
        {
            Left = left, Right = right, Letter = letter, Small = small,
            Rows = new Line[height], Dirty = new bool[height], Shift = new int[height]
        };
        int border = (right - left) / 14;
        p.TextLeft = left + border;
        p.TextRight = right - border;
        if (source != null) // start at a heading, a different one in each panel
        {
            p.Source = rnd.Next(source.Length);
            while (p.Source > 0 && !source[p.Source].StartsWith(">")) p.Source--;
        }
        for (int y = 0; y < height; y++) p.Dirty[y] = true;
        panels.Add(p);
        Restart(p);
        p.Wait = panels.Count == 1 ? 0 : rnd.Next(40);
    }

    // A new page starts somewhere else, so that no area stays lit for hours.
    void Restart(Panel p)
    {
        foreach (var line in p.Lines) Touch(p, line);
        p.Lines.Clear();
        Array.Clear(p.Rows, 0, height);
        p.Light = 1;
        p.Closing = false;
        p.NextX = p.TextLeft + rnd.Next(Math.Max(1, (p.TextRight - p.TextLeft) / 12));
        p.NextY = height / 40 + rnd.Next(Math.Max(1, (int)(p.Letter * pitch)));
        p.Wait = 10 + rnd.Next(20);
    }

    static void Touch(Panel p, Line line)
    {
        int end = Math.Min(p.Dirty.Length, line.Y + line.Height);
        for (int y = Math.Max(0, line.Y); y < end; y++) p.Dirty[y] = true;
    }

    // False when the panel is full.
    bool AddLine(Panel p)
    {
        bool heading = false;
        if (p.Pending.Count == 0)
        {
            string text = source == null ? RandomText(rnd, characters) : source[p.Source % source.Length];
            heading = source != null && text.StartsWith(">");
            if (heading && p.Lines.Count > 0) p.NextY += (int)(p.Letter * pitch * 0.6f);
            text = source == null ? text : Write(face, Reports.Fill(text.TrimStart('>'), rnd));
            if (text.Trim() == "") text = RandomText(rnd, characters); // nothing that can be transcribed
            int letterSize = heading ? p.Letter * 13 / 10 : p.Letter;
            if (p.NextY + letterSize * pitch > height && p.Lines.Count > 0) return false;
            foreach (string part in Fonts.Wrap(face, text, letterSize, settings.Bold, settings.Italic, Math.Max(letterSize, p.TextRight - p.NextX))) p.Pending.Enqueue(part);
            p.Source++;
        }
        else if (p.NextY + p.Letter * pitch > height && p.Lines.Count > 0) return false;

        int size = heading ? p.Letter * 13 / 10 : p.Letter;
        string shown = p.Pending.Dequeue();
        var line = new Line { Size = size, Height = Math.Max(4, (int)(size * pitch)) };
        line.Ends = Fonts.LetterEnds(face, shown, size, settings.Bold, settings.Italic);
        line.Margin = Math.Max(2, (int)(size * (pitch - 1) / 2));
        line.Width = line.Ends[line.Ends.Length - 1] + 2 * line.Margin;
        line.X = p.NextX - line.Margin;
        line.Y = p.NextY;
        line.Base = heading ? 1 : 0.65f + 0.35f * (float)rnd.NextDouble();
        if (p.Small) line.Base *= 0.8f;
        Fonts.BuildLine(face, shown, size, settings.Bold, settings.Italic, line.Width, line.Height, line.Margin, out line.Core, out line.Glow);
        if (settings.ColorMode == 2)
        {
            line.Hue = new byte[line.Width];
            int from = 0;
            for (int i = 0; i < line.Ends.Length; i++)
            {
                byte hue = (byte)rnd.Next(Hues);
                int to = i == line.Ends.Length - 1 ? line.Width : line.Ends[i] + line.Margin;
                for (; from < to; from++) line.Hue[from] = hue;
            }
        }
        p.Lines.Add(line);
        for (int y = Math.Max(0, line.Y); y < Math.Min(height, line.Y + line.Height); y++) p.Rows[y] = line;
        p.NextY += line.Height;
        return true;
    }

    void SetTint(Color value)
    {
        tint = value;
        hot = Blend(value, highlight, 0.18f);
        int gray = Math.Min(value.R, Math.Min(value.G, value.B)) * 9 / 10;
        deep = Color.FromArgb(value.R - gray, value.G - gray, value.B - gray); // the backdrop keeps only the pure hue
    }

    void Update(Panel p)
    {
        if (p.Closing)
        {
            p.Light -= 0.07f;
            foreach (var line in p.Lines) Touch(p, line);
            if (p.Light <= 0) Restart(p);
        }
        else if (p.Lines.Count > 0 && !p.Lines[p.Lines.Count - 1].Done)
        {
            var line = p.Lines[p.Lines.Count - 1];
            line.Typed += typing * (p.Small ? 1.6f : 1);
            Touch(p, line);
            if (line.Done) p.Wait = 2 + rnd.Next(10);
        }
        else if (p.Wait > 0) p.Wait--;
        else if (p.NextY < 0) p.Closing = true; // the full page has been shown long enough
        else if (!AddLine(p))
        {
            p.NextY = -1;
            p.Wait = 120 + rnd.Next(150);
        }

        foreach (var line in p.Lines)
        {
            if (line.FlickerTicks == 0 && rnd.Next(260) == 0) line.FlickerTicks = 3 + rnd.Next(8);
            if (line.FlickerTicks == 0) continue;
            line.FlickerTicks--;
            line.Flicker = line.FlickerTicks == 0 ? 1 : 0.35f + 0.65f * (float)rnd.NextDouble();
            Touch(p, line);
        }

        // Interference: some strips jump sideways for a moment.
        if (p.Glitch == 0 && rnd.Next(110) == 0) p.Glitch = 4 + rnd.Next(9);
        if (p.Glitch > 0 && --p.Glitch % 2 == 0)
        {
            for (int y = 0; y < height; y++)
                if (p.Shift[y] != 0) { p.Shift[y] = 0; p.Dirty[y] = true; }
            for (int n = p.Glitch > 0 ? 3 + rnd.Next(4) : 0; n > 0; n--)
            {
                int top = rnd.Next(height), size = 1 + rnd.Next(Math.Max(1, p.Letter * 2 / 3));
                if (p.Lines.Count > 0 && n > 1) // mostly over the text, where it shows
                {
                    var line = p.Lines[rnd.Next(p.Lines.Count)];
                    top = Math.Max(0, Math.Min(height - 1, line.Y + line.Height / 2 - line.Size / 2 + rnd.Next(line.Size)));
                }
                int shift = (rnd.Next(2) * 2 - 1) * (1 + rnd.Next(Math.Max(1, p.Letter)));
                for (int y = top; y < Math.Min(height, top + size); y++) { p.Shift[y] = shift; p.Dirty[y] = true; }
            }
        }
    }

    void MoveSweep()
    {
        float spread = height * 0.018f;
        int reach = (int)(spread * 3) + 1;
        Action<bool> band = lit =>
        {
            for (int y = Math.Max(0, (int)sweepY - reach); y <= Math.Min(height - 1, (int)sweepY + reach); y++)
            {
                sweep[y] = lit ? (float)Math.Exp(-(y - sweepY) * (y - sweepY) / (spread * spread)) : 0;
                foreach (var p in panels) p.Dirty[y] = true;
            }
        };
        if (sweepWait > 0) { sweepWait--; return; }
        band(false);
        sweepY += height * (0.002f + settings.Speed * 0.0008f);
        if (sweepY > height + reach)
        {
            sweepY = -reach;
            sweepWait = 45 + rnd.Next(120);
        }
        else band(true);
    }

    public override void Step()
    {
        tick++;
        if (settings.ColorMode == 1 && tick % CycleTicks == 0)
        {
            SetTint(FromHue(tick / CycleTicks * CycleStep % 360));
            foreach (var p in panels) foreach (var line in p.Lines) Touch(p, line);
        }
        MoveSweep();
        foreach (var p in panels) Update(p);

        // The backdrop breathes and its grid drifts so slowly that a few rows per tick are enough.
        if (ambient || settings.ColorMode == 1)
        {
            if (refreshed >= height)
            {
                refreshed = 0;
                breath = 1 + 0.2f * (float)Math.Sin(tick * 0.02);
                gridShift = tick / 40;
            }
            int until = Math.Min(height, refreshed + Math.Max(1, height / 24));
            for (; refreshed < until; refreshed++) foreach (var p in panels) p.Dirty[refreshed] = true;
        }

        foreach (var p in panels)
            for (int y = 0; y < height; y++)
                if (p.Dirty[y])
                {
                    p.Dirty[y] = false;
                    DrawBackdrop(p, y);
                    if (p.Rows[y] != null) DrawText(p, p.Rows[y], y);
                }
    }

    void DrawBackdrop(Panel p, int y)
    {
        // Strength of the light over the background color, in 1/65536.
        int glow = ambient ? (int)(down[y] * 0.26f * breath) : 0;
        int flat = (int)(sweep[y] * (ambient ? 9000 : 5000));
        if (p.Shift[y] != 0) flat += rnd.Next(5000); // static
        if (ambient && (y + gridShift) % grid == 0) flat += down[y] * 10;
        bool dim = ambient && y % scan == 0;
        int line = ambient ? down[y] * 10 : 0;
        int r0 = back.R << 8, g0 = back.G << 8, b0 = back.B << 8;
        int dr = deep.R - back.R, dg = deep.G - back.G, db = deep.B - back.B;
        int row = y * width, dither = (y & 7) * 8, next = grid - 1 - (p.Left + gridShift) % grid;
        for (int x = p.Left; x < p.Right; x++)
        {
            int k = glow * across[x] + flat;
            if (next-- == 0) { k += line * across[x] >> 8; next = grid - 1; }
            if (dim) k = k * 7 / 8;
            int d = Bayer[dither + (x & 7)]; // hides the steps of a dark gradient
            pixels[row + x] = unchecked((int)0xFF000000) | (r0 + (dr * k >> 8) + d >> 8) << 16
                | (g0 + (dg * k >> 8) + d >> 8) << 8 | b0 + (db * k >> 8) + d >> 8;
        }
    }

    void DrawText(Panel p, Line line, int y)
    {
        float light = Math.Min(1, line.Base * line.Flicker * (1 + 0.5f * sweep[y])) * p.Light;
        int glowGain = (int)(light * 256), coreGain = (int)(light * (y % scan == 0 ? 0.6f : 1) * 256);
        int typed = Math.Min(line.Ends.Length, (int)line.Typed);
        int edge = line.Done ? line.Width : line.Margin + (typed == 0 ? 0 : line.Ends[typed - 1]);
        int source = (y - line.Y) * line.Width, target = y * width + line.X + p.Shift[y];
        int from = Math.Max(0, p.Left - line.X - p.Shift[y]), to = Math.Min(edge, p.Right - line.X - p.Shift[y]);
        Color t = tint, h = hot;
        for (int i = from; i < to; i++)
        {
            int glow = line.Glow[source + i];
            if (glow == 0) continue;
            glow = glow * glowGain >> 8;
            int core = line.Core[source + i] * coreGain >> 8;
            if (line.Hue != null) { t = rainbow[line.Hue[i]]; h = rainbowHot[line.Hue[i]]; }
            int old = pixels[target + i];
            int r = old >> 16 & 255, g = old >> 8 & 255, b = old & 255;
            r += (t.R - r) * glow / 255; g += (t.G - g) * glow / 255; b += (t.B - b) * glow / 255;
            r += (h.R - r) * core / 255; g += (h.G - g) * core / 255; b += (h.B - b) * core / 255;
            pixels[target + i] = unchecked((int)0xFF000000) | r << 16 | g << 8 | b;
        }

        // The block that writes.
        int middle = line.Y + line.Height / 2;
        if (line.Done || Math.Abs(y - middle) > line.Size * 2 / 5) return;
        int first = Math.Max(p.Left, line.X + edge + line.Size / 10), last = Math.Min(p.Right, first + line.Size / 2);
        for (int x = first; x < last; x++) pixels[y * width + x] = Blend(back, hot, 0.8f * light).ToArgb();
    }

    // Ordered pattern of 0..252 in steps of 4.
    static byte[] MakeBayer()
    {
        var pattern = new byte[64];
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int value = 0;
                for (int bit = 0; bit < 3; bit++)
                    value = value << 2 | ((x ^ y) >> bit & 1) << 1 | (y >> bit & 1);
                pattern[y * 8 + x] = (byte)(value * 4);
            }
        return pattern;
    }
}
