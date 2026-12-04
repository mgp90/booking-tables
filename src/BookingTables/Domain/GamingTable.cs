using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

/// <summary>A physical table in the shop that can be booked.</summary>
public class GamingTable
{
    public int Id { get; set; }

    [RequiredField, MaxChars(50)]
    public string Name { get; set; } = "";

    public int TableTypeId { get; set; }

    public TableType? TableType { get; set; }

    /// <summary>Maximum number of players the table fits.</summary>
    [Between(1, 50)]
    public int Capacity { get; set; } = 4;

    /// <summary>Inactive tables are kept for history but cannot be booked.</summary>
    public bool IsActive { get; set; } = true;

    public List<Booking> Bookings { get; set; } = [];
}
