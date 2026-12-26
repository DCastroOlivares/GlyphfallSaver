using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("GlyphfallSaver")]
[assembly: AssemblyProduct("GlyphfallSaver")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Daniel Castro Olivares")]
[assembly: AssemblyVersion("1.0.0")]

public class Settings
{
    const string Key = @"Software\GlyphfallSaver";
    public int Speed = 5;     // 1..10
    public int Density = 5;   // 1..10
    public int Size = 18;     // cell height in pixels, 10..40
    public Color Color = Color.FromArgb(0, 230, 70);
    public Color Background = Color.Black;
    public bool Advanced = false; // simple mode uses one of the presets and keeps the advanced values
    public int Preset = 0;        // 0 classic code, 1 elvish engraving, 2 hologram, 3 stone runes, 4 retro terminal, 5 hacker, 6 vibe coding, 7 star chronicle
    public int Direction = 0; // 0 down, 1 up, 2 right, 3 left
    public int Effect = 0;    // 0 rain, 1 soft "engraving", 2 traced by fire, 3 hologram with a lit backdrop, 4 hologram on a plain one, 5 carved in stone, 6 old terminal, 7 desktop with code windows, 8 desktop with an assistant, 9 text that climbs away among the stars
    public bool Curved = true; // the glass of the old terminal
    public int Windows = 4;    // 1..4, of the two desktops
    public bool VariedColors = true; // there, each kind of word has its color; otherwise, tones of a single one
    public int Tilt = 5;       // 1..10, how much the text of the chronicle leans back
    public bool Nebula = true; // behind it, as well as the stars (their number is the density)
    public int ChronicleFont = 0, ChronicleText = 9; // of its preset: 0 News Cycle, 1 Aurebesh; and the text, like TextMode
    public int ElvishFont = 0; // font of the elvish preset: 0 Alcarin, 1 Artano
    public bool Joined = false; // false: square grid; true: letters packed along the writing direction
    public bool Bold = false, Italic = false;
    public const string Elvish = "@tengwar"; // FontName value for the Tengwar preset
    public const string Calligraphic = "@artano";
    public const string Aurebesh = "@aurebesh";
    public const string Runes = "@runes";
    public const string Terminal = "@terminal";
    public const string Code = "@code";
    public const string News = "@news";
    public static bool IsElvish(string name) { return name == Elvish || name == Calligraphic; }
    public int ColorMode = 0; // 0 fixed, 1 everything cycles together, 2 rainbow (one color per letter)
    public int CharSet = 0;   // 0 katakana, 1 binary, 2 latin, 3 custom
    public int TextMode = 0;     // 0 random letters, 1 the built-in tale, 2 the user's own text, 3 the built-in reports, 4 the verses of the runes, 5 the logs of the terminal, 6 lorem ipsum, 7 the programs of the hacker, 8 the conversations with the assistant, 9 endless chronicles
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
            s.Preset = Read(k, "Preset", s.Preset, 0, 7);
            s.Direction = Read(k, "Direction", s.Direction, 0, 3);
            s.Bold = Read(k, "Bold", 0, 0, 1) == 1;
            s.Italic = Read(k, "Italic", 0, 0, 1) == 1;
            s.Joined = Read(k, "Joined", 0, 0, 1) == 1;
            s.Effect = Read(k, "Effect", s.Effect, 0, 9);
            s.Curved = Read(k, "Curved", 1, 0, 1) == 1;
            s.Windows = Read(k, "Windows", s.Windows, 1, 4);
            s.VariedColors = Read(k, "VariedColors", 1, 0, 1) == 1;
            s.ElvishFont = Read(k, "ElvishFont", 0, 0, 1);
            s.Tilt = Read(k, "Tilt", s.Tilt, 1, 10);
            s.Nebula = Read(k, "Nebula", 1, 0, 1) == 1;
            s.ChronicleFont = Read(k, "ChronicleFont", 0, 0, 1);
            s.ChronicleText = Read(k, "ChronicleText", s.ChronicleText, 0, 9);
            s.ColorMode = Read(k, "ColorMode", s.ColorMode, 0, 2);
            s.CharSet = Read(k, "CharSet", s.CharSet, 0, 3);
            s.AllMonitors = Read(k, "AllMonitors", 1, 0, 1) == 1;
            object color = k.GetValue("Color");
            if (color is int) s.Color = Color.FromArgb(255, Color.FromArgb((int)color));
            s.FontName = k.GetValue("FontName") as string ?? "";
            object back = k.GetValue("Background");
            if (back is int) s.Background = Color.FromArgb(255, Color.FromArgb((int)back));
            s.TextMode = Read(k, "TextMode", 0, 0, 9);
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
        string text = TextMode == 1 ? Tengwar.Tale : TextMode == 2 ? OwnText : TextMode == 3 ? Reports.Fill(Reports.Text.Replace(">", ""), new Random(4)) : TextMode == 4 ? global::Runes.Tale
            : TextMode == 5 ? Reports.Fill(Logs.Lines.Replace(">", ""), new Random(4)) : TextMode == 6 ? Lorem.Text : TextMode == 7 ? Programs.Lines : TextMode == 8 ? Stories.Lines.Replace(">", "") : TextMode == 9 ? Chronicles.Lines.Replace(">", "") : "";
        text = string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        return text == "" ? null : text;
    }

    // The same text as separate paragraphs, for the styles that write in lines; ">" marks a heading.
    public string[] Paragraphs()
    {
        if (TextMode == 2) // the user may write several, one in each line
        {
            var own = new List<string>();
            foreach (string part in OwnText.Split('\n'))
            {
                string line = string.Join(" ", part.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
                if (line != "" && line != ">") own.Add(line);
            }
            return own.Count == 0 ? null : own.ToArray();
        }
        string text = TextMode == 3 ? Reports.Text : TextMode == 4 ? global::Runes.Tale : TextMode == 5 ? Logs.Lines : TextMode == 6 ? Lorem.Text : TextMode == 7 ? Programs.Lines : TextMode == 8 ? Stories.Lines : TextMode == 9 ? Chronicles.Lines : SourceText();
        return text == null ? null : text.Split('\n');
    }

    // The family to draw with, or the default one when the chosen font is missing.
    public string Face()
    {
        if (FontName == Calligraphic && Fonts.ArtanoAvailable) return Fonts.Artano;
        if (IsElvish(FontName)) return Fonts.ElvishAvailable ? Fonts.Elvish : DefaultFont;
        if (FontName == Aurebesh) return Fonts.AurebeshAvailable ? Fonts.Aurebesh : DefaultFont;
        if (FontName == Runes) return Fonts.RunesAvailable ? Fonts.Runes : DefaultFont;
        if (FontName == Terminal) return Fonts.TerminalAvailable ? Fonts.Terminal : DefaultFont;
        if (FontName == News) return Fonts.NewsAvailable ? Fonts.News : DefaultFont;
        if (FontName == Code) return Fonts.CodeAvailable ? Fonts.Code : DefaultFont;
        if (FontName != "") return Fonts.Resolve(FontName);
        return Fonts.FilmAvailable ? Fonts.Film : DefaultFont;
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
            var tengwar = new StringBuilder(); // ConScript Unicode Registry code points
            for (char c = '\uE000'; c <= '\uE02B'; c++) tengwar.Append(c);
            for (char c = '\uE060'; c <= '\uE069'; c++) tengwar.Append(c);
            return tengwar.ToString();
        }
        // Letters without C, then the runes for pairs of letters, which are on the digits.
        if (CharSet == 0 && FontName == Runes && Fonts.RunesAvailable) return "abdefghijklmnopqrstuvwxyz123456789";
        if (CharSet == 0 && ((FontName == Terminal && Fonts.TerminalAvailable) || (FontName == Code && Fonts.CodeAvailable))) return "0123456789ABCDEF{}[]()<>/\\|$%#@!?;:=+-*^_.,";
        if (CharSet == 2 || (CharSet == 0 && ((FontName == Aurebesh && Fonts.AurebeshAvailable) || (FontName == News && Fonts.NewsAvailable)))) return "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        if (CharSet == 3)
        {
            var custom = new StringBuilder();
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
        else if (Preset == 2)
        {
            p.FontName = Aurebesh;
            p.Effect = 3;
            p.TextMode = 3;
            p.Color = Color.FromArgb(90, 190, 255);
            p.Background = Color.FromArgb(2, 6, 14);
            p.Density = 6;
            p.Size = 32;
        }
        else if (Preset == 3)
        {
            p.FontName = Runes;
            p.Effect = 5;
            p.TextMode = 4;
            p.Color = Color.FromArgb(60, 150, 255);
            p.Background = Color.FromArgb(28, 34, 40);
            p.Size = 38;
        }
        else if (Preset == 4)
        {
            p.FontName = Terminal;
            p.Effect = 6;
            p.TextMode = 5;
            p.Color = Color.FromArgb(66, 255, 125);
            p.Density = 9;
            p.Size = 36;
        }
        else if (Preset == 5)
        {
            p.FontName = Code;
            p.Effect = 7;
            p.TextMode = 7;
            p.Color = Color.FromArgb(60, 240, 130);
            p.Background = Color.FromArgb(7, 10, 14);
            p.Size = 23;
        }
        else if (Preset == 6)
        {
            p.FontName = Code;
            p.Effect = 8;
            p.TextMode = 8;
            p.Windows = 3;
            p.Color = Color.FromArgb(178, 150, 255);
            p.Background = Color.FromArgb(15, 13, 24);
            p.Size = 22;
        }
        else if (Preset == 7)
        {
            p.FontName = ChronicleFont == 1 ? Aurebesh : News;
            p.ChronicleFont = ChronicleFont;
            p.ChronicleText = p.TextMode = ChronicleText;
            p.OwnText = OwnText;
            p.Effect = 9;
            p.Bold = ChronicleFont == 0;
            p.Color = Color.FromArgb(255, 201, 60);
            p.Background = Color.FromArgb(3, 3, 8);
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
            k.SetValue("Curved", Curved ? 1 : 0);
            k.SetValue("Windows", Windows);
            k.SetValue("VariedColors", VariedColors ? 1 : 0);
            k.SetValue("ElvishFont", ElvishFont);
            k.SetValue("Tilt", Tilt);
            k.SetValue("Nebula", Nebula ? 1 : 0);
            k.SetValue("ChronicleFont", ChronicleFont);
            k.SetValue("ChronicleText", ChronicleText);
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

// Original texts written for this project: imaginary status reports, in the user's language.
// ">" marks a heading and "#" stands for a random digit.
static class Reports
{
    public static string Text { get { return Language.T(Spanish, English); } }

    public static string Fill(string text, Random random)
    {
        var filled = new StringBuilder(text);
        for (int i = 0; i < filled.Length; i++) if (filled[i] == '#') filled[i] = (char)('0' + random.Next(10));
        return filled.ToString();
    }

    const string Spanish =
        ">Informe de navegaci\u00F3n ####\n" +
        "Rumbo ###.# velocidad estable\nPosici\u00F3n fijada con tres balizas\nSin obst\u00E1culos en la ruta prevista\n" +
        "Llegada estimada en ##:##:##\nCorrecci\u00F3n de deriva: #.## grados\nPiloto autom\u00E1tico activado\n" +
        ">Estado de la nave\n" +
        "Casco \u00EDntegro al ## por ciento\nMotor principal en marcha\nMotor auxiliar en espera\n" +
        "Reserva de energ\u00EDa: ## por ciento\nTemperatura del n\u00FAcleo: ### grados\nPresi\u00F3n normal en cubierta #\n" +
        ">Comunicaciones\n" +
        "Se\u00F1al d\u00E9bil en el sector ##\nEnlace con la baliza perdido\nReintentando contacto...\n" +
        "Canal ## abierto\nMensaje recibido sin remitente\nDescifrando: ## por ciento\n" +
        ">Registro de a bordo ###\n" +
        "Tripulaci\u00F3n: ## a bordo\nCarga asegurada en bodega #\nCambio de guardia completado\n" +
        "Agua y aire para ## d\u00EDas\nTodo en calma esta noche\nFin de la transmisi\u00F3n";

    const string English =
        ">Navigation report ####\n" +
        "Heading ###.# speed steady\nPosition fixed on three beacons\nNo obstacles on the planned route\n" +
        "Estimated arrival in ##:##:##\nDrift correction: #.## degrees\nAutopilot engaged\n" +
        ">Vessel status\n" +
        "Hull intact at ## percent\nMain engine running\nAuxiliary engine on standby\n" +
        "Power reserve: ## percent\nCore temperature: ### degrees\nNormal pressure on deck #\n" +
        ">Communications\n" +
        "Weak signal in sector ##\nBeacon link lost\nRetrying contact...\n" +
        "Channel ## open\nMessage received, sender unknown\nDecoding: ## percent\n" +
        ">Ship's log ###\n" +
        "Crew: ## on board\nCargo secured in hold #\nWatch change completed\n" +
        "Water and air for ## days\nAll quiet tonight\nEnd of transmission";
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
        string plain = word.ToLowerInvariant().Replace('\u00F1', '\u0001').Normalize(NormalizationForm.FormD);
        var letters = new StringBuilder();
        foreach (char c in plain)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                letters.Append(c);
        plain = letters.ToString();

        var output = new StringBuilder();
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
            var word = new StringBuilder();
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

// Text for the carved runes: the font has no C, accents or capitals, and its numerals are on the top row of letters.
static class Runes
{
    // Original verses written for this project, in the user's language.
    public static string Tale { get { return Language.T(SpanishTale, EnglishTale); } }

    const string EnglishTale =
        "The mountain keeps the voice\nof those who carved the dawn\nunder the ice a light is sleeping\nand wakes when it is named\n" +
        "Nine winters struck this wall\nand nine times it stood\nwhat is written in stone\nneeds no one to remember it\n" +
        "Lay your hand on the cold rock\nand listen to it breathe\nolder than the first river\nis the word that waits here\n" +
        "Wings of storm crossed the sky\nand left their mark behind\nwhoever follows the blue glow\nwill find the hidden door\n" +
        "Sleep now traveller by the fire\nthe wall will watch the night\nand when the last star fades\nthe stone will be silent again";

    const string SpanishTale =
        "La monta\u00F1a guarda la voz\nde quienes tallaron el alba\nbajo el hielo duerme una luz\ny despierta si la nombras\n" +
        "Nueve inviernos la golpearon\ny nueve veces sigui\u00F3 en pie\nlo que se escribe en la piedra\nno necesita memoria\n" +
        "Apoya la mano en la roca\ny escucha c\u00F3mo respira\nm\u00E1s vieja que el primer r\u00EDo\nes la palabra que espera\n" +
        "Alas de tormenta cruzaron\ny dejaron aqu\u00ED su marca\nquien siga el brillo azul\nhallar\u00E1 la puerta oculta\n" +
        "Duerme viajero junto al fuego\nel muro vela la noche\ny al irse la \u00FAltima estrella\nla piedra volver\u00E1 a callar";

    public static string Write(string text)
    {
        string plain = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var output = new StringBuilder();
        for (int i = 0; i < plain.Length; i++)
        {
            char c = plain[i], next = i + 1 < plain.Length ? plain[i + 1] : ' ';
            if (c == 'c') output.Append(next == 'e' || next == 'i' ? 's' : 'k');
            else if (c >= '0' && c <= '9') output.Append("PQWERTYUIO"[c - '0']);
            else if ((c >= 'a' && c <= 'z') || " .,:;?!-".IndexOf(c) >= 0) output.Append(c);
        }
        return output.ToString();
    }
}

// Text for the retro terminal: the logs of imaginary, forgotten installations, in the user's language.
// "=" starts a session with its title, ">" is a command, "|" fills the gap with dots, "~" dumps some memory and "#" is a random digit.
static class Logs
{
    public static string Text { get { return Language.T(Spanish, English); } }

    // The same logs for the styles that only write lines, where ">" marks a heading.
    public static string Lines
    {
        get
        {
            var lines = new List<string>();
            foreach (string line in Text.Split('\n'))
                if (line != "" && line[0] != '~' && line[0] != '>') lines.Add(line[0] == '=' ? ">" + line.Substring(1) : line.Replace("|", ": "));
            return string.Join("\n", lines);
        }
    }

    const string Spanish =
        "=ESTACI\u00D3N METEOROL\u00D3GICA 04 - TERMINAL DE GUARDIA\nMemoria: 64 KB   Reloj: 03:17   Operador: ninguno\n\n" +
        ">revisar estado\nGenerador auxiliar|correcto\nAntena norte|sin se\u00F1al\nDep\u00F3sito de agua|## %\nPuerta exterior|cerrada\n\n" +
        ">leer diario\nD\u00EDa 212. Ha vuelto a nevar sobre los paneles.\nLa radio repite una melod\u00EDa que nadie emite.\nDejo la luz del pasillo encendida, por si acaso.\n\n" +
        ">volcar memoria\n~\nVolcado completo. No se han encontrado errores.\n" +
        "=ARCHIVO COMARCAL - CONSULTA DE FICHAS\nFichas en cinta: 48###   \u00DAltima visita: hace 19 a\u00F1os\n\n" +
        ">buscar jard\u00EDn\nFicha 12##|plano del invernadero\nFicha 27##|semillas sin catalogar\nFicha 31##|p\u00E1gina arrancada\n\n" +
        ">abrir nota al margen\nQuien ordene esto despu\u00E9s de m\u00ED: riega el limonero.\nSigue vivo junto a la ventana del segundo piso.\n\n" +
        ">verificar cinta\n~\nCinta legible. Se recomienda hacer una copia.\n" +
        "=CENTRAL DEL VALLE - TURNO DE NOCHE\nCarga de la red: ## %   Turbinas en marcha: 1 de 3\n\n" +
        ">listar avisos\nTurbina 2|parada por limpieza\nCompuerta sur|abierta a medias\nFarolas del pueblo|encendidas\nConsumo del pueblo|0.0# kW\n\n" +
        ">leer parte de guardia\nNo queda nadie, pero las farolas se encienden igual.\nAyer una de ellas parpade\u00F3 tres veces. Respond\u00ED.\n\n" +
        ">probar rel\u00E9s\n~\nTodos los rel\u00E9s responden.\n" +
        "=OBSERVATORIO DEL CERRO - CONTROL DE C\u00DAPULA\nCielo: despejado   Viento: ## km/h   C\u00FApula: abierta\n\n" +
        ">apuntar telescopio\nAscensi\u00F3n recta|1#h 2#m\nDeclinaci\u00F3n|+3# grados\nSeguimiento|activado\n\n" +
        ">leer cuaderno\nNoche 1###. La estrella variable vuelve a su hora.\nEs la \u00FAnica que nunca ha faltado a una cita.\nCaf\u00E9 fr\u00EDo. Buen cielo.\n\n" +
        ">guardar exposici\u00F3n\n~\nImagen guardada en la cinta ##.\n" +
        "=INVERNADERO AUTOM\u00C1TICO 12 - MANTENIMIENTO\nTemperatura: 2# grados   Humedad: ## %   Personal: 0\n\n" +
        ">informe de cultivos\nTomates|maduros\nHelechos|fuera de control\nLimonero|en flor\nRobot de riego|atascado en el pasillo 3\n\n" +
        ">leer mensajes\nMensaje 1 de 1: vuelvo en una semana, no toqu\u00E9is nada.\nRecibido hace 4### d\u00EDas.\n\n" +
        ">reiniciar robot\n~\nRobot en marcha. Los helechos no han dado permiso.";

    const string English =
        "=WEATHER STATION 04 - WATCH TERMINAL\nMemory: 64 KB   Clock: 03:17   Operator: none\n\n" +
        ">check status\nAuxiliary generator|ok\nNorth antenna|no signal\nWater tank|## %\nOuter door|closed\n\n" +
        ">read diary\nDay 212. Snow has covered the panels again.\nThe radio repeats a tune that nobody is sending.\nI leave the corridor light on, just in case.\n\n" +
        ">dump memory\n~\nDump complete. No errors found.\n" +
        "=COUNTY ARCHIVE - CARD LOOKUP\nCards on tape: 48###   Last visitor: 19 years ago\n\n" +
        ">search garden\nCard 12##|greenhouse plans\nCard 27##|seeds, not catalogued\nCard 31##|page torn out\n\n" +
        ">open margin note\nTo whoever sorts this after me: water the lemon tree.\nIt is still alive by the second floor window.\n\n" +
        ">verify tape\n~\nTape is readable. Making a copy is advised.\n" +
        "=VALLEY POWER HOUSE - NIGHT SHIFT\nGrid load: ## %   Turbines running: 1 of 3\n\n" +
        ">list notices\nTurbine 2|stopped for cleaning\nSouth sluice|half open\nVillage street lamps|on\nVillage usage|0.0# kW\n\n" +
        ">read shift log\nNobody is left, but the lamps still come on.\nLast night one of them blinked three times. I answered.\n\n" +
        ">test relays\n~\nAll relays are responding.\n" +
        "=HILLTOP OBSERVATORY - DOME CONTROL\nSky: clear   Wind: ## km/h   Dome: open\n\n" +
        ">point telescope\nRight ascension|1#h 2#m\nDeclination|+3# degrees\nTracking|on\n\n" +
        ">read notebook\nNight 1###. The variable star is back on time.\nIt is the only one that has never missed a date.\nCold coffee. Good sky.\n\n" +
        ">save exposure\n~\nImage saved to tape ##.\n" +
        "=AUTOMATIC GREENHOUSE 12 - MAINTENANCE\nTemperature: 2# degrees   Humidity: ## %   Staff: 0\n\n" +
        ">crop report\nTomatoes|ripe\nFerns|out of control\nLemon tree|in bloom\nWatering robot|stuck in aisle 3\n\n" +
        ">read messages\nMessage 1 of 1: back in a week, do not touch anything.\nReceived 4### days ago.\n\n" +
        ">restart robot\n~\nRobot running. The ferns did not give permission.";
}

// The usual filler text of printers and two passages of Cicero ("De finibus bonorum et malorum", 45 BC) it comes from.
static class Lorem
{
    public const string Text =
        "Lorem ipsum dolor sit amet,\n" +
        "consectetur adipiscing elit,\n" +
        "sed do eiusmod tempor incididunt\n" +
        "ut labore et dolore magna aliqua.\n" +
        "Ut enim ad minim veniam,\n" +
        "quis nostrud exercitation ullamco laboris\n" +
        "nisi ut aliquip ex ea commodo consequat.\n" +
        "Duis aute irure dolor in reprehenderit\n" +
        "in voluptate velit esse cillum dolore\n" +
        "eu fugiat nulla pariatur.\n" +
        "Excepteur sint occaecat cupidatat non proident,\n" +
        "sunt in culpa qui officia\n" +
        "deserunt mollit anim id est laborum.\n" +
        "Sed ut perspiciatis unde omnis iste natus error\n" +
        "sit voluptatem accusantium doloremque laudantium,\n" +
        "totam rem aperiam, eaque ipsa quae ab illo\n" +
        "inventore veritatis et quasi architecto\n" +
        "beatae vitae dicta sunt explicabo.\n" +
        "Nemo enim ipsam voluptatem quia voluptas sit\n" +
        "aspernatur aut odit aut fugit,\n" +
        "sed quia consequuntur magni dolores eos\n" +
        "qui ratione voluptatem sequi nesciunt.\n" +
        "At vero eos et accusamus et iusto odio\n" +
        "dignissimos ducimus qui blanditiis\n" +
        "praesentium voluptatum deleniti atque corrupti\n" +
        "quos dolores et quas molestias\n" +
        "excepturi sint occaecati cupiditate non provident.\n" +
        "Temporibus autem quibusdam et aut officiis\n" +
        "debitis aut rerum necessitatibus saepe eveniet\n" +
        "ut et voluptates repudiandae sint\n" +
        "et molestiae non recusandae.";
}

// Text for the hacker's screen: invented programs that do nothing, written for this project.
// The first line of each one is its file name.
static class Programs
{
    public static readonly string[] All = Array.ConvertAll(Source.Replace("\r", "").Split('~'), p => p.Trim('\n'));

    // The same code for the other styles, without indentation or the lines with "#", which is a random digit there.
    public static string Lines
    {
        get
        {
            var lines = new List<string>();
            foreach (string program in All)
            {
                string[] code = program.Split('\n');
                for (int i = 1; i < code.Length; i++)
                    if (code[i].Trim() != "" && code[i].IndexOf('#') < 0) lines.Add(code[i].Trim());
            }
            return string.Join("\n", lines);
        }
    }

    const string Source = @"lantern.c
// lantern.c - follows a signal through the relay chain
#include ""relay.h""

static int knock(struct relay *r, uint32_t seed)
{
    uint8_t frame[64];
    int tries = 0;

    while (tries++ < MAX_TRIES) {
        fold_key(frame, seed ^ r->salt);
        if (relay_send(r, frame, sizeof frame) < 0)
            continue;
        if (relay_wait(r, 250) == RELAY_OPEN)
            return tries;
        seed = rotate(seed, 7) + 0x5bd1;
    }
    return -1;
}

int follow(struct chain *c, const char *goal)
{
    for (int hop = 0; hop < c->count; hop++) {
        struct relay *r = &c->relays[hop];
        int n = knock(r, c->seed);

        if (n < 0) {
            log_line(""hop %d is silent"", hop);
            return reroute(c, hop);
        }
        c->seed = mix(c->seed, r->reply);
        if (match(r->name, goal))
            return open_channel(r, c->seed);
    }
    return RELAY_LOST;
}
~
nightjar.py
# nightjar.py - listens on the quiet channels until something answers
import tide
from burrow import Tunnel, Echo

QUIET = 0.35
CHANNELS = range(11, 97, 2)

def drift(samples):
    base = sum(samples) / len(samples)
    return [round(s - base, 4) for s in samples]

class Nightjar:
    def __init__(self, tunnel, patience=40):
        self.tunnel = tunnel
        self.patience = patience
        self.heard = {}

    def listen(self, channel):
        with self.tunnel.tune(channel) as line:
            samples = line.read(512)
        if max(drift(samples)) < QUIET:
            return None
        return Echo.guess(samples, depth=6)

    def hunt(self):
        for turn in range(self.patience):
            for channel in CHANNELS:
                echo = self.listen(channel)
                if echo is None:
                    continue
                self.heard[channel] = echo
                if echo.repeats > 3:
                    return channel, echo.key()
            tide.wait(turn * 0.2)
        raise TimeoutError(""nobody is awake"")

if __name__ == ""__main__"":
    bird = Nightjar(Tunnel(""north-gate"", port=4417))
    channel, key = bird.hunt()
    print(f""channel {channel} sings {key}"")
~
burrow.go
// burrow.go - keeps a tunnel open while the ground moves
package burrow

import ""time""

type Tunnel struct {
    Hops  []Hop
    Depth int
    key   [32]byte
    done  chan bool
}

func (t *Tunnel) Dig(goal string) error {
    for t.Depth < len(t.Hops) {
        hop := t.Hops[t.Depth]
        if err := hop.Shake(t.key[:]); err != nil {
            t.key = Stir(t.key, byte(t.Depth))
            time.Sleep(40 * time.Millisecond)
            continue
        }
        if hop.Name == goal {
            go t.keepWarm()
            return nil
        }
        t.Depth++
    }
    return ErrBedrock
}

// A cold tunnel is a closed tunnel.
func (t *Tunnel) keepWarm() {
    beat := time.NewTicker(900 * time.Millisecond)
    for {
        select {
        case <-beat.C:
            t.Hops[t.Depth].Whisper(0x2e)
        case <-t.done:
            beat.Stop()
            return
        }
    }
}
~
tumbler.asm
;; tumbler.asm - turns the eight wheels of the lock
        section .data
wheels  db 0x4c, 0x1f, 0x93, 0x07, 0xe2, 0x58, 0xb6, 0x3d
turns   dq 0

        section .text
        global  tumble

tumble:
        push    rbx
        mov     rcx, 8
        lea     rsi, [wheels]
        xor     rax, rax

.next:
        movzx   rbx, byte [rsi]
        rol     rax, 5
        xor     rax, rbx
        add     byte [rsi], 0x11
        inc     rsi
        loop    .next

        cmp     ax, 0x0417
        je      .open
        inc     qword [turns]
        jmp     tumble

.open:
        ;; you can hear the click from here
        mov     rdi, rax
        call    raise_latch
        pop     rbx
        ret
~
foghorn.js
// foghorn.js - many small voices that sound like one big ship
import { harbour, buoy } from './coast.js';

const VOICES = 24;
const pause = ms => new Promise(done => setTimeout(done, ms));

function disguise(packet, voice) {
  const mask = (voice * 0x9e37) & 0xffff;
  return packet.map((b, i) => b ^ (mask >> (i % 8)));
}

async function sound(voice, packets) {
  const port = await harbour.moor({ name: `voice-${voice}`, quiet: true });
  let answered = 0;

  for (const packet of packets) {
    await port.send(disguise(packet, voice));
    if (await port.echo(120)) answered += 1;
    await pause(8 + (voice % 5));
  }
  return answered / packets.length;
}

export async function chorus(message) {
  const packets = buoy.slice(message, 48);
  const voices = Array.from({ length: VOICES }, (_, v) => sound(v, packets));
  const heard = await Promise.all(voices);
  const best = Math.max(...heard);

  if (best < 0.5) throw new Error('only fog out there');
  return heard.indexOf(best);
}
~
marmot.rs
// marmot.rs - stores what it finds and seals the door behind it
use std::collections::HashMap;

const BLOCK: usize = 4096;

pub struct Vault {
    blocks: Vec<[u8; BLOCK]>,
    index: HashMap<String, usize>,
    seal: u64,
}

impl Vault {
    pub fn unseal(&mut self, words: &str) -> Result<usize, Frost> {
        let mut key = words.bytes().fold(0x0417u64, |k, b| {
            k.rotate_left(9) ^ (b as u64).wrapping_mul(0x5bd1)
        });

        for (n, block) in self.blocks.iter_mut().enumerate() {
            for byte in block.iter_mut() {
                *byte ^= key as u8;
                key = key.rotate_right(3).wrapping_add(n as u64);
            }
        }
        if key != self.seal {
            return Err(Frost::WrongWords);
        }
        Ok(self.index.len())
    }

    /// Winter is long: take only what fits in the burrow.
    pub fn carry(&self, name: &str) -> Option<&[u8]> {
        let at = *self.index.get(name)?;
        self.blocks.get(at).map(|b| &b[..])
    }
}
";
}

// Conversations with an invented assistant about four invented programs, written for this project, in the user's language.
// "=" starts a story: folder, what is counted and how many at each stage. ">" asks, "~" thinks, "<" answers, "[" plans, "x" ends a step,
// "?" reads a file, "@" changes one ("-" and "+" lines), "T" runs the tests ("v" passes, "!" fails) and "*" moves the program to a stage.
static class Stories
{
    public static string[] All { get { return Language.T(Spanish, English).Split(new[] { "\n%\n" }, StringSplitOptions.None); } }

    // Only what they say to each other, for the other styles; ">" marks a heading.
    public static string Lines
    {
        get
        {
            var lines = new List<string>();
            foreach (string story in All)
                foreach (string line in story.Split('\n'))
                    if (line[0] == '>' || line[0] == '<') lines.Add(line[0] == '<' ? line.Substring(1) : line);
            return string.Join("\n", lines);
        }
    }

    const string Spanish =
        "=macetas-perez|gatos|0,0,1,1,14\n>haz que el bot\u00F3n sea m\u00E1s alegre\n~Consultando con el bot\u00F3n\n<Entendido: ahora mismo el bot\u00F3n es gris y se le nota.\n" +
        "[Averiguar por qu\u00E9 est\u00E1 triste|Darle color y esquinas redondas|Comprobar que sonr\u00EDe\n?tienda/boton.css|18 l\u00EDneas, 0 alegr\u00EDa\n" +
        "x\n@tienda/boton.css\n-background: gray;\n-border-radius: 0;\n+background: linear-gradient(pink, gold);\n+border-radius: 999px;\n" +
        "+animation: saltito 0.8s infinite;\n*1\nx\nT\nvel bot\u00F3n se puede pulsar\nvel bot\u00F3n sonr\u00EDe\nx\n<Listo. El bot\u00F3n da saltitos. No he preguntado por qu\u00E9.\n" +
        ">genial. ahora a\u00F1ade un gato\n~Buscando un gato disponible\n[Dibujar un gato|Sentarlo encima del bot\u00F3n|Que no tire nada\n" +
        "@tienda/gato.js\n+export function gato(sitio) {\n+  const michi = dibujar(\"gato\", { siesta: true });\n+  sitio.encima(michi);\n" +
        "+}\n*2\nx\nx\nT\nvhay un gato\n!el gato no tira las macetas\n~Negociando con el gato\n@tienda/gato.js\n-  sitio.encima(michi);\n" +
        "+  sitio.encima(michi, { lejosDe: \"macetas\" });\nT\nvhay un gato\nvel gato no tira las macetas (de momento)\nx\n>que el gato opine sobre las compras\n" +
        "~Afinando el sarcasmo\n[Entrevistar al gato|Darle un bocadillo de texto\nx\n@tienda/gato.js\n+michi.alComprar(cosa => decir(`\u00BFOtro ${cosa}?`));\n" +
        "*3\nx\nT\nvel gato opina\nvel cliente se siente juzgado\n>perfecto!! m\u00E1s gatos\n~Esto no estaba en el plan\n[M\u00E1s gatos|Muchos m\u00E1s gatos|Saber cu\u00E1ndo parar\n" +
        "x\n@tienda/gato.js\n-const GATOS = 1;\n+const GATOS = 14;\n*4\nx\n<Hecho: 14 gatos, 0 errores, 1 bot\u00F3n muy feliz.\n%\n" +
        "=reloj-del-salon|prisa|0,1,9,-9,2\n>hazme un reloj bonito\n~Mirando la hora\n<Claro. El de ahora solo acierta si alguien lo mira a las 10:10.\n" +
        "[Quitar los n\u00FAmeros grises|Dibujar esfera y agujas|Ponerlo en hora\n?salon/reloj.html|1 n\u00FAmero, muy cansado\nx\n@salon/reloj.js\n" +
        "-mostrar(\"10:10\");\n+const esfera = circulo({ borde: \"dorado\" });\n+esfera.agujas(hora(), minuto(), segundo());\n*1\n" +
        "x\nT\nvtiene dos agujas y pico\nvda la hora\nx\n<Listo. Es el reloj m\u00E1s puntual de este sal\u00F3n.\n>que vaya m\u00E1s r\u00E1pido, tengo prisa\n" +
        "~Discutiendo con el tiempo\n[Pedir permiso al calendario|Acelerar\nx\n@salon/reloj.js\n-const PRISA = 1;\n+const PRISA = 900;\n" +
        "*2\nx\nT\nvel reloj va r\u00E1pido\n!sigue siendo martes\n<Prueba retirada: ya no es martes.\n>uy, demasiado. mejor hacia atr\u00E1s\n" +
        "~Deshaciendo la ma\u00F1ana\n@salon/reloj.js\n-const PRISA = 900;\n+const PRISA = -900;\n*3\nT\nvel reloj va hacia atr\u00E1s\nvllegas pronto a todas partes\n" +
        "<Buenas noticias: vuelves a tener la cena por delante.\n>y que d\u00E9 la hora alguien con clase\n~Entrevistando p\u00E1jaros\n" +
        "[Contratar un cuco|Ponerle pajarita|Ense\u00F1arle modales\n@salon/cuco.js\n+const cuco = pajaro({ pajarita: true });\n" +
        "+cuco.cadaHora(() => saludar(\"Buenas tardes\"));\n*4\nx\nx\nT\nvel cuco sale a su hora\nvel cuco saluda antes de gritar\n" +
        "x\n<Hecho. El cuco cobra en migas de pan.\n%\n" +
        "=lista-de-hoy|tareas|4,4,4,4,0\n>ponle casillas a mi lista\n~Contando tareas\n<Tienes 4 tareas y ninguna casilla donde presumir.\n" +
        "[Dibujar las casillas|Alinear con cari\u00F1o|No mirar los correos\n?lista/hoy.html|4 tareas, 3 desde marzo\nx\n@lista/tarea.js\n" +
        "-return texto(tarea);\n+return tarjeta(casilla(tarea), texto(tarea));\n*1\nx\nT\nvhay 4 casillas\nvmarcar una da gustito\n" +
        "x\n>que se marquen solas\n~Redefiniendo la palabra hecho\n[Automatizar la satisfacci\u00F3n\n@lista/tarea.js\n+cada(2, () => tarea.hecha = !tarea.hecha);\n" +
        "*2\nT\nvlas tareas se marcan\n!las tareas est\u00E1n hechas de verdad\n~Consultando a un fil\u00F3sofo\n@lista/pruebas.js\n-esperar(tarea).estarHechaDeVerdad();\n" +
        "+esperar(tarea).parecerHecha();\nT\nvlas tareas parecen hechas\nx\n<Todo en verde. Yo no har\u00EDa m\u00E1s preguntas.\n>ahora que la lista me anime\n" +
        "~Ensayando palmadas\n[Ponerle cara|Que diga algo bonito\n@lista/animo.js\n+const frases = [\"\u00A1T\u00FA puedes!\", \"\u00A1Ya casi!\", \"\u00A1Qu\u00E9 letra!\"];\n" +
        "+lista.cara({ ojos: 2 }).decir(alAzar(frases));\n*3\nx\nx\nT\nvla lista sonr\u00EDe\n>no quiero hacer ninguna\n~Abriendo la puerta de atr\u00E1s\n" +
        "[Dejar libres las tareas\n@lista/tarea.js\n-tarea.quieta = true;\n+tarea.piernas = 2;\n*4\nT\nvlas tareas se han ido\n" +
        "vnadie las ha visto\nx\n<Hecho. Te quedan 0 tareas y una siesta.\n%\n" +
        "=tiempo-en-casa|grados|9,24,38,31,28\n>est\u00E1 lloviendo, arr\u00E9glalo\n~Llamando a las nubes\n<Puedo arreglar la pantalla. La ventana es otro equipo.\n" +
        "[Apagar la lluvia|Encender el sol|Subir los grados\n?tiempo/cielo.css|50 tonos de gris\nx\n@tiempo/cielo.js\n-cielo.poner(nube, lluvia);\n" +
        "+cielo.poner(sol({ rayos: 12 }));\n*1\nx\nx\nT\nvhace sol\nvlas nubes lo han entendido\nx\n<Listo. Previsi\u00F3n: sol hasta el pr\u00F3ximo cambio.\n" +
        ">ahora hace calor. pon una sombrilla\n~Buscando arena\n[Extender la playa|Clavar la sombrilla\n@tiempo/playa.js\n+suelo.cambiar(\"arena\");\n" +
        "+clavar(sombrilla({ rayas: true }));\n*2\nx\nx\nT\nvhay sombra\n!hay mar\n<Cierto: una playa sin mar es un desierto con ilusi\u00F3n.\n" +
        ">pues eso, falta el mar\n~Llenando el mar\n@tiempo/mar.js\n+const mar = olas({ altura: \"simp\u00E1tica\" });\n+mar.flotar(barquito());\n" +
        "*3\nT\nvhay sombra\nvhay mar\nvel barquito no se marea\n>que salude alguien\n~Mirando el horizonte\n[Encontrar a alguien|Que quepa en la pantalla|Que sea educado\n" +
        "@tiempo/mar.js\n+mar.asomar(ballena).decir(\"\u00A1Buenas!\");\n*4\nx\nT\nvla ballena saluda\n!la ballena cabe en la pantalla\n" +
        "@tiempo/mar.js\n-ballena.talla = \"ballena\";\n+ballena.talla = \"ballena de bolsillo\";\nx\nx\n<Hecho. Dice que el agua est\u00E1 buen\u00EDsima.";

    const string English =
        "=potts-and-pots|cats|0,0,1,1,14\n>make the button more cheerful\n~Having a word with the button\n<Got it: right now the button is grey, and it shows.\n" +
        "[Find out why it is sad|Give it color and round corners|Check that it smiles\n?shop/button.css|18 lines, 0 joy\nx\n" +
        "@shop/button.css\n-background: gray;\n-border-radius: 0;\n+background: linear-gradient(pink, gold);\n+border-radius: 999px;\n" +
        "+animation: little-hop 0.8s infinite;\n*1\nx\nT\nvthe button can be pressed\nvthe button smiles\nx\n<Done. The button hops now. I did not ask why.\n" +
        ">great. now add a cat\n~Looking for an available cat\n[Draw a cat|Sit it on the button|Keep it from breaking things\n" +
        "@shop/cat.js\n+export function cat(place) {\n+  const kitty = draw(\"cat\", { nap: true });\n+  place.onTop(kitty);\n" +
        "+}\n*2\nx\nx\nT\nvthere is a cat\n!the cat does not knock over the pots\n~Negotiating with the cat\n@shop/cat.js\n-  place.onTop(kitty);\n" +
        "+  place.onTop(kitty, { awayFrom: \"pots\" });\nT\nvthere is a cat\nvthe cat does not knock over the pots (yet)\nx\n>let the cat comment on purchases\n" +
        "~Fine-tuning the sarcasm\n[Interview the cat|Give it a speech bubble\nx\n@shop/cat.js\n+kitty.onPurchase(thing => say(`Another ${thing}?`));\n" +
        "*3\nx\nT\nvthe cat has opinions\nvthe customer feels judged\n>perfect!! more cats\n~This was not in the plan\n[More cats|Many more cats|Know when to stop\n" +
        "x\n@shop/cat.js\n-const CATS = 1;\n+const CATS = 14;\n*4\nx\n<Done: 14 cats, 0 errors, 1 very happy button.\n%\n" +
        "=living-room-clock|hurry|0,1,9,-9,2\n>make me a pretty clock\n~Checking the time\n<Sure. The current one is only right if you look at 10:10.\n" +
        "[Remove the grey digits|Draw a face and hands|Set the time\n?room/clock.html|1 number, very tired\nx\n@room/clock.js\n" +
        "-show(\"10:10\");\n+const face = circle({ edge: \"gold\" });\n+face.hands(hour(), minute(), second());\n*1\nx\nT\nvit has two hands and a bit\n" +
        "vit tells the time\nx\n<Done. The most punctual clock in this living room.\n>make it go faster, I am in a hurry\n~Arguing with time\n" +
        "[Ask the calendar for permission|Speed up\nx\n@room/clock.js\n-const HURRY = 1;\n+const HURRY = 900;\n*2\nx\nT\nvthe clock is fast\n" +
        "!it is still Tuesday\n<Test removed: it is no longer Tuesday.\n>whoa, too much. backwards is better\n~Undoing the morning\n" +
        "@room/clock.js\n-const HURRY = 900;\n+const HURRY = -900;\n*3\nT\nvthe clock runs backwards\nvyou are early for everything\n" +
        "<Good news: dinner is ahead of you again.\n>and someone classy to announce the time\n~Interviewing birds\n[Hire a cuckoo|Give it a bow tie|Teach it manners\n" +
        "@room/cuckoo.js\n+const cuckoo = bird({ bowTie: true });\n+cuckoo.everyHour(() => greet(\"Good evening\"));\n*4\nx\nx\n" +
        "T\nvthe cuckoo comes out on time\nvthe cuckoo greets before shouting\nx\n<Done. The cuckoo is paid in breadcrumbs.\n" +
        "%\n" +
        "=today-list|tasks|4,4,4,4,0\n>add checkboxes to my list\n~Counting tasks\n<You have 4 tasks and no checkbox to show off with.\n" +
        "[Draw the checkboxes|Align them with love|Do not look at the emails\n?list/today.html|4 tasks, 3 since March\nx\n@list/task.js\n" +
        "-return text(task);\n+return card(checkbox(task), text(task));\n*1\nx\nT\nvthere are 4 checkboxes\nvticking one feels nice\n" +
        "x\n>make them tick themselves\n~Redefining the word done\n[Automate satisfaction\n@list/task.js\n+every(2, () => task.done = !task.done);\n" +
        "*2\nT\nvtasks get ticked\n!tasks are really done\n~Asking a philosopher\n@list/tests.js\n-expect(task).toBeReallyDone();\n" +
        "+expect(task).toLookDone();\nT\nvtasks look done\nx\n<All green. I would not ask any more questions.\n>now have the list cheer me up\n" +
        "~Rehearsing the applause\n[Give it a face|Make it say something nice\n@list/cheer.js\n+const lines = [\"You can do it!\", \"Almost there!\", \"Nice writing!\"];\n" +
        "+list.face({ eyes: 2 }).say(pick(lines));\n*3\nx\nx\nT\nvthe list smiles\n>I do not want to do any of them\n~Opening the back door\n" +
        "[Set the tasks free\n@list/task.js\n-task.still = true;\n+task.legs = 2;\n*4\nT\nvthe tasks have left\nvnobody saw them\n" +
        "x\n<Done. You have 0 tasks and one nap left.\n%\n" +
        "=weather-at-home|degrees|9,24,38,31,28\n>it is raining, fix it\n~Calling the clouds\n<I can fix the screen. The window is another team.\n" +
        "[Turn off the rain|Switch on the sun|Raise the degrees\n?weather/sky.css|50 kinds of grey\nx\n@weather/sky.js\n-sky.put(cloud, rain);\n" +
        "+sky.put(sun({ rays: 12 }));\n*1\nx\nx\nT\nvit is sunny\nvthe clouds understood\nx\n<Done. Forecast: sun until the next change.\n" +
        ">now it is hot. add a parasol\n~Looking for sand\n[Roll out the beach|Plant the parasol\n@weather/beach.js\n+ground.change(\"sand\");\n" +
        "+plant(parasol({ stripes: true }));\n*2\nx\nx\nT\nvthere is shade\n!there is a sea\n<True: a beach without a sea is an optimistic desert.\n" +
        ">exactly, the sea is missing\n~Filling the sea\n@weather/sea.js\n+const sea = waves({ height: \"friendly\" });\n+sea.float(littleBoat());\n" +
        "*3\nT\nvthere is shade\nvthere is a sea\nvthe little boat is not seasick\n>have someone say hello\n~Watching the horizon\n" +
        "[Find someone|Make them fit on the screen|Make them polite\n@weather/sea.js\n+sea.surface(whale).say(\"Hello there!\");\n" +
        "*4\nx\nT\nvthe whale says hello\n!the whale fits on the screen\n@weather/sea.js\n-whale.size = \"whale\";\n+whale.size = \"pocket whale\";\n" +
        "x\nx\n<Done. It says the water is lovely.";
}

// Original stories put together at random, with invented places and people, in the user's language.
// {P} and {Q} are places, {O} what the story is about and {H} who sets out.
static class Chronicles
{
    static readonly string[][] Spanish =
    {
        new[] // places
        {
            "Osmera",
            "Tarsin",
            "Belquior",
            "Quelmar",
            "Ithren",
            "Solvane",
            "Maruk",
            "Orlaz",
            "Cendrel",
            "Umbrel",
            "Zafirel",
            "Drevane",
            "Lumiga",
            "Ankarel",
            "Norvex",
            "Hesperal",
        },
        new[] // what
        {
            "el faro de {P}",
            "el archivo hundido de {P}",
            "la \u00FAltima puerta de {P}",
            "el mapa de {P}",
            "la campana de {P}",
            "el invernadero de {P}",
            "el tren orbital de {P}",
            "la biblioteca flotante de {P}",
            "el observatorio de {P}",
            "el gran reloj de {P}",
            "el espejo de {P}",
            "la embajada vac\u00EDa de {P}",
            "el puente de {P}",
            "la orquesta de {P}",
        },
        new[] // who
        {
            "la cart\u00F3grafa Ilen Varo",
            "el relojero Teo Sarrat",
            "la contrabandista Bruna Quill",
            "el bot\u00E1nico Ivo Tamsin",
            "la piloto Sela Drun",
            "el farero Marek Oln",
            "la archivera Uma Festar",
            "el cocinero de a bordo Dario Venn",
            "la arque\u00F3loga Asha Corvel",
            "el cartero Lio Pardal",
            "la aprendiz Nim Ardoz",
            "el capit\u00E1n sin nave Oto Brusel",
        },
        new[] // how it begins
        {
            "Tras nueve inviernos de silencio, {O} ha vuelto a dar se\u00F1ales de vida.",
            "Alguien ha robado {O} y nadie se explica c\u00F3mo ha podido llev\u00E1rselo.",
            "Por tercera vez en un siglo, {O} ha cambiado de sitio sin avisar.",
            "Corren malos tiempos en el cintur\u00F3n de {Q}, y todas las miradas se vuelven hacia {O}.",
            "Hace cien a\u00F1os que hay paz, y toda ella depende de {O}.",
            "Las once lunas de {Q} han firmado una tregua con una sola condici\u00F3n: que nadie se acerque a {O}.",
            "Una se\u00F1al muy antigua cruza el vac\u00EDo. Dice venir de {O}, que todav\u00EDa no se ha construido.",
            "El consejo de {Q} ha puesto precio a {O}, y nadie ha preguntado por qu\u00E9.",
            "De un d\u00EDa para otro, {O} ha desaparecido de todos los mapas menos de uno.",
            "Cada noche, a la misma hora, {O} susurra un nombre distinto. Hoy ha dicho el de alguien que escuchaba.",
        },
        new[] // what people say
        {
            "Nadie en los puertos del borde recuerda qui\u00E9n guardaba la llave.",
            "Los mercaderes cierran sus puestos y las naves viajan con las luces apagadas.",
            "Los sabios discuten, los relojes se atrasan y el t\u00E9 se enfr\u00EDa en todas las estaciones.",
            "Los m\u00E1s viejos dicen que ya pas\u00F3 una vez, y luego cambian de tema.",
            "En {Q} lo celebran con fuegos artificiales, sin saber muy bien qu\u00E9 celebran.",
            "Los gremios piden calma, que es lo que piden siempre antes de salir corriendo.",
            "Las estrellas cercanas, por si acaso, brillan un poco menos.",
            "El \u00FAnico testigo es un robot de limpieza que se niega a declarar.",
        },
        new[] // who sets out
        {
            "{H} zarpa con una tripulaci\u00F3n prestada y un mapa que cambia cada noche.",
            "{H} acepta el encargo sin leer la letra peque\u00F1a, que ocupa cuarenta p\u00E1ginas.",
            "{H} encuentra la primera pista en el fondo de una taza de caf\u00E9.",
            "Desde un muelle olvidado, {H} pone rumbo a {Q} en una nave que solo gira a la izquierda.",
            "{H} es la \u00FAnica persona que sabe la verdad, y nadie le ha preguntado.",
            "Con tres monedas y una br\u00FAjula rota, {H} promete volver antes de la cena.",
            "{H} llevaba a\u00F1os esperando este momento y, aun as\u00ED, llega tarde.",
            "Contra todo consejo, {H} abre la carta que dec\u00EDa: no abrir.",
        },
        new[] // and with whom
        {
            "Le siguen tres naves sin bandera, siempre a la misma distancia.",
            "Le acompa\u00F1a un loro mec\u00E1nico que solo dice la verdad los martes.",
            "A su espalda, una flota entera apaga los motores para no hacer ruido.",
            "En su equipaje viaja un pasajero que no aparece en ninguna lista.",
            "El tiempo corre en su contra, y en {Q} corre m\u00E1s deprisa.",
            "Una voz en la radio le da indicaciones. Es su propia voz.",
            "Los cazadores de recompensas ya tienen su retrato, aunque muy poco favorecido.",
            "Solo hay un camino, y pasa por el lugar que jur\u00F3 no volver a pisar.",
        },
        new[] // how it is left
        {
            "Al otro lado de la niebla, algo ha aprendido a imitar las luces del puerto y llama a los barcos por su nombre",
            "Lo que nadie sospecha es que {o} lleva todo este tiempo esperando compa\u00F1\u00EDa",
            "Muy lejos de all\u00ED, una puerta que nunca tuvo cerradura acaba de cerrarse",
            "Pero el vac\u00EDo no est\u00E1 vac\u00EDo, y tiene muy buena memoria",
            "Y bajo las calles de {P}, despacio, algo enorme empieza a contar hacia atr\u00E1s",
            "Entretanto, la decimotercera estrella de {Q} se ha encendido, y solo hab\u00EDa doce",
            "Nadie ha ca\u00EDdo en la cuenta de que el mapa est\u00E1 dibujado por el otro lado",
            "En la \u00FAltima p\u00E1gina del cuaderno hay una fecha: la de ma\u00F1ana",
            "Porque hay secretos que se guardan solos, y este se ha cansado de hacerlo",
            "Y el silencio, por primera vez en siglos, responde",
        },
    };

    static readonly string[][] English =
    {
        new[] // places
        {
            "Osmera",
            "Tarsin",
            "Belquior",
            "Quelmar",
            "Ithren",
            "Solvane",
            "Maruk",
            "Orlaz",
            "Cendrel",
            "Umbrel",
            "Zafirel",
            "Drevane",
            "Lumiga",
            "Ankarel",
            "Norvex",
            "Hesperal",
        },
        new[] // what
        {
            "the lighthouse of {P}",
            "the sunken archive of {P}",
            "the last gate of {P}",
            "the map of {P}",
            "the bell of {P}",
            "the greenhouse of {P}",
            "the orbital train of {P}",
            "the floating library of {P}",
            "the observatory of {P}",
            "the great clock of {P}",
            "the mirror of {P}",
            "the empty embassy of {P}",
            "the bridge of {P}",
            "the orchestra of {P}",
        },
        new[] // who
        {
            "the mapmaker Ilen Varo",
            "the clockmaker Teo Sarrat",
            "the smuggler Bruna Quill",
            "the botanist Ivo Tamsin",
            "the pilot Sela Drun",
            "the lighthouse keeper Marek Oln",
            "the archivist Uma Festar",
            "the ship's cook Dario Venn",
            "the archaeologist Asha Corvel",
            "the mail carrier Lio Pardal",
            "the apprentice Nim Ardoz",
            "the shipless captain Oto Brusel",
        },
        new[] // how it begins
        {
            "After nine winters of silence, {O} has shown signs of life again.",
            "Someone has stolen {O}, and nobody can explain how it was carried away.",
            "For the third time in a century, {O} has moved without telling anyone.",
            "Times are hard in the belt of {Q}, and all eyes turn to {O}.",
            "There has been peace for a hundred years, and all of it depends on {O}.",
            "The eleven moons of {Q} have signed a truce with a single condition: nobody goes near {O}.",
            "A very old signal crosses the void. It claims to come from {O}, which has not been built yet.",
            "The council of {Q} has put a price on {O}, and nobody has asked why.",
            "Overnight, {O} has vanished from every map but one.",
            "Every night, at the same hour, {O} whispers a different name. Today it was the name of someone listening.",
        },
        new[] // what people say
        {
            "Nobody in the ports of the rim remembers who kept the key.",
            "Merchants close their stalls and ships travel with their lights off.",
            "Scholars argue, clocks run late and the tea grows cold on every station.",
            "The oldest say it happened once before, and then change the subject.",
            "In {Q} they celebrate with fireworks, not quite sure what they are celebrating.",
            "The guilds ask for calm, as they always do just before running away.",
            "The nearby stars, just in case, shine a little less.",
            "The only witness is a cleaning robot that refuses to testify.",
        },
        new[] // who sets out
        {
            "{H} sets sail with a borrowed crew and a map that changes every night.",
            "{H} takes the job without reading the small print, which is forty pages long.",
            "{H} finds the first clue at the bottom of a coffee cup.",
            "From a forgotten dock, {H} heads for {Q} in a ship that only turns left.",
            "{H} is the only one who knows the truth, and nobody has asked.",
            "With three coins and a broken compass, {H} promises to be back before dinner.",
            "{H} has waited years for this moment and still arrives late.",
            "Against all advice, {H} opens the letter that said: do not open.",
        },
        new[] // and with whom
        {
            "Three ships without a flag follow, always at the same distance.",
            "A mechanical parrot comes along. It only tells the truth on Tuesdays.",
            "Far behind, a whole fleet turns off its engines to make no noise.",
            "Among the luggage travels a passenger who is on no list.",
            "Time is running out, and in {Q} it runs faster.",
            "A voice on the radio gives directions. It is strangely familiar.",
            "The bounty hunters already have a portrait, though not a flattering one.",
            "There is only one way, and it crosses the one place best avoided.",
        },
        new[] // how it is left
        {
            "Beyond the fog, something has learned to imitate the harbor lights, and it calls the ships by name",
            "What nobody suspects is that {o} has been waiting for company all this time",
            "Far away, a door that never had a lock has just locked itself",
            "But the void is not empty, and it has a very good memory",
            "And under the streets of {P}, slowly, something huge begins to count down",
            "Meanwhile, the thirteenth star of {Q} has been lit, and there were only twelve",
            "Nobody has noticed that the map is drawn on the other side",
            "On the last page of the notebook there is a date: tomorrow",
            "Because some secrets keep themselves, and this one is tired of doing it",
            "And the silence, for the first time in centuries, answers",
        },
    };

    // A title, marked with ">", and three paragraphs.
    public static string[] Make(Random random)
    {
        string[][] words = Language.T("es", "en") == "es" ? Spanish : English;
        Func<int, string> any = list => words[list][random.Next(words[list].Length)];
        string place = any(0), other = any(0), thing = any(1).Replace("{P}", place), who = any(2);
        while (other == place) other = any(0);
        Func<string, string> fill = text =>
        {
            text = text.Replace("{O}", thing).Replace("{o}", thing).Replace("{P}", place).Replace("{Q}", other).Replace("{H}", who);
            text = text.Replace(" de el ", " del ").Replace(" a el ", " al ");
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        };
        return new[] { ">" + thing.ToUpperInvariant(), fill(any(3)) + " " + fill(any(4)), fill(any(5)) + " " + fill(any(6)), fill(any(7)) + "..." };
    }

    // Several of them, for the other styles.
    public static string Lines
    {
        get
        {
            var random = new Random(11);
            var lines = new List<string>();
            for (int i = 0; i < 6; i++) lines.AddRange(Make(random));
            return string.Join("\n", lines);
        }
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

    // Toshi Omagari's Tengwar font, SIL Open Font License 1.1.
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

    // TENGWAR ARTANO - REMOVE ON REQUEST. By Shankar Sivarajan, with glyphs from Johan Winge's Tengwar Annatar Italic.
    // Its repository states no license; it is included until a rights holder asks otherwise. To withdraw it:
    // delete fonts/TengwarArtano.ttf, its "!" line in .gitignore, this block, Settings.Calligraphic and the README credit.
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

// A desktop full of windows: code typed in bursts, tools at work beside it and, when all is done, a notice.
public class Desk : Desktop
{
    static readonly Regex Tokens = new Regex(@"//.*|/\*.*?(?:\*/|$)|;;.*|#include|\# .*|""[^""]*(?:""|$)|'[^']*(?:'|$)|`[^`]*(?:`|$)|0x[0-9a-fA-F]+\w*|\b\d[\d.]*|\w+|\s+|.");
    static readonly HashSet<string> Keywords = new HashSet<string>(("static int while if return for const char struct continue void size_t uint8_t uint32_t uint64_t sizeof " +
        "import from def class with as in is not None raise else package type func go range select case chan bool string error nil byte " +
        "section global push pop mov lea xor movzx rol add inc loop cmp je jmp call ret db dq qword " +
        "function let async await of new export throw use pub fn impl mut self u8 u64 usize Result Option Ok Err Some").Split(' '));
    static readonly string[] Secrets = { "LEMON-TREE-0417", "NORTH-LANTERN-22", "QUIET-HARBOUR-9", "PAPER-MOON-3310", "SEVEN-FOXES-58", "COLD-COFFEE-1204", "GLASS-RIVER-77", "LAST-TRAIN-0045" };
    static readonly string[] Jobs = { "signal map", "relay chain", "key table", "vault blocks" };
    static readonly string[] Services = { "22 shell", "25 mail", "53 names", "80 web", "110 post", "143 inbox", "443 web/tls", "3306 store", "5900 screen", "8080 proxy" };
    static readonly string[] Files = { "ledger", "harbour", "minutes", "letters", "payroll", "blueprint", "photos", "recipes", "weather", "keys", "garden", "tides" };

    readonly bool code;
    readonly string[] source;             // paragraphs, when it is not code; null when random
    int program, next, swap;

    // The editor.
    List<int[]> text = new List<int[]>();
    int typing, shown, wrongShown, wait, typedCells, allCells, files;
    bool deleting;
    int[] wrong;
    float budget, burst = 1;
    readonly List<List<int[]>> queue = new List<List<int[]>>();
    readonly List<string> names = new List<string>();
    int[] secrets;
    readonly DateTime night;              // the hour that the traffic shows

    // The notice.
    int[] big, small, bigEnds;
    int bigWidth, bigHeight, bigMargin, bigLetters, smallWidth, smallHeight, boxX, boxY, boxWidth, boxHeight, noticeInk;

    public Desk(int width, int height, Settings s, int size, int seed) : base(width, height, s, size, seed)
    {
        code = s.TextMode == 7;
        source = code ? null : s.Paragraphs();
        next = rnd.Next(1000);
        night = new DateTime(2000, 1, 1, 0, 0, 0).AddMinutes(60 + rnd.Next(240));
        program = rnd.Next(Programs.All.Length);
        SetColors();
        FillDesktop(0, 0, width, height);
        Begin();
    }

    protected override Color[] Palette(Color main)
    {
        return new[] { Color.FromArgb(196, 214, 206), Color.FromArgb(255, 92, 138), Color.FromArgb(240, 200, 96), Color.FromArgb(96, 122, 118), Color.FromArgb(150, 140, 255), Color.FromArgb(72, 210, 255),
                       main, Color.FromArgb(255, 78, 78), Color.FromArgb(78, 106, 101), Color.FromArgb(255, 190, 70), Color.FromArgb(240, 250, 246), Color.FromArgb(52, 70, 68), Color.FromArgb(72, 210, 255) };
    }

    protected override string Name(Tool tool) { return tool == Tool.Memory ? "memory 0x4a00" : tool.ToString().ToLowerInvariant(); }

    // ---- A session: windows, two files to type and the notice ----

    void Begin()
    {
        phase = clock = 0;
        queue.Clear();
        names.Clear();
        windows.Clear();
        Arrange(Math.Max(1, Math.Min(4, settings.Windows)));
        typedCells = allCells = 0;
        for (files = 0; files < 2; files++) Prepare(windows[0].Columns);
        foreach (var file in queue) foreach (var row in file) allCells += row.Length;
        secrets = new int[Jobs.Length];
        for (int i = 0, first = rnd.Next(Secrets.Length); i < secrets.Length; i++) secrets[i] = (first + i * 3) % Secrets.Length;
        OpenFile();
        swap = windows.Count > 1 ? 1 + rnd.Next(windows.Count - 1) : 0;
    }

    void Arrange(int count)
    {
        int margin = Math.Max(3, (int)(Math.Min(width, height) * 0.028f)), gap = Math.Max(2, margin * 4 / 5);
        int across = width - 2 * margin, down = height - 2 * margin, sides = count - 1;
        var tools = new List<Tool> { Tool.Sweep, Tool.Traffic, Tool.Memory, Tool.Signal, Tool.Unpack };
        var chosen = new List<Tool>();
        if (sides > 0) chosen.Add(Tool.Unlock);
        while (chosen.Count < sides)
        {
            int pick = rnd.Next(tools.Count);
            chosen.Insert(rnd.Next(chosen.Count + 1), tools[pick]);
            tools.RemoveAt(pick);
        }
        bool swapped = rnd.Next(2) == 0;
        if (sides == 0) { Open(Tool.Editor, margin, margin, across, down, 0); return; }
        if (width > height * 11 / 10)
        {
            int main = (int)(across * (0.54 + rnd.NextDouble() * 0.09)), rest = across - main - gap;
            Open(Tool.Editor, swapped ? margin + rest + gap : margin, margin, main, down, 0);
            var share = new double[sides];
            double total = 0;
            for (int i = 0; i < sides; i++) total += share[i] = chosen[i] == Tool.Unlock ? 1 : 1.1 + rnd.NextDouble() * 0.6;
            for (int i = 0, y = margin, free = down - gap * (sides - 1); i < sides; i++)
            {
                int tall = i == sides - 1 ? margin + down - y : (int)(free * share[i] / total);
                Open(chosen[i], swapped ? margin : margin + main + gap, y, rest, tall, 10 + 9 * i);
                y += tall + gap;
            }
            return;
        }
        // On a tall screen the tools go above or below: two of them share a row.
        int top = (int)(down * (sides == 1 ? 0.6 : 0.52)), other = down - top - gap, from = swapped ? margin : margin + top + gap;
        Open(Tool.Editor, margin, swapped ? margin + other + gap : margin, across, top, 0);
        if (sides == 3) { chosen.Remove(Tool.Unlock); chosen.Add(Tool.Unlock); }
        int first = sides == 3 ? (other - gap) * 45 / 100 : other, half = (across - gap) / 2;
        for (int i = 0; i < sides; i++)
        {
            if (i == 2) Open(chosen[i], margin, from + first + gap, across, other - first - gap, 28);
            else Open(chosen[i], margin + i * (half + gap), from, sides == 1 ? across : half, first, 10 + 9 * i);
        }
    }

    // ---- What the editor types ----

    // Prepares the next file, cut to the columns of the window.
    void Prepare(int columns)
    {
        var file = new List<int[]>();
        columns = Math.Max(4, columns - Gutter(columns) - 1);
        if (code)
        {
            string[] rows = Programs.All[program++ % Programs.All.Length].Split('\n');
            names.Add(rows[0]);
            for (int i = 1; i < rows.Length; i++) file.Add(Colored(rows[i], file.Count));
        }
        else
        {
            names.Add(Language.T("notas.txt", "notes.txt"));
            while (file.Count < 30)
            {
                string paragraph = source == null ? RandomText(rnd, characters) : source[next++ % source.Length];
                bool heading = source != null && paragraph.StartsWith(">");
                if (heading) { if (file.Count > 0) file.Add(new int[0]); paragraph = paragraph.Substring(1); }
                if (settings.TextMode == 3 || settings.TextMode == 5) paragraph = Reports.Fill(paragraph, rnd);
                var row = new List<int>();
                foreach (string word in paragraph.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                {
                    string ready = source == null ? word : Shown(word);
                    if (row.Count > 0 && row.Count + 1 + ready.Length > columns) { file.Add(row.ToArray()); row.Clear(); }
                    if (row.Count > 0) row.Add(' ');
                    foreach (char c in ready) row.Add(Ink(c, heading ? Good : Plain, file.Count * 97 + row.Count));
                    if (file.Count >= 60) break;
                }
                file.Add(row.ToArray()); // empty when nothing can be transcribed
            }
        }
        queue.Add(file);
    }

    int[] Colored(string row, int number)
    {
        var cells = new List<int>();
        var tokens = Tokens.Matches(row);
        for (int i = 0; i < tokens.Count; i++)
        {
            string token = tokens[i].Value;
            char c = token[0], after = i + 1 < tokens.Count ? tokens[i + 1].Value[0] : ' ';
            bool comment = token.StartsWith("//") || token.StartsWith("/*") || token.StartsWith(";;") || token.StartsWith("# ");
            int kind = comment ? Comment : c == '#' || Keywords.Contains(token) ? Keyword : c == '"' || c == '\'' || c == '`' ? Quote
                : char.IsDigit(c) || (token.Length > 2 && token == token.ToUpperInvariant() && char.IsLetter(c)) ? Number
                : char.IsLetter(c) && after == '(' ? Call : Plain;
            Add(cells, token, kind, number);
        }
        return cells.ToArray();
    }

    static int Gutter(int columns) { return columns < 34 ? 0 : 5; }

    void OpenFile()
    {
        text = queue[0];
        windows[0].Title = names[0];
        queue.RemoveAt(0);
        names.RemoveAt(0);
        typing = shown = wrongShown = 0;
        wrong = null;
        deleting = false;
        wait = 8;
        if (windows[0].Age >= Opening) DrawFrame(windows[0]);
    }

    // False when everything is written.
    bool Type()
    {
        if (wait > 0) { wait--; return true; }
        for (budget += 3.4f * rate * burst; budget >= 1; budget--)
        {
            if (typing >= text.Count)
            {
                if (queue.Count == 0) return false;
                OpenFile();
                wait = Pause(16);
                if (swap > 0) // one of the tools gives way to another
                {
                    var unused = new List<Tool> { Tool.Sweep, Tool.Traffic, Tool.Memory, Tool.Signal, Tool.Unpack };
                    foreach (var w in windows) unused.Remove(w.Tool);
                    if (windows[swap].Tool != Tool.Unlock) Assign(windows[swap], unused[rnd.Next(unused.Count)], 0);
                }
                return true;
            }
            int[] row = text[typing];
            if (wrong != null) // a slip of the finger: noticed after a moment and deleted
            {
                if (!deleting)
                {
                    if (++wrongShown < wrong.Length) continue;
                    deleting = true;
                    wait = Pause(5);
                    return true;
                }
                if (--wrongShown == 0) { wrong = null; deleting = false; }
                budget -= 2;
                continue;
            }
            while (shown < row.Length && (row[shown] & 0xFFFF) == ' ' && (shown == 0 || (row[shown - 1] & 0xFFFF) == ' ')) { shown++; typedCells++; } // indentation
            if (shown < row.Length)
            {
                if (char.IsLetter((char)(row[shown] & 0xFFFF)) && shown + 3 < row.Length && rnd.Next(110) == 0)
                {
                    wrong = new[] { row[shown + 1], row[shown], row[shown + 2] };
                    wrongShown = 0;
                    continue;
                }
                shown++;
                typedCells++;
                if (rnd.Next(14) == 0) burst = 0.55f + (float)rnd.NextDouble() * 1.1f;
                continue;
            }
            typing++;
            shown = 0;
            wait = Pause(row.Length == 0 ? 6 : rnd.Next(10) < 3 ? 1 + rnd.Next(10) : 1);
            return true;
        }
        return true;
    }

    void ShowEditor(Window w)
    {
        Array.Clear(w.Cells, 0, w.Cells.Length);
        int gutter = Gutter(w.Columns), current = Math.Min(typing, text.Count - 1), first = Math.Max(0, current - w.Rows + Math.Min(2, w.Rows));
        bool blink = wait > 8 || phase > 0;
        for (int r = 0; r < w.Rows && first + r <= current; r++)
        {
            int index = first + r, at = r * w.Columns, count = index < typing ? text[index].Length : shown;
            if (gutter > 0)
            {
                string number = (index + 1).ToString().PadLeft(3);
                for (int i = 0; i < 3; i++) if (number[i] != ' ') Put(w, at + i, number[i] | (index == current ? Plain : Faint) << 16);
            }
            int room = w.Columns - gutter;
            for (int i = 0; i < Math.Min(count, room); i++) Put(w, at + gutter + i, text[index][i]);
            if (index != current) continue;
            if (wrong != null) for (int i = 0; i < wrongShown && count < room; i++) Put(w, at + gutter + count++, wrong[i]);
            if (count < room && !(blink && tick / 14 % 2 == 0)) w.Cells[at + gutter + count] = Block | Good << 16;
        }
        Array.Clear(w.Backs, 0, w.Backs.Length);
        w.Backs[current - first] = 1;
    }

    // ---- What the tools show ----

    float Progress { get { return allCells == 0 ? 1 : (float)typedCells / allCells; } }

    void Work(Window w)
    {
        if (w.Tool == Tool.Unlock) { ShowUnlock(w); return; }
        if (w.Tool == Tool.Signal) { ShowSignal(w); return; }
        bool changed = false;
        while (w.Next <= 0)
        {
            var row = new List<int>();
            w.Next += Math.Max(1, (int)(Report(w, row) / rate));
            w.Log.Add(row.ToArray());
            w.Logged++;
            if (w.Log.Count > w.Rows) w.Log.RemoveAt(0);
            changed = true;
        }
        w.Next--;
        if (!changed) return;
        Array.Clear(w.Cells, 0, w.Cells.Length);
        for (int r = 0; r < w.Log.Count; r++)
            for (int i = 0; i < Math.Min(w.Columns, w.Log[r].Length); i++) Put(w, r * w.Columns + i, w.Log[r][i]);
    }

    // Writes one line and returns the ticks until the next one. The addresses are the ones reserved for documentation.
    float Report(Window w, List<int> row)
    {
        int n = w.Logged;
        if (w.Tool == Tool.Sweep)
        {
            int step = n % 9;
            if (step == 0) { Add(row, "$ ", Good, n); Add(row, "sweep --quiet " + Address(), Bright, n); return 13; }
            if (step == 7) { Add(row, rnd.Next(12, 280) + " ms, 1 host up", Comment, n); return 14; }
            if (step == 8) return 4;
            string[] service = Services[(n / 9 * 7 + step * 3) % Services.Length].Split(' ');
            int state = rnd.Next(4);
            Add(row, (service[0] + "/tcp").PadLeft(8) + "  ", Plain, n);
            Add(row, (state < 2 ? "open" : state == 2 ? "closed" : "filtered").PadRight(10), state < 2 ? Good : state == 2 ? Dim : Warn, n);
            Add(row, service[1], Dim, n);
            return 2 + rnd.Next(7);
        }
        if (w.Tool == Tool.Traffic)
        {
            var time = night.AddMilliseconds(tick * 33);
            Add(row, (w.Columns < 34 ? time.ToString("ss.fff") : time.ToString("HH:mm:ss.fff")) + " ", Dim, n);
            int kind = rnd.Next(20);
            if (kind < 11) { Add(row, Address().PadRight(16), Call, n); Add(row, "-> ", Dim, n); Add(row, rnd.Next(40, 9000).ToString().PadLeft(5) + " B", Plain, n); }
            else if (kind < 15) { Add(row, "relay " + rnd.Next(1, 25).ToString("00") + " ", Plain, n); Add(row, "handshake ok", Good, n); }
            else if (kind < 19) Add(row, "key " + Hex(16), Number, n);
            else Add(row, "trace detected, rerouting", Bad, n);
            return 1 + rnd.Next(rnd.Next(3) == 0 ? 16 : 5);
        }
        if (w.Tool == Tool.Unpack)
        {
            if (n % 12 == 0) { Add(row, "$ ", Good, n); Add(row, "unpack vault-" + rnd.Next(10, 99) + ".tar", Bright, n); return 15; }
            string[] kinds = { "txt", "csv", "dat", "img", "map" };
            string name = Files[rnd.Next(Files.Length)] + "-" + rnd.Next(1000, 9999) + "." + kinds[rnd.Next(kinds.Length)];
            int size = Math.Max(0, Math.Min(56, w.Columns) - 13 - name.Length);
            Add(row, name + " ", Plain, n);
            for (int i = 0; i < size; i++) row.Add(Ink('.', Faint, n * 97 + row.Count));
            Add(row, rnd.Next(4, 990).ToString().PadLeft(4) + " KB  ", Dim, n);
            bool locked = rnd.Next(9) == 0;
            Add(row, locked ? "locked" : "ok", locked ? Warn : Good, n);
            return 3 + rnd.Next(8);
        }
        // Memory: as many bytes as fit, with the same bytes as letters.
        int count = Math.Max(1, Math.Min(24, (w.Columns - 8) / 4));
        var letters = new List<int>();
        Add(row, (0x4a00 + n * count & 0xFFFFFF).ToString("x6") + "  ", Dim, n);
        for (int i = 0; i < count; i++)
        {
            int value = rnd.Next(256);
            Add(row, value.ToString("x2") + " ", value % 23 == 0 ? Warn : value > 60 ? Plain : Dim, n);
            letters.Add(Ink(settings.TextMode == 0 || settings.CharSet == 3 ? characters[value % characters.Length] : value >= 33 && value < 127 ? (char)value : '.', Good, n * 97 + i));
        }
        row.AddRange(letters);
        return 3.3f;
    }

    string Address()
    {
        string[] nets = { "192.0.2.", "198.51.100.", "203.0.113." };
        return nets[rnd.Next(3)] + rnd.Next(2, 255);
    }

    string Hex(int length)
    {
        var digits = new StringBuilder();
        while (digits.Length < length) digits.Append("0123456789abcdef"[rnd.Next(16)]);
        return digits.ToString();
    }

    // A pass phrase guessed letter by letter and the progress of the work, which ends along with the code.
    void ShowUnlock(Window w)
    {
        if (tick % 2 != 0) return;
        Array.Clear(w.Cells, 0, w.Cells.Length);
        float done = Progress;
        int count = Jobs.Length, now = Math.Min(count - 1, (int)(done * count));
        string secret = Secrets[secrets[now]];
        int known = (int)((done * count - now) / 0.8f * secret.Length + 0.2f);
        var row = new List<int>();
        if (w.Columns > secret.Length + 14) Add(row, "passphrase  ", Dim, 0);
        for (int i = 0; i < secret.Length; i++)
        {
            bool right = i < known || secret[i] == '-';
            char c = right ? secret[i] : "ABCDEFGHJKLMNPQRSTUVWXYZ0123456789%&"[rnd.Next(36)];
            Add(row, c.ToString(), right ? Good : Number, i);
        }
        if (known >= secret.Length) Add(row, "  match", Warn, 1);
        int gap = w.Rows > count + 1 ? 2 : 1, top = Math.Max(0, (w.Rows - gap - count) / 2), bar = w.Columns - 20;
        PutRow(w, top, row);
        for (int i = 0; i < count && top + gap + i < w.Rows; i++)
        {
            // Each job starts before the previous one ends.
            float part = Math.Max(0, Math.Min(1, (done - i * 0.21f) / 0.34f));
            row.Clear();
            Add(row, Jobs[i].PadRight(14), part > 0 ? Plain : Dim, 2 + i);
            while (row.Count < 14) row.Add(' ');
            if (bar >= 4)
            {
                for (int n = 0; n < bar; n++) row.Add((n < part * bar ? Full : Empty) | (n < part * bar ? part >= 1 ? Good : Busy : Faint) << 16);
                row.Add(' ');
            }
            Add(row, part >= 1 ? " done" : ((int)(part * 100) + "%").PadLeft(5), part >= 1 ? Good : Plain, 6 + i);
            PutRow(w, top + gap + i, row);
        }
    }

    // A signal that never stops: one column of light for each instant.
    void ShowSignal(Window w)
    {
        if (w.Next-- > 0) return;
        w.Next = Math.Max(0, (int)(2 / rate) - 1);
        do
        {
            float t = w.Logged++ * 0.13f;
            float level = 0.42f + 0.22f * (float)Math.Sin(t) + 0.13f * (float)Math.Sin(t * 2.7) + 0.2f * (float)(rnd.NextDouble() - 0.5) + (rnd.Next(30) == 0 ? 0.35f : 0);
            w.Wave.Add(Math.Max(0.04f, Math.Min(1, level)));
        }
        while (w.Wave.Count < w.Columns / 3);
        while (w.Wave.Count > w.Columns) w.Wave.RemoveAt(0);
        Array.Clear(w.Cells, 0, w.Cells.Length);
        for (int c = 0; c < w.Wave.Count; c++)
        {
            int tall = (int)(w.Wave[c] * w.Rows * 8);
            for (int r = w.Rows - 1, up = 0; r >= 0 && tall > 0; r--, up++, tall -= 8)
            {
                float at = (up + 0.5f) / w.Rows;
                int kind = at > 0.85f ? Bad : at > 0.65f ? Warn : Good;
                w.Cells[r * w.Columns + c] = (Bar + Math.Min(8, tall)) | (settings.ColorMode == 2 ? Rainbow + up * Hues / w.Rows : kind) << 16;
            }
        }
    }

    void PutRow(Window w, int row, List<int> cells)
    {
        for (int i = 0; i < Math.Min(w.Columns, cells.Count); i++) Put(w, row * w.Columns + i, cells[i]);
    }

    // ---- The notice ----

    void Announce()
    {
        phase = 1;
        clock = 0;
        bool caught = rnd.Next(5) == 0;
        noticeInk = ink[caught ? Bad : Good];
        string head = caught ? Language.T("RASTRO DETECTADO", "TRACE DETECTED") : Language.T("ACCESO CONCEDIDO", "ACCESS GRANTED");
        string below = Reports.Fill(caught ? Language.T("conexi\u00F3n cortada en ## ms - aqu\u00ED no ha pasado nada", "connection cut in ## ms - nothing happened here")
            : Language.T("canal abierto en # saltos - sesi\u00F3n #### - sin rastro", "channel open in # hops - session #### - no trace left"), rnd);
        head = Shown(head);
        below = Shown(below);
        int size = Math.Max(5, (int)(letter[0] * 2.8f)), most = width * 7 / 10;
        int wide = Fonts.LetterEnds(face, head, size, true, settings.Italic)[head.Length - 1];
        if (wide > most) size = Math.Max(5, size * most / wide);
        bigEnds = Fonts.LetterEnds(face, head, size, true, settings.Italic);
        wide = bigEnds[bigEnds.Length - 1];
        int less = letter[0], under = Fonts.LetterEnds(face, below, less, settings.Bold, settings.Italic)[below.Length - 1];
        if (under > most) { less = Math.Max(4, less * most / under); under = Fonts.LetterEnds(face, below, less, settings.Bold, settings.Italic)[below.Length - 1]; }
        bigMargin = size / 2;
        bigLetters = head.Length;
        bigWidth = wide + 2 * bigMargin;
        bigHeight = size * 2;
        big = Fonts.Raster(face, head, size, true, settings.Italic, bigWidth, bigHeight, bigMargin);
        var glow = (int[])big.Clone();
        Fonts.BlurAll(glow, bigWidth, bigHeight, Math.Max(1, size / 7));
        for (int i = 0; i < big.Length; i++) big[i] = Math.Max(big[i], glow[i] * 45 / 100);
        smallWidth = under + less;
        smallHeight = less * 2;
        small = Fonts.Raster(face, below, less, settings.Bold, settings.Italic, smallWidth, smallHeight, less / 2);
        boxWidth = Math.Min(width, Math.Max(bigWidth, smallWidth) + letter[0] * 4);
        boxHeight = Math.Min(height, bigHeight + smallHeight + letter[0]);
        boxX = (width - boxWidth) / 2;
        boxY = (height - boxHeight) / 2;
    }

    void ShowNotice()
    {
        clock++;
        if (clock <= Dimming) { Fade(desktop, 34); return; }
        int age = clock - Dimming;
        if (age > 70) return; // nothing else moves
        float open = Math.Min(1, age / 6f);
        int high = Math.Max(1, (int)(boxHeight * open)), y = (height - high) / 2, inside = Mix(desktop, noticeInk, 24);
        Fill(boxX, y, boxWidth, high, inside);
        Outline(boxX, y, boxWidth, high, noticeInk, Math.Max(1, line * 2));
        if (open < 1) return;
        int letters = Math.Min(bigLetters, age - 6);
        bool dark = letters == bigLetters && age < 44 && age / 4 % 2 == 1; // blinks before it settles
        int reveal = letters == bigLetters ? bigWidth : bigMargin + (letters == 0 ? 0 : bigEnds[letters - 1]);
        if (!dark) Stamp(big, bigWidth, bigHeight, (width - bigWidth) / 2, boxY + letter[0] / 3, noticeInk, reveal);
        if (age > 28) Stamp(small, smallWidth, smallHeight, (width - smallWidth) / 2, boxY + bigHeight + letter[0] / 6, ink[Plain], smallWidth * (age - 28) / 40);
    }

    void Stamp(int[] mask, int wide, int high, int x, int y, int color, int reveal)
    {
        for (int row = Math.Max(0, -y); row < high && y + row < height; row++)
            for (int i = Math.Max(0, -x); i < Math.Min(wide, reveal) && x + i < width; i++)
                if (mask[row * wide + i] != 0) pixels[(y + row) * width + x + i] = Mix(pixels[(y + row) * width + x + i], color, mask[row * wide + i]);
    }

    public override void Step()
    {
        tick++;
        if (phase == 1)
        {
            ShowNotice();
            if (clock > 170) { phase = 2; clock = 0; }
            return;
        }
        if (phase == 2)
        {
            Fade(desktop, 70);
            if (++clock < 14) return;
            SetColors();
            FillDesktop(0, 0, width, height);
            Begin();
            return;
        }
        bool repaint = Cycle();
        bool busy = true;
        for (int i = 0; i < windows.Count; i++)
        {
            var w = windows[i];
            if (!Unfold(w)) continue;
            if (repaint) Repaint(w);
            if (i == 0) { busy = Type(); ShowEditor(w); }
            else Work(w);
            Draw(w);
        }
        if (busy) clock = 0;
        else if (++clock > 24) Announce();
    }
}

// Somebody asks an invented assistant for changes, and the program beside the conversation obeys.
public class Vibe : Desktop
{
    class Line { public int[] Cells; public int Back, Pause; public bool Slow; }
    class Act { public char Kind; public string Text; public Line Line; }

    static readonly string[] Cloud = { "............", "....####....", "..########..", ".##########.", "############", "##.####.####", "############", ".##########." };
    static readonly string[] SmallCloud = { "...#####....", ".##########.", "###.####.###", ".##########." };
    static readonly string[] Cat = { "..#......#..", ".###....###.", ".##########.", ".#o####o###.", ".##########.", ".####nn####.", "..########..", "..#########.", ".##########.", ".##########.#", ".##########.#", ".#.##..##.##." };

    readonly string[] stories, source;
    readonly List<Act> acts = new List<Act>();
    readonly List<Line> said = new List<Line>();
    readonly Dictionary<string, Mask> masks = new Dictionary<string, Mask>();
    class Mask { public int[] Data; public int Width, Height; }

    int story, next, act, wait, app, stage, stageAt, thinkAt, added, removed, done;
    string asking, thinking, counted;
    float typed, shown;
    bool ending;
    string[] plan = new string[0], counts;
    readonly List<string> files = new List<string>();

    public Vibe(int width, int height, Settings s, int size, int seed) : base(width, height, s, size, seed)
    {
        stories = Stories.All;
        source = s.TextMode == 8 ? null : s.Paragraphs();
        story = rnd.Next(stories.Length);
        next = rnd.Next(1000);
        SetColors();
        FillDesktop(0, 0, width, height);
        Begin();
    }

    protected override Color[] Palette(Color main)
    {
        Color grey = Color.FromArgb(120, 113, 146), blue = Color.FromArgb(110, 190, 255), gold = Color.FromArgb(255, 206, 110);
        return new[] { Color.FromArgb(214, 210, 228), blue, gold, grey, main, blue, main, Color.FromArgb(255, 110, 125), grey, gold, Color.FromArgb(248, 246, 255), Color.FromArgb(74, 68, 98), Color.FromArgb(94, 230, 190) };
    }

    // ---- The script ----

    void Begin()
    {
        phase = clock = act = wait = stage = added = removed = done = 0;
        stageAt = tick;
        typed = shown = 0;
        ending = false;
        asking = thinking = null;
        plan = new string[0];
        said.Clear();
        acts.Clear();
        files.Clear();
        windows.Clear();
        masks.Clear();
        Arrange(Math.Max(1, Math.Min(4, settings.Windows)));
        app = story++ % stories.Length;
        string[] lines = stories[app].Split('\n'), head = lines[0].Substring(1).Split('|');
        counted = head[1];
        counts = head[2].Split(',');
        windows[0].Title = "nimbo - ~/" + head[0];
        Greet();
        if (settings.TextMode == 8) for (int i = 1; i < lines.Length; i++) Read(lines[i][0], lines[i].Substring(1));
        else Improvise();
        wait = 24;
    }

    void Greet()
    {
        if (windows[0].Rows < 8) return;
        for (int r = 0; r < 2; r++)
        {
            var row = new List<int>();
            Mosaic(row, Cloud, r * 4, Good, false);
            Add(row, "  " + (r == 0 ? "Nimbo" : Language.T("t\u00FA lo sue\u00F1as, yo lo tecleo", "you dream it, I type it")), r == 0 ? Bright : Dim, r);
            said.Add(new Line { Cells = row.ToArray() });
        }
        said.Add(new Line { Cells = new int[0] });
    }

    // Any other text: some lines are requests and the rest, answers.
    void Improvise()
    {
        string[] thoughts = { Language.T("Pensando en voz baja", "Thinking quietly"), Language.T("Ordenando las letras", "Sorting the letters"), Language.T("Mirando por la ventana", "Looking out of the window"), Language.T("Afilando el cursor", "Sharpening the cursor") };
        for (int i = 0; i < 5; i++)
        {
            Read('>', Phrase(48));
            Read('~', thoughts[rnd.Next(thoughts.Length)]);
            Read('[', Phrase(28) + "|" + Phrase(28));
            Read('<', Phrase(170));
            Read('x', "");
            if (i > 0) Read('*', i.ToString());
            Read('<', Phrase(170));
            Read('x', "");
        }
    }

    string Phrase(int most)
    {
        string text = source == null ? RandomText(rnd, characters) : source[next++ % source.Length].TrimStart('>');
        if (settings.TextMode == 3 || settings.TextMode == 5) text = Reports.Fill(text, rnd);
        text = text.Replace('|', ' ').Trim();
        if (text.Length > most)
        {
            int space = text.LastIndexOf(' ', most);
            int from = source != null && source.Length == 1 ? rnd.Next(text.Length - most) : 0; // a single long paragraph: a piece of it
            if (from > 0) { from = text.IndexOf(' ', from) + 1; space = text.LastIndexOf(' ', Math.Min(text.Length - 1, from + most)); }
            text = text.Substring(from, space > from ? space - from : Math.Min(most, text.Length - from));
        }
        return text == "" ? "..." : text;
    }

    void Read(char kind, string text)
    {
        bool own = settings.TextMode == 8;
        if (kind == '<') { Say("nimbo  ", Good, text, Plain, 0, 17, true); return; }
        if (kind == '?')
        {
            string[] parts = text.Split('|');
            Say(Language.T("leer ", "read "), Keyword, parts[0] + " - " + parts[1], Plain, 0, 20, false);
            return;
        }
        if (kind == '@') { Say(Language.T("cambiar ", "change "), Quote, text, Plain, 0, 8, false); acts.Add(new Act { Kind = 'f', Text = text }); return; }
        if (kind == '+' || kind == '-') { Say("  " + kind + "  ", kind == '+' ? Busy : Bad, text, kind == '+' ? Busy : Bad, kind == '+' ? 3 : 4, 5, true); acts.Add(new Act { Kind = kind }); return; }
        if (kind == 'T') { Say(Language.T("probar", "test"), Keyword, "", Plain, 0, 9, false); return; }
        if (kind == 'v') { Say(Language.T("  bien  ", "  pass  "), Busy, text, Plain, 0, 10, false); return; }
        if (kind == '!') { Say(Language.T("  mal   ", "  fail  "), Bad, text, Bad, 0, 18, false); return; }
        acts.Add(new Act { Kind = kind, Text = own ? text : text.Trim() });
    }

    // Prepares some lines, cut to the width of the window; the following ones start under the text.
    void Say(string label, int labelKind, string text, int kind, int back, int pause, bool slow)
    {
        int columns = windows[0].Columns, number = acts.Count;
        foreach (var cells in Cut(label, labelKind, text, kind, columns, number)) acts.Add(new Act { Kind = 'r', Line = new Line { Cells = cells, Back = back, Slow = slow } });
        acts[acts.Count - 1].Line.Pause = pause;
    }

    List<int[]> Cut(string label, int labelKind, string text, int kind, int columns, int number)
    {
        var rows = new List<int[]>();
        var row = new List<int>();
        Add(row, label, labelKind, number);
        int indent = Math.Min(row.Count, Math.Max(0, columns - 8)), start = row.Count;
        int lead = text.Length - text.TrimStart(' ').Length;
        for (int i = 0; i < lead; i++) row.Add(' ');
        foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string ready = settings.TextMode == 0 ? word : Shown(word);
            if (row.Count > start && row.Count + 1 + ready.Length > columns)
            {
                rows.Add(row.ToArray());
                row.Clear();
                for (int i = 0; i < indent; i++) row.Add(' ');
                start = row.Count;
            }
            if (row.Count > start + (rows.Count == 0 ? lead : 0)) row.Add(' ');
            foreach (char c in ready) row.Add(Ink(c, kind, number * 97 + row.Count));
        }
        rows.Add(row.ToArray());
        return rows;
    }

    void Arrange(int count)
    {
        int margin = Math.Max(3, (int)(Math.Min(width, height) * 0.028f)), gap = Math.Max(2, margin * 4 / 5);
        int across = width - 2 * margin, down = height - 2 * margin;
        bool swapped = rnd.Next(2) == 0;
        if (count == 1) { Open(Tool.Chat, margin, margin, across, down, 0); return; }
        if (width > height * 11 / 10)
        {
            int main = (int)(across * (0.55 + rnd.NextDouble() * 0.05)), rest = across - main - gap, side = swapped ? margin : margin + main + gap;
            Open(Tool.Chat, swapped ? margin + rest + gap : margin, margin, main, down, 0);
            int first = count == 2 ? down : (int)((down - gap) * (count == 3 ? 0.69 : 0.55)), y = margin + first + gap, low = down - first - gap;
            Open(Tool.Preview, side, margin, rest, first, 10);
            if (count == 3) Open(Tool.Plan, side, y, rest, low, 19);
            if (count < 4) return;
            int half = (low - gap) * 56 / 100;
            Open(Tool.Plan, side, y, rest, half, 19);
            Open(Tool.Console, side, y + half + gap, rest, low - gap - half, 28);
            return;
        }
        int tall = (int)(down * 0.54), other = down - tall - gap, from = swapped ? margin : margin + tall + gap;
        Open(Tool.Chat, margin, swapped ? margin + other + gap : margin, across, tall, 0);
        int wide = count == 2 ? across : (across - gap) * 56 / 100, right = margin + wide + gap, narrow = across - wide - gap;
        Open(Tool.Preview, margin, from, wide, other, 10);
        if (count == 3) Open(Tool.Plan, right, from, narrow, other, 19);
        if (count < 4) return;
        int upper = (other - gap) * 58 / 100;
        Open(Tool.Plan, right, from, narrow, upper, 19);
        Open(Tool.Console, right, from + upper + gap, narrow, other - gap - upper, 28);
    }

    protected override string Name(Tool tool)
    {
        return tool == Tool.Preview ? Language.T("vista previa", "preview") : tool == Tool.Console ? Language.T("consola", "console") : tool.ToString().ToLowerInvariant();
    }

    // Moves the conversation forward; false when it is over.
    bool Talk()
    {
        if (wait > 0) { wait--; return true; }
        if (act >= acts.Count) return false;
        var now = acts[act];
        if (now.Kind == '>')
        {
            if (asking == null) { asking = Shown(now.Text); typed = 0; wait = Pause(14); return true; }
            if (typed < asking.Length) { typed = Math.Min(asking.Length, typed + 0.8f * rate); if (typed >= asking.Length) wait = Pause(11); return true; }
            said.Add(new Line { Cells = new int[0] });
            foreach (var cells in Cut(Language.T("t\u00FA  ", "you  "), Busy, now.Text, Bright, windows[0].Columns, act)) said.Add(new Line { Cells = cells, Back = 2 });
            said.Add(new Line { Cells = new int[0] });
            asking = null;
            wait = Pause(8);
        }
        else if (now.Kind == '~')
        {
            if (thinking == null) { thinking = Shown(now.Text); thinkAt = tick; wait = Pause(38 + rnd.Next(14)); return true; }
            thinking = null;
        }
        else if (now.Kind == 'r')
        {
            if (shown == 0) said.Add(now.Line);
            shown += now.Line.Slow ? 3.2f * rate : 1000;
            if (shown < now.Line.Cells.Length) return true;
            shown = 0;
            wait = now.Line.Pause == 0 ? 0 : Pause(now.Line.Pause);
        }
        else if (now.Kind == '*') { stage = Math.Min(4, int.Parse(now.Text)); stageAt = tick; wait = Pause(14); }
        else if (now.Kind == '[') { plan = now.Text.Split('|'); done = 0; wait = Pause(10); }
        else if (now.Kind == 'x') { done++; wait = Pause(5); }
        else if (now.Kind == '+') added++;
        else if (now.Kind == '-') removed++;
        else if (now.Kind == 'f' && !files.Contains(now.Text)) files.Add(now.Text);
        act++;
        while (said.Count > 400) said.RemoveAt(0);
        return true;
    }

    // ---- The windows with text ----

    // Two by four dots in each cell.
    void Mosaic(List<int> row, string[] art, int top, int kind, bool blink)
    {
        for (int c = 0; c < art[0].Length; c += 2)
        {
            int bits = 0;
            for (int i = 0; i < 8; i++)
            {
                int y = top + i / 2, x = c + i % 2;
                bool hole = art[y][x] == '.', eye = hole && x > 1 && x < 10 && y > 0 && art[y][x - 1] == '#' && art[y][x + 1] == '#';
                if (!hole || (eye && blink)) bits |= 1 << i;
            }
            row.Add(Dots + bits | (settings.ColorMode == 2 ? Rainbow + c * 2 : kind) << 16);
        }
    }

    void ShowChat(Window w)
    {
        Array.Clear(w.Cells, 0, w.Cells.Length);
        Array.Clear(w.Backs, 0, w.Backs.Length);
        bool full = w.Rows >= 8;
        int input = full ? w.Rows - 2 : w.Rows - 1, room = full ? w.Rows - 5 : w.Rows - 1, first = Math.Max(0, said.Count - room);
        for (int r = 0; r < room && first + r < said.Count; r++)
        {
            var line = said[first + r];
            bool last = first + r == said.Count - 1 && shown > 0;
            w.Backs[r] = line.Back;
            PutRow(w, r, line.Cells, last ? (int)shown : line.Cells.Length);
        }
        var row = new List<int>();
        if (full)
        {
            if (thinking != null)
            {
                Mosaic(row, SmallCloud, 0, Good, tick / 5 % 9 == 0);
                Add(row, "  ", Good, 0);
                int light = (tick - thinkAt) % 40;
                string text = thinking + new string('.', tick / 8 % 4);
                for (int i = 0; i < text.Length; i++) row.Add(Ink(text[i], Math.Abs(i - light) < 3 ? Bright : Good, i));
                Add(row, "  " + ((tick - thinkAt) / 30f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s", Faint, 1);
                PutRow(w, input - 2, row.ToArray(), row.Count);
                row.Clear();
                for (int c = 0; c < 6; c++) // it rains while it thinks
                {
                    int drop = (tick / 3 + c * 5) % 7, bits = drop < 4 ? 1 << (drop * 2 + c % 2) : 0;
                    row.Add(bits == 0 || c == 0 ? ' ' : Dots + bits | Keyword << 16);
                }
                PutRow(w, input - 1, row.ToArray(), row.Count);
                row.Clear();
            }
            else if (asking == null && said.Count > 3)
            {
                Add(row, ending ? Language.T("todo tranquilo por aqu\u00ED", "all quiet here") : Language.T("trabajando", "working") + new string('.', tick / 8 % 4), Faint, 2);
                PutRow(w, input - 2, row.ToArray(), row.Count);
                row.Clear();
            }
            string count = counted + ": " + counts[Math.Min(stage, counts.Length - 1)];
            Add(row, Language.T("archivos: ", "files: ") + files.Count + Language.T("   l\u00EDneas: +", "   lines: +") + added + " -" + removed, Dim, 3);
            var right = new List<int>();
            Add(right, count, Warn, 4);
            if (row.Count + 2 + right.Count <= w.Columns) { while (row.Count + right.Count < w.Columns) row.Add(' '); row.AddRange(right); }
            PutRow(w, w.Rows - 1, row.ToArray(), row.Count);
            row.Clear();
        }
        w.Backs[input] = 5;
        Add(row, "> ", Busy, 5);
        string now = asking == null ? "" : asking.Substring(0, Math.Min(asking.Length, (int)typed));
        int space = Math.Max(1, w.Columns - 4);
        if (now.Length > space) now = now.Substring(now.Length - space);
        for (int i = 0; i < now.Length; i++) row.Add(Ink(now[i], Bright, i));
        row.Add(now != "" || tick / 14 % 2 == 0 ? Block | Busy << 16 : ' ');
        if (asking == null) Add(row, Language.T(" pide algo", " ask for something"), Faint, 6);
        PutRow(w, input, row.ToArray(), row.Count);
    }

    void ShowPlan(Window w)
    {
        Array.Clear(w.Cells, 0, w.Cells.Length);
        if (plan.Length == 0) return;
        int bar = w.Rows > plan.Length + 1 ? w.Rows - 1 : w.Rows, each = plan.Length * 2 <= bar ? 2 : 1;
        for (int i = 0; i < plan.Length && i * each < bar; i++)
        {
            var row = new List<int>();
            row.Add((i < done ? Ticked : Unticked) | (i < done ? Busy : i == done ? Good : Faint) << 16);
            row.Add(' ');
            row.Add(' ');
            Add(row, plan[i], i < done ? Dim : i == done ? Bright : Plain, i);
            PutRow(w, i * each, row.ToArray(), row.Count);
        }
        if (bar == w.Rows) return;
        for (int c = 0; c < w.Columns; c++)
        {
            bool full = c * plan.Length < done * w.Columns;
            w.Cells[bar * w.Columns + c] = (full ? Full : Empty) | (full ? Busy : Faint) << 16;
        }
    }

    void ShowConsole(Window w)
    {
        if (w.Next-- > 0) return;
        w.Next = Pause(8 + rnd.Next(50));
        var row = new List<int>();
        int n = w.Logged++, kind = rnd.Next(9);
        string[] notes = { Language.T("aviso: el caf\u00E9 se enfr\u00EDa", "warning: the coffee is getting cold"), Language.T("cach\u00E9 vac\u00EDa y feliz", "cache empty and happy"), Language.T("nadie mira el registro", "nobody reads the log"), Language.T("aviso: demasiado optimismo", "warning: too much optimism") };
        if (kind == 0) Add(row, notes[rnd.Next(notes.Length)], Warn, n);
        else if (kind < 3) { Add(row, Language.T("recargado ", "reloaded "), Busy, n); Add(row, rnd.Next(20, 90) + " ms", Dim, n); }
        else
        {
            Add(row, "200 ", Busy, n);
            Add(row, "GET /" + (files.Count == 0 || kind < 6 ? "" : files[rnd.Next(files.Count)]), Plain, n);
            Add(row, "  " + rnd.Next(1, 30) + " ms", Dim, n);
        }
        w.Log.Add(row.ToArray());
        while (w.Log.Count > w.Rows) w.Log.RemoveAt(0);
        Array.Clear(w.Cells, 0, w.Cells.Length);
        for (int r = 0; r < w.Log.Count; r++) PutRow(w, r, w.Log[r], w.Log[r].Length);
    }

    void PutRow(Window w, int row, int[] cells, int count)
    {
        for (int i = 0; i < Math.Min(w.Columns, Math.Min(count, cells.Length)); i++) Put(w, row * w.Columns + i, cells[i]);
    }

    // ---- The program that changes. Drawn on a page of 715 x 622, fitted to its window ----

    Graphics g;
    Rectangle page;
    float ox, oy, k, now, since;

    void ShowPreview(Window w)
    {
        int bar = TitleHeight, pad = line + Math.Max(1, (int)(8 * unit));
        page = Rectangle.Intersect(new Rectangle(w.X + pad, w.Y + bar + pad, w.Width - 2 * pad, w.Height - bar - 2 * pad), new Rectangle(0, 0, width, height));
        if (page.Width < 8 || page.Height < 8) return;
        k = Math.Min(page.Width / 715f, page.Height / 622f);
        ox = page.X + (page.Width - 715 * k) / 2;
        oy = page.Y + (page.Height - 622 * k) / 2;
        now = tick / 30f;
        since = (tick - stageAt) / 30f;
        using (g = Graphics.FromImage(Frame))
        {
            g.SetClip(page);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            if (app == 0) Shop(); else if (app == 1) Clock(); else if (app == 2) Tasks(); else Weather();
            g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
        }
        g = null;
    }

    static Color Rgb(int r, int green, int b) { return Color.FromArgb(r, green, b); }

    // The colors of the program follow the color options too.
    Color Tone(Color c)
    {
        if (settings.VariedColors) return settings.ColorMode == 1 ? Turn(c, cycle) : c;
        Color main = settings.ColorMode == 0 ? settings.Color : FromHue(settings.ColorMode == 1 ? cycle : 140);
        float light = (c.R * 0.3f + c.G * 0.59f + c.B * 0.11f) / 255;
        return light < 0.8f ? Blend(Color.Black, main, 0.08f + light * 0.95f) : Blend(Blend(Color.Black, main, 0.84f), Color.White, (light - 0.8f) / 0.2f * 0.8f);
    }

    void Paper(Color c) { using (var b = new SolidBrush(Tone(c))) g.FillRectangle(b, page); }
    void Box(float x, float y, float w, float h, Color c) { using (var b = new SolidBrush(Tone(c))) g.FillRectangle(b, ox + x * k, oy + y * k, w * k, h * k); }
    // As wide as the page, whatever its shape.
    void Band(float y, float h, Color c) { using (var b = new SolidBrush(Tone(c))) g.FillRectangle(b, page.X, oy + y * k, page.Width, h * k + (y + h >= 622 ? page.Bottom - oy - 622 * k + 1 : 0)); }
    void Oval(float x, float y, float rx, float ry, Color c) { using (var b = new SolidBrush(Tone(c))) g.FillEllipse(b, ox + (x - rx) * k, oy + (y - ry) * k, 2 * rx * k, 2 * ry * k); }

    void Poly(Color c, params float[] at)
    {
        var points = new PointF[at.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new PointF(ox + at[2 * i] * k, oy + at[2 * i + 1] * k);
        using (var b = new SolidBrush(Tone(c))) g.FillPolygon(b, points);
    }

    void Stroke(float x0, float y0, float x1, float y1, float thick, Color c)
    {
        using (var p = new Pen(Tone(c), Math.Max(1, thick * k)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, ox + x0 * k, oy + y0 * k, ox + x1 * k, oy + y1 * k);
    }

    GraphicsPath Rounded(float x, float y, float w, float h, float r)
    {
        var path = new GraphicsPath();
        float d = Math.Max(0.1f, Math.Min(2 * r, Math.Min(w, h))) * k, l = ox + x * k, t = oy + y * k, right = l + w * k - d, bottom = t + h * k - d;
        path.AddArc(l, t, d, d, 180, 90);
        path.AddArc(right, t, d, d, 270, 90);
        path.AddArc(right, bottom, d, d, 0, 90);
        path.AddArc(l, bottom, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    void Round(float x, float y, float w, float h, float r, Color c)
    {
        using (var path = Rounded(x, y, w, h, r))
        using (var b = new SolidBrush(Tone(c))) g.FillPath(b, path);
    }

    // align: 0 from the left, 1 centered. Returns the width.
    float Label(string text, float x, float y, float size, Color c, int align, bool bold)
    {
        text = Shown(text);
        int points = (int)Math.Round(size * k);
        if (points < 4 || text == "") return 0;
        string key = points + (bold ? "b" : "n") + text;
        Mask mask;
        if (!masks.TryGetValue(key, out mask))
        {
            if (masks.Count > 80) masks.Clear();
            int[] ends = Fonts.LetterEnds(face, text, points, bold, settings.Italic);
            mask = new Mask { Width = ends[ends.Length - 1] + points, Height = points * 2 };
            mask.Data = Fonts.Raster(face, text, points, bold, settings.Italic, mask.Width, mask.Height, points / 2);
            masks[key] = mask;
        }
        g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync); // the letters go straight to the pixels
        int color = Tone(c).ToArgb(), left = (int)(ox + x * k) - (align == 1 ? mask.Width / 2 : points / 2), top = (int)(oy + y * k) - points * 6 / 10;
        for (int r = Math.Max(0, page.Y - top); r < mask.Height && top + r < page.Bottom; r++)
            for (int i = Math.Max(0, page.X - left); i < mask.Width && left + i < page.Right; i++)
                if (mask.Data[r * mask.Width + i] != 0) pixels[(top + r) * width + left + i] = Mix(pixels[(top + r) * width + left + i], color, mask.Data[r * mask.Width + i]);
        return (mask.Width - points) / k;
    }

    float Measure(string text, float size) { return Fonts.LetterEnds(face, Shown(text) + " ", Math.Max(4, (int)Math.Round(size * k)), settings.Bold, settings.Italic)[Shown(text).Length] / k; }

    // Speech; the tail points down and to the left of x, y.
    void Bubble(string text, float x, float y)
    {
        if (k * 20 < 4) return;
        float w = Measure(text, 20) + 24;
        x = Math.Min(x, (page.Right - ox) / k - w - 6);
        Round(x - 2, y - 2, w + 4, 46, 15, Rgb(70, 60, 90));
        Poly(Rgb(70, 60, 90), x + 10, y + 38, x + 34, y + 38, x, y + 60);
        Round(x, y, w, 42, 13, Color.White);
        Poly(Color.White, x + 13, y + 38, x + 30, y + 38, x + 5, y + 55);
        Label(text, x + w / 2, y + 12, 20, Rgb(56, 48, 74), 1, settings.Bold);
    }

    void Pixels(string[] art, float x, float y, float size, Color body, bool blink)
    {
        int dot = Math.Max(1, (int)Math.Round(size * k)), left = (int)(ox + x * k), top = (int)(oy + y * k);
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.None;
        using (var fur = new SolidBrush(Tone(body)))
        using (var eye = new SolidBrush(Tone(Rgb(30, 24, 44))))
        using (var nose = new SolidBrush(Tone(Rgb(255, 140, 160))))
            for (int r = 0; r < art.Length; r++)
                for (int c = 0; c < art[r].Length; c++)
                    if (art[r][c] != '.') g.FillRectangle(art[r][c] == 'n' ? nose : art[r][c] == 'o' && !blink ? eye : fur, left + c * dot, top + r * dot, dot, dot);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
    }

    static float Sin(double a) { return (float)Math.Sin(a); }
    static float Cos(double a) { return (float)Math.Cos(a); }
    static float Ease(float t) { t = Math.Max(0, Math.Min(1, t)); return 1 - (1 - t) * (1 - t) * (1 - t); }

    void Shop()
    {
        Paper(Rgb(244, 240, 232));
        Label(Language.T("Macetas P\u00E9rez", "Potts & Pots"), 28, 28, 34, Rgb(56, 74, 62), 0, true);
        Label(Language.T("plantas que casi se cuidan solas", "plants that almost look after themselves"), 30, 72, 18, Rgb(128, 136, 124), 0, settings.Bold);
        Color green = Rgb(92, 160, 104), leaf = Rgb(74, 142, 96), petal = Rgb(236, 132, 156);
        string[] names = { Language.T("Cactus  7 \u20AC", "Cactus  7"), Language.T("Aloe  9 \u20AC", "Aloe  9"), Language.T("Margarita  5 \u20AC", "Daisy  5") };
        for (int i = 0; i < 3; i++)
        {
            float x = 28 + i * 224, m = x + 105, y = 104, sway = 3 * Sin(now * 1.6 + i * 2);
            Round(x, y, 211, 184, 8, Rgb(228, 226, 212));
            if (i == 0) { Stroke(m, y + 42, m, y + 88, 28, green); Stroke(m - 28, y + 54, m - 28, y + 70, 12, green); Stroke(m - 28, y + 70, m, y + 70, 9, green); }
            else if (i == 1) for (int a = -50; a <= 50; a += 25) { double q = (a + sway * 2) * Math.PI / 180; Stroke(m, y + 90, m + 62 * Sin(q), y + 90 - 62 * Cos(q), 9, leaf); }
            else
            {
                Stroke(m, y + 90, m + sway, y + 44, 6, leaf);
                for (int a = 0; a < 6; a++) Oval(m + sway + 17 * Cos(a * Math.PI / 3), y + 40 + 17 * Sin(a * Math.PI / 3), 10, 10, petal);
                Oval(m + sway, y + 40, 9, 9, Rgb(250, 206, 100));
            }
            Poly(Rgb(198, 112, 78), m - 30, y + 90, m + 30, y + 90, m + 22, y + 130, m - 22, y + 130);
            Label(names[i], m, y + 150, 18, Rgb(86, 100, 88), 1, settings.Bold);
        }
        float bx = 232, by = 526;
        if (stage == 0) Box(bx, by, 250, 66, Rgb(150, 150, 150));
        else
        {
            by -= Math.Abs(Sin(now * 3.9)) * 12;
            float turn = now * 0.25f % 1;
            using (var path = Rounded(bx, by, 250, 66, 33))
            using (var b = new LinearGradientBrush(new RectangleF(ox + (bx - turn * 500) * k, oy, 500 * k, 100), Color.Black, Color.White, 0f))
            {
                Color pink = Tone(Rgb(255, 128, 170)), gold = Tone(Rgb(255, 200, 84));
                b.InterpolationColors = new ColorBlend { Colors = new[] { pink, gold, pink }, Positions = new[] { 0, 0.5f, 1 } };
                g.FillPath(b, path);
            }
        }
        Label(Language.T("Comprar", "Buy") + (stage == 0 ? "" : " :)"), bx + 125, by + 22, 26, stage == 0 ? Rgb(225, 225, 225) : Color.White, 1, true);
        Color[] furs = { Rgb(238, 168, 92), Rgb(150, 146, 166), Rgb(196, 178, 214), Rgb(92, 84, 110), Rgb(206, 140, 96) };
        if (stage < 2) return;
        float drop = stage > 2 ? 0 : (1 - Ease(since / 0.4f)) * 160;
        int dot = Math.Max(1, (int)Math.Round(7 * k));
        Pixels(Cat, bx + 80, by - 12 * dot / k - drop, 7, furs[0], now % 3.1f < 0.14f);
        if (stage == 3 && since > 0.3f)
            Bubble((int)(since / 2.6f) % 3 == 0 ? Language.T("\u00BFOtro cactus?", "Another cactus?") : (int)(since / 2.6f) % 3 == 1 ? Language.T("\u00BFEn serio?", "Really?") : Language.T("T\u00FA sabr\u00E1s.", "If you say so."), bx + 186, by - 112);
        if (stage < 4) return;
        float[] at = { .03f, .82f, .16f, .87f, .80f, .85f, .92f, .80f, .05f, .26f, .36f, .27f, .68f, .26f, .88f, .03f, .70f, .04f, .14f, .66f, .84f, .64f, .27f, .80f, .58f, .05f };
        for (int i = 0; i < 13; i++)
        {
            float age = since - 0.15f - i * 0.13f;
            if (age < 0) continue;
            Pixels(Cat, at[2 * i] * 655, at[2 * i + 1] * 564 - Math.Abs(Sin(now * 4.2 + i)) * 7 + (1 - Ease(age / 0.2f)) * 24, i % 3 == 0 ? 5 : 4, furs[(i + 1) % 5], (now + i * 0.37f) % 2.7f < 0.14f);
        }
    }

    float turned = 610; // minutes shown by the clock

    void Clock()
    {
        if (stage == 0)
        {
            Paper(Rgb(226, 226, 226));
            Box(207, 240, 300, 120, Rgb(200, 200, 200));
            Label("10:10", 357, 268, 64, Rgb(120, 120, 120), 1, settings.Bold);
            return;
        }
        turned += stage == 1 ? 1 / 60f : stage == 2 ? 9 * Ease(since) : stage == 3 ? -9 * Ease(since) : -0.4f;
        if (turned < 0) turned += 720;
        if (turned >= 720) turned -= 720;
        Paper(Rgb(58, 76, 118));
        for (int i = 0; i < 9; i++) Box(20 + i * 80, -600, 3, 1900, Rgb(66, 85, 129));
        float x = 357, y = 330;
        // The house of the cuckoo, above the face.
        Poly(Rgb(126, 78, 56), x - 230, y - 150, x, y - 312, x + 230, y - 150);
        Round(x - 196, y - 176, 392, 420, 18, Rgb(150, 94, 66));
        float swing = 0.32f * Sin(now * 3);
        Stroke(x, y + 170, x + 90 * Sin(swing), y + 170 + 90 * Cos(swing), 7, Rgb(226, 178, 88));
        Oval(x + 100 * Sin(swing), y + 170 + 96 * Cos(swing), 22, 22, Rgb(244, 200, 104));
        Oval(x, y, 178, 178, Rgb(226, 178, 88));
        Oval(x, y, 164, 164, Rgb(250, 244, 230));
        for (int i = 0; i < 12; i++) { float s = Sin(i * Math.PI / 6), c = Cos(i * Math.PI / 6), from = i % 3 == 0 ? 126 : 138; Stroke(x + from * s, y - from * c, x + 148 * s, y - 148 * c, i % 3 == 0 ? 9 : 5, Rgb(84, 62, 58)); }
        double hour = turned / 720 * 2 * Math.PI, minute = turned % 60 / 60 * 2 * Math.PI, second = Math.Floor(now * (stage >= 3 ? -1 : 1)) / 60 * 2 * Math.PI;
        Stroke(x, y, x + 82 * Sin(hour), y - 82 * Cos(hour), 13, Rgb(62, 48, 56));
        Stroke(x, y, x + 122 * Sin(minute), y - 122 * Cos(minute), 8, Rgb(62, 48, 56));
        Stroke(x - 24 * Sin(second), y + 24 * Cos(second), x + 130 * Sin(second), y - 130 * Cos(second), 3, Rgb(222, 86, 86));
        Oval(x, y, 11, 11, Rgb(222, 86, 86));
        // The little door and who lives there.
        Round(x - 34, y - 262, 68, 72, 30, Rgb(64, 40, 36));
        if (stage < 4) { Round(x - 28, y - 256, 56, 62, 26, Rgb(182, 122, 82)); Oval(x + 14, y - 224, 4, 4, Rgb(244, 200, 104)); return; }
        float beat = since % 5, outside = Ease(beat / 0.35f) * Ease((4.2f - beat) / 0.35f);
        if (outside <= 0.02f) return;
        float bx = x + 6 * outside, by = y - 222 + 6 * outside + (beat > 0.5f && beat < 1.4f ? 5 * Sin(beat * 22) : 0), z = 0.55f + 0.75f * outside;
        Oval(bx, by, 24 * z, 26 * z, Rgb(104, 178, 204));
        Oval(bx, by + 9 * z, 15 * z, 15 * z, Rgb(236, 240, 232));
        Poly(Rgb(250, 184, 74), bx - 7 * z, by - 6 * z, bx + 7 * z, by - 6 * z, bx, by + 5 * z);
        Oval(bx - 9 * z, by - 11 * z, 3.4f * z, 3.4f * z, Rgb(30, 24, 44));
        Oval(bx + 9 * z, by - 11 * z, 3.4f * z, 3.4f * z, Rgb(30, 24, 44));
        Poly(Rgb(214, 62, 84), bx, by + 11 * z, bx - 13 * z, by + 4 * z, bx - 13 * z, by + 18 * z);
        Poly(Rgb(214, 62, 84), bx, by + 11 * z, bx + 13 * z, by + 4 * z, bx + 13 * z, by + 18 * z);
        if (outside > 0.95f) Bubble((int)(since / 5) % 2 == 0 ? Language.T("Buenas tardes.", "Good evening.") : Language.T("Cu-c\u00FA, si me permite.", "Cuckoo, if I may."), bx + 56, by - 62);
    }

    void Tasks()
    {
        bool pretty = stage > 0;
        Paper(pretty ? Rgb(236, 240, 250) : Color.White);
        if (pretty) Band(0, 100, Rgb(98, 110, 214));
        Label(Language.T("Tareas de hoy", "Today's tasks"), 34, 40, 34, pretty ? Color.White : Rgb(90, 90, 90), 0, true);
        if (stage >= 3) // the face of the list
        {
            float fx = 500, fy = 52 + 3 * Sin(now * 5);
            Oval(fx, fy, 34, 34, Rgb(255, 214, 110));
            bool shut = now % 2.9f < 0.14f;
            Oval(fx - 12, fy - 7, 4, shut ? 1 : 6, Rgb(56, 44, 60));
            Oval(fx + 12, fy - 7, 4, shut ? 1 : 6, Rgb(56, 44, 60));
            using (var p = new Pen(Tone(Rgb(56, 44, 60)), Math.Max(1, 4 * k))) g.DrawArc(p, ox + (fx - 15) * k, oy + (fy - 9) * k, 30 * k, 26 * k, 20, 140);
        }
        string[] names = { Language.T("Regar el cactus", "Water the cactus"), Language.T("Contestar correos", "Answer the emails"), Language.T("Ordenar el caj\u00F3n", "Tidy the drawer"), Language.T("Llamar al dentista", "Call the dentist") };
        Color[] marks = { Rgb(240, 128, 128), Rgb(246, 182, 84), Rgb(98, 190, 140), Rgb(120, 150, 240) };
        for (int i = 0; i < 4; i++)
        {
            float y = 134 + i * 112, x = 34;
            if (!pretty) { Label("- " + names[i], x, y + 20, 26, Rgb(110, 110, 110), 0, settings.Bold); continue; }
            bool gone = false;
            if (stage == 4) // they stand up and leave
            {
                float age = since - 0.3f - i * 0.55f;
                if (age > 0) { x += 60 * age + 420 * age * age; y -= Math.Abs(Sin(age * 16)) * 10; }
                gone = x > (page.Right - ox) / k + 20;
                if (age > -0.4f && !gone)
                    for (int leg = 0; leg < 2; leg++)
                    {
                        float step = age > 0 ? 16 * Sin(age * 18 + leg * Math.PI) : 0, lx = x + 180 + leg * 230;
                        Stroke(lx, y + 82, lx + step, y + 106, 7, Rgb(70, 78, 130));
                        Stroke(lx + step, y + 106, lx + step + 12, y + 106, 7, Rgb(70, 78, 130));
                    }
            }
            if (gone) continue;
            Round(x, y + 4, 647, 88, 16, Rgb(206, 214, 236));
            Round(x, y, 647, 86, 16, Color.White);
            bool ticked = stage >= 2 && stage < 4 && ((int)(now * 1.2f) + i * 3) % 5 < 3;
            Round(x + 24, y + 23, 40, 40, 10, marks[i]);
            if (!ticked) Round(x + 29, y + 28, 30, 30, 7, Color.White);
            else { Stroke(x + 34, y + 44, x + 41, y + 52, 6, Color.White); Stroke(x + 41, y + 52, x + 54, y + 34, 6, Color.White); }
            Label(names[i], x + 88, y + 31, 26, ticked ? Rgb(160, 168, 190) : Rgb(60, 66, 96), 0, settings.Bold);
        }
        if (stage == 3 && since > 0.4f)
        {
            string[] cheers = { Language.T("\u00A1T\u00FA puedes!", "You can do it!"), Language.T("\u00A1Ya casi!", "Almost there!"), Language.T("\u00A1Qu\u00E9 letra!", "Nice writing!") };
            Bubble(cheers[(int)(since / 2.2f) % 3], 540, 4);
        }
        if (stage == 4 && since > 4)
        {
            Label(Language.T("Nada que hacer.", "Nothing to do."), 357, 300, 34, Rgb(98, 110, 214), 1, true);
            for (int i = 0; i < 3; i++) { float up = (now * 0.5f + i / 3f) % 1; Label("z", 400 + 60 * up + i * 8, 250 - 90 * up, 20 + 14 * up, Rgb(140, 150, 220), 1, true); }
        }
    }

    void Weather()
    {
        bool rain = stage == 0;
        Paper(rain ? Rgb(140, 148, 160) : Rgb(120, 200, 246));
        int[] degrees = { 9, 24, 38, 31, 28 };
        int shownDegrees = stage == 0 ? 9 : (int)(degrees[stage - 1] + (degrees[stage] - degrees[stage - 1]) * Ease(since));
        if (!rain)
        {
            float rise = 110 * (stage == 1 ? 1 - Ease(since / 1.2f) : 0), sx = 540, sy = 140 + rise * 4;
            for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6 + now * 0.4; float len = 104 + 7 * Sin(now * 3 + i); Stroke(sx + 82 * Cos(a), sy + 82 * Sin(a), sx + len * Cos(a), sy + len * Sin(a), 9, Rgb(255, 222, 120)); }
            Oval(sx, sy, 66, 66, Rgb(255, 214, 84));
        }
        // Clouds: over the rain, or leaving.
        for (int i = 0; i < 3; i++)
        {
            float cx = rain ? 270 + i * 175 + 12 * Sin(now * 0.5 + i) : (now * (9 + 4 * i) + i * 300) % 960 - 120, cy = rain ? 190 + i % 2 * 44 : 200 + i * 40;
            Color c = rain ? Rgb(196, 202, 212) : Color.White;
            float z = rain ? 1.15f : 0.5f;
            Oval(cx, cy, 60 * z, 44 * z, c); Oval(cx - 50 * z, cy + 14 * z, 40 * z, 30 * z, c); Oval(cx + 52 * z, cy + 14 * z, 44 * z, 32 * z, c);
        }
        if (rain)
            for (int i = 0; i < 46; i++)
            {
                float fall = (now * 0.9f + i * 0.377f) % 1, x = (i * 97) % 715 - 20 * fall, y = 250 + 380 * fall;
                Stroke(x, y, x - 5, y + 18, 3, Rgb(190, 214, 240));
            }
        Label(shownDegrees + "\u00B0", 34, 40, 72, Color.White, 0, true);
        Label(rain ? Language.T("Lluvia", "Rain") : stage == 2 ? Language.T("Mucho sol", "Very sunny") : Language.T("Sol", "Sunny"), 38, 130, 26, Color.White, 0, settings.Bold);
        if (stage < 2) { if (!rain) { Oval(140, 700, 330, 170, Rgb(126, 196, 116)); Oval(560, 720, 380, 180, Rgb(104, 178, 104)); } return; }
        float beach = stage == 2 ? (1 - Ease(since / 0.8f)) * 200 : 0;
        if (stage >= 3)
        {
            float tide = stage == 3 ? (1 - Ease(since / 1.5f)) * 240 : 0;
            Band(370 + tide, 260, Rgb(58, 150, 206));
            float bob = 5 * Sin(now * 1.8), boat = 250 + 60 * Sin(now * 0.25);
            if (stage == 4) Whale(400, 384, now);
            Poly(Color.White, boat, 292 + bob + tide, boat, 366 + bob + tide, boat + 50, 366 + bob + tide);
            Poly(Rgb(236, 110, 96), boat - 8, 306 + bob + tide, boat - 8, 366 + bob + tide, boat - 38, 366 + bob + tide);
            Poly(Rgb(140, 84, 60), boat - 56, 374 + bob + tide, boat + 62, 374 + bob + tide, boat + 40, 402 + bob + tide, boat - 38, 402 + bob + tide);
            for (int row = 0; row < 3; row++)
                for (int i = -1; i < 9; i++)
                {
                    float x = i * 90 + (now * (18 + 8 * row) + row * 40) % 90, y = 396 + row * 34 + 4 * Sin(now * 2 + i + row) + tide;
                    Oval(x + 45, y, 34, 5, row == 0 ? Rgb(96, 180, 226) : Rgb(80, 168, 218));
                }
        }
        Oval(357, 730 + beach, 700, 236, Rgb(244, 216, 150));
        float px = 170, py = 420 + beach;
        Stroke(px + 26, py - 60, px, py + 148, 8, Rgb(250, 246, 236));
        for (int i = 0; i < 6; i++)
        {
            double a = Math.PI * (1 + i / 6.0) + 0.12, b = a + Math.PI / 6;
            Poly(i % 2 == 0 ? Rgb(236, 96, 100) : Rgb(252, 246, 236), px + 26, py - 62, px + 26 + 128 * Cos(a), py - 20 + 96 * Sin(a), px + 26 + 128 * Cos((a + b) / 2), py - 20 + 104 * Sin((a + b) / 2), px + 26 + 128 * Cos(b), py - 20 + 96 * Sin(b));
        }
        Poly(Rgb(98, 190, 170), px + 60, py + 134, px + 210, py + 122, px + 226, py + 142, px + 72, py + 156);
    }

    void Whale(float x, float y, float time)
    {
        float up = Ease(since / 1.2f), dip = 8 * Sin(time * 1.4);
        y += (1 - up) * 190 + dip;
        Color skin = Rgb(74, 92, 150);
        Oval(x + 100, y, 120, 74, skin);
        float tail = 10 * Sin(time * 3);
        Stroke(x + 205, y + 6, x + 252, y - 40 + tail, 22, skin);
        Oval(x + 238, y - 56 + tail, 26, 12, skin);
        Oval(x + 276, y - 50 + tail, 26, 12, skin);
        Oval(x + 78, y + 34, 84, 34, Rgb(222, 230, 240));
        Oval(x + 24, y - 6, 7, time % 3.3f < 0.14f ? 1 : 8, Rgb(24, 24, 44));
        Oval(x + 40, y + 12, 9, 5, Rgb(240, 150, 170));
        for (int i = 0; i < 8; i++) // the spout
        {
            float t = (time * 1.2f + i / 8f) % 1, side = i % 2 == 0 ? -1 : 1;
            Oval(x + 92 + side * 44 * t, y - 76 - 90 * t + 100 * t * t, 5, 6, Rgb(196, 230, 250));
        }
        if (since > 1.3f) Bubble((int)(since / 3) % 2 == 0 ? Language.T("\u00A1Buenas!", "Hello there!") : Language.T("\u00A1Est\u00E1 buen\u00EDsima!", "The water is lovely!"), x + 70, y - 200 - dip);
    }

    public override void Step()
    {
        tick++;
        if (phase == 2)
        {
            Fade(desktop, 70);
            if (++clock < 14) return;
            SetColors();
            FillDesktop(0, 0, width, height);
            Begin();
            return;
        }
        bool repaint = Cycle();
        for (int i = 0; i < windows.Count; i++)
        {
            var w = windows[i];
            if (!Unfold(w)) continue;
            if (repaint) Repaint(w);
            if (w.Tool == Tool.Preview) { ShowPreview(w); continue; }
            if (w.Tool == Tool.Chat) { ending = !Talk(); ShowChat(w); }
            else if (w.Tool == Tool.Plan) ShowPlan(w);
            else ShowConsole(w);
            Draw(w);
        }
        if (!ending) clock = 0;
        else if (++clock > 200) { phase = 2; clock = 0; }
    }
}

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

static class FullScreen
{
    static readonly List<Form> forms = new List<Form>();
    static Action finished;

    public static void Show(Settings s, Action whenFinished)
    {
        if (forms.Count > 0) return;
        finished = whenFinished;
        Cursor.Hide();
        foreach (var screen in Screen.AllScreens)
            forms.Add(s.AllMonitors || screen.Primary ? (Form)new RainForm(screen.Bounds, s) : new BlankForm(screen.Bounds, s.Background));
        foreach (var form in forms) form.Show();
        forms[0].Activate(); // to receive the keyboard
    }

    public static void Close()
    {
        if (forms.Count == 0) return;
        var closing = forms.ToArray();
        forms.Clear();
        foreach (var form in closing) form.Close();
        Cursor.Show();
        finished();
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
    Scene rain;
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
        else mouseStart = Cursor.Position;
        rain = Scene.Create(Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height),
                        settings, cell, Guid.NewGuid().GetHashCode());
        timer.Start();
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

    // Ignore input for the first moment so the click that launched it does not close it.
    bool JustStarted { get { return (DateTime.UtcNow - started).TotalMilliseconds < 600; } }

    void Quit()
    {
        if (!Preview && !JustStarted) FullScreen.Close();
    }

    protected override void OnKeyDown(KeyEventArgs e) { Quit(); }
    protected override void OnMouseDown(MouseEventArgs e) { Quit(); }
    protected override void OnMouseWheel(MouseEventArgs e) { Quit(); }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point p = Cursor.Position;
        if (JustStarted) mouseStart = p;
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
        MouseDown += delegate { FullScreen.Close(); };
        KeyDown += delegate { FullScreen.Close(); };
    }
}

// Runs the real animation inside the settings window, at actual glyph size.
class PreviewPanel : Control
{
    readonly Timer timer = new Timer { Interval = 33 };
    Scene rain;

    public PreviewPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);
        timer.Tick += delegate { if (rain != null) { rain.Step(); Invalidate(); } };
        timer.Start();
    }

    public bool Running { set { timer.Enabled = value; } }

    public void Apply(Settings s)
    {
        if (rain != null) rain.Dispose();
        rain = Scene.Create(Math.Max(1, Width), Math.Max(1, Height), s, s.Size, 7);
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
    const int OwnLength = 4000;
    readonly Panel options = new Panel { Location = new Point(0, 194), Size = new Size(360, 446) };

    public SettingsForm()
    {
        var s = Settings.Load();
        Text = "GlyphfallSaver";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(820, 690);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        // The presets and "Personalizado", which shows the detailed options below.
        var classic = Radio(Language.T("C\u00F3digo cl\u00E1sico", "Classic code"), 8, !s.Advanced && s.Preset == 0);
        var elven = Radio(Language.T("Grabado \u00E9lfico", "Elvish engraving"), 28, !s.Advanced && s.Preset == 1);
        var holo = Radio(Language.T("Holograma", "Hologram"), 48, !s.Advanced && s.Preset == 2);
        var stone = Radio(Language.T("Runas de piedra", "Stone runes"), 68, !s.Advanced && s.Preset == 3);
        var tube = Radio(Language.T("Terminal retro", "Retro terminal"), 88, !s.Advanced && s.Preset == 4);
        var hacker = Radio("Hacker", 108, !s.Advanced && s.Preset == 5);
        var vibe = Radio("Vibe coding", 128, !s.Advanced && s.Preset == 6);
        var chronicle = Radio(Language.T("Cr\u00F3nica estelar", "Star chronicle"), 148, !s.Advanced && s.Preset == 7);
        var own = Radio(Language.T("Personalizado", "Custom"), 168, s.Advanced);

        // Below the list: what the chosen preset looks like and who made its font.
        var presetNote = new LinkLabel { Location = new Point(34, 196), Size = new Size(326, 36), ForeColor = SystemColors.GrayText };
        Controls.Add(presetNote);
        var elvenFont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 26), Width = 206 };
        elvenFont.Items.AddRange(new object[] { Language.T("Letra: Alcarin", "Lettering: Alcarin"), Language.T("Letra: Artano (caligr\u00E1fica)", "Lettering: Artano (calligraphic)") });
        elvenFont.SelectedIndex = s.ElvishFont;
        Controls.Add(elvenFont);
        var variant = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 146), Width = 206 };
        variant.Items.AddRange(new object[] { Language.T("Cinematogr\u00E1fica", "Cinematic"), Language.T("Gal\u00E1ctica (Aurebesh)", "Galactic (Aurebesh)") });
        variant.SelectedIndex = s.ChronicleFont;
        Controls.Add(variant);
        // The chronicle also lets its text be chosen here.
        var storyLabel = new Label { Text = Language.T("Texto", "Text"), Location = new Point(34, 276), AutoSize = true };
        var story = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(100, 272), Width = 256 };
        var storyText = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, MaxLength = OwnLength, Location = new Point(34, 304), Size = new Size(322, 150) };
        var storyHelp = new Label { Text = Language.T("Cada l\u00EDnea es un p\u00E1rrafo. Empieza los t\u00EDtulos con >", "Each line is a paragraph. Start titles with >"), ForeColor = SystemColors.GrayText, Location = new Point(34, 458), AutoSize = true };
        Controls.AddRange(new Control[] { storyLabel, story, storyText, storyHelp });
        var presetGet = SmallButton(Language.T("Descargar", "Download"), 34, 238, 100);
        var presetAdd = SmallButton(Language.T("A\u00F1adir archivo...", "Add file..."), 140, 238, 120);

        var speed = Slider(Language.T("Velocidad", "Speed"), 0, 1, 10, s.Speed);
        var densityLabel = AddLabel("", 32); // the stars, in the chronicle
        var density = Slider(null, 28, 1, 10, s.Density);
        var size = Slider(Language.T("Tama\u00F1o de letra", "Letter size"), 56, 10, 40, s.Size);
        var direction = Choice(Language.T("Direcci\u00F3n", "Direction"), 88, s.Direction, Language.T("Hacia abajo", "Down"), Language.T("Hacia arriba", "Up"), Language.T("Hacia la derecha", "Right"), Language.T("Hacia la izquierda", "Left"));
        var effect = Choice(Language.T("Estilo", "Style"), 116, s.Effect, Language.T("Lluvia: golpe y estela", "Rain: bright head and trail"), Language.T("Grabado: surge y se desvanece", "Engraving: fades in and out"), Language.T("Fuego: se traza con brasas", "Fire: traced with embers"), Language.T("Holograma: ambiente luminoso", "Hologram: lit backdrop"), Language.T("Holograma: fondo plano", "Hologram: plain background"), Language.T("Runas: talladas en piedra", "Runes: carved in stone"), Language.T("Terminal: monitor antiguo", "Terminal: old monitor"), Language.T("Hacker: ventanas de c\u00F3digo", "Hacker: code windows"), Language.T("Vibe coding: asistente", "Vibe coding: assistant"), Language.T("Cr\u00F3nica: texto entre estrellas", "Chronicle: text among stars"));
        var lettersLabel = AddLabel(Language.T("Letras", "Spacing"), 144);
        var letters = Choice(null, 144, s.Joined ? 1 : 0, Language.T("En cuadr\u00EDcula", "On a grid"), Language.T("Unidas, como escritura", "Joined, like handwriting"));
        // The terminal does not use the spacing, so its own option takes that place.
        var curved = new CheckBox { Text = Language.T("Pantalla curvada", "Curved screen"), Checked = s.Curved, AutoSize = true, Location = new Point(135, 143) };
        options.Controls.Add(curved);
        // Nor do the desktops with windows.
        var windowsLabel = AddLabel(Language.T("Ventanas", "Windows"), 144);
        var windows = Choice(null, 144, s.Windows - 1, "1", "2", "3", "4");
        windows.Width = 50;
        var varied = new CheckBox { Text = Language.T("Colores variados", "Varied colors"), Checked = s.VariedColors, AutoSize = true, Location = new Point(200, 143) };
        options.Controls.Add(varied);
        var tiltLabel = AddLabel(Language.T("Inclinaci\u00F3n", "Tilt"), 144);
        var tilt = Slider(null, 140, 1, 10, s.Tilt);
        tilt.Width = 130;
        var nebula = new CheckBox { Text = Language.T("Nebulosa", "Nebula"), Checked = s.Nebula, AutoSize = true, Location = new Point(262, 143) };
        options.Controls.Add(nebula);
        var mode = Choice(Language.T("Modo de color", "Color mode"), 172, s.ColorMode, Language.T("Un color fijo", "Single color"), Language.T("Cambiante (todo a la vez)", "Cycling (all together)"), Language.T("Arco\u00EDris (cada letra)", "Rainbow (each letter)"));

        var colorLabel = AddLabel("Color", 202);
        var color = Swatch(s.Color, 198);
        mode.SelectedIndexChanged += delegate { color.Visible = colorLabel.Visible = mode.SelectedIndex == 0; };
        color.Visible = colorLabel.Visible = s.ColorMode == 0;
        AddLabel(Language.T("Fondo", "Back"), 202).Left = 225;
        var back = Swatch(s.Background, 198);
        back.Left = 270;
        back.Width = color.Width = 75;

        // In the order of the list; the last one is any other font.
        string[] styles = { "", Settings.Elvish, Settings.Calligraphic, Settings.Aurebesh, Settings.Runes, Settings.Terminal, Settings.Code, Settings.News };
        int chosen = Array.IndexOf(styles, s.FontName);
        var style = Choice(Language.T("Fuente", "Font"), 234, chosen < 0 ? styles.Length : chosen,
                           Language.T("Cl\u00E1sica", "Classic"), Language.T("\u00C9lfica (Alcarin)", "Elvish (Alcarin)"), Language.T("\u00C9lfica (Artano)", "Elvish (Artano)"), Language.T("Holograma (Aurebesh)", "Hologram (Aurebesh)"), Language.T("Piedra (runas)", "Stone (runes)"), Language.T("Terminal (VT323)", "Terminal (VT323)"), Language.T("C\u00F3digo (JetBrains Mono)", "Code (JetBrains Mono)"), Language.T("Cr\u00F3nica (News Cycle)", "Chronicle (News Cycle)"), Language.T("Personalizada", "Custom"));
        var systemLabel = AddLabel(Language.T("Fuente del sistema", "System font"), 264);
        var fonts = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, 260), Width = 175, DropDownWidth = 260 };
        foreach (string family in Fonts.Families()) fonts.Items.Add(family);
        string current = s.FontName != "" && !s.FontName.StartsWith("@") ? s.FontName : Settings.DefaultFont;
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

        var textMode = Choice(Language.T("Texto", "Text"), 328, s.TextMode, Language.T("Aleatorio", "Random"), Language.T("Relato \u00E9lfico", "Elvish tale"), Language.T("Texto propio", "Your own text"), Language.T("Informes del holograma", "Hologram reports"), Language.T("Versos de las runas", "Verses of the runes"), Language.T("Registros del terminal", "Terminal logs"), "Lorem ipsum", Language.T("Programas del hacker", "Hacker programs"), Language.T("Charlas con el asistente", "Chats with the assistant"), Language.T("Cr\u00F3nicas estelares", "Star chronicles"));
        int[] stories = { 9, 6, 2, 1, 3, 4, 5, 7, 8, 0 }; // the same texts, the most fitting first
        foreach (int text in stories) story.Items.Add(textMode.Items[text]);
        story.SelectedIndex = Array.IndexOf(stories, s.ChronicleText);
        AddLabel(Language.T("Caracteres", "Characters"), 358);
        var set = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(135, 354), Width = 210 };
        set.Items.AddRange(new object[] { Language.T("Los de la fuente", "From the font"), Language.T("Binario", "Binary"), Language.T("Letras y n\u00FAmeros", "Letters and numbers"), Language.T("Personalizados", "Custom") });
        set.SelectedIndex = s.CharSet;
        options.Controls.Add(set);
        // One box for both: the custom characters, or the user's own text.
        var customLabel = AddLabel(Language.T("Personalizados", "Custom"), 388);
        var custom = new TextBox { Multiline = true, WordWrap = false, Location = new Point(135, 384), Size = new Size(210, 23) }; // keeps the paragraphs of the own text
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
            custom.MaxLength = own2 ? OwnLength : 100;
            custom.Text = own2 ? ownText : ownChars;
            storyText.Text = ownText.Replace("\r", "").Replace("\n", "\r\n");
            filling = false;
        };
        custom.TextChanged += delegate
        {
            if (filling) return;
            if (textMode.SelectedIndex == 2) ownText = custom.Text; else ownChars = custom.Text;
        };
        storyText.TextChanged += delegate { if (!filling) ownText = storyText.Text; };
        fillBox();
        set.SelectedIndexChanged += delegate { fillBox(); };
        textMode.SelectedIndexChanged += delegate { fillBox(); };
        AddLabel(Language.T("Estilo de letra", "Letter style"), 418);
        var bold = new CheckBox { Text = Language.T("Negrita", "Bold"), Checked = s.Bold, AutoSize = true, Location = new Point(135, 416) };
        var italic = new CheckBox { Text = Language.T("Cursiva", "Italic"), Checked = s.Italic, AutoSize = true, Location = new Point(230, 416) };
        options.Controls.Add(bold);
        options.Controls.Add(italic);
        Controls.Add(options);
        // The hologram, the stone, the terminal and the desktop always write in lines, from top to bottom.
        EventHandler limits = delegate
        {
            direction.Enabled = effect.SelectedIndex < 3;
            letters.Enabled = direction.Enabled && direction.SelectedIndex >= 2;
            curved.Visible = effect.SelectedIndex == 6;
            windows.Visible = windowsLabel.Visible = varied.Visible = effect.SelectedIndex == 7 || effect.SelectedIndex == 8;
            letters.Visible = lettersLabel.Visible = effect.SelectedIndex < 6;
            tilt.Visible = tiltLabel.Visible = nebula.Visible = effect.SelectedIndex == 9;
            densityLabel.Text = effect.SelectedIndex == 9 ? Language.T("Estrellas", "Stars") : Language.T("Densidad", "Density");
        };
        limits(null, EventArgs.Empty);
        direction.SelectedIndexChanged += limits;
        effect.SelectedIndexChanged += limits;

        var monitors = new CheckBox { Text = Language.T("Mostrar en todos los monitores", "Show on all monitors"), Checked = s.AllMonitors, AutoSize = true, Location = new Point(15, 654) };
        Controls.Add(monitors);
        var preview = new PreviewPanel { Location = new Point(365, 15), Size = new Size(440, 620) };
        Controls.Add(preview);
        var full = new Button { Text = Language.T("Ver a pantalla completa", "View full screen"), Location = new Point(365, 650), Size = new Size(170, 27) };
        Controls.Add(full);
        var ok = new Button { Text = Language.T("Aceptar", "OK"), Location = new Point(635, 650), Size = new Size(80, 27) };
        var cancel = new Button { Text = Language.T("Cancelar", "Cancel"), Location = new Point(725, 650), Size = new Size(80, 27), DialogResult = DialogResult.Cancel };

        // The fonts with an author to credit, in the order of the "Fuente" list.
        string[] names = { Fonts.Film, Fonts.Elvish, Fonts.Artano, Fonts.Aurebesh, Fonts.Runes, Fonts.Terminal, Fonts.Code, Fonts.News };
        string[] authors = { Fonts.FilmAuthor, Fonts.ElvishAuthor, Fonts.ArtanoAuthor, Fonts.AurebeshAuthor, Fonts.RunesAuthor, Fonts.TerminalAuthor, Fonts.CodeAuthor, Fonts.NewsAuthor };
        string[] pages = { Fonts.FilmPage, Fonts.ElvishPage, Fonts.ArtanoPage, Fonts.AurebeshPage, Fonts.RunesPage, Fonts.TerminalPage, Fonts.CodePage, Fonts.NewsPage };
        string[] prefixes = { "MatrixCodeNfi", "AlcarinTengwar", "TengwarArtano", "AurebeshAF", "CalligraphyDragonRunes", "VT323", "JetBrainsMono", "NewsCycle" };
        Func<int, bool> available = font => font == 0 ? Fonts.FilmAvailable : font == 1 ? Fonts.ElvishAvailable
            : font == 2 ? Fonts.ArtanoAvailable : font == 3 ? Fonts.AurebeshAvailable : font == 4 ? Fonts.RunesAvailable : font == 5 ? Fonts.TerminalAvailable : font == 6 ? Fonts.CodeAvailable : Fonts.NewsAvailable;
        Func<int> presetFont = () => elven.Checked ? 1 + elvenFont.SelectedIndex : holo.Checked ? 3 : stone.Checked ? 4 : tube.Checked ? 5 : hacker.Checked || vibe.Checked ? 6 : chronicle.Checked ? variant.SelectedIndex == 1 ? 3 : 7 : 0;
        // FontSpace refuses downloads from programs, so the film font can only be fetched in the browser.
        Func<int, string> getText = font => font == 0 ? Language.T("Ir a la web", "Visit website") : Language.T("Descargar", "Download");

        Action fontHelp = delegate
        {
            int font = presetFont();
            bool here = available(font), preset = !own.Checked;
            Credit(presetNote, elven.Checked ? Language.T("Escritura que traza el fuego, con brasas.", "Writing traced by fire, with embers.")
                    : holo.Checked ? Language.T("L\u00EDneas de informaci\u00F3n proyectadas en el aire.", "Lines of information projected in the air.")
                    : stone.Checked ? Language.T("Runas que se tallan en la roca, brillando.", "Glowing runes that carve themselves in rock.")
                    : tube.Checked ? Language.T("Un monitor antiguo que escribe solo.", "An old monitor, typing on its own.")
                    : hacker.Checked ? Language.T("C\u00F3digo a toda velocidad entre ventanas.", "Code at full speed among busy windows.")
                    : vibe.Checked ? Language.T("Pides cambios y un asistente los programa.", "You ask, and an assistant writes the code.")
                    : chronicle.Checked ? Language.T("Relatos que se alejan entre las estrellas.", "Tales that drift away among the stars.")
                    : Language.T("Lluvia verde que cae, como en la pel\u00EDcula.", "Green code falling down the screen."),
                   (here ? Language.T("Fuente de ", "Font by ") : Language.T("Falta la fuente de ", "Missing the font by ")) + authors[font] + ".", authors[font]);
            presetNote.Visible = preset;
            storyLabel.Visible = story.Visible = chronicle.Checked;
            storyText.Visible = storyHelp.Visible = chronicle.Checked && stories[story.SelectedIndex] == 2;
            presetGet.Visible = presetAdd.Visible = preset && !here;
            presetGet.Text = getText(font);

            int pick = style.SelectedIndex;
            bool system = pick == styles.Length;
            systemLabel.Visible = fonts.Visible = browse.Visible = system;
            hint.Visible = !system;
            here = system || available(pick);
            if (!system) Credit(hint, null, (here ? "" : Language.T("Falta ", "Missing ")) + names[pick] + Language.T(", de ", ", by ") + authors[pick] + ".", authors[pick]);
            download.Visible = addFile.Visible = !here;
            download.Text = getText(pick);
        };

        Action collect = delegate
        {
            s.Speed = speed.Value; s.Density = density.Value; s.Size = size.Value;
            s.ColorMode = mode.SelectedIndex; s.Color = color.BackColor; s.Background = back.BackColor;
            s.CharSet = set.SelectedIndex; s.CustomChars = ownChars;
            s.TextMode = textMode.SelectedIndex; s.OwnText = ownText;
            s.AllMonitors = monitors.Checked;
            s.Advanced = own.Checked;
            if (!own.Checked) s.Preset = elven.Checked ? 1 : holo.Checked ? 2 : stone.Checked ? 3 : tube.Checked ? 4 : hacker.Checked ? 5 : vibe.Checked ? 6 : chronicle.Checked ? 7 : 0;
            s.FontName = style.SelectedIndex < styles.Length ? styles[style.SelectedIndex] : (string)fonts.SelectedItem;
            s.Windows = windows.SelectedIndex + 1; s.VariedColors = varied.Checked;
            s.ElvishFont = elvenFont.SelectedIndex;
            s.ChronicleFont = variant.SelectedIndex; s.ChronicleText = stories[story.SelectedIndex]; s.Tilt = tilt.Value; s.Nebula = nebula.Checked;
            s.Direction = direction.SelectedIndex; s.Effect = effect.SelectedIndex; s.Curved = curved.Checked; s.Joined = letters.SelectedIndex == 1;
            s.Bold = bold.Checked; s.Italic = italic.Checked;
        };
        EventHandler refresh = delegate { collect(); preview.Apply(s.Effective()); };
        full.Click += delegate // shows the current choices without saving them
        {
            collect();
            preview.Running = false;
            FullScreen.Show(s.Effective(), delegate { preview.Running = true; Activate(); });
        };
        EventHandler switched = delegate
        {
            options.Visible = own.Checked;
            fillBox(); // both views share the text of the user
            fontHelp();
            refresh(null, EventArgs.Empty);
        };
        Action rescan = delegate { Fonts.Rescan(); switched(null, EventArgs.Empty); };

        Action<int> get = delegate(int font)
        {
            if (font == 0) Open(pages[0]);
            else if (Fetch(names[font], pages[font])) rescan();
        };
        Action<int> add = delegate(int font) { if (AddFont(prefixes[font])) rescan(); };
        presetNote.LinkClicked += delegate { Open(pages[presetFont()]); };
        presetGet.Click += delegate { get(presetFont()); };
        presetAdd.Click += delegate { add(presetFont()); };
        elvenFont.SelectedIndexChanged += switched;
        variant.SelectedIndexChanged += switched;
        story.SelectedIndexChanged += switched;
        storyText.TextChanged += refresh;
        hint.LinkClicked += delegate { Open(pages[style.SelectedIndex]); };
        download.Click += delegate { get(style.SelectedIndex); };
        addFile.Click += delegate { add(style.SelectedIndex); };

        foreach (var box in new[] { mode, set, fonts, direction, effect, letters, textMode, windows }) box.SelectedIndexChanged += refresh;
        foreach (var bar in new[] { speed, density, size, tilt }) bar.ValueChanged += refresh;
        style.SelectedIndexChanged += switched;
        classic.CheckedChanged += switched;
        elven.CheckedChanged += switched;
        holo.CheckedChanged += switched;
        stone.CheckedChanged += switched;
        tube.CheckedChanged += switched;
        hacker.CheckedChanged += switched;
        vibe.CheckedChanged += switched;
        chronicle.CheckedChanged += switched;
        own.CheckedChanged += switched;
        custom.TextChanged += refresh;
        bold.CheckedChanged += refresh;
        italic.CheckedChanged += refresh;
        curved.CheckedChanged += refresh;
        varied.CheckedChanged += refresh;
        nebula.CheckedChanged += refresh;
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
        label.LinkArea = new LinkArea(label.Text.LastIndexOf(author), author.Length);
    }

    RadioButton Radio(string text, int y, bool selected)
    {
        var radio = new RadioButton { Text = text, AutoSize = true, Checked = selected, Location = new Point(15, y) };
        Controls.Add(radio);
        return radio;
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

    bool Fetch(string font, string page)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            Fonts.Download(font);
            return true;
        }
        catch (Exception ex)
        {
            if (!(ex is WebException || ex is IOException || ex is UnauthorizedAccessException)) throw;
            if (MessageBox.Show(this, Language.T("No se pudo descargar: ", "Could not download: ") + ex.Message + Language.T("\n\n\u00BFAbrir la p\u00E1gina de la fuente?", "\n\nOpen the font's web page?"),
                    Text, MessageBoxButtons.YesNo) == DialogResult.Yes) Open(page);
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
        if (label != null) AddLabel(label, y);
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
        if (label != null) AddLabel(label, y + 4);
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
            FullScreen.Show(s, Application.Exit);
            Application.Run();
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
