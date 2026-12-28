using Helpdesk.Api.Sla;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Helpdesk.Tests;

public class SlaSettingsTests
{
    private static readonly DateTimeOffset FridayAfternoonUtc = new(2027, 1, 15, 16, 0, 0, TimeSpan.Zero);

    // Builds just the calendar setup from the given settings, without starting a web host.
    private static ServiceProvider ProviderWith(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(s => s.Key, s => (string?)s.Value))
            .Build();
        return new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddBusinessCalendar().BuildServiceProvider();
    }

    [Fact]
    public void Without_settings_the_helpdesk_is_open_09_to_17_utc_on_weekdays()
    {
        var calendar = ProviderWith().GetRequiredService<BusinessCalendar>();

        // Friday 16:00 UTC plus two hours: one hour on Friday, one on Monday morning.
        Assert.Equal(new DateTimeOffset(2027, 1, 18, 10, 0, 0, TimeSpan.Zero), calendar.AddBusinessTime(FridayAfternoonUtc, TimeSpan.FromHours(2)));
    }

    [Fact]
    public void The_time_zone_hours_and_holidays_come_from_configuration()
    {
        var calendar = ProviderWith(
            ("Sla:TimeZone", "America/New_York"),
            ("Sla:Opens", "08:30"),
            ("Sla:Closes", "16:30"),
            ("Sla:Holidays:0", "2027-01-18")).GetRequiredService<BusinessCalendar>();

        // 16:00 UTC is 11:00 in New York. Five and a half hours takes it to 16:30 on Friday, so one more
        // hour starts on Tuesday (Monday is a holiday) at 08:30 and ends at 09:30 New York time (14:30 UTC).
        var result = calendar.AddBusinessTime(FridayAfternoonUtc, TimeSpan.FromHours(6.5));

        Assert.Equal(new DateTimeOffset(2027, 1, 19, 14, 30, 0, TimeSpan.Zero), result.ToUniversalTime());
    }

    [Fact]
    public void An_unknown_time_zone_is_rejected()
    {
        var provider = ProviderWith(("Sla:TimeZone", "Not/AZone"));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<BusinessCalendar>());
    }

    [Fact]
    public void Opening_after_closing_is_rejected()
    {
        var provider = ProviderWith(("Sla:Opens", "17:00"), ("Sla:Closes", "09:00"));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<BusinessCalendar>());
    }

    [Fact]
    public void The_app_registers_the_calendar()
    {
        using var factory = new ApiFactory();

        Assert.NotNull(factory.Services.GetRequiredService<BusinessCalendar>());
    }
}
