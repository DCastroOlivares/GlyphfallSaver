using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// Fonts are handled with GDI because GDI+ cannot read OpenType/CFF (.otf) fonts.
static class Fonts
{
    // "Matrix Code NFI" by Norfok Incredible Font Design (http://www.norfok.com), free for private use.
    // Not distributed with this project.
    public const string Film = "Matrix Code NFI";
    public const string FilmAuthor = "Norfok Incredible Font Design";
    public const string FilmPage = "https://www.fontspace.com/matrix-code-nfi-font-f11467";

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct LOGFONT
    {
        public int Height, Width, Escapement, Orientation, Weight;
        public byte Italic, Underline, StrikeOut, CharacterSet, OutPrecision, ClipPrecision, Quality, Pitch;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Face;
    }
    struct RECT { public int Left, Top, Right, Bottom; }
    struct SIZE { public int Width, Height; }
    struct GLYPHMETRICS { public int BoxX, BoxY, OriginX, OriginY; public short StepX, StepY; }
    struct MAT2 { public int M11, M12, M21, M22; }
    [DllImport("gdi32.dll", EntryPoint = "GetGlyphOutlineW")] static extern int GetGlyphOutline(IntPtr hdc, uint c, uint format, out GLYPHMETRICS m, int size, IntPtr buffer, ref MAT2 matrix);
    delegate int EnumProc(ref LOGFONT font, IntPtr metrics, uint type, IntPtr param);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int EnumFontFamiliesEx(IntPtr hdc, ref LOGFONT font, EnumProc proc, IntPtr param, uint flags);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int AddFontResourceEx(string file, uint flags, IntPtr reserved);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFontIndirect(ref LOGFONT font);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern bool GetTextExtentPoint32(IntPtr hdc, string text, int count, out SIZE size);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern int SetTextColor(IntPtr hdc, int color);
    [DllImport("gdi32.dll")] static extern int SetBkMode(IntPtr hdc, int mode);
    [DllImport("gdi32.dll")] static extern uint SetTextAlign(IntPtr hdc, uint mode);
    [DllImport("gdi32.dll")] static extern int SetPolyFillMode(IntPtr hdc, int mode);
    [DllImport("gdi32.dll")] static extern IntPtr GetStockObject(int index);
    [DllImport("gdi32.dll")] static extern bool BeginPath(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern bool EndPath(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern bool FillPath(IntPtr hdc);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern bool TextOut(IntPtr hdc, int x, int y, string text, int count);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern bool GetTextExtentExPoint(IntPtr hdc, string text, int count, int max, IntPtr fit, [Out] int[] ends, out SIZE size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int DrawText(IntPtr hdc, string text, int count, ref RECT box, uint format);

    // Every installed TrueType and OpenType family.
    public static SortedSet<string> Families()
    {
        var names = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
        var filter = new LOGFONT { CharacterSet = 1 };
        using (var bmp = new Bitmap(1, 1))
        using (var g = Graphics.FromImage(bmp))
        {
            IntPtr hdc = g.GetHdc();
            EnumFontFamiliesEx(hdc, ref filter, delegate(ref LOGFONT f, IntPtr m, uint type, IntPtr p)
            {
                // 4 = TrueType flag (also set for some OpenType); 0 = OpenType/CFF. '@' = vertical variant.
                if ((type & 1) == 0 && !f.Face.StartsWith("@")) names.Add(f.Face);
                return 1;
            }, IntPtr.Zero, 0);
            g.ReleaseHdc(hdc);
        }
        return names;
    }

    // Toshi Omagari's Tengwar font, SIL Open Font License 1.1. Included with this project.
    public const string Elvish = "Alcarin Tengwar";
    public const string ElvishAuthor = "Toshi Omagari";
    public const string ElvishPage = "https://github.com/Tosche/Alcarin-Tengwar";

    // By AurekFonts, dedicated to the public domain (CC0). Included with this project.
    public const string Aurebesh = "Aurebesh AF";
    public const string AurebeshAuthor = "AurekFonts";
    public const string AurebeshPage = "https://aurekfonts.github.io/?font=AurebeshAF";

    static bool? filmAvailable, elvishAvailable, artanoAvailable, aurebeshAvailable, runesAvailable, terminalAvailable, codeAvailable, newsAvailable;

    public static bool AurebeshAvailable
    {
        get { return (aurebeshAvailable ?? (aurebeshAvailable = Find(Aurebesh, "AurebeshAF"))).Value; }
    }

    // CALLIGRAPHY DRAGON RUNES - REMOVE ON REQUEST. Published by "hiith" under the SIL Open Font License 1.1 and included with this project.
    // The alphabet itself was designed by Bethesda Softworks for one of its games. To withdraw it, delete the two
    // fonts/CalligraphyDragonRunes files, the "!" line in .gitignore, this block, Settings.Runes and the README credit.
    public const string Runes = "CalligraphyDragonRunes";
    public const string RunesAuthor = "hiith";
    public const string RunesPage = "https://fontlibrary.org/en/font/fountain-pen-dragon-runes";

    public static bool RunesAvailable
    {
        get { return (runesAvailable ?? (runesAvailable = Find(Runes, "CalligraphyDragonRunes"))).Value; }
    }

    // By Peter Hull, SIL Open Font License 1.1. Included with this project.
    public const string Terminal = "VT323";
    public const string TerminalAuthor = "Peter Hull";
    public const string TerminalPage = "https://fonts.google.com/specimen/VT323";

    public static bool TerminalAvailable
    {
        get { return (terminalAvailable ?? (terminalAvailable = Find(Terminal, "VT323"))).Value; }
    }

    // By JetBrains, SIL Open Font License 1.1. Included with this project.
    public const string Code = "JetBrains Mono";
    public const string CodeAuthor = "JetBrains";
    public const string CodePage = "https://github.com/JetBrains/JetBrainsMono";

    public static bool CodeAvailable
    {
        get { return (codeAvailable ?? (codeAvailable = Find(Code, "JetBrainsMono"))).Value; }
    }

    // By Nathan Willis, after the News Gothic of 1908. SIL Open Font License 1.1. Included with this project.
    public const string News = "News Cycle";
    public const string NewsAuthor = "Nathan Willis";
    public const string NewsPage = "https://fonts.google.com/specimen/News+Cycle";

    public static bool NewsAvailable
    {
        get { return (newsAvailable ?? (newsAvailable = Find(News, "NewsCycle"))).Value; }
    }

    // By Shankar Sivarajan, with glyphs from Johan Winge's Tengwar Annatar Italic. Its repository states no license,
    // so it is not included: the user can download it from there. Without it, Alcarin Tengwar is used.
    public const string Artano = "Tengwar Artano";
    public const string ArtanoAuthor = "Shankar Sivarajan";
    public const string ArtanoPage = "https://github.com/shankarsivarajan/TengwarArtano";

    public static bool ArtanoAvailable
    {
        get { return (artanoAvailable ?? (artanoAvailable = Find(Artano, "TengwarArtano"))).Value; }
    }

    public static bool FilmAvailable
    {
        get { return (filmAvailable ?? (filmAvailable = Find(Film, "MatrixCodeNfi"))).Value; }
    }

    public static bool ElvishAvailable
    {
        get { return (elvishAvailable ?? (elvishAvailable = Find(Elvish, "AlcarinTengwar"))).Value; }
    }

    // Where the font files are kept, next to the program.
    static string Folder { get { return Path.Combine(Application.StartupPath, "fonts"); } }

    // Forget what was found, after adding a font file.
    public static void Rescan() { filmAvailable = elvishAvailable = artanoAvailable = aurebeshAvailable = runesAvailable = terminalAvailable = codeAvailable = newsAvailable = null; }

    // Only called when the user presses the button.
    public static void Download(string font)
    {
        Directory.CreateDirectory(Folder);
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var web = new WebClient())
        {
            if (font == Aurebesh)
            {
                byte[] file = web.DownloadData("https://raw.githubusercontent.com/AurekFonts/AurekFonts.github.io/HEAD/AurebeshAF/AurebeshAF-Canon.otf");
                File.WriteAllBytes(Path.Combine(Folder, "AurebeshAF-Canon.otf"), file);
                return;
            }
            if (font == Runes)
            {
                byte[] file = web.DownloadData("https://raw.githubusercontent.com/posh-crouton/dovahzul-archive/HEAD/fonts/calligraphy-dragon-runes/CalligraphyDragonRunes_Medi.ttf");
                File.WriteAllBytes(Path.Combine(Folder, "CalligraphyDragonRunes_Medi.ttf"), file);
                return;
            }
            if (font == Terminal)
            {
                const string folder = "https://raw.githubusercontent.com/google/fonts/HEAD/ofl/vt323/";
                byte[] terms = web.DownloadData(folder + "OFL.txt");
                byte[] file = web.DownloadData(folder + "VT323-Regular.ttf");
                File.WriteAllBytes(Path.Combine(Folder, "VT323-OFL.txt"), terms);
                File.WriteAllBytes(Path.Combine(Folder, "VT323-Regular.ttf"), file);
                return;
            }
            if (font == Code)
            {
                const string folder = "https://raw.githubusercontent.com/JetBrains/JetBrainsMono/HEAD/";
                byte[] terms = web.DownloadData(folder + "OFL.txt");
                byte[] file = web.DownloadData(folder + "fonts/ttf/JetBrainsMono-Regular.ttf");
                File.WriteAllBytes(Path.Combine(Folder, "JetBrainsMono-OFL.txt"), terms);
                File.WriteAllBytes(Path.Combine(Folder, "JetBrainsMono-Regular.ttf"), file);
                return;
            }
            if (font == News)
            {
                const string folder = "https://raw.githubusercontent.com/google/fonts/HEAD/ofl/newscycle/";
                byte[] terms = web.DownloadData(folder + "OFL.txt");
                byte[] file = web.DownloadData(folder + "NewsCycle-Bold.ttf");
                File.WriteAllBytes(Path.Combine(Folder, "NewsCycle-OFL.txt"), terms);
                File.WriteAllBytes(Path.Combine(Folder, "NewsCycle-Bold.ttf"), file);
                return;
            }
            if (font == Artano)
            {
                byte[] file = web.DownloadData("https://raw.githubusercontent.com/shankarsivarajan/TengwarArtano/HEAD/TengwarArtano.ttf");
                File.WriteAllBytes(Path.Combine(Folder, "TengwarArtano.ttf"), file);
                return;
            }
            const string root = "https://raw.githubusercontent.com/Tosche/Alcarin-Tengwar/HEAD/";
            byte[] license = web.DownloadData(root + "OFL.txt");
            byte[] regular = web.DownloadData(root + "Fonts%20Static/AlcarinTengwar-Regular.ttf");
            File.WriteAllBytes(Path.Combine(Folder, "AlcarinTengwar-OFL.txt"), license);
            File.WriteAllBytes(Path.Combine(Folder, "AlcarinTengwar-Regular.ttf"), regular);
        }
    }

    // Copies a font the user downloaded (.ttf, .otf, or the .zip containing it) to the "fonts" folder.
    public static bool AddFile(string source, string filePrefix)
    {
        Func<string, bool> wanted = name =>
            (name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".otf", StringComparison.OrdinalIgnoreCase)) &&
            name.Replace(" ", "").Replace("-", "").StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase);
        Directory.CreateDirectory(Folder);
        if (!source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            if (!wanted(Path.GetFileName(source))) return false;
            File.Copy(source, Path.Combine(Folder, Path.GetFileName(source)), true);
            return true;
        }
        using (var zip = ZipFile.OpenRead(source))
            foreach (var entry in zip.Entries)
                if (wanted(entry.Name))
                {
                    entry.ExtractToFile(Path.Combine(Folder, entry.Name), true);
                    return true;
                }
        return false;
    }

