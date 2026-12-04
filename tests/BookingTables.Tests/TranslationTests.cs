using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BookingTables.Tests;

public class TranslationTests
{
    [Fact]
    public void Text_follows_the_current_language()
    {
        Assert.Equal("Reservar mesa", InCulture("es", () => Text.T("Book a table")));
        Assert.Equal("Book a table", InCulture("en", () => Text.T("Book a table")));
        Assert.Equal("Tienes 1 de 3 reservas próximas permitidas.", InCulture("es", () => Text.T("You have {0} of {1} allowed upcoming bookings.", 1, 3)));
        Assert.Equal("viernes 4 de diciembre", InCulture("es", () => Text.Date(new DateOnly(2026, 12, 4), "dddd d MMMM")));
        Assert.Equal("Friday 4 December", InCulture("en", () => Text.Date(new DateOnly(2026, 12, 4), "dddd d MMMM")));
    }

    [Fact]
    public void Text_without_a_translation_shows_in_English()
    {
        Assert.Equal("Not translated yet {0}", InCulture("es", () => Text.T("Not translated yet {0}")));
    }

    [Fact]
    public void Every_text_in_the_app_has_a_Spanish_translation_with_the_same_placeholders()
    {
        var app = FindAppFolder();
        var spanish = XDocument.Load(Path.Combine(app, "Resources", "SharedResource.es.resx"))
            .Root!.Elements("data").ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

        var used = Directory.EnumerateFiles(app, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".razor") || f.EndsWith(".cs"))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\bT\(\s*""((?:[^""\\]|\\.)*)""").Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();

        Assert.NotEmpty(used);
        var untranslated = used.Where(text => !spanish.ContainsKey(text)).ToList();
        Assert.True(untranslated.Count == 0, "Add these to Resources/SharedResource.es.resx: " + string.Join(" | ", untranslated));
        // .NET resource lookups ignore case, so "Open" and "open" would clash and one would show in English.
        var clashing = spanish.Keys.GroupBy(k => k, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => string.Join(" / ", g)).ToList();
        Assert.True(clashing.Count == 0, "These texts differ only in capitals; reword one of each: " + string.Join(" | ", clashing));
        var mismatched = spanish.Where(t => Placeholders(t.Key) != Placeholders(t.Value)).Select(t => t.Key).ToList();
        Assert.True(mismatched.Count == 0, "Spanish placeholders differ from the English for: " + string.Join(" | ", mismatched));
    }

    [Fact]
    public void Every_theme_name_has_a_Spanish_translation()
    {
        var untranslated = Themes.All.Where(t => InCulture("es", () => Text.T(t.Name)) == t.Name).Select(t => t.Name).ToList();
        Assert.True(untranslated.Count == 0, "Add these theme names to Resources/SharedResource.es.resx: " + string.Join(" | ", untranslated));
    }

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Order());

    /// <summary>The app's source folder, found from this test file's location (tests/BookingTables.Tests).</summary>
    private static string FindAppFolder([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "src", "BookingTables"));

    private static T InCulture<T>(string culture, Func<T> action)
    {
        var (ui, current) = (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
        CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = new CultureInfo(culture);
        try { return action(); }
        finally { (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture) = (ui, current); }
    }
}
