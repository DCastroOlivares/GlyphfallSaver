using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

public class Settings
{
    const string Key = @"Software\GlyphfallSaver";
    public int Speed = 5;     // 1..10
    public int Density = 5;   // 1..10
    public int Size = 18;     // cell height in pixels, 10..40
    public Color Color = Color.FromArgb(0, 230, 70);
    public Color Background = Color.Black;
    public bool Advanced = false; // simple mode uses one of the presets and keeps the advanced values
    public int Preset = 0;        // 0 classic code, 1 elvish engraving
    public int Direction = 0; // 0 down, 1 up, 2 right, 3 left
    public int Effect = 0;    // 0 rain, 1 soft "engraving", 2 traced by fire
    public int ElvishFont = 0; // font of the elvish preset: 0 Alcarin, 1 Artano
    public bool Joined = false; // false: square grid; true: letters packed along the writing direction
    public bool Bold = false, Italic = false;
    public const string Elvish = "@tengwar"; // FontName value for the Tengwar preset
    public const string Calligraphic = "@artano";
    public static bool IsElvish(string name) { return name == Elvish || name == Calligraphic; }
    public int ColorMode = 0; // 0 fixed, 1 everything cycles together, 2 rainbow (one color per letter)
    public int CharSet = 0;   // 0 katakana, 1 binary, 2 latin, 3 custom
    public int TextMode = 0;     // 0 random letters, 1 the built-in tale, 2 the user's own text
    public string OwnText = "";
    public string CustomChars = "";
    public bool AllMonitors = true;
    public const string DefaultFont = "MS Gothic";
    public string FontName = "";          // "" = film style; else installed family name or .ttf path

    public static Settings Load()
    {
        var s = new Settings();
        using (var k = Registry.CurrentUser.OpenSubKey(Key))
        {
            if (k == null) return s;
            s.Speed = Read(k, "Speed", s.Speed, 1, 10);
            s.Density = Read(k, "Density", s.Density, 1, 10);
            s.Size = Read(k, "Size", s.Size, 10, 40);
            s.Advanced = Read(k, "Advanced", 0, 0, 1) == 1;
            s.Preset = Read(k, "Preset", s.Preset, 0, 1);
            s.Direction = Read(k, "Direction", s.Direction, 0, 3);
            s.Bold = Read(k, "Bold", 0, 0, 1) == 1;
            s.Italic = Read(k, "Italic", 0, 0, 1) == 1;
            s.Joined = Read(k, "Joined", 0, 0, 1) == 1;
            s.Effect = Read(k, "Effect", s.Effect, 0, 2);
            s.ElvishFont = Read(k, "ElvishFont", 0, 0, 1);
            s.ColorMode = Read(k, "ColorMode", s.ColorMode, 0, 2);
            s.CharSet = Read(k, "CharSet", s.CharSet, 0, 3);
            s.AllMonitors = Read(k, "AllMonitors", 1, 0, 1) == 1;
            object color = k.GetValue("Color");
            if (color is int) s.Color = Color.FromArgb(255, Color.FromArgb((int)color));
            s.FontName = k.GetValue("FontName") as string ?? "";
            object back = k.GetValue("Background");
            if (back is int) s.Background = Color.FromArgb(255, Color.FromArgb((int)back));
            s.TextMode = Read(k, "TextMode", 0, 0, 2);
            s.OwnText = k.GetValue("OwnText") as string ?? "";
            s.CustomChars = k.GetValue("CustomChars") as string ?? "";
        }
        return s;
    }

    static int Read(RegistryKey k, string name, int def, int min, int max)
    {
        object v = k.GetValue(name);
        return v is int ? Math.Max(min, Math.Min(max, (int)v)) : def;
    }

    // The text to write, or null for random letters.
    public string SourceText()
    {
        string text = TextMode == 1 ? Tengwar.Tale : TextMode == 2 ? OwnText : "";
        text = string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        return text == "" ? null : text;
    }

    // The glyphs to rain, without spaces; falls back to katakana if the custom set is empty.
    public string Characters()
    {
        if (CharSet == 1) return "01";
        // The film font keeps its katakana on lowercase letters and punctuation; capitals are plain Latin.
        if (CharSet == 0 && FontName == "" && Fonts.FilmAvailable)
            return "abcdefghijklmnopqrstuvwxyz{|}!\"#$%&'()*+,-./:;<=>?[\\]^0123456789Z";
        if (CharSet == 0 && ((FontName == Elvish && Fonts.ElvishAvailable) || (FontName == Calligraphic && Fonts.ArtanoAvailable)))
        {
            var tengwar = new System.Text.StringBuilder(); // ConScript Unicode Registry code points
            for (char c = '\uE000'; c <= '\uE02B'; c++) tengwar.Append(c);
            for (char c = '\uE060'; c <= '\uE069'; c++) tengwar.Append(c);
            return tengwar.ToString();
        }
        if (CharSet == 2) return "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        if (CharSet == 3)
        {
            var custom = new System.Text.StringBuilder();
            foreach (char c in CustomChars)
                if (!char.IsWhiteSpace(c) && !char.IsControl(c) && !char.IsSurrogate(c) && custom.Length < 100)
                    custom.Append(c);
            if (custom.Length > 0) return custom.ToString();
        }
        string chars = "0123456789Z:.=*+-<>|";
        for (char c = '\uFF66'; c <= '\uFF9D'; c++) chars += c; // half-width katakana
        return chars;
    }

