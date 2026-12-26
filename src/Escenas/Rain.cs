using System;
using System.Collections.Generic;
using System.Drawing;

// Lanes of glyph slots, either a square grid or letters packed like writing. Only slots whose look changed are redrawn, so it stays light on large screens.
// Each glyph is stored once as a coverage mask and tinted while it is copied, so any color is free.
public class Rain : Scene
{
    const int Levels = 24;    // 0 = black, Levels-1 = brightest
    const int Head = Levels;  // whitish leading glyph
    const int CycleStep = 3;  // degrees of hue
    const int CycleTicks = 8; // ticks per step: a full turn takes about half a minute

    class Drop { public float Y, Speed; public int Column; } // Y runs along the lane, Column picks the lane

    readonly Random rnd;
    readonly int cw, ch, maskWidth, maskHeight, pitch, slice;
    readonly bool fire, words;
    readonly int[] wordWidth;
    readonly int[] sequence; // glyphs in reading order when writing a text, null when random
    int cursor;
    class Ember { public float X, Y, Vx, Vy; public int Life; }
    readonly List<Ember> embers = new List<Ember>();
    readonly List<KeyValuePair<int, int>> underEmbers = new List<KeyValuePair<int, int>>();
    readonly int glyphCount, mode;
    readonly Color fixedColor, background, highlight;
    readonly byte[] mask;
    readonly float[] light;
    readonly bool[] rising;
    readonly int direction, lanes;
    readonly int[] laneStart, laneCount;
    readonly Rectangle[] slot;   // where each slot is on screen
    readonly Point[] offset;      // which part of the glyph mask it shows
    readonly bool soft, joined;
    readonly int[] glyph, hue, shown;
    readonly List<Drop> drops = new List<Drop>();
    readonly float speed, fade;
    int tick;

    public Rain(int width, int height, Settings s, int cellHeight, int seed) : base(width, height, s.Background)
    {
        rnd = new Random(seed);
        ch = Math.Max(4, cellHeight);
        cw = Math.Max(3, Settings.IsElvish(s.FontName) || s.FontName == Settings.Aurebesh || s.FontName == Settings.Runes ? ch : ch * 3 / 4);
        maskWidth = s.Joined ? ch * 5 / 4 : cw; // packed letters keep their natural width
        direction = s.Direction;
        fire = s.Effect == 2;
        soft = s.Effect == 1;
        joined = s.Joined && direction >= 2; // only horizontal writing is packed
        speed = 0.12f + s.Speed * 0.09f;          // cells per tick
        fade = 0.022f + s.Speed * 0.004f;
        mode = s.ColorMode;
        fixedColor = s.Color;
        background = s.Background;
        highlight = background.GetBrightness() > 0.6f ? Color.Black : Color.White; // keeps heads visible

        string chars = s.Characters();
        glyphCount = chars.Length;
        string face = s.Face();
        bool tengwar = face == Fonts.Artano || face == Fonts.Elvish;
        string text = s.SourceText();
        var list = !tengwar ? null : text != null ? Tengwar.Words(text) : s.CharSet == 0 ? Tengwar.RandomWords(48) : null;
        if (tengwar && text != null && list.Count == 0) // nothing that can be transcribed
        {
            text = null;
            list = Tengwar.RandomWords(48);
        }
        words = joined && list != null;
        if (words)
        {
            var unique = new List<string>(new HashSet<string>(list));
            if (text != null) sequence = list.ConvertAll(w => unique.IndexOf(w)).ToArray();
            mask = Fonts.BuildWords(face, unique, ch, s.Bold, s.Italic, out maskWidth, out maskHeight, out wordWidth);
            glyphCount = unique.Count;
        }
        else
        {
            if (text != null)
            {
                string line = Write(face, text); // one letter per cell
                if (line.Trim() == "") line = Write(face, "abc");
                line += " ";
                chars = new string(new List<char>(new HashSet<char>(line)).ToArray());
                glyphCount = chars.Length;
                sequence = new int[line.Length];
                for (int i = 0; i < line.Length; i++) sequence[i] = chars.IndexOf(line[i]);
            }
            maskHeight = ch;
            mask = Fonts.BuildMask(face, chars, maskWidth, ch, soft || fire, s.Bold, s.Italic);
        }
        pitch = maskHeight;
        // Fire traces each letter bit by bit, so horizontal letters are cut into thin slices.
        slice = (fire || words) && joined ? Math.Max(2, ch / 12) : 0;
        lanes = direction < 2 ? width / cw + 1 : height / pitch + 1;
        if (slice > 0) speed = (1 + s.Speed) * ch * 0.05f / slice; // same pace in pixels

        laneStart = new int[lanes];
        laneCount = new int[lanes];
        var places = new List<Rectangle>();
        var parts = new List<Point>();
        var letters = new List<int>();
        Layout(s.Joined, places, parts, letters);
        slot = places.ToArray();
        offset = parts.ToArray();
        glyph = letters.ToArray();

        light = new float[slot.Length];
        rising = new bool[slot.Length];
        hue = new int[slot.Length];
        shown = new int[slot.Length];
        for (int i = 0; i < hue.Length; i++) hue[i] = RandomHue();

        int perColumn = s.Density > 5 ? 2 : 1;
        double chance = s.Density > 5 ? (s.Density) / 10.0 : (s.Density) / 5.0;
        for (int x = 0; x < lanes; x++)
            for (int n = 0; n < perColumn; n++)
                if (rnd.NextDouble() < chance)
                {
                    var d = new Drop { Column = x };
                    Reset(d);
                    drops.Add(d);
                }

    }

