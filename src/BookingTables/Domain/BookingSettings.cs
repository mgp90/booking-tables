using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

/// <summary>Shop-wide booking rules the admin can change. There is a single row, with Id 1.</summary>
public class BookingSettings
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    /// <summary>How far ahead a guest can book.</summary>
    [Between(1, 365)]
    public int MaxDaysInAdvance { get; set; } = 30;

    /// <summary>Minimum notice before the start time for a new booking.</summary>
    [Between(0, 168)]
    public int MinHoursBeforeBooking { get; set; } = 1;

    /// <summary>A guest can cancel or change a booking only up to this many hours before it starts.</summary>
    [Between(0, 168)]
    public int MinHoursBeforeCancel { get; set; } = 2;

    /// <summary>How many upcoming confirmed bookings one guest may hold at once.</summary>
    [Between(1, 50)]
    public int MaxActiveBookingsPerGuest { get; set; } = 3;

    /// <summary>Start times offered to guests are multiples of this interval from opening time.</summary>
    [Between(5, 120)]
    public int SlotIntervalMinutes { get; set; } = 30;
}