    // What is actually shown: the advanced values, or the chosen preset.
    public Settings Effective()
    {
        if (Advanced) return this;
        var p = new Settings { AllMonitors = AllMonitors };
        if (Preset == 1)
        {
            p.FontName = ElvishFont == 1 ? Calligraphic : Elvish;
            p.ElvishFont = ElvishFont;
            p.Direction = 2;
            p.Effect = 2;
            p.TextMode = 1;
            p.Joined = true;
            p.Italic = ElvishFont == 0; // Artano is already slanted
            p.Color = Color.FromArgb(255, 170, 30);
            p.Speed = 3;
            p.Density = 6;
            p.Size = 30;
        }
        return p;
    }

    public void Save()
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
        {
            k.SetValue("Speed", Speed);
            k.SetValue("Density", Density);
            k.SetValue("Size", Size);
            k.SetValue("Advanced", Advanced ? 1 : 0);
            k.SetValue("Preset", Preset);
            k.SetValue("Direction", Direction);
            k.SetValue("Effect", Effect);
            k.SetValue("ElvishFont", ElvishFont);
            k.SetValue("Joined", Joined ? 1 : 0);
            k.SetValue("Bold", Bold ? 1 : 0);
            k.SetValue("Italic", Italic ? 1 : 0);
            k.SetValue("ColorMode", ColorMode);
            k.SetValue("CharSet", CharSet);
            k.SetValue("AllMonitors", AllMonitors ? 1 : 0);
            k.SetValue("Color", Color.ToArgb());
            k.SetValue("CustomChars", CustomChars);
            k.SetValue("TextMode", TextMode);
            k.SetValue("OwnText", OwnText);
            k.SetValue("Background", Background.ToArgb());
            k.SetValue("FontName", FontName);
        }
    }
}

// Spanish when Windows is displayed in Spanish; English for every other language.
static class Language
{
    public static string T(string spanish, string english)
    {
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? spanish : english;
    }
}

// Approximate letter-by-letter transcription of Spanish or English text into Tengwar (ConScript Unicode code points).
// Vowels are marks over the previous consonant, or over a short carrier when there is none.
static class Tengwar
{
    // Original text written for this project, in the user's language.
    public static string Tale { get { return Language.T(SpanishTale, EnglishTale); } }

    const string EnglishTale =
        "Beneath the sleeping mountains burns a flame that no one lit. " +
        "Travellers cross the ancient wood when the moon touches the river, and the stars keep the name of every path. " +
        "A smith with grey hands forged the night in metal and wrote upon it a song of fire. " +
        "Whoever reads it will hear the distant sea, the wind in the towers and the footsteps of forgotten kings. " +
        "Do not fear the shadow, wanderer, for every ember remembers the sun. " +
        "Follow the silver light to the door of stone, leave your fear there and return with the dawn. " +
        "Then the white trees will bloom, and the old song will be told once more beside the hearth.";

    const string SpanishTale =
        "Bajo las monta\u00F1as dormidas arde una llama que nadie encendi\u00F3. " +
        "Los viajeros cruzan el bosque antiguo cuando la luna toca el r\u00EDo, y las estrellas guardan el nombre de cada sendero. " +
        "Un herrero de manos grises forj\u00F3 la noche en metal y escribi\u00F3 en ella un canto de fuego. " +
        "Quien lo lea oir\u00E1 el mar lejano, el viento en las torres y el paso de los reyes olvidados. " +
        "No temas a la sombra, caminante, pues toda brasa recuerda el sol. " +
        "Sigue la luz de plata hasta la puerta de piedra, deja all\u00ED tu miedo y vuelve con el alba. " +
        "Entonces florecer\u00E1n los \u00E1rboles blancos y la vieja canci\u00F3n ser\u00E1 contada otra vez junto al hogar.";

    const char Carrier = '\uE02E';

    public static bool IsMark(char c) { return c >= '\uE040' && c <= '\uE04F'; }

    public static List<string> Words(string text)
    {
        var result = new List<string>();
        foreach (string word in text.Split(' '))
        {
            string written = Write(word);
            int start = 0, letters = 0; // very long words are cut so that they fit on the canvas
            for (int i = 0; i < written.Length; i++)
                if (!IsMark(written[i]) && ++letters > 12)
                {
                    result.Add(written.Substring(start, i - start));
                    start = i;
                    letters = 1;
                }
            if (written.Length > start) result.Add(written.Substring(start));
        }
        return result;
    }

