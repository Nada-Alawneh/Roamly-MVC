using Microsoft.AspNetCore.Authentication;
using Roamly.Web.Services.Agreements;
using Roamly.Web.Services.Payments;
using Roamly.Web.Services.AI;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Email;
using Roamly.Web.Services.Auth;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services;

var importAccounts = args.SequenceEqual(new[] { "--import-accounts" });
var builder = WebApplication.CreateBuilder(importAccounts ? [] : args);

builder.Services.AddControllersWithViews();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("roamly-ai", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Ollama:QuestionsPerWindow", 30), Window = TimeSpan.FromMinutes(5) }));
    options.AddPolicy("trip-texts", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(5) }));
    options.AddPolicy("contact", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(15) }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("email-code", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(15) }));
    options.AddPolicy("registration", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(15) }));
    options.AddPolicy("password-recovery", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(15) }));
});
builder.Services.AddMemoryCache();
builder.Services.AddScoped<HostingService>();
builder.Services.AddSingleton<Roamly.Web.Services.Media.PhotoStore>();
builder.Services.AddScoped<SupplierCatalogService>();
builder.Services.AddScoped<PackageChangeService>();
builder.Services.AddScoped<ChatOffers>();
builder.Services.AddScoped<Roamly.Web.Services.Dashboards.DashboardService>();
builder.Services.AddScoped<TravelerAiPlanner>();
builder.Services.AddScoped<RoleAiContext>();
builder.Services.AddScoped<TravelerLookupPlanner>();
builder.Services.AddScoped<AssistantAnswers>();
builder.Services.AddScoped<RoleAnswers>();
builder.Services.AddScoped<LiveAnswers>();
builder.Services.AddScoped<HostAnswers>();
builder.Services.AddScoped<BookingAllocationService>();
builder.Services.AddScoped<AgreementTerms>();
builder.Services.AddScoped<SimulatedBookingPayment>();
builder.Services.AddScoped<PaymentEnvironment>();
builder.Services.AddScoped<Roamly.Web.Services.AI.ServiceOfferTranslator>();
builder.Services.AddHttpClient<JoPaccSandboxCheckout>(client =>
{
    client.BaseAddress = new Uri(JoPaccSandboxCheckout.SandboxOrigin);
    client.Timeout = TimeSpan.FromSeconds(20);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient<Roamly.Web.Services.Display.ExchangeRates>(client => client.Timeout = TimeSpan.FromSeconds(4));
builder.Services.AddHttpClient<OllamaClient>((services, client) =>
{
    var cfg = services.GetRequiredService<IConfiguration>();
    client.BaseAddress = new Uri(cfg["Ollama:BaseUrl"] ?? "http://localhost:11434/");
    client.Timeout = TimeSpan.FromSeconds(120);
});
builder.Services.AddDbContext<RoamlyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Roamly")));

builder.Services.AddIdentity<RoamlyIdentityUser, IdentityRole<Guid>>(options =>
{
    options.SignIn.RequireConfirmedEmail = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<RoamlyDbContext>()
.AddDefaultTokenProviders();
// Password reset links say they work for one hour.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(1));
builder.Services.AddAuthentication().AddCookie("Roamly.Applicant", options =>
{
    options.LoginPath = "/sign-in";
    options.Cookie.Name = ".Roamly.Applicant";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.SlidingExpiration = false;
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/sign-in";
    options.Cookie.HttpOnly = true;
    // An approved partner who has not paid yet is already signed in: their workspace opens from the subscription page.
    var toSignIn = options.Events.OnRedirectToLogin;
    options.Events.OnRedirectToLogin = async context =>
    {
        if (HttpMethods.IsGet(context.Request.Method) && (await context.HttpContext.AuthenticateAsync("Roamly.Applicant")).Succeeded)
            context.Response.Redirect("/subscriptions");
        else await toSignIn(context);
    };
});
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddTransient<SmtpIdentityEmailSender>();
builder.Services.AddTransient<IEmailSender<RoamlyIdentityUser>>(services => services.GetRequiredService<SmtpIdentityEmailSender>());
builder.Services.AddScoped<AccountMailService>();
builder.Services.AddScoped<EmailCodeService>();
builder.Services.AddSingleton<AccountMailSignal>();
builder.Services.AddHostedService<AccountMailDelivery>();

var app = builder.Build();

if (importAccounts)
{
    await AccountProvisioner.ImportAsync(app.Services, Console.In);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/status/500");
}
app.UseMiddleware<Roamly.Web.Services.ClosedRequestMiddleware>();
app.UseStatusCodePagesWithReExecute("/status/{0}");

app.UseOldAddresses();
app.UseRouting();
var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".vtt"] = "text/vtt";
contentTypes.Mappings[".md"] = "text/plain; charset=utf-8";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypes,
    OnPrepareResponse = context =>
    {
        if (app.Environment.IsDevelopment() && context.File.Name is
            ("i18n.js" or "concierge.js" or "concierge-theme.css" or "concierge-map.svg"))
        {
            context.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseMiddleware<Roamly.Web.Services.BusyDatabaseMiddleware>();
app.MapControllers();

app.Run();
