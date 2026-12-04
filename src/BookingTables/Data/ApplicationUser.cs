using Microsoft.AspNetCore.Identity;
using BookingTables.Domain;

namespace BookingTables.Data;

public class ApplicationUser : IdentityUser
{
    /// <summary>The guest's name, shown to the shop and used as the first player on their bookings.</summary>
    [PersonalData]
    [MaxChars(Booking.MaxNameLength)]
    public string? Name { get; set; }
}
