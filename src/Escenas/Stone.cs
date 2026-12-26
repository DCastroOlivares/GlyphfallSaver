using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;

// A stone wall where runes carve themselves: each letter appears glowing, cools down and stays engraved until the wall heals.
// The wall is drawn once; afterwards only the columns of text that are still glowing are drawn again.
public class Stone : Scene
{
    class Line
    {
        public int X, Y, Width, Height, Margin;
        public int[] Carved;              // the engraved wall
        public byte[] Core, Near, Halo;   // letters, the light at their edge and the light over the stone
        public int[] Cut, Lit, Spread;    // per column, 0..256: how deep, how bright, how much light reaches it
        public Color[] Tint;              // per column, only for the rainbow
        public float Front;               // where it is being engraved
        public bool Started, Active;
        public int From, To;              // columns to draw again
    }

    class Mote { public float X, Y, Vx, Vy, Size; public int Life, Max; public bool Dust; public Color Tint; }

    const int CycleStep = 3, CycleTicks = 8;

    readonly Random rnd;
    readonly Settings settings;
    readonly string face, characters;
    readonly string[] source;     // paragraphs, null when random
    readonly int letter;
    readonly float speed, pitch;
    readonly Color peak;          // the wall in full light
    readonly int[] wall;
    readonly float[] relief, shade;
    readonly byte[] gain;         // how much each point of the wall reflects the glow

    readonly List<Line> lines = new List<Line>();
    readonly Queue<string> pending = new Queue<string>(), page = new Queue<string>();
    readonly List<Mote> motes = new List<Mote>();
    readonly List<KeyValuePair<int, int>> underMotes = new List<KeyValuePair<int, int>>();
    int next, wait, phase, tick, pageY, pageShift; // phases: 0 bare wall, 1 engraving, 2 finished, 3 healing
    float heal = 1;

    public Stone(int width, int height, Settings s, int cellHeight, int seed) : base(width, height, s.Background)
    {
        rnd = new Random(seed);
        settings = s;
        letter = Math.Max(6, (int)Math.Min(cellHeight * 2.8f, width / 11f)); // carved letters are large
        speed = letter * (0.06f + s.Speed * 0.03f);
        pitch = 2.3f - s.Density * 0.06f;
        face = s.Face();
        characters = s.Characters();
        source = s.Paragraphs();
        if (source != null) next = rnd.Next(source.Length);

        // The background color, as seen in the half-light; black means plain grey-blue stone.
        Color b = s.Background;
        peak = Math.Max(b.R, Math.Max(b.G, b.B)) < 8 ? Color.FromArgb(112, 136, 160)
            : Color.FromArgb(Math.Min(235, b.R * 4), Math.Min(235, b.G * 4), Math.Min(235, b.B * 4));

        relief = new float[width * height];
        shade = new float[width * height];
        gain = new byte[width * height];
        wall = new int[width * height];
        BuildWall(seed);
        Array.Copy(wall, pixels, wall.Length);
        NewPage();
    }

