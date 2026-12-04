using BookingTables.Data;
using BookingTables.Domain;
using Microsoft.EntityFrameworkCore;
using static BookingTables.Text;

namespace BookingTables.Services;

/// <summary>A start time offered to a guest, and whether a table is free for the whole game.</summary>
public sealed record Slot(TimeOnly Start, TimeOnly End, int FreeTables, string? UnavailableReason)
{
    public bool IsAvailable => UnavailableReason is null;
}

/// <summary>
/// A guest's booking. <paramref name="OtherPlayers"/> are the names of everyone but the guest, who is
/// always the first player under the name on their profile.
/// </summary>
public sealed record BookingRequest(string UserId, int GameId, DateOnly Date, TimeOnly StartTime, int Players, IReadOnlyList<string> OtherPlayers, string? Notes);

public sealed record BookingResult(Booking? Booking, string? Error)
{
    public bool Succeeded => Error is null;
    public static BookingResult Ok(Booking booking) => new(booking, null);
    public static BookingResult Fail(string error) => new(null, error);
}

/// <summary>
/// The guest booking rules: which start times are free, and creating, changing and cancelling bookings.
/// Admin limits come from <see cref="BookingSettings"/>, opening hours from <see cref="ShopSchedule"/>.
/// </summary>
public sealed class BookingService(IDbContextFactory<ApplicationDbContext> dbFactory, TimeProvider clock)
{
    // Checking for a free table and inserting the booking must happen as one step, or two guests
    // could get the same table. One app instance with SQLite, so a process-wide lock is enough;
    // running several instances would need a database-level guard instead.
    private static readonly SemaphoreSlim WriteLock = new(1, 1);

    // Slot reasons are English keys; pages show them with T(reason).

    /// <summary>Slot reason when the shop has no active table of the right type big enough for the group.</summary>
    public const string NoTableFits = "No table fits";

