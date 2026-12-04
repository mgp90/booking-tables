namespace BookingTables.Components.Shared;

/// <summary>A message shown at the top of a page after an action.</summary>
public sealed record Notice(string Text, string Kind)
{
    public static Notice Success(string text) => new(text, "success");
    public static Notice Warning(string text) => new(text, "warning");
    public static Notice Error(string text) => new(text, "danger");
}
