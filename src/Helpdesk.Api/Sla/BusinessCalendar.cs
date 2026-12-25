namespace Helpdesk.Api.Sla;

// Counts time only while the helpdesk is open: weekdays from opens (inclusive) to closes (exclusive), in the given
// time zone, except on holidays. All arithmetic is done on instants, so a clock change cannot add or lose an hour.
public class BusinessCalendar(TimeZoneInfo zone, TimeOnly opens, TimeOnly closes, IEnumerable<DateOnly>? holidays = null)
{
    private const int MaxDaysSearched = 3660;

    private readonly HashSet<DateOnly> holidays = [.. holidays ?? []];

    // The moment when "duration" of business time has passed since "start".
    public DateTimeOffset AddBusinessTime(DateTimeOffset start, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);
        if (duration == TimeSpan.Zero)
            return start;

        var remaining = duration;
        var date = LocalDate(start);
        for (var day = 0; day < MaxDaysSearched; day++, date = date.AddDays(1))
        {
            if (!IsOpenOn(date))
                continue;

            var (opening, closing) = Window(date);
            var from = start > opening ? start : opening;
            if (from >= closing)
                continue;

            var available = closing - from;
            if (remaining <= available)
                return from + remaining;

            remaining -= available;
        }

        throw new InvalidOperationException("No business time found within ten years; check the opening hours and holidays.");
    }

    // How much business time lies between two moments.
    public TimeSpan BusinessTimeBetween(DateTimeOffset from, DateTimeOffset to)
    {
        var total = TimeSpan.Zero;
        if (to <= from)
            return total;

        for (var date = LocalDate(from); date <= LocalDate(to); date = date.AddDays(1))
        {
            if (!IsOpenOn(date))
                continue;

            var (opening, closing) = Window(date);
            var overlapStart = from > opening ? from : opening;
            var overlapEnd = to < closing ? to : closing;
            if (overlapEnd > overlapStart)
                total += overlapEnd - overlapStart;
        }

        return total;
    }

    private bool IsOpenOn(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !holidays.Contains(date);

    private DateOnly LocalDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    private (DateTimeOffset Opening, DateTimeOffset Closing) Window(DateOnly date) =>
        (ToInstant(date, opens), ToInstant(date, closes));

    private DateTimeOffset ToInstant(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        // A time the clocks skipped (spring forward) does not exist, so use the hour after it.
        if (zone.IsInvalidTime(local))
            local = local.AddHours(1);

        // For an ambiguous time (clocks go back) the standard-time reading is used.
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
