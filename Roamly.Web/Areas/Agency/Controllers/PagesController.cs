using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Agency.Controllers;

[Area("Agency")]
[Route("agencyDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("coordination.html")]
    public IActionResult Coordination() => View();

    [HttpGet("index.html")]
    public IActionResult Index() => View();

    [HttpGet("packages.html")]
    public IActionResult Packages() => View();
}
