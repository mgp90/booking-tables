using System.ComponentModel.DataAnnotations;
using BookingTables.Data;

namespace BookingTables.Domain;

public enum BookingStatus
{
    Confirmed = 1,
    CancelledByGuest = 2,
    CancelledByAdmin = 3,
}

/// <summary>A guest's reservation of one table for one game at a given date and time.</summary>
public class Booking
{
    /// <summary>Longest name allowed for a guest or a player.</summary>
    public const int MaxNameLength = 100;

    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }

    public int GameId { get; set; }
    public Game? Game { get; set; }

    public int GamingTableId { get; set; }
    public GamingTable? GamingTable { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly StartTime { get; set; }

    /// <summary>Stored rather than computed so later changes to a game's duration don't move existing bookings.</summary>
    public TimeOnly EndTime { get; set; }

    [Between(1, 50)]
    public int Players { get; set; }

    /// <summary>
    /// Who is playing, in order: the guest who booked first, then the others.
    /// Bookings made before names were asked for have none.
    /// </summary>
    public List<BookingPlayer> PlayerNames { get; set; } = [];

    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    [MaxChars(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAtUtc { get; set; }

    public bool IsActive => Status == BookingStatus.Confirmed;
}

/// <summary>One player's name on a booking.</summary>
public class BookingPlayer
{
    public int Id { get; set; }

    public int BookingId { get; set; }

    /// <summary>1 for the guest who booked, then 2, 3… for the others.</summary>
    public int Position { get; set; }

    [RequiredField, MaxChars(Booking.MaxNameLength)]
    public string Name { get; set; } = "";
}
