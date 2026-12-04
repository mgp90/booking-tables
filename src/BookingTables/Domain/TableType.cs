using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

/// <summary>A kind of gaming table, such as high tables to stand at or low tables to sit at. Managed by the admin.</summary>
public class TableType
{
    /// <summary>Ids of the two types every shop starts with.</summary>
    public const int HighId = 1, LowId = 2;

    public int Id { get; set; }

    [RequiredField, MaxChars(50)]
    public string Name { get; set; } = "";

    /// <summary>Short explanation shown next to the name, e.g. "standing".</summary>
    [MaxChars(100)]
    public string? Description { get; set; }

    /// <summary>
    /// Hidden types can't be picked for new tables or games, and nothing of this type can be booked.
    /// Existing tables, games and bookings keep it.
    /// </summary>
    public bool IsActive { get; set; } = true;

    public List<GamingTable> Tables { get; set; } = [];

    public List<Game> Games { get; set; } = [];

    /// <summary>Name with the description, e.g. "High (standing)".</summary>
    public string Label => string.IsNullOrWhiteSpace(Description) ? Name : $"{Name} ({Description})";
}