    public DateTime Now => clock.GetLocalNow().DateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public async Task<BookingSettings> GetSettingsAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await GetSettingsAsync(db, ct);
    }

    /// <summary>The last date a guest may book, given the admin's limit.</summary>
    public DateOnly LastBookableDate(BookingSettings settings) => Today.AddDays(settings.MaxDaysInAdvance);

    /// <summary>Whether a guest can still cancel or change this booking themself.</summary>
    public bool CanGuestChange(Booking booking, BookingSettings settings) =>
        booking.IsActive && booking.Date.ToDateTime(booking.StartTime) - Now >= TimeSpan.FromHours(settings.MinHoursBeforeCancel);

    /// <summary>
    /// Every start time on <paramref name="date"/> at which the game fits in opening hours, and whether
    /// a suitable table is free then. <paramref name="ignoreBookingId"/> leaves out the guest's own
    /// booking when they are changing it.
    /// </summary>
    public async Task<IReadOnlyList<Slot>> GetSlotsAsync(int gameId, DateOnly date, int players, int? ignoreBookingId = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var game = await db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Id == gameId, ct);
        if (game is null) return [];

        var settings = await GetSettingsAsync(db, ct);
        var schedule = await ShopSchedule.LoadAsync(db, date, date, ct);
        var tables = await SuitableTablesAsync(db, game.TableTypeId, players, ct);
        var bookings = await BookingsOnAsync(db, tables, date, ignoreBookingId, ct);
        var earliest = Now.AddHours(settings.MinHoursBeforeBooking);

        var slots = new List<Slot>();
        foreach (var period in schedule.GetOpenPeriods(date))
        {
            foreach (var (start, end) in StartTimes(period, game.Duration, TimeSpan.FromMinutes(settings.SlotIntervalMinutes)))
            {
                var free = tables.Count(t => IsFree(t.Id, start, end, bookings));
                string? reason =
                    date.ToDateTime(start) < earliest ? "Too soon" :
                    tables.Count == 0 ? NoTableFits :
                    free == 0 ? "Fully booked" :
                    null;
                slots.Add(new Slot(start, end, free, reason));
            }
        }
        return slots;
    }

    /// <summary>Creates a booking, or moves <paramref name="changingBookingId"/> to the requested game and time.</summary>
    public async Task<BookingResult> BookAsync(BookingRequest request, int? changingBookingId = null, CancellationToken ct = default)
    {
        await WriteLock.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var settings = await GetSettingsAsync(db, ct);

            Booking? existing = null;
            if (changingBookingId is { } id)
            {
                existing = await db.Bookings.Include(b => b.PlayerNames).FirstOrDefaultAsync(b => b.Id == id && b.UserId == request.UserId, ct);
                if (existing is null) return BookingResult.Fail(T("That booking was not found."));
                if (!CanGuestChange(existing, settings))
                    return BookingResult.Fail(T("Bookings can only be changed up to {0} hours before they start.", settings.MinHoursBeforeCancel));
            }

            var game = await db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Id == request.GameId && g.IsActive && g.TableType!.IsActive, ct);
            if (game is null) return BookingResult.Fail(T("That game is not available."));
            if (request.Players < game.MinPlayers || request.Players > game.MaxPlayers)
                return BookingResult.Fail(T("{0} is for {1}–{2} players.", game.Name, game.MinPlayers, game.MaxPlayers));

            var guestName = await db.Users.Where(u => u.Id == request.UserId).Select(u => u.Name).FirstOrDefaultAsync(ct);
            if (string.IsNullOrWhiteSpace(guestName)) return BookingResult.Fail(T("Add your name to your profile before booking."));
            var others = request.OtherPlayers.Select(n => n.Trim()).ToList();
            if (others.Count != request.Players - 1 || others.Any(n => n.Length == 0))
                return BookingResult.Fail(T("Enter the name of each player."));
            if (others.Any(n => n.Length > Booking.MaxNameLength))
                return BookingResult.Fail(T("Player names can have at most {0} characters.", Booking.MaxNameLength));
            List<string> names = [guestName.Trim(), .. others];

            if (request.Date < Today) return BookingResult.Fail(T("That date has passed."));
            if (request.Date > LastBookableDate(settings))
                return BookingResult.Fail(T("You can book up to {0} days ahead.", settings.MaxDaysInAdvance));

            var start = request.StartTime;
            if (start.ToTimeSpan() + game.Duration > TimeSpan.FromDays(1))
                return BookingResult.Fail(T("The game would run past midnight."));
            var end = start.Add(game.Duration);

            if (request.Date.ToDateTime(start) < Now.AddHours(settings.MinHoursBeforeBooking))
                return BookingResult.Fail(T("Bookings need at least {0} hour(s) notice.", settings.MinHoursBeforeBooking));

            var schedule = await ShopSchedule.LoadAsync(db, request.Date, request.Date, ct);
            if (!schedule.IsWithinOpenHours(request.Date, start, end))
                return BookingResult.Fail(T("The shop is not open for the whole game at that time."));

            var nowDate = Today;
            var nowTime = TimeOnly.FromDateTime(Now);
            var mine = await db.Bookings.AsNoTracking()
                .Where(b => b.UserId == request.UserId && b.Status == BookingStatus.Confirmed && b.Id != changingBookingId)
                .Where(b => b.Date > nowDate || (b.Date == nowDate && b.EndTime > nowTime))
                .ToListAsync(ct);
            if (mine.Count >= settings.MaxActiveBookingsPerGuest)
                return BookingResult.Fail(T("You can have at most {0} upcoming bookings.", settings.MaxActiveBookingsPerGuest));
            if (mine.Any(b => b.Date == request.Date && Overlaps(b.StartTime, b.EndTime, start, end)))
                return BookingResult.Fail(T("You already have a booking at that time."));

            var tables = await SuitableTablesAsync(db, game.TableTypeId, request.Players, ct);
            if (tables.Count == 0) return BookingResult.Fail(T("No table fits {0} players for this game.", request.Players));
            var bookings = await BookingsOnAsync(db, tables, request.Date, changingBookingId, ct);
            // Tables are ordered smallest first, so big tables stay free for big groups.
            var table = tables.FirstOrDefault(t => IsFree(t.Id, start, end, bookings));
            if (table is null) return BookingResult.Fail(T("Sorry, no table is free at that time any more. Please pick another time."));

            var booking = existing ?? new Booking { UserId = request.UserId };
            booking.GameId = game.Id;
            booking.GamingTableId = table.Id;
            booking.Date = request.Date;
            booking.StartTime = start;
            booking.EndTime = end;
            booking.Players = request.Players;
            booking.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
            SetPlayerNames(booking, names);
            if (existing is null) db.Bookings.Add(booking);
            await db.SaveChangesAsync(ct);

            booking.Game = game;
            booking.GamingTable = table;
            return BookingResult.Ok(booking);
        }
        finally
        {
            WriteLock.Release();
        }
    }

    public async Task<BookingResult> CancelAsync(string userId, int bookingId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var settings = await GetSettingsAsync(db, ct);
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId, ct);
        if (booking is null) return BookingResult.Fail(T("That booking was not found."));
        if (!booking.IsActive) return BookingResult.Fail(T("That booking is already cancelled."));
        if (!CanGuestChange(booking, settings))
            return BookingResult.Fail(T("Bookings can only be cancelled up to {0} hours before they start. Please contact the shop.", settings.MinHoursBeforeCancel));

        booking.Status = BookingStatus.CancelledByGuest;
        booking.CancelledAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return BookingResult.Ok(booking);
    }

    /// <summary>Start times every <paramref name="step"/> from the period start, for games that end by the period end.</summary>
    internal static IEnumerable<(TimeOnly Start, TimeOnly End)> StartTimes(TimeRange period, TimeSpan duration, TimeSpan step)
    {
        // Work in TimeSpan: TimeOnly arithmetic wraps around midnight.
        for (var s = period.Start.ToTimeSpan(); s + duration <= period.End.ToTimeSpan(); s += step)
        {
            yield return (TimeOnly.FromTimeSpan(s), TimeOnly.FromTimeSpan(s + duration));
        }
    }

    /// <summary>Updates the names in place, so a changed booking keeps one row per position.</summary>
    private static void SetPlayerNames(Booking booking, List<string> names)
    {
        booking.PlayerNames.RemoveAll(p => p.Position > names.Count);
        for (var i = 0; i < names.Count; i++)
        {
            var player = booking.PlayerNames.FirstOrDefault(p => p.Position == i + 1);
            if (player is null) booking.PlayerNames.Add(new BookingPlayer { Position = i + 1, Name = names[i] });
            else player.Name = names[i];
        }
        booking.PlayerNames.Sort((a, b) => a.Position.CompareTo(b.Position));
    }

    private static bool Overlaps(TimeOnly aStart, TimeOnly aEnd, TimeOnly bStart, TimeOnly bEnd) => aStart < bEnd && bStart < aEnd;

    private static bool IsFree(int tableId, TimeOnly start, TimeOnly end, List<Booking> bookings) =>
        !bookings.Any(b => b.GamingTableId == tableId && Overlaps(b.StartTime, b.EndTime, start, end));

    private static async Task<BookingSettings> GetSettingsAsync(ApplicationDbContext db, CancellationToken ct) =>
        await db.BookingSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == BookingSettings.SingletonId, ct) ?? new BookingSettings();

    private static Task<List<GamingTable>> SuitableTablesAsync(ApplicationDbContext db, int tableTypeId, int players, CancellationToken ct) =>
        db.GamingTables.AsNoTracking().Include(t => t.TableType)
            .Where(t => t.IsActive && t.TableTypeId == tableTypeId && t.TableType!.IsActive && t.Capacity >= players)
            .OrderBy(t => t.Capacity).ThenBy(t => t.Name)
            .ToListAsync(ct);

    private static Task<List<Booking>> BookingsOnAsync(ApplicationDbContext db, List<GamingTable> tables, DateOnly date, int? ignoreBookingId, CancellationToken ct)
    {
        var ids = tables.Select(t => t.Id).ToList();
        return db.Bookings.AsNoTracking()
            .Where(b => b.Date == date && b.Status == BookingStatus.Confirmed && ids.Contains(b.GamingTableId) && b.Id != ignoreBookingId)
            .ToListAsync(ct);
    }
}