    static string Write(string word)
    {
        // Split accents from vowels but keep the n with tilde.
        string plain = word.ToLowerInvariant().Replace('\u00F1', '\u0001').Normalize(System.Text.NormalizationForm.FormD);
        var letters = new System.Text.StringBuilder();
        foreach (char c in plain)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                letters.Append(c);
        plain = letters.ToString();

        var output = new System.Text.StringBuilder();
        bool free = false; // the last letter can still take a vowel
        for (int i = 0; i < plain.Length; i++)
        {
            char c = plain[i], next = i + 1 < plain.Length ? plain[i + 1] : ' ';
            int vowel = "aeiou".IndexOf(c);
            if (vowel >= 0)
            {
                if (!free) output.Append(Carrier);
                output.Append("\uE040\uE046\uE044\uE04A\uE04C"[vowel]);
                free = false;
                continue;
            }
            string sign;
            if (c == 'c' && next == 'h') { sign = "\uE002"; i++; }
            else if (c == 't' && next == 'h') { sign = "\uE008"; i++; }
            else if (c == 's' && next == 'h') { sign = "\uE00A"; i++; }
            else if (c == 'l' && next == 'l') { sign = "\uE023"; i++; }
            else if (c == 'r' && next == 'r') { sign = "\uE021"; i++; }
            else if ((c == 'q' || c == 'g') && next == 'u' && i + 2 < plain.Length && "ei".IndexOf(plain[i + 2]) >= 0)
            { sign = c == 'q' ? "\uE003" : "\uE007"; i++; }
            else if (c == 'c' && "ei".IndexOf(next) >= 0) sign = "\uE008";
            else if (c == 'g' && "ei".IndexOf(next) >= 0) sign = "\uE00B";
            else if (c >= '0' && c <= '9') sign = ((char)(0xE060 + c - '0')).ToString();
            else
            {
                int at = "tpckqdbgfvjnm\u0001wyrlszhx".IndexOf(c);
                if (at < 0) continue; // punctuation
                sign = "\uE000\uE001\uE003\uE003\uE003\uE004\uE005\uE007\uE009\uE00D\uE00B\uE010\uE011\uE012\uE015\uE016\uE020\uE022\uE024\uE026\uE028\uE003"[at].ToString();
                if (c == 'x') sign += "\uE024";
            }
            output.Append(sign);
            free = true;
        }
        return output.ToString();
    }

    public static List<string> RandomWords(int count)
    {
        var random = new Random(3);
        var result = new List<string>();
        for (int i = 0; i < count; i++)
        {
            var word = new System.Text.StringBuilder();
            for (int n = 2 + random.Next(5); n > 0; n--)
            {
                word.Append((char)(0xE000 + random.Next(36)));
                if (random.Next(5) < 3) word.Append("\uE040\uE042\uE044\uE046"[random.Next(4)]);
            }
            result.Add(word.ToString());
        }
        return result;
    }
}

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

    // Toshi Omagari's Tengwar font, SIL Open Font License 1.1.
    public const string Elvish = "Alcarin Tengwar";
    public const string ElvishAuthor = "Toshi Omagari";
    public const string ElvishPage = "https://github.com/Tosche/Alcarin-Tengwar";

    static bool? filmAvailable, elvishAvailable, artanoAvailable;

    // TENGWAR ARTANO - REMOVE ON REQUEST. By Shankar Sivarajan, with glyphs from Johan Winge's Tengwar Annatar Italic.
    // Its repository states no license; it is included until a rights holder asks otherwise. To withdraw it:
    // delete TengwarArtano.ttf, its "!" line in .gitignore, this block, Settings.Calligraphic and the README credit.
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

    // Forget what was found, after adding a font file.
    public static void Rescan() { filmAvailable = elvishAvailable = artanoAvailable = null; }

    // Only called when the user presses the button.
    public static void DownloadElvish(bool artano)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        using (var web = new WebClient())
        {
            if (artano)
            {
                byte[] file = web.DownloadData("https://raw.githubusercontent.com/shankarsivarajan/TengwarArtano/HEAD/TengwarArtano.ttf");
                File.WriteAllBytes(Path.Combine(Application.StartupPath, "TengwarArtano.ttf"), file);
                return;
            }
            const string root = "https://raw.githubusercontent.com/Tosche/Alcarin-Tengwar/HEAD/";
            byte[] license = web.DownloadData(root + "OFL.txt");
            byte[] font = web.DownloadData(root + "Fonts%20Static/AlcarinTengwar-Regular.ttf");
            File.WriteAllBytes(Path.Combine(Application.StartupPath, "AlcarinTengwar-OFL.txt"), license);
            File.WriteAllBytes(Path.Combine(Application.StartupPath, "AlcarinTengwar-Regular.ttf"), font);
        }
    }

    // Copies a font the user downloaded (.ttf, .otf, or the .zip containing it) next to the program.
    public static bool AddFile(string source, string filePrefix)
    {
        Func<string, bool> wanted = name =>
            (name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".otf", StringComparison.OrdinalIgnoreCase)) &&
            name.Replace(" ", "").Replace("-", "").StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase);
        if (!source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
        {
            if (!wanted(Path.GetFileName(source))) return false;
            File.Copy(source, Path.Combine(Application.StartupPath, Path.GetFileName(source)), true);
            return true;
        }
        using (var zip = ZipFile.OpenRead(source))
            foreach (var entry in zip.Entries)
                if (wanted(entry.Name))
                {
                    entry.ExtractToFile(Path.Combine(Application.StartupPath, entry.Name), true);
                    return true;
                }
        return false;
    }

    // Installed in Windows, or a font file placed next to the program.
    static bool Find(string family, string filePrefix)
    {
        foreach (string file in Directory.GetFiles(Application.StartupPath))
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
            if (System.Text.Encoding.ASCII.GetString(d, entry, 4) != "name") continue;
            int table = u32(entry + 8), strings = table + u16(table + 4);
            string found = null;
            for (int i = 0; i < u16(table + 2); i++)
            {
                int r = table + 6 + i * 12;
                if (u16(r) != 3 || u16(r + 6) != 1) continue; // Windows platform, family name
                string name = System.Text.Encoding.BigEndianUnicode.GetString(d, strings + u16(r + 10), u16(r + 8));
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

    static void Blur(int[] data, int start, int stride, int count, int radius, int[] line)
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

// Lanes of glyph slots, either a square grid or letters packed like writing. Only slots whose look changed are redrawn, so it stays light on large screens.
// Each glyph is stored once as a coverage mask and tinted while it is copied, so any color is free.
public class Rain : IDisposable
{
    const int Levels = 24;    // 0 = black, Levels-1 = brightest
    const int Head = Levels;  // whitish leading glyph
    const int CycleStep = 3;  // degrees of hue
    const int CycleTicks = 8; // ticks per step: a full turn takes about half a minute

    class Drop { public float Y, Speed; public int Column; } // Y runs along the lane, Column picks the lane

    readonly Random rnd;
    readonly int width, height, cw, ch, maskWidth, maskHeight, pitch, slice;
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
    readonly int[] glyph, hue, shown, pixels;
    readonly List<Drop> drops = new List<Drop>();
    readonly float speed, fade;
    GCHandle pin;
    int tick;

    public readonly Bitmap Frame;

    public Rain(int width, int height, Settings s, int cellHeight, int seed)
    {
        rnd = new Random(seed);
        this.width = width;
        this.height = height;
        ch = Math.Max(4, cellHeight);
        cw = Math.Max(3, Settings.IsElvish(s.FontName) ? ch : ch * 3 / 4);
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
        string face = s.FontName == Settings.Calligraphic && Fonts.ArtanoAvailable ? Fonts.Artano
            : Settings.IsElvish(s.FontName) ? (Fonts.ElvishAvailable ? Fonts.Elvish : Settings.DefaultFont)
            : s.FontName != "" ? Fonts.Resolve(s.FontName)
            : Fonts.FilmAvailable ? Fonts.Film : Settings.DefaultFont;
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
                string line;
                if (tengwar) // one letter per cell, without the vowel marks
                {
                    var plain = new System.Text.StringBuilder();
                    foreach (char c in string.Join(" ", list)) if (!Tengwar.IsMark(c)) plain.Append(c);
                    line = plain.ToString();
                }
                else line = text.ToUpperInvariant();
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

        // The bitmap shares memory with the pixel array.
        pixels = new int[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = background.ToArgb();
        pin = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        Frame = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, pin.AddrOfPinnedObject());
    }

    int RandomHue() { return rnd.Next(24) * 15; }

    static Color FromHue(int degrees)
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

    static Color Blend(Color a, Color b, float t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t),
                              (int)(a.B + (b.B - a.B) * t));
    }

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

    public void Step()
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

    public void Dispose()
    {
        Frame.Dispose();
        if (pin.IsAllocated) pin.Free();
    }
}

