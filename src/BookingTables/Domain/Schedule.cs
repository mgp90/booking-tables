using System.ComponentModel.DataAnnotations;

namespace BookingTables.Domain;

/// <summary>Regular opening hours for one day of the week (one row per weekday).</summary>
public class WeeklyOpeningHours : IValidatableObject
{
    /// <summary>The weekday is also the key: there is exactly one row per day.</summary>
    [Key]
    public DayOfWeek DayOfWeek { get; set; }

    public bool IsOpen { get; set; } = true;

    public TimeOnly OpenTime { get; set; } = new(10, 0);

    public TimeOnly CloseTime { get; set; } = new(22, 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsOpen && CloseTime <= OpenTime)
        {
            yield return new ValidationResult(Text.T("{0}: closing time must be after opening time.", Text.DayName(DayOfWeek)), [nameof(CloseTime)]);
        }
    }
}

/// <summary>
/// A time bracket in which the shop is closed during an open day, such as a midday break.
/// When <see cref="DayOfWeek"/> is null the break applies to every day.
/// </summary>
public class ClosingBreak : IValidatableObject
{
    public int Id { get; set; }

    public DayOfWeek? DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; } = new(14, 0);

    public TimeOnly EndTime { get; set; } = new(16, 0);

    [MaxChars(100)]
    public string? Reason { get; set; }

    public bool AppliesTo(DayOfWeek day) => DayOfWeek is null || DayOfWeek == day;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(Text.T("The break must end after it starts."), [nameof(EndTime)]);
        }
    }
}

/// <summary>
/// An exception to the weekly schedule for one date: close an otherwise open day
/// (holiday) or open an otherwise closed day, optionally with different hours.
/// </summary>
public class SpecialDay : IValidatableObject
{
    public int Id { get; set; }

    public DateOnly Date { get; set; }

    public bool IsOpen { get; set; }

    /// <summary>Hours for that date; null means use the weekly hours.</summary>
    public TimeOnly? OpenTime { get; set; }

    public TimeOnly? CloseTime { get; set; }

    [MaxChars(200)]
    public string? Reason { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IsOpen)
        {
            yield break;
        }

        if (OpenTime.HasValue != CloseTime.HasValue)
        {
            yield return new ValidationResult(Text.T("Give both opening and closing time, or neither to use the weekly hours."), [nameof(OpenTime), nameof(CloseTime)]);
        }
        else if (OpenTime.HasValue && CloseTime <= OpenTime)
        {
            yield return new ValidationResult(Text.T("Closing time must be after opening time."), [nameof(CloseTime)]);
        }
    }
}

public static class Week
{
    /// <summary>Weekdays in the order a shop schedule is usually read.</summary>
    public static readonly IReadOnlyList<DayOfWeek> MondayFirst =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    ];

    /// <summary>0 for Monday through 6 for Sunday.</summary>
    public static int MondayIndex(DayOfWeek day) => ((int)day + 6) % 7;
}
