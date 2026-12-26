using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;

// Text that climbs away over a field of stars, on a plane seen in perspective.
// Every line is drawn once, flat, and kept as sums of its rows: any stretch of it, however far, is averaged at the same cost.
public class Crawl : Scene
{
    class Line
    {
        public double Top;        // on the page
        public int Height, First, Last; // rows with something in them
        public ushort[] Sums;     // for each column, the sum of the rows above
        public byte[] Hue;        // for each column, only for the rainbow
    }

    const int Hues = 36;
    readonly Settings settings;
    readonly Random rnd;
    readonly string face, characters;
    readonly string[] source;     // null: endless chronicles, or random letters
    readonly List<Line> lines = new List<Line>();
    readonly Queue<string> pending = new Queue<string>();
    readonly Queue<Action> drawing = new Queue<Action>(); // lines already placed, one for each frame
    readonly int[] sky;
    readonly bool[] written;      // rows with text in the last frame
    readonly int[] starAt, starColor;
    readonly float[] starPhase, starPace;
    readonly int dot;             // size of a star

    readonly int wide, em;        // the page, in its own pixels
    readonly int shift;           // so that the sums fit in 16 bits
    readonly double scale;        // pixels of the page in one of the screen, at the bottom edge
    readonly double horizon, depth, pace;
    readonly int bands = Math.Max(1, Math.Min(4, Environment.ProcessorCount));
    readonly float[][] columns;
    double scroll, bottom;        // the point of the page at the bottom edge, and where the next line goes
    int tick, next;

    public Crawl(int width, int height, Settings s, int seed) : base(width, height, s.Background)
    {
        settings = s;
        rnd = new Random(seed);
        face = s.Face();
        characters = s.Characters();
        source = Source();
        next = source == null ? 0 : rnd.Next(source.Length);
        while (source != null && next > 0 && !source[next].StartsWith(">")) next--; // start at a heading

        bool tall = height > width;
        double column = Math.Max(1, width * (tall ? 0.9 : 0.8));
        wide = (int)Math.Max(1, Math.Min(2000, column));
        scale = wide / column;
        em = Math.Max(3, (int)(width * scale * (tall ? 0.06 : 0.04) * s.Size / 30 * Fit()));
        while (255L * RowHeight(em * 8 / 5) >> shift > 65535) shift++;

        // The more it leans, the lower the horizon and the shorter the letters.
        horizon = height * (0.06 + (s.Tilt - 5) * 0.06);
        depth = (height - horizon) / (1.47 - 0.04 * s.Tilt) * scale;
        pace = height * 0.0034 * (0.2 + 0.16 * s.Speed) * scale;
        scroll = em * 5;

        sky = new int[width * height];
        written = new bool[height];
        columns = new float[bands][];
        for (int i = 0; i < bands; i++) columns[i] = new float[wide + 1];
        PaintSky();
        dot = Math.Max(1, (int)Math.Round(Math.Min(width, height) / 720.0));
        double unit = Math.Max(0.6, Math.Min(width, height) / 720.0);
        int stars = (int)(width / unit * height / unit / 1772 * (s.Density - 1) / 4);
        starAt = new int[stars];
        starColor = new int[stars];
        starPhase = new float[stars];
        starPace = new float[stars];
        for (int i = 0; i < stars; i++)
        {
            starAt[i] = rnd.Next(sky.Length);
            float light = 0.14f + 0.8f * (float)Math.Pow(rnd.NextDouble(), 3.2);
            int kind = rnd.Next(3);
            Color c = kind == 0 ? Color.White : kind == 1 ? Color.FromArgb(205, 220, 255) : Color.FromArgb(255, 232, 205);
            starColor[i] = Color.FromArgb((int)(255 * light), c).ToArgb();
            starPhase[i] = (float)(rnd.NextDouble() * 6.28);
            starPace[i] = (float)(0.4 + rnd.NextDouble() * 1.6);
        }
        starBack = new int[stars];
        for (int i = 0; i < stars; i++) starBack[i] = sky[starAt[i]];
        for (int i = 0; i < stars; i++) Twinkle(i);
        Array.Copy(sky, pixels, sky.Length);
    }

    readonly int[] starBack;      // what is behind each star

