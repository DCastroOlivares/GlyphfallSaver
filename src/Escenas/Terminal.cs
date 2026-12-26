using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;

// The screen of an old terminal: text typed letter by letter on a curved tube, with scan lines, glow and a cursor that leaves a trail.
// The text is kept on a flat picture and only the parts of the glass that changed are drawn again from it.
public class Terminal : Scene
{
    class Item { public string Text; public float Rate; public int Wait; } // letters per tick (0 = at once), ticks of pause after it
    class Block { public int X, Y; public float Level; }

    const string Symbols = "{}[]()<>/\\|$%#@!?;:=+-*^_.,";
    const int Hues = 24, CycleStep = 3, CycleTicks = 8, Opening = 22, Closing = 14;
    const float Bend = 0.055f;

    readonly Random rnd;
    readonly Settings settings;
    readonly string face, characters;
    readonly string[] source;    // sessions of the logs, or paragraphs; null when random
    readonly bool curved, hues;
    readonly int letter, cell, pitch, rows, top, left, room, stride;
    readonly float unit, rate;   // size of the details compared with a 720 line picture; typing speed
    readonly byte[] core, glow, coreShown, glowShown; // the flat picture, without and with the cursor
    readonly byte[] shade;       // darkening of the glass towards the edges
    readonly byte[][] hue;       // color of each column of each row of text, only for the rainbow
    readonly float[] scan, band, glare, noise;
    readonly int[] shift, first, last; // sideways displacement of the flat rows; columns to draw again on each line of the screen
    readonly Color back, highlight;
    readonly Color[] rainbow = new Color[Hues];
    readonly byte[] blockCore, blockGlow;
    readonly int blockWidth, blockHeight, blockMargin;
    readonly List<Block> trail = new List<Block>();
    readonly Queue<Item> pending = new Queue<Item>();

    Item item;                   // the line being written
    byte[] lineCore, lineGlow;
    int[] ends;
    int lineWidth, lineHeight, lineMargin, shown, row, next, wait, tick, blink, phase, clock, tear, tearTop, flicker, bandAt, address;
    float typed, gain = 1, on, spread = 1, wide = 1, beam;
    Color tint;