    // Soft relief with stains, chips and a few cracks. The large shapes are computed on a coarser grid on very large screens.
    void BuildWall(int seed)
    {
        double scale = Math.Max(0.6, Math.Max(width, height) / 1280.0), fineScale = Math.Min(scale, 1.4);
        double ox = (seed & 1023) * 13.7, oy = (seed >> 10 & 1023) * 11.3;
        int step = Math.Max(1, (int)Math.Round(Math.Max(width, height) / 1900.0));
        int gw = width / step + 2, gh = height / step + 2;
        var rough = new float[gw * gh];
        var tone = new float[gw * gh];
        Parallel.For(0, gh, j =>
        {
            for (int i = 0; i < gw; i++)
            {
                double x = i * step / scale + ox, y = j * step / scale + oy;
                double wx = Noise(x / 200, y / 200, 4) * 0.8, wy = Noise(x / 200 + 31, y / 200 + 7, 4) * 0.8;
                double big = Noise(x / 300 + wx, y / 240 + wy, 5), medium = Noise(x / 45 + 4, y / 45, 4);
                double edge = Noise(x / 300 + wx * 0.9 + 9, y / 300 + wy * 0.9 + 3, 5) - 0.5;
                double crack = Math.Exp(-edge * edge / 0.000005) * Math.Min(1, Math.Max(0, Noise(x / 330 + 70, y / 330, 3) * 4 - 1.7));
                double chip = Math.Max(0, medium - 0.66) * 9, stain = Noise(x / 120 + wx * 2 + 50, y / 120 + wy * 2, 5);
                rough[j * gw + i] = (float)((big * 26 + medium * 4 - crack * 3 - chip * 2) * scale);
                tone[j * gw + i] = (float)((0.70 + 0.75 * (stain - 0.5) + 0.35 * (medium - 0.5)) * (1 - 0.5 * crack));
            }
        });
        Parallel.For(0, height, y =>
        {
            int j = y / step;
            float v = y % step / (float)step;
            for (int x = 0; x < width; x++)
            {
                int at = j * gw + x / step, p = y * width + x;
                float u = x % step / (float)step;
                float a = (1 - u) * (1 - v), b = u * (1 - v), c = (1 - u) * v, d = u * v;
                float fine = (float)Noise((x + ox) / (7 * fineScale), (y + oy) / (7 * fineScale), 3);
                relief[p] = rough[at] * a + rough[at + 1] * b + rough[at + gw] * c + rough[at + gw + 1] * d + fine * 1.1f * (float)fineScale;
                shade[p] = tone[at] * a + tone[at + 1] * b + tone[at + gw] * c + tone[at + gw + 1] * d + 0.22f * (fine - 0.5f);
            }
        });
        Parallel.For(0, height, y =>
        {
            double ny = (y - height / 2.0) / height;
            for (int x = 0; x < width; x++)
            {
                int p = y * width + x;
                float light = Light(x, y, 0, 0);
                gain[p] = (byte)Math.Max(0, Math.Min(255, shade[p] * (0.5f + 0.8f * light) * 128));
                double nx = (x - width / 2.0) / width;
                shade[p] *= (float)(0.22 + 0.78 * Math.Exp(-4 * (nx * nx + ny * ny)));
                wall[p] = Rock(shade[p] * light, (float)Hash(x + 5000, y));
            }
        });
    }

    // Light from the lower right on the relief, tilted further by the given slopes.
    float Light(int x, int y, float dx, float dy)
    {
        int row = y * width;
        dx += relief[row + Math.Min(width - 1, x + 1)] - relief[row + Math.Max(0, x - 1)];
        dy += relief[Math.Min(height - 1, y + 1) * width + x] - relief[Math.Max(0, y - 1) * width + x];
        return Math.Max(0, (dx * 0.42f + dy * 0.58f + 0.70f) / (float)Math.Sqrt(1 + dx * dx + dy * dy));
    }

    int Rock(float light, float dither)
    {
        return Pack((int)(peak.R * light + dither), (int)(peak.G * light + dither), (int)(peak.B * light + dither));
    }

    static int Pack(int r, int g, int b)
    {
        r = r < 0 ? 0 : r > 255 ? 255 : r;
        g = g < 0 ? 0 : g > 255 ? 255 : g;
        b = b < 0 ? 0 : b > 255 ? 255 : b;
        return unchecked((int)0xFF000000) | r << 16 | g << 8 | b;
    }

