namespace BookingTables.Data;

/// <summary>
/// Role names. Anyone signed in without the Admin role is a guest, so guests need no role of their own.
/// </summary>
public static class Roles
{
    public const string Admin = "Admin";

    // Fixed id so the seeded role stays the same across migrations.
    internal const string AdminRoleId = "6f1c1d3e-2b0a-4c39-9a51-6e2f3d8a7b10";
}
