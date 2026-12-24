using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Host.Controllers;

[Area("Host")]
[Authorize(Roles = "Host")]
public sealed class PagesController : Controller
{
    [HttpGet("/hostDashboard/index.html")]
    public IActionResult Index() => LocalRedirect("/hosting/overview");

    [HttpPost("/hostDashboard/requests/decision")]
    [ValidateAntiForgeryToken]
    public IActionResult Decide(Guid id) => LocalRedirect($"/hosting/{id}");
}