    // ---- The sky ----

    void PaintSky()
    {
        Color back = settings.Background;
        if (!settings.Nebula)
        {
            for (int i = 0; i < sky.Length; i++) sky[i] = back.ToArgb();
            return;
        }
        // Clouds in a slanted band, with the tint of the background; worked out on a coarse grid.
        int most = Math.Max(back.R, Math.Max(back.G, back.B));
        float[] tint = most == 0 ? new[] { 34f, 34f, 48f } : new[] { 14 + back.R * 48f / most, 14 + back.G * 48f / most, 14 + back.B * 48f / most };
        const int Step = 8;
        int across = width / Step + 2, down = height / Step + 2;
        var cloud = new float[across * down];
        for (int octave = 0; octave < 3; octave++)
        {
            int cells = new[] { 6, 12, 28 }[octave];
            int wideCells = Math.Max(1, Math.Min(4 * cells, (int)Math.Round((double)cells * width / height))); // round clouds on any screen
            float weight = new[] { 0.5f, 0.3f, 0.2f }[octave];
            var noise = new float[(cells + 2) * (wideCells + 2)];
            for (int i = 0; i < noise.Length; i++) noise[i] = (float)rnd.NextDouble();
            int stride = wideCells + 2;
            for (int y = 0; y < down; y++)
                for (int x = 0; x < across; x++)
                {
                    float u = Math.Min(wideCells, x * Step * (float)wideCells / width), v = Math.Min(cells, y * Step * (float)cells / height);
                    int c = (int)u, r = (int)v;
                    u -= c; v -= r;
                    u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
                    float top = noise[r * stride + c] * (1 - u) + noise[r * stride + c + 1] * u, low = noise[(r + 1) * stride + c] * (1 - u) + noise[(r + 1) * stride + c + 1] * u;
                    cloud[y * across + x] += weight * (top * (1 - v) + low * v);
                }
        }
        for (int y = 0; y < down; y++)
            for (int x = 0; x < across; x++)
            {
                double away = (y * Step - height * 0.62 + (x * Step - width / 2.0) * 0.42 * height * 16 / 9 / Math.Max(1, width)) / (height * 0.29);
                cloud[y * across + x] = Math.Max(0, Math.Min(1, (cloud[y * across + x] - 0.42f) * 2.2f)) * (float)Math.Exp(-away * away);
            }
        int grain = rnd.Next() | 1;
        for (int y = 0; y < height; y++)
        {
            int r = y / Step;
            float v = y % Step / (float)Step;
            for (int x = 0; x < width; x++)
            {
                int c = x / Step, at = r * across + c;
                float u = x % Step / (float)Step;
                float light = (cloud[at] * (1 - u) + cloud[at + 1] * u) * (1 - v) + (cloud[at + across] * (1 - u) + cloud[at + across + 1] * u) * v;
                grain = grain * 1103515245 + 12345;
                float dust = (grain >> 16 & 255) / 255f; // hides the steps between such dark tones
                sky[y * width + x] = -16777216 | Math.Min(255, (int)(back.R + light * tint[0] + dust)) << 16
                    | Math.Min(255, (int)(back.G + light * tint[1] + dust)) << 8 | Math.Min(255, (int)(back.B + light * tint[2] + dust));
            }
        }
    }

    void Twinkle(int i)
    {
        int x = starAt[i] % width, y = starAt[i] / width, strong = (int)((starColor[i] >> 24 & 255) * (0.78 + 0.22 * Math.Sin(tick / 30.0 * starPace[i] + starPhase[i])));
        int color = Mix(starBack[i], starColor[i], strong);
        for (int r = y; r < Math.Min(height, y + dot); r++)
            for (int c = x; c < Math.Min(width, x + dot); c++) sky[r * width + c] = pixels[r * width + c] = color;
    }

    static int Mix(int back, int front, int amount) // 0..255
    {
        int rest = 255 - amount;
        return -16777216 | ((back >> 16 & 255) * rest + (front >> 16 & 255) * amount) / 255 << 16
            | ((back >> 8 & 255) * rest + (front >> 8 & 255) * amount) / 255 << 8 | ((back & 255) * rest + (front & 255) * amount) / 255;
    }

