using System.Text;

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