    public Terminal(int width, int height, Settings s, int size, int seed) : base(width, height, Color.Black)
    {
        rnd = new Random(seed);
        settings = s;
        curved = s.Curved;
        hues = s.ColorMode == 2;
        back = s.Background;
        highlight = back.GetBrightness() > 0.6f ? Color.Black : Color.White;
        face = s.Face();
        characters = s.CharSet == 0 && s.TextMode != 0 ? Symbols : s.Characters();
        // Letters a third larger than the setting; in small windows they grow more slowly, so that a line still fits.
        float wanted = size * 4 / 3f, limit = Math.Max(8, width / 18f);
        letter = Math.Max(6, (int)Math.Round(wanted <= limit ? wanted : limit + (wanted - limit) * 0.3f));
        unit = height / 720f;
        rate = s.Speed / 5f;
        cell = Math.Max(2, Fonts.LetterEnds(face, "M", letter, s.Bold, s.Italic)[0]);
        pitch = Math.Max(letter, (int)Math.Round(letter * (1.55f - 0.055f * s.Density)));
        rows = Math.Max(1, (int)(height * 0.84f) / pitch);
        top = (height - rows * pitch) / 2;
        room = Math.Max(cell, (int)(width * (width < letter * 24 ? 0.86f : 0.74f)));
        left = (width - room) / 2;
        stride = width + 2; // a spare column and row, for the interpolation
        core = new byte[stride * (height + 2)];
        glow = new byte[core.Length];
        coreShown = new byte[core.Length];
        glowShown = new byte[core.Length];
        shift = new int[height + 2];
        band = new float[height + 2];
        first = new int[height];
        last = new int[height];
        for (int i = 0; i < Hues; i++) rainbow[i] = FromHue(i * 360 / Hues);
        tint = s.ColorMode == 0 ? s.Color : FromHue(s.ColorMode == 2 ? 140 : 0); // green glass for the rainbow
        if (hues)
        {
            hue = new byte[rows][];
            for (int i = 0; i < rows; i++) hue[i] = new byte[stride];
        }

        int period = Math.Max(2, (int)Math.Round(letter * 0.09f)), dark = Math.Max(1, period / 3);
        scan = new float[height + 2];
        for (int y = 0; y < scan.Length; y++) scan[y] = y % period >= period - dark ? (period == 2 ? 0.62f : 0.52f) : 1;
        noise = new float[1 << 16];
        for (int i = 0; i < noise.Length; i++) // sum of three, close to a normal distribution
            noise[i] = ((float)(rnd.NextDouble() + rnd.NextDouble() + rnd.NextDouble()) - 1.5f) * 0.017f;
        glare = new float[width];
        for (int x = 0; x < width; x++) glare[x] = (float)Math.Exp(-Math.Pow(((x + 0.5) * 2 / width - 1 - 0.45) / 0.55, 2)) * 0.10f;
        shade = new byte[width * height];
        Parallel.For(0, height, y =>
        {
            float v = (y + 0.5f) * 2 / height - 1;
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) * 2 / width - 1, r2 = u * u + v * v, light = Math.Min(1, 1.08f - 0.42f * r2);
                if (curved)
                {
                    float q = (1 + Bend * r2) / (1 + Bend * 0.55f);
                    float ex = Math.Max(0, Math.Abs(u) * q - 0.915f) / 0.07f, ey = Math.Max(0, Math.Abs(v) * q - 0.855f) / 0.12f;
                    light *= Math.Max(0, Math.Min(1, (1 - (float)Math.Sqrt(ex * ex + ey * ey)) * 10));
                }
                shade[y * width + x] = (byte)(255 * Math.Max(curved ? 0 : 0.2f, light));
            }
        });

        // The cursor and its glow.
        blockMargin = Math.Max(1, letter / 2);
        blockWidth = cell + 2 * blockMargin;
        blockHeight = letter * 72 / 100 + 2 * blockMargin;
        var block = new int[blockWidth * blockHeight];
        for (int y = blockMargin; y < blockHeight - blockMargin; y++)
            for (int x = blockMargin + (cell > 6 ? 1 : 0); x < blockWidth - blockMargin; x++) block[y * blockWidth + x] = 255;
        blockCore = Array.ConvertAll(block, v => (byte)v);
        Fonts.BlurAll(block, blockWidth, blockHeight, Math.Max(1, blockMargin / 2));
        blockGlow = Array.ConvertAll(block, v => (byte)(v * 7 / 10));

        source = s.TextMode == 5 ? Logs.Text.Substring(1).Split(new[] { "\n=" }, StringSplitOptions.None) : s.Paragraphs();
        if (source != null)
        {
            next = rnd.Next(source.Length);
            while (s.TextMode != 5 && next > 0 && !source[next].StartsWith(">")) next--; // start at a heading
        }
        SwitchOn();
    }

    // ---- What is written ----

    void SwitchOn()
    {
        Array.Clear(core, 0, core.Length);
        Array.Clear(glow, 0, glow.Length);
        Array.Clear(coreShown, 0, core.Length);
        Array.Clear(glowShown, 0, core.Length);
        trail.Clear();
        pending.Clear();
        item = null;
        lineCore = null;
        row = 0;
        phase = clock = 0;
        wait = 12;
        wide = spread = 1;
        address = rnd.Next(0x1000, 0xE000);
        if (settings.TextMode == 5) Session(source[next++ % source.Length]);
        else if (source == null) Dump(rows + rows / 2, false);
        else
        {
            for (int lines = 0, n = 0; n < source.Length && lines < rows * 3 / 2; n++)
            {
                string text = Reports.Fill(source[next++ % source.Length], rnd);
                if (settings.TextMode != 3 && settings.TextMode != 8) { Say(text, 1.3f, 6); lines += 1 + text.Length * cell / room; continue; }
                if (text.StartsWith(">")) { if (lines > 0) { Say("", 0, 3); lines++; } Say("> " + text.Substring(1), 0.55f, 14); }
                else Say(text, 1.6f, 5);
                lines++;
            }
            Say("", 0, 3);
        }
        Say("> ", 0.55f, 90);
    }

    void Session(string text)
    {
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = Reports.Fill(lines[i], rnd);
            int gap = line.IndexOf('|');
            if (line == "") Say("", 0, 3);
            else if (line == "~") Dump(Math.Max(3, rows * 6 / 10), true);
            else if (line[0] == '>') Say("> " + line.Substring(1), 0.55f, 14);
            else if (gap < 0) Say(line, i == 0 ? 1.5f : 1.3f, 6);
            else
            {
                string name = line.Substring(0, gap), value = line.Substring(gap + 1);
                int dots = Math.Min(38, room / cell - value.Length - 1) - name.Length - 2;
                Say(dots < 2 ? name + ": " + value : name + " " + new string('.', dots) + " " + value, 2.3f, 4);
            }
        }
    }

    // Addresses followed by bytes and symbols, as wide as the text area.
    void Dump(int count, bool bytes)
    {
        int columns = room / cell - 7, each = bytes ? Math.Max(1, Math.Min(32, (columns - 2) / 5)) : Math.Max(4, Math.Min(96, columns));
        for (int i = 0; i < count; i++, address += each)
        {
            var line = new StringBuilder();
            if (columns >= 8) line.AppendFormat("0x{0:X4}  ", address & 0xFFFF);
            if (bytes)
            {
                for (int n = 0; n < each; n++) line.AppendFormat("{0:X2} ", rnd.Next(256));
                line.Append(' ');
            }
            for (int n = bytes ? 2 * each : each; n > 0; n--) line.Append(characters[rnd.Next(characters.Length)]);
            pending.Enqueue(new Item { Text = Shown(line.ToString()), Rate = 7.7f, Wait = 1 });
        }
        if (bytes) Say("", 0, 3);
    }

    // The scripts have no letters of their own for everything; other fonts show the text as it is.
    string Shown(string text)
    {
        bool script = face == Fonts.Runes || face == Fonts.Artano || face == Fonts.Elvish;
        if (!script) return face == Fonts.Aurebesh ? text.ToUpperInvariant() : text;
        // Random letters of the script are already written in it.
        return settings.TextMode == 0 ? text : Write(face, text);
    }

    void Say(string text, float speed, int pause)
    {
        text = Shown(text);
        if (text.Trim() == "") { pending.Enqueue(new Item { Text = "", Wait = pause }); return; }
        var parts = Fonts.Wrap(face, text, letter, settings.Bold, settings.Italic, room);
        for (int i = 0; i < parts.Count; i++)
            pending.Enqueue(new Item { Text = parts[i] == ">" ? "> " : parts[i], Rate = speed, Wait = i == parts.Count - 1 ? pause : 0 });
    }

    // ---- The flat picture ----

    void StartLine()
    {
        if (item != null) row++;
        if (row >= rows) { Scroll(); row = rows - 1; }
        item = pending.Dequeue();
        typed = shown = 0;
        blink = 0;
        lineCore = null;
        ends = null;
        if (item.Text == "") { wait = item.Wait; return; }
        ends = Fonts.LetterEnds(face, item.Text, letter, settings.Bold, settings.Italic);
        lineMargin = letter;
        lineWidth = ends[ends.Length - 1] + 2 * lineMargin;
        lineHeight = letter + 2 * lineMargin;
        Fonts.BuildLine(face, item.Text, letter, settings.Bold, settings.Italic, lineWidth, lineHeight, lineMargin, out lineCore, out lineGlow);
        if (hues)
            for (int i = 0, x = Math.Max(0, left); i < ends.Length; i++)
            {
                byte value = (byte)rnd.Next(Hues);
                for (; x < Math.Min(stride, left + ends[i]); x++) hue[row][x] = value;
            }
    }

    void Scroll()
    {
        int moved = Math.Min(core.Length, pitch * stride), kept = core.Length - moved;
        foreach (var data in new[] { core, glow })
        {
            Array.Copy(data, moved, data, 0, kept);
            Array.Clear(data, kept, moved);
        }
        Array.Copy(core, coreShown, core.Length);
        Array.Copy(glow, glowShown, glow.Length);
        foreach (var block in trail) block.Y -= pitch;
        if (hues)
        {
            var oldest = hue[0];
            Array.Copy(hue, 1, hue, 0, rows - 1);
            Array.Clear(oldest, 0, oldest.Length);
            hue[rows - 1] = oldest;
        }
        MarkAll();
    }

    // Copies the columns of the line that have just been typed.
    void Reveal(int from, int to)
    {
        int x0 = left - lineMargin, y0 = top + row * pitch + pitch / 2 - lineHeight / 2;
        from = Math.Max(from, -x0);
        to = Math.Min(Math.Min(to, lineWidth), width - x0);
        if (from >= to) return;
        for (int y = Math.Max(0, -y0); y < Math.Min(lineHeight, height - y0); y++)
            for (int i = from, p = (y0 + y) * stride + x0 + from, q = y * lineWidth + from; i < to; i++, p++, q++)
            {
                core[p] = Math.Max(core[p], lineCore[q]);
                glow[p] = (byte)Math.Min(255, glow[p] + lineGlow[q]);
            }
        Restore(x0 + from, y0, x0 + to, y0 + lineHeight);
    }

    // Takes the cursor away from an area.
    void Restore(int x0, int y0, int x1, int y1)
    {
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(width, x1); y1 = Math.Min(height, y1);
        if (x0 >= x1 || y0 >= y1) return;
        for (int y = y0; y < y1; y++)
        {
            Array.Copy(core, y * stride + x0, coreShown, y * stride + x0, x1 - x0);
            Array.Copy(glow, y * stride + x0, glowShown, y * stride + x0, x1 - x0);
        }
        Mark(x0, y0, x1, y1);
    }

    void Stamp(Block block)
    {
        int level = (int)(block.Level * 256);
        for (int y = Math.Max(0, -block.Y); y < Math.Min(blockHeight, height - block.Y); y++)
            for (int x = Math.Max(0, -block.X); x < Math.Min(blockWidth, width - block.X); x++)
            {
                int p = (block.Y + y) * stride + block.X + x, q = y * blockWidth + x;
                coreShown[p] = (byte)Math.Max(coreShown[p], blockCore[q] * level >> 8);
                glowShown[p] = (byte)Math.Min(255, glowShown[p] + (blockGlow[q] * level >> 8));
            }
        Mark(block.X, block.Y, block.X + blockWidth, block.Y + blockHeight);
    }

    // ---- From the flat picture to the glass ----

    void MarkAll()
    {
        for (int y = 0; y < height; y++) { first[y] = 0; last[y] = width; }
    }

    // Marks what an area of the flat picture covers on the screen.
    void Mark(int x0, int y0, int x1, int y1)
    {
        int low = y0, high = y1, from = x0, to = x1;
        if (curved)
        {
            float minX = width, minY = height, maxX = 0, maxY = 0;
            for (int i = 0; i <= 4; i++)
                for (int side = 0; side < 4; side++)
                {
                    float fx = side == 0 ? x0 : side == 1 ? x1 : x0 + (x1 - x0) * i / 4f, fy = side == 2 ? y0 : side == 3 ? y1 : y0 + (y1 - y0) * i / 4f;
                    float su = fx * 2 / width - 1, sv = fy * 2 / height - 1, u = su, v = sv;
                    for (int n = 0; n < 6; n++)
                    {
                        float q = (1 + Bend * 0.55f) / (1 + Bend * (u * u + v * v));
                        u = su * q;
                        v = sv * q;
                    }
                    minX = Math.Min(minX, u); maxX = Math.Max(maxX, u);
                    minY = Math.Min(minY, v); maxY = Math.Max(maxY, v);
                    if (i == 0 && side == 0) { minX = maxX = u; minY = maxY = v; }
                }
            int extra = 3 + height / 300;
            from = (int)((minX + 1) * width / 2) - extra; to = (int)((maxX + 1) * width / 2) + extra;
            low = (int)((minY + 1) * height / 2) - extra; high = (int)((maxY + 1) * height / 2) + extra;
        }
        else { from -= 2; to += 2; low -= 2; high += 2; }
        from = Math.Max(0, from);
        to = Math.Min(width, to);
        for (int y = Math.Max(0, low); y < Math.Min(height, high); y++)
        {
            first[y] = Math.Min(first[y], from);
            last[y] = Math.Max(last[y], to);
        }
    }

    void Draw()
    {
        long area = 0;
        for (int y = 0; y < height; y++) area += Math.Max(0, last[y] - first[y]);
        if (area > 40000) Parallel.For(0, height, DrawRow);
        else for (int y = 0; y < height; y++) DrawRow(y);
        for (int y = 0; y < height; y++) { first[y] = width; last[y] = 0; }
    }

    void DrawRow(int y)
    {
        int from = first[y], to = last[y];
        if (from >= to) return;
        float halfX = width / 2f, halfY = height / 2f, v = (y + 0.5f) / halfY - 1;
        float level = 1 / (1 + Bend * 0.55f), bend = Bend * level;
        float glareY = (float)Math.Exp(-(v + 0.75f) * (v + 0.75f) * 4);
        float line = beam > 0 ? (float)Math.Exp(-Math.Pow((y - halfY) / ((2 + (phase == 0 ? Math.Max(0, on) * 300 : 0)) * unit), 2)) * beam : 0;
        float beamWidth = phase == 0 ? Math.Min(1, clock / 8f) : wide;
        bool scaled = wide < 1 || spread < 1;
        float backR = back.R, backG = back.G, backB = back.B, tintR = tint.R, tintG = tint.G, tintB = tint.B, hot = highlight.R;
        int grain = (int)((uint)(y * 7919 + tick * 104729) * 2654435761u >> 16);
        for (int x = from, p = y * width + from; x < to; x++, p++)
        {
            int dim = shade[p];
            if (dim == 0) { pixels[p] = unchecked((int)0xFF000000); continue; }
            float u = (x + 0.5f) / halfX - 1, r2 = u * u + v * v, fx = u, fy = v;
            if (curved) { float q = level + bend * r2; fx *= q; fy *= q; }
            bool outside = false;
            if (scaled) { fx /= wide; fy /= spread; outside = fx <= -1 || fx >= 1 || fy <= -1 || fy >= 1; }
            float c = 0, g = 0, rowLight = 1, bright = 0;
            int hueRow = 0, column = 0;
            if (!outside)
            {
                fx = (fx + 1) * halfX - 0.5f;
                fy = (fy + 1) * halfY - 0.5f;
                int iy = fy <= 0 ? 0 : (int)fy;
                if (iy >= height) iy = height - 1;
                float dy = fy - iy;
                if (dy < 0) dy = 0;
                fx += shift[iy];
                int ix = fx <= 0 ? 0 : (int)fx;
                if (ix >= width) ix = width - 1;
                float dx = fx - ix;
                if (dx < 0) dx = 0; else if (dx > 1) dx = 1;
                int at = iy * stride + ix;
                float s0 = scan[iy] * (1 - dy), s1 = scan[iy + 1] * dy;
                g = glowShown[at] * (1 / 255f);
                if (g > 0 || coreShown[at] > 0)
                    c = ((coreShown[at] * (1 - dx) + coreShown[at + 1] * dx) * s0 + (coreShown[at + stride] * (1 - dx) + coreShown[at + stride + 1] * dx) * s1) * (1 / 255f);
                rowLight = s0 + s1;
                bright = band[iy];
                column = ix;
                hueRow = (iy - top) / pitch;
            }
            if (line > 0 && Math.Abs(u) < beamWidth) c += line;
            float glass = ((0.098f - 0.043f * r2 + 0.05f * bright + glare[x] * glareY) * (0.65f + 0.35f * rowLight) + noise[grain + x & 0xFFFF]) * on * gain;
            float light = (c * (0.95f + 0.25f * bright) + g * 0.85f) * gain;
            if (glass < 0) glass = 0;
            if (light > 1) light = 1;
            float r = backR * on + (tintR - backR * on) * glass, gr = backG * on + (tintG - backG * on) * glass, b = backB * on + (tintB - backB * on) * glass;
            if (light > 0)
            {
                float tr = tintR, tg = tintG, tb = tintB;
                if (hues && hueRow >= 0 && hueRow < rows) { var t = rainbow[hue[hueRow][column]]; tr = t.R; tg = t.G; tb = t.B; }
                r += (tr - r) * light; gr += (tg - gr) * light; b += (tb - b) * light;
                float peak = c * dim / 255 - 0.55f;
                if (peak > 0)
                {
                    peak = Math.Min(0.4f, peak * 0.6f);
                    r += (hot - r) * peak; gr += (hot - gr) * peak; b += (hot - b) * peak;
                }
            }
            pixels[p] = unchecked((int)0xFF000000) | (int)r * dim / 255 << 16 | (int)gr * dim / 255 << 8 | (int)b * dim / 255;
        }
    }

    // ---- Each tick ----

    void MoveBand()
    {
        int reach = (int)(height * 0.09f) + 1, old = bandAt;
        bandAt = (int)((tick * 0.0055f % 1.35f - 0.15f) * height);
        for (int y = Math.Max(0, old - reach); y <= Math.Min(height - 1, old + reach); y++) band[y] = 0;
        for (int y = Math.Max(0, bandAt - reach); y <= Math.Min(height - 1, bandAt + reach); y++)
            band[y] = 0.5f + 0.5f * (float)Math.Cos((y - bandAt) * Math.PI / reach);
        Mark(0, old - reach, width, old + reach + 1);
        Mark(0, bandAt - reach, width, bandAt + reach + 1);
    }

    // Now and then a strip jumps sideways, or the whole picture flickers.
    void Disturb()
    {
        int size = Math.Max(2, (int)(70 * unit));
        if (tear > 0 || rnd.Next(85) == 0)
        {
            if (tear == 0) { tear = 5; tearTop = rnd.Next(Math.Max(1, height - size)); }
            tear--;
            int jump = tear == 0 ? 0 : (int)Math.Round((rnd.NextDouble() * 14 - 7) * unit);
            for (int y = tearTop; y < Math.Min(height, tearTop + size); y++) shift[y] = jump;
            Mark(0, tearTop, width, Math.Min(height, tearTop + size));
        }
        if (flicker > 0 || rnd.Next(110) == 0)
        {
            if (flicker == 0) flicker = 4 + rnd.Next(4);
            gain = --flicker == 0 ? 1 : 0.88f + 0.16f * (float)rnd.NextDouble();
            MarkAll();
        }
        for (int y = tick % 16; y < height; y += 16) { first[y] = 0; last[y] = width; } // keeps the grain alive
    }

    void Type()
    {
        foreach (var block in trail) Restore(block.X, block.Y, block.X + blockWidth, block.Y + blockHeight);
        bool typing = item != null && ends != null && shown < ends.Length;
        if (typing)
        {
            typed += item.Rate * rate * (item.Rate < 1 ? 0.6f + 0.8f * (float)rnd.NextDouble() : 1); // commands are typed by hand
            int until = Math.Min(ends.Length, (int)typed);
            if (until > shown)
            {
                Reveal(shown == 0 ? 0 : lineMargin + ends[shown - 1], until == ends.Length ? lineWidth : lineMargin + ends[until - 1]);
                shown = until;
            }
            if (shown == ends.Length) { wait = item.Wait; blink = 0; }
        }
        else if (wait > 0) wait--;
        else if (pending.Count > 0) StartLine();
        else { phase = 2; clock = 0; }

        for (int i = trail.Count - 1; i >= 0; i--)
            if ((trail[i].Level *= 0.62f) < 0.04f) trail.RemoveAt(i);
        if (typing || blink++ % 32 < 18)
        {
            int x = left + (ends == null || shown == 0 ? 0 : ends[shown - 1]) - blockMargin, y = top + Math.Min(row, rows - 1) * pitch + pitch / 2 - blockHeight / 2;
            trail.RemoveAll(b => b.X == x && b.Y == y);
            trail.Add(new Block { X = x, Y = y, Level = 1 });
        }
        foreach (var block in trail) Stamp(block);
    }

    public override void Step()
    {
        tick++;
        clock++;
        if (settings.ColorMode == 1 && tick % CycleTicks == 0)
        {
            tint = FromHue(tick / CycleTicks * CycleStep % 360);
            MarkAll();
        }
        if (tick % 2 == 0) MoveBand(); // it is so soft that half the ticks are enough
        beam = 0;
        if (phase == 0) // a bright line that opens into the picture
        {
            float open = Math.Max(0, Math.Min(1, (clock - 8) / 12f));
            on = Math.Max(0, Math.Min(1, (clock - 6) / 15f));
            beam = (1 - open) * (1 - open) * 1.2f;
            MarkAll();
            if (clock >= Opening) { on = 1; beam = 0; phase = 1; }
        }
        else if (phase == 1)
        {
            Disturb();
            Type();
        }
        else // and the picture that closes into the line
        {
            float t = clock / (float)Closing;
            spread = Math.Max(0.004f, 1 - t * 2.2f);
            wide = t < 0.5f ? 1 : Math.Max(0.001f, 1 - (t - 0.5f) * 2);
            on = Math.Max(0, 1 - t * 2);
            gain = clock <= Closing ? 1 + 0.6f * t : 0;
            beam = t > 0.3f && t < 1 ? 1.1f : 0;
            if (clock <= Closing + 1) MarkAll(); else { Array.Clear(first, 0, height); Array.Clear(last, 0, height); }
            if (clock > Closing + 24) { gain = 1; SwitchOn(); on = 0; }
        }
        Draw();
    }
}
