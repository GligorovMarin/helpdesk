namespace Helpdesk.Api.Auth;

public class JwtOptions
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "helpdesk";
    public string Audience { get; set; } = "helpdesk";
    public int ExpiryMinutes { get; set; } = 60;
}
