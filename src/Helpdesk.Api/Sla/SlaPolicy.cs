using Helpdesk.Api.Tickets;

namespace Helpdesk.Api.Sla;

public record SlaDeadlines(DateTimeOffset FirstResponseDueAt, DateTimeOffset ResolutionDueAt);

public static class SlaPolicy
{
    // Targets in business hours, counted from the moment the ticket is opened.
    private static (TimeSpan FirstResponse, TimeSpan Resolution) TargetsFor(Priority priority) => priority switch
    {
        Priority.Urgent => (TimeSpan.FromHours(1), TimeSpan.FromHours(4)),
        Priority.High => (TimeSpan.FromHours(4), TimeSpan.FromHours(8)),
        Priority.Normal => (TimeSpan.FromHours(8), TimeSpan.FromHours(24)),
        Priority.Low => (TimeSpan.FromHours(16), TimeSpan.FromHours(40)),
        _ => throw new ArgumentOutOfRangeException(nameof(priority))
    };

    // Deadlines are returned in UTC, which is what the database stores.
    public static SlaDeadlines DeadlinesFor(BusinessCalendar calendar, DateTimeOffset createdAt, Priority priority)
    {
        var (firstResponse, resolution) = TargetsFor(priority);
        return new SlaDeadlines(
            calendar.AddBusinessTime(createdAt, firstResponse).ToUniversalTime(),
            calendar.AddBusinessTime(createdAt, resolution).ToUniversalTime());
    }
}