class RainForm : Form
{
    [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    struct RECT { public int Left, Top, Right, Bottom; }

    readonly Settings settings;
    readonly IntPtr previewParent;
    readonly Timer timer = new Timer { Interval = 33 };
    readonly DateTime started = DateTime.UtcNow;
    Rain rain;
    Point mouseStart;

    bool Preview { get { return previewParent != IntPtr.Zero; } }

    public RainForm(Rectangle bounds, Settings s) : this(s, IntPtr.Zero)
    {
        Bounds = bounds;
        TopMost = true;
    }

    public RainForm(Settings s, IntPtr parent)
    {
        settings = s;
        previewParent = parent;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
        timer.Tick += delegate
        {
            if (Preview && !IsWindow(previewParent)) { Application.Exit(); return; }
            if (rain == null) return;
            rain.Step();
            Invalidate();
        };
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int cell = settings.Size;
        if (Preview)
        {
            SetParent(Handle, previewParent);
            SetWindowLong(Handle, -16, GetWindowLong(Handle, -16) | 0x40000000); // WS_CHILD
            RECT r;
            GetClientRect(previewParent, out r);
            Bounds = new Rectangle(0, 0, r.Right, r.Bottom);
            cell = 8;
        }
        else
        {
            Cursor.Hide();
            mouseStart = Cursor.Position;
        }
        rain = new Rain(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height),
                        settings, cell, Guid.NewGuid().GetHashCode());
        timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (rain == null) e.Graphics.Clear(Color.Black);
        else e.Graphics.DrawImageUnscaled(rain.Frame, 0, 0);
    }

    // Ignore input for the first moment so the click that launched it does not close it.
    void Quit()
    {
        if (!Preview && (DateTime.UtcNow - started).TotalMilliseconds > 600) Application.Exit();
    }

