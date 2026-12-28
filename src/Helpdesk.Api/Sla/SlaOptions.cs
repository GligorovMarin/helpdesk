namespace Helpdesk.Api.Sla;

// Business hours used to count SLA time. Set under "Sla" in configuration.
public class SlaOptions
{
    public string TimeZone { get; set; } = "UTC";
    public TimeOnly Opens { get; set; } = new(9, 0);
    public TimeOnly Closes { get; set; } = new(17, 0);
    public List<DateOnly> Holidays { get; set; } = [];
}