    // ---- The text ----

    string[] Source()
    {
        if (settings.TextMode == 9 || settings.TextMode == 0) return null;
        string[] all = settings.TextMode == 6 ? new[] { settings.SourceText() } : settings.Paragraphs();
        if (all == null) return null;
        var parts = new List<string>();
        foreach (string text in all)
        {
            string rest = text.Trim();
            while (rest.Length > 330) // long ones, cut after a sentence
            {
                int end = rest.IndexOf(". ", 200);
                if (end < 0 || end > 500) end = rest.IndexOf(' ', 300);
                if (end < 0) break;
                parts.Add(rest.Substring(0, end + 1).Trim());
                rest = rest.Substring(end + 1).Trim();
            }
            if (rest != "" && rest != ">") parts.Add(rest);
        }
        return parts.Count == 0 ? null : parts.ToArray();
    }

    // Letters of very different widths take up about the same room.
    double Fit()
    {
        string sample = Shown("the quick brown fox jumps over the lazy dog").Replace(" ", "");
        if (sample == "") return 1;
        double average = Fonts.LetterEnds(face, sample, 100, settings.Bold, settings.Italic)[sample.Length - 1] / 100.0 / sample.Length;
        return Math.Max(0.5, Math.Min(1.2, 0.49 / Math.Max(0.1, average)));
    }

    string Shown(string text)
    {
        if (settings.TextMode == 0) return text;
        if (face == Fonts.Aurebesh)
        {
            var plain = new StringBuilder();
            foreach (char c in text.Normalize(NormalizationForm.FormD)) if (c >= ' ' && c < 127) plain.Append(char.ToUpperInvariant(c));
            return plain.ToString();
        }
        return face == Fonts.Runes || face == Fonts.Elvish || face == Fonts.Artano ? Write(face, text) : text;
    }

    void Refill()
    {
        if (settings.TextMode == 0)
        {
            string text = RandomText(rnd, characters);
            while (text.Length < 130) text += " " + RandomText(rnd, characters);
            pending.Enqueue(text);
        }
        else if (source == null) foreach (string part in Chronicles.Make(rnd)) pending.Enqueue(part);
        else
        {
            string text = source[next++ % source.Length];
            pending.Enqueue(settings.TextMode == 3 || settings.TextMode == 5 ? Reports.Fill(text, rnd) : text);
        }
    }

    static int RowHeight(int size) { return size * 2; }