    protected override void OnKeyDown(KeyEventArgs e) { Quit(); }
    protected override void OnMouseDown(MouseEventArgs e) { Quit(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Quit(); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point p = Cursor.Position;
        if (Math.Abs(p.X - mouseStart.X) + Math.Abs(p.Y - mouseStart.Y) > 12) Quit();
    }
}

// Black cover for secondary monitors when the rain is limited to the primary one.
class BlankForm : Form
{
    public BlankForm(Rectangle bounds, Color background)
    {
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = background;
        Bounds = bounds;
        MouseDown += delegate { Application.Exit(); };
        KeyDown += delegate { Application.Exit(); };
    }
}

// Runs the real animation inside the settings window, at actual glyph size.
class PreviewPanel : Control
{
    readonly Timer timer = new Timer { Interval = 33 };
    Rain rain;

    public PreviewPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        timer.Tick += delegate { if (rain != null) { rain.Step(); Invalidate(); } };
        timer.Start();
    }

    public void Apply(Settings s)
    {
        if (rain != null) rain.Dispose();
        rain = new Rain(Math.Max(1, Width), Math.Max(1, Height), s, s.Size, 7);
        for (int i = 0; i < 90; i++) rain.Step(); // start with the screen already raining
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (rain == null) e.Graphics.Clear(Color.Black);
        else e.Graphics.DrawImageUnscaled(rain.Frame, 0, 0);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            if (rain != null) rain.Dispose();
            rain = null;
        }
        base.Dispose(disposing);
    }
}

class SettingsForm : Form
{
    readonly Panel options = new Panel { Location = new Point(0, 152), Size = new Size(360, 446) };

