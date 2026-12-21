namespace Roamly.Web.Services.Payments;

public sealed class PaymentEnvironment(IWebHostEnvironment environment, IConfiguration configuration)
{
    public bool IsSimulation(HttpContext context) => IsLoopbackDevelopment(context) && configuration.GetValue<bool>("Payments:EnableSimulation");
    public bool IsJoPaccSandbox(HttpContext context) => IsLoopbackDevelopment(context) && configuration.GetValue<bool>("Payments:EnableJoPaccSandbox");

    private bool IsLoopbackDevelopment(HttpContext context) =>
        environment.IsDevelopment() && context.Request.Host.Host is "localhost" or "127.0.0.1" &&
        context.Connection.RemoteIpAddress is { } ip &&
        System.Net.IPAddress.IsLoopback(ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip);
}