    void AddParagraph(string text)
    {
        bool title = text.StartsWith(">") && settings.TextMode != 0;
        string[] words = Shown(title ? text.Substring(1) : text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return;
        double step = em * 1.275;
        if (title)
        {
            bottom += bottom == 0 ? 0 : step * 2.3;
            string whole = string.Join(" ", words);
            int size = em * 8 / 5, length = Measure(whole, size);
            if (length > wide) { size = Math.Max(3, (int)((long)size * wide / length)); length = Measure(whole, size); }
            AddLine(new[] { whole }, new[] { Math.Max(0, (wide - length) / 2) }, size, size * 0.35);
            bottom += step * 2;
            return;
        }

        // Words that do not fit in a whole line are cut.
        var list = new List<string>();
        foreach (string word in words)
        {
            string rest = word;
            while (rest.Length > 1 && Measure(rest, em) > wide)
            {
                int fits = rest.Length - 1;
                while (fits > 1 && Measure(rest.Substring(0, fits), em) > wide) fits--;
                list.Add(rest.Substring(0, fits));
                rest = rest.Substring(fits);
            }
            list.Add(rest);
        }
        int count = list.Count, space = Math.Max(1, em * 3 / 10);
        var lengths = new int[count];
        for (int i = 0; i < count; i++) lengths[i] = Measure(list[i], em);

        // Of all the ways to cut the lines, the one with the most even gaps.
        var cost = new double[count + 1];
        var cut = new int[count + 1];
        for (int i = count - 1; i >= 0; i--)
        {
            cost[i] = double.MaxValue;
            int used = -space;
            for (int j = i; j < count; j++)
            {
                used += lengths[j] + space;
                if (used > wide && j > i) break;
                double loose = j == count - 1 ? 0 : (wide - used) / (double)space / Math.Max(1, j - i);
                if (j == count - 1 && j == i && count > 2) loose = 1.5; // a single word at the end
                double total = loose * loose * loose + (j == i && j < count - 1 ? 50 : 0) + cost[j + 1];
                if (total < cost[i]) { cost[i] = total; cut[i] = j + 1; }
            }
        }
        int rows = 0;
        for (int from = 0; from < count; from = cut[from], rows++)
        {
            int to = cut[from], used = 0;
            for (int i = from; i < to; i++) used += lengths[i];
            double gap = to == count || to - from == 1 ? space : Math.Min(space * 4.0, (wide - used) / (double)(to - from - 1)), x = 0;
            var places = new int[to - from];
            for (int i = from; i < to; i++) { places[i - from] = (int)x; x += lengths[i] + gap; }
            AddLine(list.GetRange(from, to - from).ToArray(), places, em, 0);
            bottom += step;
        }
        bottom += step * (rows > 1 ? 0.75 : 0.15); // short lines, like the ones of a log, go together
    }

    int Measure(string text, int size) { return Fonts.LetterEnds(face, text, size, settings.Bold, settings.Italic)[text.Length - 1]; }

    void AddLine(string[] words, int[] places, int size, double lower)
    {
        double top = bottom + lower;
        drawing.Enqueue(() => DrawLine(words, places, size, top));
    }

    void DrawLine(string[] words, int[] places, int size, double top)
    {
        int rows = RowHeight(size), margin = Math.Max(2, size / 3);
        var flat = new int[wide * rows];
        var line = new Line { Top = top - rows / 2 + em / 2, Height = rows, First = rows };
        if (settings.ColorMode == 2) line.Hue = new byte[wide];
        int letter = rnd.Next(Hues);
        for (int w = 0; w < words.Length; w++)
        {
            int[] ends = Fonts.LetterEnds(face, words[w], size, settings.Bold, settings.Italic);
            int length = ends[ends.Length - 1] + 2 * margin;
            int[] drawn = Fonts.Raster(face, words[w], size, settings.Bold, settings.Italic, length, rows, margin);
            for (int y = 0; y < rows; y++)
                for (int x = Math.Max(0, margin - places[w]); x < length; x++)
                {
                    int to = places[w] - margin + x;
                    if (to >= wide) break;
                    if (drawn[y * length + x] > flat[y * wide + to]) flat[y * wide + to] = drawn[y * length + x];
                }
            if (line.Hue == null) continue;
            for (int i = 0, x = places[w]; i < ends.Length; i++, letter++)
                for (; x < Math.Min(wide, places[w] + ends[i] + size / 3); x++) line.Hue[x] = (byte)(letter % Hues);
        }
        var glow = (int[])flat.Clone();
        Fonts.BlurAll(glow, wide, rows, Math.Max(1, size / 12));
        line.Sums = new ushort[wide * (rows + 1)];
        for (int x = 0; x < wide; x++)
        {
            int sum = 0;
            for (int y = 0; y < rows; y++)
            {
                int at = y * wide + x, value = Math.Min(255, flat[at] + glow[at] * (255 - flat[at]) / 900);
                if (value > 0) { line.First = Math.Min(line.First, y); line.Last = Math.Max(line.Last, y + 1); }
                sum += value;
                line.Sums[at + wide] = (ushort)(sum >> shift);
            }
        }
        lines.Add(line);
    }

    // ---- Every frame ----

    public override void Step()
    {
        tick++;
        for (int i = tick % 3; i < starAt.Length; i += 3) Twinkle(i);
        scroll += pace;
        for (int guard = 0; bottom < scroll + em * 5 && guard < 40; guard++)
        {
            if (pending.Count == 0) Refill();
            AddParagraph(pending.Dequeue());
        }
        do if (drawing.Count > 0) drawing.Dequeue()(); while (tick == 1 && drawing.Count > 0);
        double farthest = scroll - ((height - horizon) / (height * 0.11) - 1) * depth;
        while (lines.Count > 0 && lines[0].Top + lines[0].Height < farthest) lines.RemoveAt(0);

        var colors = new int[settings.ColorMode == 2 ? Hues : 1];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = (settings.ColorMode == 0 ? settings.Color : FromHue(settings.ColorMode == 1 ? tick / 2 % 360 : i * 360 / Hues)).ToArgb();
        if (bands == 1 || width * height < 200000) for (int i = 0; i < bands; i++) DrawRows(i, colors);
        else Parallel.For(0, bands, i => DrawRows(i, colors));
        // Kept small, so that the numbers do not lose precision after days.
        if (scroll > 1e6 && drawing.Count == 0) { scroll -= 1e6; bottom -= 1e6; foreach (var line in lines) line.Top -= 1e6; }
    }

    // One of every few rows, so that several processors share the work.
    void DrawRows(int band, int[] colors)
    {
        float[] sum = columns[band];
        for (int y = Math.Max(0, (int)(horizon + height * 0.11)) / bands * bands + band; y < height; y += bands)
        {
            double above = y - horizon;
            double fade = Math.Min(1, (above - height * 0.11) / (height * 0.22));
            if (fade <= 0) continue;
            double far = (height - horizon) / (above + 0.5); // 1 at the bottom edge
            double high = (height - horizon) / Math.Max(0.01, above), low = (height - horizon) / (above + 1);
            double v0 = scroll - (high - 1) * depth, v1 = scroll - (low - 1) * depth;
            if (v1 - v0 < 1) { double middle = (v0 + v1) / 2; v0 = middle - 0.5; v1 = middle + 0.5; }

            Line hue = null;
            bool any = false;
            foreach (var line in lines)
            {
                double from = Math.Max(line.First, v0 - line.Top), to = Math.Min(line.Last, v1 - line.Top);
                if (to <= from) continue;
                if (!any) Array.Clear(sum, 0, sum.Length);
                any = true;
                if (hue == null || Math.Abs(line.Top + line.Height / 2 - v0) < Math.Abs(hue.Top + hue.Height / 2 - v0)) hue = line;
                AddRow(line, from, to, (float)((1 << shift) / (v1 - v0)), sum);
            }
            if (!any && !written[y]) continue;
            written[y] = any;

            double step = far * scale, half = wide / 2.0 / step + 1;
            int left = Math.Max(0, (int)(width / 2.0 - half)), right = Math.Min(width, (int)(width / 2.0 + half) + 1), row = y * width;
            if (left >= right) continue;
            Array.Copy(sky, row + left, pixels, row + left, right - left);
            if (!any) continue;
            float total = 0;
            for (int x = 0; x < wide; x++) { float value = sum[x]; sum[x] = total; total += value; }
            sum[wide] = total;
            double box = Math.Max(1, step), start = (left + 0.5 - width / 2.0) * step + wide / 2.0 - box / 2;
            float amount = (float)(Math.Pow(fade, 0.9) / box);
            for (int x = left; x < right; x++, start += step)
            {
                float value = At(sum, start + box) - At(sum, start);
                int strong = (int)(value * amount + 0.5f);
                if (strong <= 0) continue;
                int color = colors.Length == 1 ? colors[0] : colors[hue.Hue[Math.Max(0, Math.Min(wide - 1, (int)(start + box / 2)))]];
                pixels[row + x] = Mix(pixels[row + x], color, Math.Min(255, strong));
            }
        }
    }

    // The part of a line between two heights, column by column.
    void AddRow(Line line, double from, double to, float unit, float[] sum)
    {
        int a = (int)from, b = Math.Min(line.Height - 1, (int)to);
        float fa = (float)(from - a), fb = (float)(to - b);
        ushort[] sums = line.Sums;
        int a0 = a * wide, a1 = Math.Min(line.Height, a + 1) * wide, b0 = b * wide, b1 = (b + 1) * wide;
        for (int x = 0; x < wide; x++)
        {
            float top = sums[a0 + x] + (sums[a1 + x] - sums[a0 + x]) * fa, low = sums[b0 + x] + (sums[b1 + x] - sums[b0 + x]) * fb;
            sum[x] += (low - top) * unit;
        }
    }

    float At(float[] sum, double place)
    {
        if (place <= 0) return 0;
        if (place >= wide) return sum[wide];
        int whole = (int)place;
        return sum[whole] + (sum[whole + 1] - sum[whole]) * (float)(place - whole);
    }
}
