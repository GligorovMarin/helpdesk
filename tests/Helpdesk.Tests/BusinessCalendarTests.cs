using Helpdesk.Api.Sla;

namespace Helpdesk.Tests;

public class BusinessCalendarTests
{
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    // Open 09:00 to 17:00 on weekdays, closed on Monday 18 January 2027.
    private readonly BusinessCalendar calendar = new(NewYork, new TimeOnly(9, 0), new TimeOnly(17, 0), [new DateOnly(2027, 1, 18)]);

    // A wall-clock time in New York, as an instant.
    private static DateTimeOffset At(int year, int month, int day, int hour, int minute = 0)
    {
        var local = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, NewYork.GetUtcOffset(local));
    }

    private static DateTime LocalTime(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, NewYork).DateTime;

    private static void AssertAt(DateTimeOffset expected, DateTimeOffset actual) =>
        Assert.Equal(LocalTime(expected), LocalTime(actual));

    [Fact]
    public void Time_inside_working_hours_is_added_directly() =>
        AssertAt(At(2027, 1, 12, 12), calendar.AddBusinessTime(At(2027, 1, 12, 10), TimeSpan.FromHours(2)));

    [Fact]
    public void A_deadline_exactly_at_closing_time_stays_on_the_same_day() =>
        AssertAt(At(2027, 1, 12, 17), calendar.AddBusinessTime(At(2027, 1, 12, 15), TimeSpan.FromHours(2)));

    [Fact]
    public void Time_left_over_at_closing_continues_the_next_morning() =>
        AssertAt(At(2027, 1, 13, 11), calendar.AddBusinessTime(At(2027, 1, 12, 16), TimeSpan.FromHours(3)));

    [Fact]
    public void The_clock_starts_at_opening_when_the_start_is_after_closing() =>
        AssertAt(At(2027, 1, 13, 10), calendar.AddBusinessTime(At(2027, 1, 12, 18), TimeSpan.FromHours(1)));

    [Fact]
    public void The_clock_starts_at_opening_when_the_start_is_before_opening() =>
        AssertAt(At(2027, 1, 12, 10), calendar.AddBusinessTime(At(2027, 1, 12, 7), TimeSpan.FromHours(1)));

    [Fact]
    public void Weekends_are_skipped() =>
        AssertAt(At(2027, 1, 25, 10), calendar.AddBusinessTime(At(2027, 1, 22, 16), TimeSpan.FromHours(2)));

    [Fact]
    public void Holidays_are_skipped() =>
        AssertAt(At(2027, 1, 19, 10), calendar.AddBusinessTime(At(2027, 1, 15, 16), TimeSpan.FromHours(2)));

    [Fact]
    public void Several_days_of_business_hours_are_counted_in_working_days()
    {
        // Three working days of eight hours, starting when the office opens on Tuesday.
        AssertAt(At(2027, 1, 14, 17), calendar.AddBusinessTime(At(2027, 1, 12, 9), TimeSpan.FromHours(24)));
    }

    [Fact]
    public void Zero_time_returns_the_start()
    {
        var start = At(2027, 1, 16, 12);

        Assert.Equal(start, calendar.AddBusinessTime(start, TimeSpan.Zero));
    }

    [Fact]
    public void Negative_time_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => calendar.AddBusinessTime(At(2027, 1, 12, 10), TimeSpan.FromHours(-1)));

    [Fact]
    public void The_working_day_keeps_its_clock_time_when_daylight_saving_starts()
    {
        // Clocks go forward on Sunday 14 March 2027, so the same 09:00 is one hour earlier in UTC on Monday.
        var deadline = calendar.AddBusinessTime(At(2027, 3, 12, 16), TimeSpan.FromHours(2));

        AssertAt(At(2027, 3, 15, 10), deadline);
        Assert.Equal(TimeSpan.FromHours(-4), TimeZoneInfo.ConvertTime(deadline, NewYork).Offset);
    }

    [Theory]
    [InlineData(2027, 1, 12, 16, 2027, 1, 13, 10, 2)]   // evening to next morning
    [InlineData(2027, 1, 15, 16, 2027, 1, 19, 10, 2)]   // across a weekend and a holiday
    [InlineData(2027, 1, 12, 10, 2027, 1, 12, 12, 2)]   // inside one day
    [InlineData(2027, 1, 12, 18, 2027, 1, 12, 20, 0)]   // entirely after closing
    [InlineData(2027, 1, 16, 10, 2027, 1, 17, 10, 0)]   // entirely on a weekend
    [InlineData(2027, 1, 12, 7, 2027, 1, 12, 19, 8)]    // a whole working day
    public void Business_time_between_two_moments_ignores_closed_hours(
        int y1, int m1, int d1, int h1, int y2, int m2, int d2, int h2, int expectedHours)
    {
        var result = calendar.BusinessTimeBetween(At(y1, m1, d1, h1), At(y2, m2, d2, h2));

        Assert.Equal(TimeSpan.FromHours(expectedHours), result);
    }

    [Fact]
    public void Business_time_between_is_zero_when_the_end_is_not_after_the_start() =>
        Assert.Equal(TimeSpan.Zero, calendar.BusinessTimeBetween(At(2027, 1, 13, 10), At(2027, 1, 12, 10)));

    [Fact]
    public void Adding_then_measuring_gives_back_the_same_amount()
    {
        // Every 37 minutes for three weeks, including nights, weekends, the holiday and the clock change.
        var first = At(2027, 3, 1, 0);
        var amounts = new[] { TimeSpan.FromMinutes(1), TimeSpan.FromHours(3), TimeSpan.FromHours(8), TimeSpan.FromHours(19.5), TimeSpan.FromHours(50) };

        for (var start = first; start < first.AddDays(21); start = start.AddMinutes(37))
            foreach (var amount in amounts)
                Assert.Equal(amount, calendar.BusinessTimeBetween(start, calendar.AddBusinessTime(start, amount)));
    }
}
