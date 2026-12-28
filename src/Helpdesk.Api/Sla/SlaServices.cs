using Microsoft.Extensions.Options;

namespace Helpdesk.Api.Sla;

public static class SlaServices
{
    // Reads the "Sla" settings and registers the business calendar built from them.
    public static IServiceCollection AddBusinessCalendar(this IServiceCollection services)
    {
        services.AddOptions<SlaOptions>()
            .BindConfiguration("Sla")
            .Validate(o => TimeZoneInfo.TryFindSystemTimeZoneById(o.TimeZone, out _) && o.Opens < o.Closes,
                "Sla:TimeZone must be a known time zone and Sla:Opens must be before Sla:Closes.")
            .ValidateOnStart();

        services.AddSingleton(provider =>
        {
            var sla = provider.GetRequiredService<IOptions<SlaOptions>>().Value;
            return new BusinessCalendar(TimeZoneInfo.FindSystemTimeZoneById(sla.TimeZone), sla.Opens, sla.Closes, sla.Holidays);
        });

        return services;
    }
}
