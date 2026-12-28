using Helpdesk.Api.Sla;
using Helpdesk.Api.Tickets;

namespace Helpdesk.Tests;

public class SlaPolicyTests
{
    private static readonly TimeZoneInfo NewYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    // Open 09:00 to 17:00 on weekdays; Monday 18 January 2027 is a holiday.
    private static readonly BusinessCalendar Calendar =
        new(NewYork, new TimeOnly(9, 0), new TimeOnly(17, 0), [new DateOnly(2027, 1, 18)]);

    // A ticket opened on Friday 15 January 2027 at 16:00 in New York, an hour before closing.
    private static readonly DateTimeOffset FridayAfternoon = new(2027, 1, 15, 21, 0, 0, TimeSpan.Zero);

    private static DateTime LocalTime(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, NewYork).DateTime;

    [Theory]
    [InlineData(Priority.Urgent, "2027-01-15 17:00", "2027-01-19 12:00")]
    [InlineData(Priority.High, "2027-01-19 12:00", "2027-01-19 16:00")]
    [InlineData(Priority.Normal, "2027-01-19 16:00", "2027-01-21 16:00")]
    [InlineData(Priority.Low, "2027-01-20 16:00", "2027-01-25 16:00")]
    public void Each_priority_has_its_own_deadlines(Priority priority, string firstResponse, string resolution)
    {
        var deadlines = SlaPolicy.DeadlinesFor(Calendar, FridayAfternoon, priority);

        Assert.Equal(DateTime.Parse(firstResponse), LocalTime(deadlines.FirstResponseDueAt));
        Assert.Equal(DateTime.Parse(resolution), LocalTime(deadlines.ResolutionDueAt));
    }

    [Theory]
    [InlineData(Priority.Low)]
    [InlineData(Priority.Normal)]
    [InlineData(Priority.High)]
    [InlineData(Priority.Urgent)]
    public void Deadlines_are_returned_in_utc_so_they_can_be_stored(Priority priority)
    {
        var deadlines = SlaPolicy.DeadlinesFor(Calendar, FridayAfternoon, priority);

        Assert.Equal(TimeSpan.Zero, deadlines.FirstResponseDueAt.Offset);
        Assert.Equal(TimeSpan.Zero, deadlines.ResolutionDueAt.Offset);
    }

    [Fact]
    public void A_more_urgent_ticket_is_never_due_later_than_a_less_urgent_one()
    {
        var all = new[] { Priority.Low, Priority.Normal, Priority.High, Priority.Urgent }
            .Select(p => SlaPolicy.DeadlinesFor(Calendar, FridayAfternoon, p))
            .ToList();

        for (var i = 1; i < all.Count; i++)
        {
            Assert.True(all[i].FirstResponseDueAt <= all[i - 1].FirstResponseDueAt);
            Assert.True(all[i].ResolutionDueAt <= all[i - 1].ResolutionDueAt);
        }
    }

    [Fact]
    public void The_first_response_is_always_due_before_the_resolution()
    {
        foreach (var priority in Enum.GetValues<Priority>())
        {
            var deadlines = SlaPolicy.DeadlinesFor(Calendar, FridayAfternoon, priority);

            Assert.True(deadlines.FirstResponseDueAt <= deadlines.ResolutionDueAt);
        }
    }
}
