namespace Roamly.Web.Services.Email;

public sealed class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Roamly";
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public bool EnableStartTls { get; set; } = true;
}
