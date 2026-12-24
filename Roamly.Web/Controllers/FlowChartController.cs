using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Admin,Supplier,Agency,Host,Traveler")]
public sealed class FlowChartController : Controller
{
    [HttpGet("/flow-chart")]
    public IActionResult Index() =>
        View(model: new[] { "Admin", "Supplier", "Agency", "Host" }.FirstOrDefault(User.IsInRole) ?? "Traveler");
}
