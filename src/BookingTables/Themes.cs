namespace BookingTables;

/// <summary>
/// The colour themes a user can pick on the account Theme page. The choice is kept in a cookie,
/// like the language, so it applies to this browser. The colours live in wwwroot/app.css.
/// </summary>
public static class Themes
{
    public const string CookieName = ".BookingTables.Theme";
    public const string Automatic = "auto";
    public const string Dark = "dark";

    /// <summary>Theme ids with their English names; pages show the names with T(name).</summary>
    public static readonly IReadOnlyList<(string Id, string Name)> All =
    [
        (Automatic, "Automatic"),
        ("light", "Light"),
        (Dark, "Dark"),
        ("forest", "Forest"),
        ("ocean", "Ocean"),
        ("sunset", "Sunset"),
    ];

    public static bool IsKnown(string? id) => All.Any(t => t.Id == id);

    public static string Current(HttpContext context) =>
        context.Request.Cookies[CookieName] is { } id && IsKnown(id) ? id : Automatic;

    /// <summary>
    /// Bootstrap's light or dark mode for a theme. Null for Automatic: a script in App.razor
    /// follows the device setting instead.
    /// </summary>
    public static string? BootstrapMode(string id) => id switch
    {
        Automatic => null,
        Dark => "dark",
        _ => "light",
    };
}