    int RandomHue() { return rnd.Next(24) * 15; }

    void Layout(bool joined, List<Rectangle> places, List<Point> parts, List<int> letters)
    {
        bool vertical = direction < 2;
        int extent = vertical ? height : width, step = vertical ? ch : cw;
        int centered = (maskWidth - cw) / 2;
        var first = new int[glyphCount];
        var size = new int[glyphCount];
        for (int g = 0; g < glyphCount; g++)
            if (words) size[g] = wordWidth[g];
            else InkRange(g, vertical, out first[g], out size[g]);

        for (int lane = 0; lane < lanes; lane++)
        {
            laneStart[lane] = places.Count;
            for (int at = 0; at < extent; )
            {
                if (joined && !words && sequence == null && rnd.Next(6) == 0) at += ch * 2 / 5; // space between words
                int g = sequence == null ? rnd.Next(glyphCount) : sequence[cursor % sequence.Length];
                if (words && at > 0 && at + size[g] > extent) break; // the word goes on the next line
                cursor++;
                if (!joined)
                {
                    places.Add(vertical ? new Rectangle(lane * cw, at, cw, step) : new Rectangle(at, lane * ch, step, ch));
                    parts.Add(Point.Empty);
                    letters.Add(g);
                    at += step;
                    continue;
                }
                int part = slice > 0 ? slice : size[g];
                for (int x = 0; x < size[g]; x += part)
                {
                    int length = Math.Min(part, size[g] - x);
                    places.Add(vertical ? new Rectangle(lane * cw, at + x, cw, length)
                                        : new Rectangle(at + x, lane * pitch, length, maskHeight));
                    parts.Add(vertical ? new Point(centered, first[g] + x) : new Point(first[g] + x, 0));
                    letters.Add(g);
                }
                at += size[g] + (words ? ch / 5 : 1);
            }
            laneCount[lane] = places.Count - laneStart[lane];
        }
    }

    // First column (or row) with ink in a glyph, and how many it spans.
    void InkRange(int g, bool rows, out int first, out int size)
    {
        int low = int.MaxValue, high = -1;
        for (int y = 0; y < ch; y++)
            for (int x = 0; x < maskWidth; x++)
                if (mask[(g * ch + y) * maskWidth + x] > 60)
                {
                    int at = rows ? y : x;
                    low = Math.Min(low, at);
                    high = Math.Max(high, at);
                }
        first = high < 0 ? 0 : low;
        size = high < 0 ? Math.Max(1, ch / 3) : high - low + 1;
    }

    // Slot at a given distance along a lane, according to the direction of travel.
    int Cell(int lane, int along)
    {
        bool backwards = direction == 1 || direction == 3;
        return laneStart[lane] + (backwards ? laneCount[lane] - 1 - along : along);
    }

    // White-hot where it is being written, then gold, orange and a dying red.
    Color Flame(Color gold, int level)
    {
        var hot = Color.FromArgb(255, 248, 200);
        if (level == Head) return Blend(gold, hot, 0.9f);
        float t = level / (float)(Levels - 1);
        var orange = Color.FromArgb(gold.R, gold.G * 45 / 100, gold.B / 4);
        Color c = t > 0.75f ? Blend(gold, hot, (t - 0.75f) * 2) : Blend(orange, gold, t / 0.75f);
        return t < 0.35f ? Blend(background, c, 0.15f + 0.85f * t / 0.35f) : c;
    }

    void Draw(int cell, int level, Color tint)
    {
        Color c = fire && level > 0 ? Flame(tint, level)
            : level == 0 ? background
            : level == Head ? Blend(tint, highlight, 0.85f)
            : soft && level > Levels * 7 / 10 ? Blend(tint, highlight, 0.6f * (level - Levels * 7 / 10) / (Levels * 3 / 10))
            : level == Levels - 1 ? Blend(tint, highlight, 0.4f)
            : Blend(background, tint, 0.13f + 0.87f * level / (Levels - 1));
        int left = slot[cell].X, top = slot[cell].Y;
        int w = Math.Min(slot[cell].Width, width - left), h = Math.Min(slot[cell].Height, height - top);
        for (int y = 0; y < h; y++)
        {
            int source = (glyph[cell] * maskHeight + offset[cell].Y + y) * maskWidth + offset[cell].X;
            int target = (top + y) * width + left;
            for (int x = 0; x < w; x++)
            {
                int m = mask[source + x];
                int red = background.R + (c.R - background.R) * m / 255;
                int green = background.G + (c.G - background.G) * m / 255;
                int blue = background.B + (c.B - background.B) * m / 255;
                pixels[target + x] = unchecked((int)0xFF000000) | red << 16 | green << 8 | blue;
            }
        }
    }

