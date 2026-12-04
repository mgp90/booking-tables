using System.Globalization;
using System.Resources;

namespace BookingTables;

/// <summary>
/// Translations. Text is written in English in the code and looked up in Resources/SharedResource.es.resx
/// for Spanish; anything not translated yet shows in English. The language is the request's UI culture,
/// chosen with the language picker (a cookie) or the browser's language.
/// </summary>
public static class Text
{
    /// <summary>Languages the app offers, the first one being the default.</summary>
    public static readonly string[] Cultures = ["en", "es"];

    private static readonly ResourceManager Resources = new("BookingTables.Resources.SharedResource", typeof(Text).Assembly);

    /// <summary>The text in the current language.</summary>
    public static string T(string text) => Resources.GetString(text, CultureInfo.CurrentUICulture) ?? text;

    /// <summary>The text in the current language, with {0}, {1}… filled in.</summary>
    public static string T(string text, params object?[] args) => string.Format(CultureInfo.CurrentCulture, T(text), args);

    /// <summary>A date in the current language. The format is translated too, e.g. "dddd d MMMM" becomes "dddd d 'de' MMMM".</summary>
    public static string Date(DateOnly date, string format) => date.ToString(T(format), CultureInfo.CurrentCulture);

    /// <summary>Weekday name in the current language, capitalised, e.g. "Monday" or "Lunes".</summary>
    public static string DayName(DayOfWeek day)
    {
        var name = CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(day);
        return char.ToUpper(name[0], CultureInfo.CurrentCulture) + name[1..];
    }

    // Validation messages, read by the attributes in Domain/Validation.cs and the account forms.
    public static string Required => T("This field is required.");
    public static string MaxChars => T("Use at most {1} characters.");
    public static string NumberBetween => T("Enter a number from {1} to {2}.");
    public static string InvalidEmail => T("Enter a valid email address.");
    public static string InvalidPhone => T("Enter a valid phone number.");
    public static string PasswordLength => T("The password must be {2} to {1} characters long.");
    public static string PasswordsDontMatch => T("The passwords don't match.");
}
