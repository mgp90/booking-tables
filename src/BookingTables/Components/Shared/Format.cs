namespace BookingTables.Components.Shared;

public static class Format
{
    /// <summary>Minutes as "45 min", "2 h" or "1 h 30 min".</summary>
    public static string Duration(int minutes) =>
        minutes < 60 ? $"{minutes} min" : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
}