    // Installed in Windows, or a font file in the "fonts" folder or next to the program.
    static bool Find(string family, string filePrefix)
    {
        var files = new List<string>(Directory.GetFiles(Application.StartupPath));
        if (Directory.Exists(Folder)) files.AddRange(Directory.GetFiles(Folder));
        foreach (string file in files)
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if ((extension == ".otf" || extension == ".ttf") &&
                Path.GetFileName(file).Replace(" ", "").Replace("-", "").StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase))
                AddFontResourceEx(file, 0x10, IntPtr.Zero); // FR_PRIVATE
        }
        return Families().Contains(family);
    }

    // Turns a setting (family name, or path to a .ttf/.otf file) into a usable family name.
    public static string Resolve(string nameOrFile)
    {
        try
        {
            string extension = Path.GetExtension(nameOrFile).ToLowerInvariant();
            if (extension == ".ttf" || extension == ".otf")
            {
                string family = FamilyOfFile(nameOrFile);
                if (family != null && AddFontResourceEx(nameOrFile, 0x10, IntPtr.Zero) > 0) return family;
            }
            else if (Families().Contains(nameOrFile)) return nameOrFile;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (ArgumentException) { }
        return Settings.DefaultFont;
    }

    // Reads the family name (name ID 1) from the font's "name" table.
    static string FamilyOfFile(string path)
    {
        byte[] d = File.ReadAllBytes(path);
        Func<int, int> u16 = at => d[at] << 8 | d[at + 1];
        Func<int, int> u32 = at => u16(at) << 16 | u16(at + 2);
        for (int t = 0; t < u16(4); t++)
        {
            int entry = 12 + t * 16;
            if (Encoding.ASCII.GetString(d, entry, 4) != "name") continue;
            int table = u32(entry + 8), strings = table + u16(table + 4);
            string found = null;
            for (int i = 0; i < u16(table + 2); i++)
            {
                int r = table + 6 + i * 12;
                if (u16(r) != 3 || u16(r + 6) != 1) continue; // Windows platform, family name
                string name = Encoding.BigEndianUnicode.GetString(d, strings + u16(r + 10), u16(r + 8));
                if (found == null || u16(r + 4) == 0x409) found = name; // prefer English
            }
            return found;
        }
        return null;
    }

    // Soft halo around each glyph, like a glowing engraving: two box blurs, which fall off smoothly.
    static void AddGlow(byte[] mask, int cw, int ch, int radius)
    {
        var line = new int[Math.Max(cw, ch)];
        for (int cell = 0; cell < mask.Length; cell += cw * ch)
        {
            var halo = new int[cw * ch];
            for (int i = 0; i < halo.Length; i++) halo[i] = mask[cell + i];
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < ch; y++) Blur(halo, y * cw, 1, cw, radius, line);
                for (int x = 0; x < cw; x++) Blur(halo, x, cw, ch, radius, line);
            }
            for (int i = 0; i < halo.Length; i++)
                mask[cell + i] = (byte)Math.Max(mask[cell + i], Math.Min(255, halo[i] * 7 / 10));
        }
    }

    public static void Blur(int[] data, int start, int stride, int count, int radius, int[] line)
    {
        for (int i = 0; i < count; i++) line[i] = data[start + i * stride];
        int sum = 0;
        for (int i = 0; i < Math.Min(radius, count); i++) sum += line[i];
        for (int i = 0; i < count; i++)
        {
            if (i + radius < count) sum += line[i + radius];
            if (i - radius - 1 >= 0) sum -= line[i - radius - 1];
            data[start + i * stride] = sum / (2 * radius + 1);
        }
    }

    // Whole Tengwar words, so that tails and strokes run into each other and vowels sit over their letter.
    // They are filled as outlines at 4x: normal text drawing cuts off whatever rises above the line height.
    // All masks share one size; "widths" says how much of it each word uses.
    public static byte[] BuildWords(string face, List<string> words, int ch, bool bold, bool italic,
                                    out int width, out int height, out int[] widths)
    {
        const int Scale = 4;
        int em = ch * Scale, left = em, baseline = em * 13 / 10;
        int bigWidth = em * 14, bigHeight = em * 5 / 2 / Scale * Scale;
        height = bigHeight / Scale;

        var spec = new LOGFONT { Height = -em, Weight = bold ? 700 : 400, Italic = (byte)(italic ? 1 : 0), CharacterSet = 1, Face = face };
        IntPtr font = CreateFontIndirect(ref spec);
        var full = new byte[words.Count][];
        widths = new int[words.Count];
        width = 1;
        var raw = new int[bigWidth * bigHeight];
        int margin = ch / 6 + 1; // room for the glow
        using (var bmp = new Bitmap(bigWidth, bigHeight, PixelFormat.Format32bppRgb))
        using (var g = Graphics.FromImage(bmp))
            for (int i = 0; i < words.Count; i++)
            {
                g.Clear(Color.Black);
                IntPtr hdc = g.GetHdc(), old = SelectObject(hdc, font), oldBrush = SelectObject(hdc, GetStockObject(0)); // white
                SetBkMode(hdc, 1);
                SetTextAlign(hdc, 24); // baseline
                SetPolyFillMode(hdc, 2); // winding: overlapping strokes stay solid
                BeginPath(hdc);
                int pen = left, center = left;
                foreach (char c in words[i])
                {
                    string text = c.ToString();
                    if (Tengwar.IsMark(c))
                    {
                        GLYPHMETRICS m;
                        var identity = new MAT2 { M11 = 0x10000, M22 = 0x10000 };
                        GetGlyphOutline(hdc, c, 0, out m, 0, IntPtr.Zero, ref identity); // size only
                        TextOut(hdc, center - m.OriginX - m.BoxX / 2, baseline, text, 1);
                        continue;
                    }
                    SIZE size;
                    GetTextExtentPoint32(hdc, text, 1, out size);
                    TextOut(hdc, pen, baseline, text, 1);
                    bool tall = (c >= '\uE008' && c < '\uE010') || (c >= '\uE018' && c < '\uE020'); // stem on the way
                    center = pen + (tall ? size.Width / 3 : size.Width / 2) + em / 14;
                    pen += size.Width;
                }
                EndPath(hdc);
                FillPath(hdc);
                SelectObject(hdc, oldBrush);
                SelectObject(hdc, old);
                g.ReleaseHdc(hdc);

                int used = Math.Min(bigWidth, pen + em) / Scale;
                var data = bmp.LockBits(new Rectangle(0, 0, bigWidth, bigHeight), ImageLockMode.ReadOnly, bmp.PixelFormat);
                for (int y = 0; y < bigHeight; y++)
                    Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), raw, y * bigWidth, used * Scale);
                bmp.UnlockBits(data);

                var small = new byte[used * height];
                int first = used, last = 0;
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < used; x++)
                    {
                        int sum = 0;
                        for (int dy = 0; dy < Scale; dy++)
                            for (int dx = 0; dx < Scale; dx++)
                                sum += raw[(y * Scale + dy) * bigWidth + x * Scale + dx] & 255;
                        if (sum == 0) continue;
                        small[y * used + x] = (byte)(sum / (Scale * Scale));
                        first = Math.Min(first, x);
                        last = Math.Max(last, x);
                    }
                int start = Math.Max(0, first - margin);
                widths[i] = Math.Max(1, Math.Min(used - 1, last + margin) - start + 1);
                if (first > last) { start = 0; widths[i] = 1; } // nothing drawn
                width = Math.Max(width, widths[i]);
                full[i] = new byte[widths[i] * height];
                for (int y = 0; y < height; y++)
                    Array.Copy(small, y * used + start, full[i], y * widths[i], widths[i]);
                AddGlow(full[i], widths[i], height, Math.Max(1, ch / 14));
            }
        DeleteObject(font);

        var result = new byte[words.Count * width * height];
        for (int i = 0; i < words.Count; i++)
            for (int y = 0; y < height; y++)
                Array.Copy(full[i], y * widths[i], result, (i * height + y) * width, widths[i]);
        return result;
    }

    // Where each letter ends when the text is written in one line.
    public static int[] LetterEnds(string face, string text, int size, bool bold, bool italic)
    {
        var ends = new int[text.Length];
        var spec = new LOGFONT { Height = -size, Weight = bold ? 700 : 400, Italic = (byte)(italic ? 1 : 0), CharacterSet = 1, Quality = 4, Face = face };
        IntPtr font = CreateFontIndirect(ref spec);
        using (var bmp = new Bitmap(1, 1))
        using (var g = Graphics.FromImage(bmp))
        {
            IntPtr hdc = g.GetHdc(), old = SelectObject(hdc, font);
            SIZE total;
            GetTextExtentExPoint(hdc, text, text.Length, 0, IntPtr.Zero, ends, out total);
            SelectObject(hdc, old);
            g.ReleaseHdc(hdc);
        }
        DeleteObject(font);
        return ends;
    }

    // Cuts a text into the lines that fit in the given width, between words where possible.
    public static List<string> Wrap(string face, string text, int size, bool bold, bool italic, int room)
    {
        var lines = new List<string>();
        int[] ends = LetterEnds(face, text, size, bold, italic);
        int start = 0;
        while (start < text.Length)
        {
            if (text[start] == ' ') { start++; continue; }
            int origin = start == 0 ? 0 : ends[start - 1], end = start + 1;
            while (end < text.Length && ends[end] - origin <= room) end++;
            if (end < text.Length)
            {
                int space = text.LastIndexOf(' ', end, end - start);
                if (space > start) end = space;
            }
            lines.Add(text.Substring(start, end - start).TrimEnd());
            start = end;
        }
        return lines;
    }

    // The coverage of a whole line of text, 0..255. "margin" is the room left on every side.
    public static int[] Raster(string face, string text, int size, bool bold, bool italic, int width, int height, int margin)
    {
        var raw = new int[width * height];
        var spec = new LOGFONT { Height = -size, Weight = bold ? 700 : 400, Italic = (byte)(italic ? 1 : 0), CharacterSet = 1, Quality = 4, Face = face };
        IntPtr font = CreateFontIndirect(ref spec);
        using (var bmp = new Bitmap(width, height, PixelFormat.Format32bppRgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Black);
                IntPtr hdc = g.GetHdc(), old = SelectObject(hdc, font);
                SetTextColor(hdc, 0x00FFFFFF);
                SetBkMode(hdc, 1);
                SetTextAlign(hdc, 24); // baseline
                TextOut(hdc, margin, height / 2 + size * 2 / 5, text, text.Length);
                SelectObject(hdc, old);
                g.ReleaseHdc(hdc);
            }
            var data = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, bmp.PixelFormat);
            Marshal.Copy(data.Scan0, raw, 0, raw.Length);
            bmp.UnlockBits(data);
        }
        DeleteObject(font);
        for (int i = 0; i < raw.Length; i++) raw[i] &= 255;
        return raw;
    }

    // A line of text and, apart, the light it casts around.
    public static void BuildLine(string face, string text, int size, bool bold, bool italic, int width, int height, int margin,
                                 out byte[] core, out byte[] glow)
    {
        int[] raw = Raster(face, text, size, bold, italic, width, height, margin);
        core = new byte[width * height];
        glow = new byte[width * height];
        for (int i = 0; i < raw.Length; i++) core[i] = (byte)raw[i];
        var near = (int[])raw.Clone();
        BlurAll(near, width, height, Math.Max(1, size / 12));
        BlurAll(raw, width, height, Math.Max(1, margin / 2));
        for (int i = 0; i < raw.Length; i++) glow[i] = (byte)Math.Min(190, near[i] * 45 / 100 + raw[i] * 80 / 100);
    }

    public static void BlurAll(int[] data, int width, int height, int radius)
    {
        var line = new int[Math.Max(width, height)];
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 0; y < height; y++) Blur(data, y * width, 1, width, radius, line);
            for (int x = 0; x < width; x++) Blur(data, x, width, height, radius, line);
        }
    }

    // One grayscale coverage mask of cw x ch per character.
    public static byte[] BuildMask(string face, string chars, int cw, int ch, bool glow, bool bold, bool italic)
    {
        bool film = face == Film, elvish = face == Elvish;
        var result = new byte[chars.Length * cw * ch];
        var spec = new LOGFONT
        {
            Height = -Math.Max(4, (int)(ch * (elvish ? 0.75f : 0.9f))), Weight = bold ? 700 : 400,
            CharacterSet = 1, Quality = 4 /* grayscale antialias */, Face = face
        };
        IntPtr upright = CreateFontIndirect(ref spec);
        spec.Italic = (byte)(italic ? 1 : 0);
        IntPtr slanted = CreateFontIndirect(ref spec);
        for (int i = 0; i < chars.Length; i++)
        {
            string text = chars[i].ToString();
            // Mirrored as in the film. The film font's digits already are.
            bool mirror = film ? !char.IsDigit(chars[i]) && !(chars[i] >= 'A' && chars[i] <= 'Z')
                               : chars[i] >= '\uFF66' && chars[i] <= '\uFF9D';
            // A mirrored italic would lean backwards, so those are slanted after mirroring.
            IntPtr font = mirror ? upright : slanted;
            SIZE size;
            using (var probe = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(probe))
            {
                IntPtr hdc = g.GetHdc(), old = SelectObject(hdc, font);
                GetTextExtentPoint32(hdc, text, 1, out size);
                SelectObject(hdc, old);
                g.ReleaseHdc(hdc);
            }
            int wide = Math.Max(cw, size.Width + (italic && !mirror ? ch / 8 : 0)); // room for the overhang
            using (var drawn = new Bitmap(wide, ch, PixelFormat.Format32bppRgb))
            using (var cell = new Bitmap(cw, ch, PixelFormat.Format32bppRgb))
            {
                using (var g = Graphics.FromImage(drawn))
                {
                    g.Clear(Color.Black);
                    IntPtr hdc = g.GetHdc(), old = SelectObject(hdc, font);
                    SetTextColor(hdc, 0x00FFFFFF);
                    SetBkMode(hdc, 1); // transparent
                    var box = new RECT { Right = wide, Bottom = ch };
                    DrawText(hdc, text, 1, ref box, 0x925); // centered, single line, no clipping or prefix
                    SelectObject(hdc, old);
                    g.ReleaseHdc(hdc);
                }
                using (var g = Graphics.FromImage(cell))
                    g.DrawImage(drawn, new Rectangle(0, 0, cw, ch)); // squeezes wide glyphs
                for (int y = 0; y < ch; y++)
                {
                    int lean = mirror && italic ? (ch / 2 - y) / 5 : 0;
                    for (int x = 0; x < cw; x++)
                    {
                        int from = x - lean;
                        if (from >= 0 && from < cw)
                            result[(i * ch + y) * cw + x] = cell.GetPixel(mirror ? cw - 1 - from : from, y).G;
                    }
                }
            }
        }
        DeleteObject(upright);
        DeleteObject(slanted);
        if (glow) AddGlow(result, cw, ch, Math.Max(1, ch / 14));
        return result;
    }
}
