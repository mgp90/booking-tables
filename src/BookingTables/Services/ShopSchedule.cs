using BookingTables.Data;
using BookingTables.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookingTables.Services;

public readonly record struct TimeRange(TimeOnly Start, TimeOnly End)
{
    public bool Contains(TimeOnly start, TimeOnly end) => Start <= start && end <= End;

    public override string ToString() => $"{Start:HH\\:mm}–{End:HH\\:mm}";
}

/// <summary>
/// Works out when the shop is open on a given date from the weekly hours,
/// the closing breaks and any special day for that date.
/// </summary>
public sealed class ShopSchedule
{
    private readonly Dictionary<DayOfWeek, WeeklyOpeningHours> weekly;
    private readonly List<ClosingBreak> breaks;
    private readonly Dictionary<DateOnly, SpecialDay> specialDays;

    public ShopSchedule(IEnumerable<WeeklyOpeningHours> weekly, IEnumerable<ClosingBreak> breaks, IEnumerable<SpecialDay> specialDays)
    {
        this.weekly = weekly.ToDictionary(w => w.DayOfWeek);
        this.breaks = breaks.ToList();
        this.specialDays = specialDays.ToDictionary(s => s.Date);
    }

    /// <summary>Loads everything needed to answer questions about dates in [from, to].</summary>
    public static async Task<ShopSchedule> LoadAsync(ApplicationDbContext db, DateOnly from, DateOnly to, CancellationToken ct = default) =>
        new(
            await db.WeeklyOpeningHours.AsNoTracking().ToListAsync(ct),
            await db.ClosingBreaks.AsNoTracking().ToListAsync(ct),
            await db.SpecialDays.AsNoTracking().Where(s => s.Date >= from && s.Date <= to).ToListAsync(ct));

    /// <summary>
    /// The periods the shop is open on <paramref name="date"/>, in order. Empty when closed all day.
    /// Breaks apply on special open days too, since they are tied to the weekday.
    /// </summary>
    public IReadOnlyList<TimeRange> GetOpenPeriods(DateOnly date)
    {
        if (!TryGetHours(date, out var open, out var close) || close <= open)
        {
            return [];
        }

        var periods = new List<TimeRange> { new(open, close) };
        foreach (var b in breaks.Where(b => b.AppliesTo(date.DayOfWeek)).OrderBy(b => b.StartTime))
        {
            periods = periods.SelectMany(p => Subtract(p, b.StartTime, b.EndTime)).ToList();
        }
        return periods;
    }

    public bool IsOpenOn(DateOnly date) => GetOpenPeriods(date).Count > 0;

    /// <summary>
    /// Confirmed bookings from <paramref name="today"/> on that no longer fit the opening hours,
    /// for example after the admin closed a day or added a break.
    /// </summary>
    public static async Task<List<Booking>> FindUpcomingOutsideHoursAsync(ApplicationDbContext db, DateOnly today, CancellationToken ct = default)
    {
        var upcoming = await db.Bookings.AsNoTracking()
            .Where(b => b.Status == BookingStatus.Confirmed && b.Date >= today)
            .ToListAsync(ct);
        if (upcoming.Count == 0) return upcoming;

        var schedule = await LoadAsync(db, today, upcoming.Max(b => b.Date), ct);
        return upcoming.Where(b => !schedule.IsWithinOpenHours(b.Date, b.StartTime, b.EndTime)).ToList();
    }

    /// <summary>True when the whole span [start, end) falls inside one open period.</summary>
    public bool IsWithinOpenHours(DateOnly date, TimeOnly start, TimeOnly end) =>
        GetOpenPeriods(date).Any(p => p.Contains(start, end));

    private bool TryGetHours(DateOnly date, out TimeOnly open, out TimeOnly close)
    {
        open = close = default;
        weekly.TryGetValue(date.DayOfWeek, out var regular);

        if (specialDays.TryGetValue(date, out var special))
        {
            if (!special.IsOpen) return false;
            // A special opening with no hours of its own uses the weekday's usual hours.
            open = special.OpenTime ?? regular?.OpenTime ?? default;
            close = special.CloseTime ?? regular?.CloseTime ?? default;
            return true;
        }

        if (regular is null || !regular.IsOpen) return false;
        open = regular.OpenTime;
        close = regular.CloseTime;
        return true;
    }

    private static IEnumerable<TimeRange> Subtract(TimeRange p, TimeOnly breakStart, TimeOnly breakEnd)
    {
        if (breakEnd <= p.Start || breakStart >= p.End)
        {
            yield return p;
            yield break;
        }
        if (breakStart > p.Start) yield return new TimeRange(p.Start, breakStart);
        if (breakEnd < p.End) yield return new TimeRange(breakEnd, p.End);
    }
}