    public SettingsForm()
    {
        var s = Settings.Load();
        Text = "GlyphfallSaver";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(820, 648);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        // Three choices; only "Personalizado" shows the detailed options below.
        var classic = Radio(Language.T("C\u00F3digo cl\u00E1sico", "Classic code"), 10, !s.Advanced && s.Preset == 0);
        var elven = Radio(Language.T("Grabado \u00E9lfico", "Elvish engraving"), 68, !s.Advanced && s.Preset == 1);
        var own = Radio(Language.T("Personalizado", "Custom"), 126, s.Advanced);

        // Under each preset: what it looks like and who made its font.
        var classicNote = Note(34, 32, 326);
        var elvenNote = Note(34, 90, 232);
        var elvenFont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 66), Width = 206 };
        elvenFont.Items.AddRange(new object[] { Language.T("Letra: Alcarin", "Lettering: Alcarin"), Language.T("Letra: Artano (caligr\u00E1fica)", "Lettering: Artano (calligraphic)") });
        elvenFont.SelectedIndex = s.ElvishFont;
        Controls.Add(elvenFont);
        var classicWeb = SmallButton(Language.T("Ir a la web", "Visit website"), 150, 8, 90);
        var classicAdd = SmallButton(Language.T("A\u00F1adir archivo...", "Add file..."), 244, 8, 112);
        var elvenGet = SmallButton(Language.T("Descargar", "Download"), 268, 100, 88);

        var speed = Slider(Language.T("Velocidad", "Speed"), 0, 1, 10, s.Speed);
        var density = Slider(Language.T("Densidad", "Density"), 28, 1, 10, s.Density);
        var size = Slider(Language.T("Tama\u00F1o de letra", "Letter size"), 56, 10, 40, s.Size);
        var direction = Choice(Language.T("Direcci\u00F3n", "Direction"), 88, s.Direction, Language.T("Hacia abajo", "Down"), Language.T("Hacia arriba", "Up"), Language.T("Hacia la derecha", "Right"), Language.T("Hacia la izquierda", "Left"));
        var effect = Choice(Language.T("Estilo", "Style"), 116, s.Effect, Language.T("Lluvia: golpe y estela", "Rain: bright head and trail"), Language.T("Grabado: surge y se desvanece", "Engraving: fades in and out"), Language.T("Fuego: se traza con brasas", "Fire: traced with embers"));
        var letters = Choice(Language.T("Letras", "Spacing"), 144, s.Joined ? 1 : 0, Language.T("En cuadr\u00EDcula", "On a grid"), Language.T("Unidas, como escritura", "Joined, like handwriting"));
        var mode = Choice(Language.T("Modo de color", "Color mode"), 172, s.ColorMode, Language.T("Un color fijo", "Single color"), Language.T("Cambiante (todo a la vez)", "Cycling (all together)"), Language.T("Arco\u00EDris (cada letra)", "Rainbow (each letter)"));

        var colorLabel = AddLabel("Color", 202);
        var color = Swatch(s.Color, 198);
        mode.SelectedIndexChanged += delegate { color.Visible = colorLabel.Visible = mode.SelectedIndex == 0; };
        color.Visible = colorLabel.Visible = s.ColorMode == 0;
        AddLabel(Language.T("Fondo", "Back"), 202).Left = 225;
        var back = Swatch(s.Background, 198);
        back.Left = 270;
        back.Width = color.Width = 75;

        var style = Choice(Language.T("Fuente", "Font"), 234, s.FontName == "" ? 0 : s.FontName == Settings.Elvish ? 1 : s.FontName == Settings.Calligraphic ? 2 : 3,
                           Language.T("Cl\u00E1sica", "Classic"), Language.T("\u00C9lfica (Alcarin)", "Elvish (Alcarin)"), Language.T("\u00C9lfica (Artano)", "Elvish (Artano)"), Language.T("Personalizada", "Custom"));
        var systemLabel = AddLabel(Language.T("Fuente del sistema", "System font"), 264);
        var fonts = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, 260), Width = 175, DropDownWidth = 260 };
        foreach (string family in Fonts.Families()) fonts.Items.Add(family);
        string current = s.FontName != "" && !Settings.IsElvish(s.FontName) ? s.FontName : Settings.DefaultFont;
        if (!fonts.Items.Contains(current)) fonts.Items.Add(current);
        fonts.SelectedItem = current;
        options.Controls.Add(fonts);
        var browse = new Button { Text = "...", Location = new Point(315, 259), Size = new Size(30, 25) };
        new ToolTip().SetToolTip(browse, Language.T("Usar un archivo .ttf u .otf", "Use a .ttf or .otf file"));
        browse.Click += delegate
        {
            using (var dialog = new OpenFileDialog { Filter = Language.T("Fuentes (*.ttf;*.otf)|*.ttf;*.otf", "Fonts (*.ttf;*.otf)|*.ttf;*.otf") })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (!fonts.Items.Contains(dialog.FileName)) fonts.Items.Add(dialog.FileName);
                    fonts.SelectedItem = dialog.FileName;
                }
        };
        options.Controls.Add(browse);
        var hint = new LinkLabel { Location = new Point(135, 257), Size = new Size(220, 36), ForeColor = SystemColors.GrayText };
        options.Controls.Add(hint);
        var download = new Button { Text = Language.T("Descargar", "Download"), Location = new Point(135, 292), Size = new Size(90, 26) };
        var addFile = new Button { Text = Language.T("A\u00F1adir archivo...", "Add file..."), Location = new Point(230, 292), Size = new Size(115, 26) };
        options.Controls.Add(download);
        options.Controls.Add(addFile);

        var textMode = Choice(Language.T("Texto", "Text"), 328, s.TextMode, Language.T("Aleatorio", "Random"), Language.T("Relato \u00E9lfico", "Elvish tale"), Language.T("Texto propio", "Your own text"));
        AddLabel(Language.T("Caracteres", "Characters"), 358);
        var set = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, 354), Width = 210 };
        set.Items.AddRange(new object[] { Language.T("Los de la fuente", "From the font"), Language.T("Binario", "Binary"), Language.T("Letras y n\u00FAmeros", "Letters and numbers"), Language.T("Personalizados", "Custom") });
        set.SelectedIndex = s.CharSet;
        options.Controls.Add(set);
        // One box for both: the custom characters, or the user's own text.
        var customLabel = AddLabel(Language.T("Personalizados", "Custom"), 388);
        var custom = new TextBox { Location = new Point(135, 384), Width = 210 };
        options.Controls.Add(custom);
        string ownChars = s.CustomChars, ownText = s.OwnText;
        bool filling = false;
        Action fillBox = delegate
        {
            bool own2 = textMode.SelectedIndex == 2;
            filling = true;
            set.Enabled = textMode.SelectedIndex == 0;
            custom.Enabled = own2 || (set.Enabled && set.SelectedIndex == 3);
            customLabel.Text = own2 ? Language.T("Tu texto", "Your text") : Language.T("Personalizados", "Custom");
            custom.MaxLength = own2 ? 1000 : 100;
            custom.Text = own2 ? ownText : ownChars;
            filling = false;
        };
        custom.TextChanged += delegate
        {
            if (filling) return;
            if (textMode.SelectedIndex == 2) ownText = custom.Text; else ownChars = custom.Text;
        };
        fillBox();
        set.SelectedIndexChanged += delegate { fillBox(); };
        textMode.SelectedIndexChanged += delegate { fillBox(); };
        AddLabel(Language.T("Estilo de letra", "Letter style"), 418);
        var bold = new CheckBox { Text = Language.T("Negrita", "Bold"), Checked = s.Bold, AutoSize = true, Location = new Point(135, 416) };
        var italic = new CheckBox { Text = Language.T("Cursiva", "Italic"), Checked = s.Italic, AutoSize = true, Location = new Point(230, 416) };
        options.Controls.Add(bold);
        options.Controls.Add(italic);
        Controls.Add(options);
        letters.Enabled = direction.SelectedIndex >= 2;
        direction.SelectedIndexChanged += delegate { letters.Enabled = direction.SelectedIndex >= 2; };

        var monitors = new CheckBox { Text = Language.T("Lluvia en todos los monitores", "Show on all monitors"), Checked = s.AllMonitors, AutoSize = true, Location = new Point(15, 612) };
        Controls.Add(monitors);
        var preview = new PreviewPanel { Location = new Point(365, 15), Size = new Size(440, 578) };
        Controls.Add(preview);
        var ok = new Button { Text = Language.T("Aceptar", "OK"), Location = new Point(635, 608), Size = new Size(80, 27) };
        var cancel = new Button { Text = Language.T("Cancelar", "Cancel"), Location = new Point(725, 608), Size = new Size(80, 27), DialogResult = DialogResult.Cancel };

        Action fontHelp = delegate
        {
            Credit(classicNote, Language.T("Lluvia verde que cae, como en la pel\u00EDcula.", "Green code falling down the screen."),
                   Fonts.FilmAvailable ? Language.T("Fuente de ", "Font by ") + Fonts.FilmAuthor + "." : Language.T("Sin la fuente de ", "Missing the font by ") + Fonts.FilmAuthor + ".",
                   Fonts.FilmAuthor);
            bool ring = elvenFont.SelectedIndex == 1;
            string elvenAuthor = ring ? Fonts.ArtanoAuthor : Fonts.ElvishAuthor;
            bool elvenHere = ring ? Fonts.ArtanoAvailable : Fonts.ElvishAvailable;
            Credit(elvenNote, Language.T("Escritura que traza el fuego, con brasas.", "Writing traced by fire, with embers."),
                   (elvenHere ? Language.T("Fuente de ", "Font by ") : Language.T("Falta la de ", "Missing: font by ")) + elvenAuthor + ".", elvenAuthor);
            classicWeb.Visible = classicAdd.Visible = !Fonts.FilmAvailable;
            elvenGet.Visible = !elvenHere;

            int pick = style.SelectedIndex;
            bool system = pick == 3, here = pick == 0 ? Fonts.FilmAvailable : pick == 1 ? Fonts.ElvishAvailable : Fonts.ArtanoAvailable;
            systemLabel.Visible = fonts.Visible = browse.Visible = system;
            hint.Visible = !system;
            string name = pick == 0 ? Fonts.Film : pick == 1 ? Fonts.Elvish : Fonts.Artano;
            string author = pick == 0 ? Fonts.FilmAuthor : pick == 1 ? Fonts.ElvishAuthor : Fonts.ArtanoAuthor;
            Credit(hint, null, (here ? "" : Language.T("Falta ", "Missing ")) + name + Language.T(", de ", ", by ") + author + ".", author);
            download.Visible = addFile.Visible = !system && !here;
            // FontSpace refuses downloads from programs, so the film font can only be fetched in the browser.
            download.Text = pick == 0 ? Language.T("Ir a la web", "Visit website") : Language.T("Descargar", "Download");
        };

        Action collect = delegate
        {
            s.Speed = speed.Value; s.Density = density.Value; s.Size = size.Value;
            s.ColorMode = mode.SelectedIndex; s.Color = color.BackColor; s.Background = back.BackColor;
            s.CharSet = set.SelectedIndex; s.CustomChars = ownChars;
            s.TextMode = textMode.SelectedIndex; s.OwnText = ownText;
            s.AllMonitors = monitors.Checked;
            s.Advanced = own.Checked;
            if (!own.Checked) s.Preset = elven.Checked ? 1 : 0;
            s.FontName = style.SelectedIndex == 0 ? "" : style.SelectedIndex == 1 ? Settings.Elvish
                : style.SelectedIndex == 2 ? Settings.Calligraphic : (string)fonts.SelectedItem;
            s.ElvishFont = elvenFont.SelectedIndex;
            s.Direction = direction.SelectedIndex; s.Effect = effect.SelectedIndex; s.Joined = letters.SelectedIndex == 1;
            s.Bold = bold.Checked; s.Italic = italic.Checked;
        };
        EventHandler refresh = delegate { collect(); preview.Apply(s.Effective()); };
        EventHandler switched = delegate
        {
            options.Visible = own.Checked;
            fontHelp();
            refresh(null, EventArgs.Empty);
        };
        Action rescan = delegate { Fonts.Rescan(); switched(null, EventArgs.Empty); };

        classicNote.LinkClicked += delegate { Open(Fonts.FilmPage); };
        elvenNote.LinkClicked += delegate { Open(elvenFont.SelectedIndex == 1 ? Fonts.ArtanoPage : Fonts.ElvishPage); };
        hint.LinkClicked += delegate { Open(style.SelectedIndex == 0 ? Fonts.FilmPage : style.SelectedIndex == 1 ? Fonts.ElvishPage : Fonts.ArtanoPage); };
        classicWeb.Click += delegate { Open(Fonts.FilmPage); };
        classicAdd.Click += delegate { if (AddFont("MatrixCodeNfi")) rescan(); };
        elvenGet.Click += delegate { if (FetchElvish(elvenFont.SelectedIndex == 1)) rescan(); };
        elvenFont.SelectedIndexChanged += switched;
        download.Click += delegate
        {
            if (style.SelectedIndex == 0) Open(Fonts.FilmPage);
            else if (FetchElvish(style.SelectedIndex == 2)) rescan();
        };
        addFile.Click += delegate
        {
            int pick = style.SelectedIndex;
            if (AddFont(pick == 1 ? "AlcarinTengwar" : pick == 2 ? "TengwarArtano" : "MatrixCodeNfi")) rescan();
        };

        foreach (var box in new[] { mode, set, fonts, direction, effect, letters, textMode }) box.SelectedIndexChanged += refresh;
        foreach (var bar in new[] { speed, density, size }) bar.ValueChanged += refresh;
        style.SelectedIndexChanged += switched;
        classic.CheckedChanged += switched;
        elven.CheckedChanged += switched;
        own.CheckedChanged += switched;
        custom.TextChanged += refresh;
        bold.CheckedChanged += refresh;
        italic.CheckedChanged += refresh;
        color.BackColorChanged += refresh;
        back.BackColorChanged += refresh;
        Load += switched; // after DPI scaling, so the preview has its final size

        ok.Click += delegate
        {
            collect();
            s.Save();
            Close();
        };
        cancel.Click += delegate { Close(); };
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    // A grey line or two where only the author's name is a link.
    static void Credit(LinkLabel label, string description, string credit, string author)
    {
        label.Text = description == null ? credit : description + "\n" + credit;
        label.LinkArea = new LinkArea(label.Text.IndexOf(author), author.Length);
    }

    RadioButton Radio(string text, int y, bool selected)
    {
        var radio = new RadioButton { Text = text, AutoSize = true, Checked = selected, Location = new Point(15, y) };
        Controls.Add(radio);
        return radio;
    }

    LinkLabel Note(int x, int y, int width)
    {
        var note = new LinkLabel { Location = new Point(x, y), Size = new Size(width, 34), ForeColor = SystemColors.GrayText };
        Controls.Add(note);
        return note;
    }

    Button SmallButton(string text, int x, int y, int width)
    {
        var button = new Button { Text = text, Location = new Point(x, y), Size = new Size(width, 24), Visible = false };
        Controls.Add(button);
        return button;
    }

    Button Swatch(Color value, int y)
    {
        var button = new Button { BackColor = value, FlatStyle = FlatStyle.Flat, Location = new Point(135, y), Size = new Size(80, 26) };
        button.Click += delegate
        {
            using (var dialog = new ColorDialog { Color = button.BackColor, FullOpen = true })
                if (dialog.ShowDialog(this) == DialogResult.OK) button.BackColor = dialog.Color;
        };
        options.Controls.Add(button);
        return button;
    }

    bool FetchElvish(bool artano)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            Fonts.DownloadElvish(artano);
            return true;
        }
        catch (Exception ex)
        {
            if (!(ex is WebException || ex is IOException || ex is UnauthorizedAccessException)) throw;
            if (MessageBox.Show(this, Language.T("No se pudo descargar: ", "Could not download: ") + ex.Message + Language.T("\n\n\u00BFAbrir la p\u00E1gina de la fuente?", "\n\nOpen the font's web page?"),
                    Text, MessageBoxButtons.YesNo) == DialogResult.Yes) Open(artano ? Fonts.ArtanoPage : Fonts.ElvishPage);
            return false;
        }
        finally { Cursor = Cursors.Default; }
    }

    bool AddFont(string prefix)
    {
        using (var dialog = new OpenFileDialog { Filter = Language.T("Fuente o .zip|*.ttf;*.otf;*.zip", "Font or .zip|*.ttf;*.otf;*.zip") })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return false;
            try
            {
                if (Fonts.AddFile(dialog.FileName, prefix)) return true;
                MessageBox.Show(this, Language.T("Ese archivo no contiene la fuente esperada.", "That file does not contain the expected font."), Text);
            }
            catch (Exception ex)
            {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)) throw;
                MessageBox.Show(this, Language.T("No se pudo a\u00F1adir: ", "Could not add: ") + ex.Message, Text);
            }
            return false;
        }
    }

    void Open(string page)
    {
        try { System.Diagnostics.Process.Start(page); }
        catch (System.ComponentModel.Win32Exception) { MessageBox.Show(this, page, Text); }
    }

    ComboBox Choice(string label, int y, int selected, params object[] items)
    {
        AddLabel(label, y);
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, y - 4), Width = 210 };
        box.Items.AddRange(items);
        box.SelectedIndex = selected;
        options.Controls.Add(box);
        return box;
    }

    Label AddLabel(string text, int y)
    {
        var label = new Label { Text = text, Location = new Point(12, y), AutoSize = true };
        options.Controls.Add(label);
        return label;
    }

    TrackBar Slider(string label, int y, int min, int max, int value)
    {
        AddLabel(label, y + 4);
        var t = new TrackBar { AutoSize = false, Minimum = min, Maximum = max, Value = value, Location = new Point(125, y), Size = new Size(225, 28), TickStyle = TickStyle.None };
        options.Controls.Add(t);
        return t;
    }
}

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); }
        catch (EntryPointNotFoundException) { SetProcessDPIAware(); }
        Application.EnableVisualStyles();

        // Windows passes /s (run), /p <hwnd> (preview) or /c[:hwnd] (configure).
        string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "/c";
        if (mode.StartsWith("/s"))
        {
            var s = Settings.Load().Effective();
            foreach (var screen in Screen.AllScreens)
            {
                Form form = s.AllMonitors || screen.Primary
                    ? (Form)new RainForm(screen.Bounds, s)
                    : new BlankForm(screen.Bounds, s.Background);
                form.Show();
            }
            Application.Run(); // any window calls Application.Exit on input
        }
        else if (mode.StartsWith("/p"))
        {
            long hwnd;
            string value = args.Length > 1 ? args[1] : mode.Substring(2).TrimStart(':');
            if (long.TryParse(value, out hwnd))
                Application.Run(new RainForm(Settings.Load().Effective(), new IntPtr(hwnd)));
        }
        else Application.Run(new SettingsForm());
    }
}
