using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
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
    public int Preset = 0;        // 0 classic code, 1 elvish engraving, 2 hologram, 3 stone runes, 4 retro terminal
    public int Direction = 0; // 0 down, 1 up, 2 right, 3 left
    public int Effect = 0;    // 0 rain, 1 soft "engraving", 2 traced by fire, 3 hologram with a lit backdrop, 4 hologram on a plain one, 5 carved in stone, 6 old terminal
    public bool Curved = true; // the glass of the old terminal
    public int ElvishFont = 0; // font of the elvish preset: 0 Alcarin, 1 Artano
    public bool Joined = false; // false: square grid; true: letters packed along the writing direction
    public bool Bold = false, Italic = false;
    public const string Elvish = "@tengwar"; // FontName value for the Tengwar preset
    public const string Calligraphic = "@artano";
    public const string Aurebesh = "@aurebesh";
    public const string Runes = "@runes";
    public const string Terminal = "@terminal";
    public static bool IsElvish(string name) { return name == Elvish || name == Calligraphic; }
    public int ColorMode = 0; // 0 fixed, 1 everything cycles together, 2 rainbow (one color per letter)
    public int CharSet = 0;   // 0 katakana, 1 binary, 2 latin, 3 custom
    public int TextMode = 0;     // 0 random letters, 1 the built-in tale, 2 the user's own text, 3 the built-in reports, 4 the verses of the runes, 5 the logs of the terminal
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
            s.Preset = Read(k, "Preset", s.Preset, 0, 4);
            s.Direction = Read(k, "Direction", s.Direction, 0, 3);
            s.Bold = Read(k, "Bold", 0, 0, 1) == 1;
            s.Italic = Read(k, "Italic", 0, 0, 1) == 1;
            s.Joined = Read(k, "Joined", 0, 0, 1) == 1;
            s.Effect = Read(k, "Effect", s.Effect, 0, 6);
            s.Curved = Read(k, "Curved", 1, 0, 1) == 1;
            s.ElvishFont = Read(k, "ElvishFont", 0, 0, 1);
            s.ColorMode = Read(k, "ColorMode", s.ColorMode, 0, 2);
            s.CharSet = Read(k, "CharSet", s.CharSet, 0, 3);
            s.AllMonitors = Read(k, "AllMonitors", 1, 0, 1) == 1;
            object color = k.GetValue("Color");
            if (color is int) s.Color = Color.FromArgb(255, Color.FromArgb((int)color));
            s.FontName = k.GetValue("FontName") as string ?? "";
            object back = k.GetValue("Background");
            if (back is int) s.Background = Color.FromArgb(255, Color.FromArgb((int)back));
            s.TextMode = Read(k, "TextMode", 0, 0, 5);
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
            : TextMode == 5 ? Reports.Fill(Logs.Lines.Replace(">", ""), new Random(4)) : "";
        text = string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
        return text == "" ? null : text;
    }

    // The same text as separate paragraphs, for the styles that write in lines; ">" marks a heading.
    public string[] Paragraphs()
    {
        string text = TextMode == 3 ? Reports.Text : TextMode == 4 ? global::Runes.Tale : TextMode == 5 ? Logs.Lines : SourceText();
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
        if (CharSet == 0 && FontName == Terminal && Fonts.TerminalAvailable) return "0123456789ABCDEF{}[]()<>/\\|$%#@!?;:=+-*^_.,";
        if (CharSet == 2 || (CharSet == 0 && FontName == Aurebesh && Fonts.AurebeshAvailable)) return "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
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

    static bool? filmAvailable, elvishAvailable, artanoAvailable, aurebeshAvailable, runesAvailable, terminalAvailable;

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
    public static void Rescan() { filmAvailable = elvishAvailable = artanoAvailable = aurebeshAvailable = runesAvailable = terminalAvailable = null; }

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
                if (settings.TextMode != 3) { Say(text, 1.3f, 6); lines += 1 + text.Length * cell / room; continue; }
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
    readonly Panel options = new Panel { Location = new Point(0, 160), Size = new Size(360, 446) };

    public SettingsForm()
    {
        var s = Settings.Load();
        Text = "GlyphfallSaver";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(820, 656);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        // The presets and "Personalizado", which shows the detailed options below.
        var classic = Radio(Language.T("C\u00F3digo cl\u00E1sico", "Classic code"), 10, !s.Advanced && s.Preset == 0);
        var elven = Radio(Language.T("Grabado \u00E9lfico", "Elvish engraving"), 34, !s.Advanced && s.Preset == 1);
        var holo = Radio(Language.T("Holograma", "Hologram"), 58, !s.Advanced && s.Preset == 2);
        var stone = Radio(Language.T("Runas de piedra", "Stone runes"), 82, !s.Advanced && s.Preset == 3);
        var tube = Radio(Language.T("Terminal retro", "Retro terminal"), 106, !s.Advanced && s.Preset == 4);
        var own = Radio(Language.T("Personalizado", "Custom"), 130, s.Advanced);

        // Below the list: what the chosen preset looks like and who made its font.
        var presetNote = new LinkLabel { Location = new Point(34, 162), Size = new Size(326, 36), ForeColor = SystemColors.GrayText };
        Controls.Add(presetNote);
        var elvenFont = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(150, 32), Width = 206 };
        elvenFont.Items.AddRange(new object[] { Language.T("Letra: Alcarin", "Lettering: Alcarin"), Language.T("Letra: Artano (caligr\u00E1fica)", "Lettering: Artano (calligraphic)") });
        elvenFont.SelectedIndex = s.ElvishFont;
        Controls.Add(elvenFont);
        var presetGet = SmallButton(Language.T("Descargar", "Download"), 34, 204, 100);
        var presetAdd = SmallButton(Language.T("A\u00F1adir archivo...", "Add file..."), 140, 204, 120);

        var speed = Slider(Language.T("Velocidad", "Speed"), 0, 1, 10, s.Speed);
        var density = Slider(Language.T("Densidad", "Density"), 28, 1, 10, s.Density);
        var size = Slider(Language.T("Tama\u00F1o de letra", "Letter size"), 56, 10, 40, s.Size);
        var direction = Choice(Language.T("Direcci\u00F3n", "Direction"), 88, s.Direction, Language.T("Hacia abajo", "Down"), Language.T("Hacia arriba", "Up"), Language.T("Hacia la derecha", "Right"), Language.T("Hacia la izquierda", "Left"));
        var effect = Choice(Language.T("Estilo", "Style"), 116, s.Effect, Language.T("Lluvia: golpe y estela", "Rain: bright head and trail"), Language.T("Grabado: surge y se desvanece", "Engraving: fades in and out"), Language.T("Fuego: se traza con brasas", "Fire: traced with embers"), Language.T("Holograma: ambiente luminoso", "Hologram: lit backdrop"), Language.T("Holograma: fondo plano", "Hologram: plain background"), Language.T("Runas: talladas en piedra", "Runes: carved in stone"), Language.T("Terminal: monitor antiguo", "Terminal: old monitor"));
        var lettersLabel = AddLabel(Language.T("Letras", "Spacing"), 144);
        var letters = Choice(null, 144, s.Joined ? 1 : 0, Language.T("En cuadr\u00EDcula", "On a grid"), Language.T("Unidas, como escritura", "Joined, like handwriting"));
        // The terminal does not use the spacing, so its own option takes that place.
        var curved = new CheckBox { Text = Language.T("Pantalla curvada", "Curved screen"), Checked = s.Curved, AutoSize = true, Location = new Point(135, 143) };
        options.Controls.Add(curved);
        var mode = Choice(Language.T("Modo de color", "Color mode"), 172, s.ColorMode, Language.T("Un color fijo", "Single color"), Language.T("Cambiante (todo a la vez)", "Cycling (all together)"), Language.T("Arco\u00EDris (cada letra)", "Rainbow (each letter)"));

        var colorLabel = AddLabel("Color", 202);
        var color = Swatch(s.Color, 198);
        mode.SelectedIndexChanged += delegate { color.Visible = colorLabel.Visible = mode.SelectedIndex == 0; };
        color.Visible = colorLabel.Visible = s.ColorMode == 0;
        AddLabel(Language.T("Fondo", "Back"), 202).Left = 225;
        var back = Swatch(s.Background, 198);
        back.Left = 270;
        back.Width = color.Width = 75;

        var style = Choice(Language.T("Fuente", "Font"), 234, s.FontName == "" ? 0 : s.FontName == Settings.Elvish ? 1 : s.FontName == Settings.Calligraphic ? 2 : s.FontName == Settings.Aurebesh ? 3 : s.FontName == Settings.Runes ? 4 : s.FontName == Settings.Terminal ? 5 : 6,
                           Language.T("Cl\u00E1sica", "Classic"), Language.T("\u00C9lfica (Alcarin)", "Elvish (Alcarin)"), Language.T("\u00C9lfica (Artano)", "Elvish (Artano)"), Language.T("Holograma (Aurebesh)", "Hologram (Aurebesh)"), Language.T("Piedra (runas)", "Stone (runes)"), Language.T("Terminal (VT323)", "Terminal (VT323)"), Language.T("Personalizada", "Custom"));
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

        var textMode = Choice(Language.T("Texto", "Text"), 328, s.TextMode, Language.T("Aleatorio", "Random"), Language.T("Relato \u00E9lfico", "Elvish tale"), Language.T("Texto propio", "Your own text"), Language.T("Informes del holograma", "Hologram reports"), Language.T("Versos de las runas", "Verses of the runes"), Language.T("Registros del terminal", "Terminal logs"));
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
        // The hologram, the stone and the terminal always write in lines, from top to bottom.
        EventHandler limits = delegate
        {
            direction.Enabled = effect.SelectedIndex < 3;
            letters.Enabled = direction.Enabled && direction.SelectedIndex >= 2;
            curved.Visible = effect.SelectedIndex == 6;
            letters.Visible = lettersLabel.Visible = !curved.Visible;
        };
        limits(null, EventArgs.Empty);
        direction.SelectedIndexChanged += limits;
        effect.SelectedIndexChanged += limits;

        var monitors = new CheckBox { Text = Language.T("Mostrar en todos los monitores", "Show on all monitors"), Checked = s.AllMonitors, AutoSize = true, Location = new Point(15, 620) };
        Controls.Add(monitors);
        var preview = new PreviewPanel { Location = new Point(365, 15), Size = new Size(440, 586) };
        Controls.Add(preview);
        var full = new Button { Text = Language.T("Ver a pantalla completa", "View full screen"), Location = new Point(365, 616), Size = new Size(170, 27) };
        Controls.Add(full);
        var ok = new Button { Text = Language.T("Aceptar", "OK"), Location = new Point(635, 616), Size = new Size(80, 27) };
        var cancel = new Button { Text = Language.T("Cancelar", "Cancel"), Location = new Point(725, 616), Size = new Size(80, 27), DialogResult = DialogResult.Cancel };

        // The fonts with an author to credit, in the order of the "Fuente" list.
        string[] names = { Fonts.Film, Fonts.Elvish, Fonts.Artano, Fonts.Aurebesh, Fonts.Runes, Fonts.Terminal };
        string[] authors = { Fonts.FilmAuthor, Fonts.ElvishAuthor, Fonts.ArtanoAuthor, Fonts.AurebeshAuthor, Fonts.RunesAuthor, Fonts.TerminalAuthor };
        string[] pages = { Fonts.FilmPage, Fonts.ElvishPage, Fonts.ArtanoPage, Fonts.AurebeshPage, Fonts.RunesPage, Fonts.TerminalPage };
        string[] prefixes = { "MatrixCodeNfi", "AlcarinTengwar", "TengwarArtano", "AurebeshAF", "CalligraphyDragonRunes", "VT323" };
        Func<int, bool> available = font => font == 0 ? Fonts.FilmAvailable : font == 1 ? Fonts.ElvishAvailable
            : font == 2 ? Fonts.ArtanoAvailable : font == 3 ? Fonts.AurebeshAvailable : font == 4 ? Fonts.RunesAvailable : Fonts.TerminalAvailable;
        Func<int> presetFont = () => elven.Checked ? 1 + elvenFont.SelectedIndex : holo.Checked ? 3 : stone.Checked ? 4 : tube.Checked ? 5 : 0;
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
                    : Language.T("Lluvia verde que cae, como en la pel\u00EDcula.", "Green code falling down the screen."),
                   (here ? Language.T("Fuente de ", "Font by ") : Language.T("Falta la fuente de ", "Missing the font by ")) + authors[font] + ".", authors[font]);
            presetNote.Visible = preset;
            presetGet.Visible = presetAdd.Visible = preset && !here;
            presetGet.Text = getText(font);

            int pick = style.SelectedIndex;
            bool system = pick == 6;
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
            if (!own.Checked) s.Preset = elven.Checked ? 1 : holo.Checked ? 2 : stone.Checked ? 3 : tube.Checked ? 4 : 0;
            s.FontName = style.SelectedIndex == 0 ? "" : style.SelectedIndex == 1 ? Settings.Elvish
                : style.SelectedIndex == 2 ? Settings.Calligraphic : style.SelectedIndex == 3 ? Settings.Aurebesh : style.SelectedIndex == 4 ? Settings.Runes : style.SelectedIndex == 5 ? Settings.Terminal : (string)fonts.SelectedItem;
            s.ElvishFont = elvenFont.SelectedIndex;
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
        hint.LinkClicked += delegate { Open(pages[style.SelectedIndex]); };
        download.Click += delegate { get(style.SelectedIndex); };
        addFile.Click += delegate { add(style.SelectedIndex); };

        foreach (var box in new[] { mode, set, fonts, direction, effect, letters, textMode }) box.SelectedIndexChanged += refresh;
        foreach (var bar in new[] { speed, density, size }) bar.ValueChanged += refresh;
        style.SelectedIndexChanged += switched;
        classic.CheckedChanged += switched;
        elven.CheckedChanged += switched;
        holo.CheckedChanged += switched;
        stone.CheckedChanged += switched;
        tube.CheckedChanged += switched;
        own.CheckedChanged += switched;
        custom.TextChanged += refresh;
        bold.CheckedChanged += refresh;
        italic.CheckedChanged += refresh;
        curved.CheckedChanged += refresh;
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
