// Spanish when Windows is displayed in Spanish; English for every other language.
static class Language
{
    public static string T(string spanish, string english)
    {
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es" ? spanish : english;
    }
}
