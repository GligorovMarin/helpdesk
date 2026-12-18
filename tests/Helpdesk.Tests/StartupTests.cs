using Microsoft.Extensions.Options;

namespace Helpdesk.Tests;

public class StartupTests
{
    [Theory]
    [InlineData("")]
    [InlineData("too-short")]
    public void The_app_refuses_to_start_without_a_long_enough_signing_key(string key)
    {
        using var factory = new ApiFactory { JwtKey = key };

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }
}
