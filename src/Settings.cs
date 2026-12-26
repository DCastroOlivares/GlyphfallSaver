using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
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
        if (CharSet == 0 && IsElvish(FontName) && (Fonts.ElvishAvailable || (FontName == Calligraphic && Fonts.ArtanoAvailable)))
        {
            var tengwar = new StringBuilder(); // letters and digits, in the Free Tengwar mapping of both fonts
            for (char c = '\uE000'; c <= '\uE02B'; c++) tengwar.Append(c);
            for (char c = '\uE070'; c <= '\uE079'; c++) tengwar.Append(c);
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
            p.Italic = ElvishFont == 0 || !Fonts.ArtanoAvailable; // Artano is already slanted; without it Alcarin is used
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