    void Reset(Drop d)
    {
        d.Y = -rnd.Next(1, laneCount[d.Column] * 2);
        d.Speed = speed * (0.5f + (float)rnd.NextDouble());
    }

    // Embers are painted over the letters, remembering what was underneath.
    void EraseEmbers()
    {
        for (int i = underEmbers.Count - 1; i >= 0; i--) pixels[underEmbers[i].Key] = underEmbers[i].Value;
        underEmbers.Clear();
    }

    void DrawEmbers()
    {
        int dot = Math.Max(1, ch / 14);
        for (int i = embers.Count - 1; i >= 0; i--)
        {
            var e = embers[i];
            e.X += e.Vx + (float)(rnd.NextDouble() - 0.5);
            e.Y += e.Vy;
            if (--e.Life <= 0) { embers.RemoveAt(i); continue; }
            Color c = Blend(background, Color.FromArgb(255, Math.Min(220, 60 + e.Life * 4), 20), Math.Min(1, e.Life / 20f));
            for (int y = (int)e.Y; y < (int)e.Y + dot; y++)
                for (int x = (int)e.X; x < (int)e.X + dot; x++)
                    if (x >= 0 && x < width && y >= 0 && y < height)
                    {
                        int at = y * width + x;
                        underEmbers.Add(new KeyValuePair<int, int>(at, pixels[at]));
                        pixels[at] = c.ToArgb();
                    }
        }
    }

    void Spark(int cell)
    {
        if (embers.Count > 600 || rnd.Next(100) >= 14) return;
        embers.Add(new Ember
        {
            X = slot[cell].X + rnd.Next(Math.Max(1, slot[cell].Width)),
            Y = slot[cell].Y + slot[cell].Height * (0.25f + 0.5f * (float)rnd.NextDouble()),
            Vx = (float)(rnd.NextDouble() - 0.5),
            Vy = -(0.4f + (float)rnd.NextDouble() * ch / 30f),
            Life = 20 + rnd.Next(40)
        });
    }

    public override void Step()
    {
        EraseEmbers();
        for (int i = 0; i < light.Length; i++)
        {
            if (rising[i])
            {
                light[i] = Math.Min(1, light[i] + (fire ? 0.2f : 0.04f));
                rising[i] = light[i] < 1;
            }
            else if (light[i] > 0) light[i] = Math.Max(0, light[i] - (fire ? fade * 0.25f : soft ? fade * 0.5f : fade));
            if (!soft && !fire && !joined && sequence == null && rnd.Next(100) < 2) glyph[i] = rnd.Next(glyphCount);
        }

        var heads = new HashSet<int>();
        foreach (var d in drops)
        {
            int length = laneCount[d.Column];
            int before = (int)Math.Floor(d.Y);
            d.Y += soft ? d.Speed * 0.6f : d.Speed;
            int now = (int)Math.Floor(d.Y);
            for (int y = before + 1; y <= now; y++)
                if (y >= 0 && y < length)
                {
                    int i = Cell(d.Column, y);
                    if (soft || fire) rising[i] = true;
                    else light[i] = 1;
                    if (fire) Spark(i);
                    if ((!soft && !fire) || light[i] == 0)
                    {
                        if (!joined && sequence == null) glyph[i] = rnd.Next(glyphCount);
                        hue[i] = RandomHue();
                    }
                }
            if (!soft && now >= 0 && now < length)
            {
                if (fire) Spark(Cell(d.Column, now));
                else heads.Add(Cell(d.Column, now));
            }
            if (now >= length) Reset(d);
        }

        // In cycle mode the whole screen shares one hue that advances over time.
        int cycle = tick++ / CycleTicks * CycleStep % 360;

        for (int i = 0; i < light.Length; i++)
        {
            int level = heads.Contains(i) ? Head : (int)Math.Ceiling((soft ? light[i] * light[i] * (3 - 2 * light[i]) : light[i]) * (Levels - 1));
            if (fire && level > 0 && level < Head) // the intensity breathes, each lane on its own beat
                level = Math.Max(1, (int)Math.Round(level * (0.84 + 0.16 * Math.Sin(tick * 0.12 + slot[i].Y * 0.05 + slot[i].X * 0.004))));
            int h = mode == 1 ? cycle : mode == 2 ? hue[i] : 0;
            int key = level == 0 ? 0 : level | glyph[i] << 8 | h << 16;
            if (key == shown[i]) continue;
            shown[i] = key;
            Draw(i, level, mode == 0 ? fixedColor : FromHue(h));
        }
        if (fire) DrawEmbers();
    }
}
