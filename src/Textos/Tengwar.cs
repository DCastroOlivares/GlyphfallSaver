using System;
using System.Collections.Generic;
using System.Text;

// Approximate letter-by-letter transcription of Spanish or English text into Tengwar (code points of the Free Tengwar mapping).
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
            else if (c >= '0' && c <= '9') sign = ((char)(0xE070 + c - '0')).ToString();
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
