using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

// An animation drawn on a bitmap that shares its memory with the pixel array.
public abstract class Scene : IDisposable
{
    public readonly Bitmap Frame;
    protected readonly int width, height;
    protected readonly int[] pixels;
    GCHandle pin;

    protected Scene(int width, int height, Color background)
    {
        this.width = width;
        this.height = height;
        pixels = new int[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = background.ToArgb();
        pin = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        Frame = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject());
    }

    public static Scene Create(int width, int height, Settings s, int letter, int seed)
    {
        if (s.Effect == 9) return new Crawl(width, height, s, seed);
        if (s.Effect == 8) return new Vibe(width, height, s, letter, seed);
        if (s.Effect == 7) return new Desk(width, height, s, letter, seed);
        if (s.Effect == 6) return new Terminal(width, height, s, letter, seed);
        if (s.Effect == 5) return new Stone(width, height, s, letter, seed);
        return s.Effect >= 3 ? (Scene)new Hologram(width, height, s, letter, seed) : new Rain(width, height, s, letter, seed);
    }

    public abstract void Step();

    // A text with the letters that a font can show.
    protected static string Write(string face, string text)
    {
        if (face == Fonts.Runes) return Runes.Write(text);
        if (face != Fonts.Artano && face != Fonts.Elvish) return text.ToUpperInvariant();
        var plain = new StringBuilder(); // one letter after another, without the vowel marks
        foreach (char c in string.Join(" ", Tengwar.Words(text))) if (!Tengwar.IsMark(c)) plain.Append(c);
        return plain.ToString();
    }

    protected static string RandomText(Random random, string characters)
    {
        var text = new StringBuilder();
        for (int words = 2 + random.Next(4); words > 0; words--)
        {
            for (int n = 2 + random.Next(8); n > 0; n--) text.Append(characters[random.Next(characters.Length)]);
            if (words > 1) text.Append(' ');
        }
        return text.ToString();
    }

    protected static Color FromHue(int degrees)
    {
        float h = degrees / 60f;
        int x = (int)(255 * (1 - Math.Abs(h % 2 - 1)));
        switch ((int)h % 6)
        {
            case 0: return Color.FromArgb(255, x, 0);
            case 1: return Color.FromArgb(x, 255, 0);
            case 2: return Color.FromArgb(0, 255, x);
            case 3: return Color.FromArgb(0, x, 255);
            case 4: return Color.FromArgb(x, 0, 255);
            default: return Color.FromArgb(255, 0, x);
        }
    }

    protected static Color Blend(Color a, Color b, float t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t),
                              (int)(a.B + (b.B - a.B) * t));
    }

    public void Dispose()
    {
        Frame.Dispose();
        if (pin.IsAllocated) pin.Free();
    }
}
