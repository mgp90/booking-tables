using BookingTables.Domain;
using BookingTables.Services;

namespace BookingTables.Tests;

public class ShopScheduleTests
{
    private static readonly DateOnly Monday = TestShop.Monday;
    private static TimeOnly T(int h, int m = 0) => new(h, m);

    private static List<WeeklyOpeningHours> OpenEveryDay() =>
        Week.MondayFirst.Select(d => new WeeklyOpeningHours { DayOfWeek = d, IsOpen = true, OpenTime = T(10), CloseTime = T(22) }).ToList();

    [Fact]
    public void Break_splits_the_day_in_two()
    {
        var schedule = new ShopSchedule(OpenEveryDay(), [new ClosingBreak { StartTime = T(14), EndTime = T(16) }], []);

        Assert.Equal([new TimeRange(T(10), T(14)), new TimeRange(T(16), T(22))], schedule.GetOpenPeriods(Monday));
    }

    [Fact]
    public void Break_for_another_weekday_does_not_apply()
    {
        var schedule = new ShopSchedule(OpenEveryDay(), [new ClosingBreak { DayOfWeek = DayOfWeek.Tuesday, StartTime = T(14), EndTime = T(16) }], []);

        Assert.Equal([new TimeRange(T(10), T(22))], schedule.GetOpenPeriods(Monday));
    }

    [Fact]
    public void Weekday_closed_every_week()
    {
        var weekly = OpenEveryDay();
        weekly.Single(w => w.DayOfWeek == DayOfWeek.Monday).IsOpen = false;

        Assert.Empty(new ShopSchedule(weekly, [], []).GetOpenPeriods(Monday));
    }

    [Fact]
    public void Special_day_closes_a_normally_open_day()
    {
        var schedule = new ShopSchedule(OpenEveryDay(), [], [new SpecialDay { Date = Monday, IsOpen = false }]);

        Assert.False(schedule.IsOpenOn(Monday));
        Assert.True(schedule.IsOpenOn(Monday.AddDays(1)));
    }

    [Fact]
    public void Special_day_opens_a_closed_day_with_its_own_hours()
    {
        var weekly = OpenEveryDay();
        weekly.Single(w => w.DayOfWeek == DayOfWeek.Monday).IsOpen = false;
        var schedule = new ShopSchedule(weekly, [], [new SpecialDay { Date = Monday, IsOpen = true, OpenTime = T(12), CloseTime = T(18) }]);

        Assert.Equal([new TimeRange(T(12), T(18))], schedule.GetOpenPeriods(Monday));
    }

    [Fact]
    public void Booking_must_fit_inside_one_open_period()
    {
        var schedule = new ShopSchedule(OpenEveryDay(), [new ClosingBreak { StartTime = T(14), EndTime = T(16) }], []);

        Assert.True(schedule.IsWithinOpenHours(Monday, T(13), T(14)));
        Assert.False(schedule.IsWithinOpenHours(Monday, T(13), T(15)));
        Assert.False(schedule.IsWithinOpenHours(Monday, T(21), T(23)));
    }

    [Fact]
    public void Start_times_step_from_period_start_and_end_by_closing()
    {
        var starts = BookingService.StartTimes(new TimeRange(T(10), T(12)), TimeSpan.FromMinutes(60), TimeSpan.FromMinutes(30))
            .Select(s => s.Start).ToList();

        Assert.Equal([T(10), T(10, 30), T(11)], starts);
    }

    [Fact]
    public void Start_times_do_not_wrap_past_midnight()
    {
        var starts = BookingService.StartTimes(new TimeRange(T(22), T(23, 59)), TimeSpan.FromMinutes(120), TimeSpan.FromMinutes(30));

        Assert.Empty(starts);
    }
}