    static double Hash(int x, int y)
    {
        unchecked
        {
            int n = x * 374761393 + y * 668265263;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0x7fffffff) / 2147483647.0;
        }
    }

    // Several octaves of smooth noise, 0..1.
    static double Noise(double x, double y, int octaves)
    {
        double sum = 0, weight = 0.5, total = 0;
        for (int o = 0; o < octaves; o++)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
            double u = x - i, v = y - j;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            sum += weight * ((Hash(i, j) * (1 - u) + Hash(i + 1, j) * u) * (1 - v) + (Hash(i, j + 1) * (1 - u) + Hash(i + 1, j + 1) * u) * v);
            total += weight;
            weight *= 0.5;
            x = x * 2.03 + 17;
            y = y * 2.03 + 5;
        }
        return sum / total;
    }

    // Chooses the next lines and where they go; Step builds them one by one while the wall is bare.
    void NewPage()
    {
        lines.Clear();
        phase = 0;
        heal = 1;
        wait = 22;
        int row = Math.Max(1, (int)(letter * pitch));
        int fit = Math.Max(1, (int)(height * 0.84f / row));
        int count = Math.Max(Math.Min(2, fit), (int)Math.Round(fit * Math.Min(1, 0.3 + 0.08 * settings.Density)));
        while (page.Count < count)
        {
            if (pending.Count == 0)
            {
                string text = source == null ? RandomText(rnd, characters)
                    : Write(face, Reports.Fill(source[next++ % source.Length].TrimStart('>'), rnd));
                if (text.Trim() == "") text = RandomText(rnd, characters); // nothing that can be transcribed
                foreach (string part in Fonts.Wrap(face, text, letter, settings.Bold, settings.Italic, width * 88 / 100)) pending.Enqueue(part);
            }
            page.Enqueue(pending.Dequeue());
        }
        // Never in the same place, so that no area stays lit for hours.
        int free = height - count * row;
        pageY = free / 2 + (int)((rnd.NextDouble() - 0.5) * Math.Max(0, free - height * 0.16));
        pageShift = (int)((rnd.NextDouble() - 0.5) * width * 0.06);
    }

    void AddLine(string text)
    {
        int[] ends = Fonts.LetterEnds(face, text, letter, settings.Bold, settings.Italic);
        int length = ends[ends.Length - 1], row = Math.Max(1, (int)(letter * pitch));
        var line = new Line { Margin = letter * 6 / 5, Height = letter * 16 / 5 };
        line.Width = length + 2 * line.Margin;
        int slack = Math.Max(0, (width - length) / 2 - letter / 3);
        line.X = (width - length) / 2 + Math.Max(-slack, Math.Min(slack, pageShift)) - line.Margin;
        line.Y = pageY + lines.Count * row + row / 2 - line.Height / 2;
        line.Front = line.Margin - letter * 0.3f;
        line.Cut = new int[line.Width];
        line.Lit = new int[line.Width];
        line.Spread = new int[line.Width];
        if (settings.ColorMode == 2) line.Tint = Rainbow(ends, line);

        int w = line.Width, h = line.Height;
        int[] core = Fonts.Raster(face, text, letter, settings.Bold, settings.Italic, w, h, line.Margin);
        int[] cut = (int[])core.Clone(), hollow = (int[])core.Clone(), near = (int[])core.Clone(), middle = (int[])core.Clone(), far = (int[])core.Clone();
        Parallel.Invoke(
            () => Fonts.BlurAll(cut, w, h, Math.Max(1, letter / 60)),
            () => Fonts.BlurAll(hollow, w, h, Math.Max(1, letter / 25)),
            () => Fonts.BlurAll(near, w, h, Math.Max(1, letter / 25)),
            () => Fonts.BlurAll(middle, w, h, Math.Max(1, letter / 6)),
            () => Fonts.BlurAll(far, w, h, Math.Max(1, letter * 6 / 10)));

        line.Core = new byte[w * h];
        line.Near = new byte[w * h];
        line.Halo = new byte[w * h];
        line.Carved = new int[w * h];
        Parallel.For(0, h, y =>
        {
            int sy = line.Y + y;
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, sx = line.X + x;
                line.Core[i] = (byte)core[i];
                line.Near[i] = (byte)near[i];
                // The light fades before the edge of the line's rectangle.
                float border = Math.Min(1, Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y)) / (letter * 0.7f));
                line.Halo[i] = (byte)Math.Min(255, (near[i] * 0.5f + middle[i] * 1.5f + far[i] * 1.6f) * 0.63f * border * border * (3 - 2 * border));
                if (sx < 0 || sy < 0 || sx >= width || sy >= height) continue;
                int p = sy * width + sx;
                line.Carved[i] = wall[p];
                if (hollow[i] == 0 && cut[i] == 0) continue;
                float dx = (cut[y * w + Math.Min(w - 1, x + 1)] - cut[y * w + Math.Max(0, x - 1)]) * (-7 / 255f);
                float dy = (cut[Math.Min(h - 1, y + 1) * w + x] - cut[Math.Max(0, y - 1) * w + x]) * (-7 / 255f);
                line.Carved[i] = Rock(shade[p] * Light(sx, sy, dx, dy) * (1 - 0.62f * cut[i] / 255) * (1 - 0.18f * hollow[i] / 255), (float)Hash(sx + 5000, sy));
            }
        });
        lines.Add(line);
    }

    // One color per letter, melting into the next.
    Color[] Rainbow(int[] ends, Line line)
    {
        var colors = new Color[line.Width];
        int at = 0;
        Color previous = FromHue(rnd.Next(24) * 15);
        for (int i = 0; i < ends.Length; i++)
        {
            Color own = FromHue(rnd.Next(24) * 15);
            int start = at, end = i == ends.Length - 1 ? line.Width : ends[i] + line.Margin;
            for (; at < end; at++) colors[at] = Blend(previous, own, Math.Min(1, (at - start) / (letter * 0.2f)));
            previous = own;
        }
        return colors;
    }

    // How each column looks now: untouched, glowing where it has just been cut, cooling down or cold.
    void Advance(Line line)
    {
        float hot = letter * 2, cooling = letter * 2.2f, gone = hot + cooling * 5.5f, reach = letter * 1.3f;
        float pulse = 0.94f + 0.06f * (float)Math.Sin(tick * 0.3);
        line.Front += speed;
        line.From = Math.Max(0, (int)(line.Front - speed - gone - reach) - 2);
        line.To = Math.Max(0, Math.Min(line.Width, (int)(line.Front + reach) + 2));
        for (int x = line.From; x < line.Width; x++)
        {
            float age = line.Front - x;
            float t = Math.Max(0, Math.Min(1, age / (letter * 0.3f)));
            t = t * t * (3 - 2 * t);
            line.Cut[x] = (int)(t * 256);
            line.Lit[x] = age <= 0 || age >= gone ? 0 : (int)(256 * t * pulse * (age < hot ? 1 : Math.Exp((hot - age) / cooling)));
        }
        Array.Copy(line.Lit, line.Spread, line.Width);
        var buffer = new int[line.Width];
        for (int pass = 0; pass < 2; pass++) Fonts.Blur(line.Spread, 0, 1, line.Width, Math.Max(1, letter / 2), buffer);
        if (line.From >= line.Width) line.Active = false;
    }

    void DrawLines()
    {
        Color tint = settings.ColorMode == 1 ? FromHue(tick / CycleTicks * CycleStep % 360) : settings.Color;
        int depth = (int)(heal * heal * (3 - 2 * heal) * 256);
        Parallel.For(0, height, y =>
        {
            int low = width, high = 0;
            foreach (var line in lines)
                if (line.Active && y >= line.Y && y < line.Y + line.Height)
                {
                    low = Math.Min(low, Math.Max(0, line.X + line.From));
                    high = Math.Max(high, Math.Min(width, line.X + line.To));
                }
            if (low >= high) return;
            int row = y * width;
            Array.Copy(wall, row + low, pixels, row + low, high - low);
            foreach (var line in lines) // also the cold ones that share this row
                if (y >= line.Y && y < line.Y + line.Height) DrawRow(line, row, (y - line.Y) * line.Width, low, high, tint, depth);
        });
    }

    void DrawRow(Line line, int row, int source, int low, int high, Color tint, int depth)
    {
        int to = Math.Min(line.Width, high - line.X);
        for (int i = Math.Max(0, low - line.X); i < to; i++)
        {
            int cut = line.Cut[i] * depth >> 8, spread = line.Spread[i];
            if (cut == 0 && spread == 0) continue;
            int p = row + line.X + i, at = source + i;
            int halo = line.Halo[at] * spread >> 8, carved = line.Carved[at], bare = wall[p];
            if (halo == 0 && carved == bare) continue;
            int old = pixels[p], r = old >> 16 & 255, g = old >> 8 & 255, b = old & 255;
            if (cut > 0 && carved != bare)
            {
                r += ((carved >> 16 & 255) - (bare >> 16 & 255)) * cut >> 8;
                g += ((carved >> 8 & 255) - (bare >> 8 & 255)) * cut >> 8;
                b += ((carved & 255) - (bare & 255)) * cut >> 8;
            }
            if (halo > 0)
            {
                Color t = line.Tint == null ? tint : line.Tint[i];
                int near = line.Near[at], light = (halo * gain[p] >> 6) + (near * spread >> 9); // over the stone, and at the edge of the letters
                int core = line.Core[at] * line.Lit[i] >> 8;
                int white = core * Math.Min(255, near * 19 / 10) * 184 >> 16; // white-hot inside
                r += (t.R * (light + core) + (255 - t.R) * white) >> 8;
                g += (t.G * (light + core) + (255 - t.G) * white) >> 8;
                b += (t.B * (light + core) + (255 - t.B) * white) >> 8;
            }
            pixels[p] = Pack(r, g, b);
        }
    }

    // Chips where the stone is being cut and motes of light rising from the hot letters.
    void Shed(Line line)
    {
        float unit = letter / 76f;
        for (int n = 0; n < 110 && motes.Count < 900; n++)
        {
            bool dust = n < 30;
            int x = (int)(line.Front - rnd.NextDouble() * letter * (dust ? 0.35 : 5)), y = rnd.Next(line.Height);
            if (x < 0 || x >= line.Width || line.Core[y * line.Width + x] < 100 || (!dust && line.Lit[x] < rnd.Next(500))) continue;
            Color t = line.Tint != null ? line.Tint[x] : settings.ColorMode == 1 ? FromHue(tick / CycleTicks * CycleStep % 360) : settings.Color;
            int life = dust ? 22 + rnd.Next(26) : 40 + rnd.Next(70);
            motes.Add(new Mote
            {
                X = line.X + x, Y = line.Y + y, Dust = dust, Life = life, Max = dust ? 48 : 110,
                Tint = dust ? Blend(Color.Black, peak, 0.75f) : Blend(t, Color.White, 0.35f),
                Vx = (float)(rnd.NextDouble() - (dust ? 0.35 : 0.5)) * (dust ? 1.6f : 0.4f) * unit,
                Vy = -(float)(rnd.NextDouble() * 0.95 + (dust ? 0 : 0.35)) * unit,
                Size = Math.Max(0.6f, (0.7f + 1.2f * (float)rnd.NextDouble()) * unit)
            });
        }
    }

    void EraseMotes()
    {
        for (int i = underMotes.Count - 1; i >= 0; i--) pixels[underMotes[i].Key] = underMotes[i].Value;
        underMotes.Clear();
    }

    void DrawMotes()
    {
        float unit = letter / 76f;
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            var m = motes[i];
            if (--m.Life <= 0) { motes.RemoveAt(i); continue; }
            m.X += m.Vx + (m.Dust ? 0 : 0.25f * unit * (float)Math.Sin(m.Life * 0.13 + m.Size * 40));
            m.Y += m.Vy;
            if (m.Dust) m.Vy += 0.1f * unit;
            float strength = Math.Min(1, m.Life / (m.Max * 0.5f));
            int reach = (int)(m.Size * (m.Dust ? 1.5f : 3)) + 1;
            for (int y = Math.Max(0, (int)m.Y - reach); y <= Math.Min(height - 1, (int)m.Y + reach); y++)
                for (int x = Math.Max(0, (int)m.X - reach); x <= Math.Min(width - 1, (int)m.X + reach); x++)
                {
                    float d = ((x - m.X) * (x - m.X) + (y - m.Y) * (y - m.Y)) / (m.Size * m.Size);
                    float a = strength * (float)(Math.Exp(-d) + (m.Dust ? 0 : 0.22 * Math.Exp(-d / 5)));
                    int k = (int)(a * 256), at = y * width + x, old = pixels[at];
                    if (k < 4) continue;
                    underMotes.Add(new KeyValuePair<int, int>(at, old));
                    pixels[at] = Pack((old >> 16 & 255) + (m.Tint.R * k >> 8), (old >> 8 & 255) + (m.Tint.G * k >> 8), (old & 255) + (m.Tint.B * k >> 8));
                }
        }
    }

    public override void Step()
    {
        tick++;
        EraseMotes();
        if (phase == 0)
        {
            if (page.Count > 0) AddLine(page.Dequeue());
            else if (--wait <= 0) phase = 1;
        }
        else if (phase == 1)
        {
            bool finished = true;
            foreach (var line in lines)
            {
                if (!line.Started) // each line waits for the end of the previous one
                {
                    line.Started = line.Active = true;
                    finished = false;
                    Advance(line);
                    break;
                }
                if (line.Active) Advance(line);
                if (line.Active) finished = false;
                if (line.Front < line.Width - line.Margin + letter / 2)
                {
                    Shed(line);
                    break;
                }
            }
            DrawLines();
            if (finished) { phase = 2; wait = 150; }
        }
        else if (phase == 2)
        {
            if (--wait <= 0) phase = 3;
        }
        else
        {
            heal = Math.Max(0, heal - 1 / 40f);
            foreach (var line in lines) { line.Active = true; line.From = 0; line.To = line.Width; }
            DrawLines();
            if (heal == 0) NewPage();
        }
        DrawMotes();
    }
}
