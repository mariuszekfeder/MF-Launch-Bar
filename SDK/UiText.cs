using System.Globalization;
using System.Resources;

public static class UiText
{
    static readonly ResourceManager English = new("SDK.English", typeof(UiText).Assembly);
    static bool useEnglish;
    public static string T(string pl,string en) => useEnglish ? en : pl;

    public static void Configure(string? language)
    {
        useEnglish = language switch
        {
            "en" => true,
            "pl" => false,
            _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "pl"
        };
    }

    public static string Get(string polish) =>
        useEnglish ? English.GetString(polish, CultureInfo.InvariantCulture) ?? polish : polish;

    public static string Format(string key, string polishFormat, params object?[] values) =>
        string.Format(CultureInfo.CurrentCulture,
            (useEnglish ? English.GetString(key, CultureInfo.InvariantCulture) : null) ?? polishFormat, values);
}
