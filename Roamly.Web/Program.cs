using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Services.Catalog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<JordanLocationService>();
builder.Services.AddDbContext<RoamlyDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Roamly")));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}

app.UseRouting();
app.UseStaticFiles();
app.MapControllers();
app.MapGet("/error", () => Results.Problem("The request could not be completed."));

app.Run();
