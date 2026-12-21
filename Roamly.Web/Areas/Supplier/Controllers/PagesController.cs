using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Supplier.Controllers;

[Authorize(Roles = "Supplier")]
[Area("Supplier")]
[Route("supplierDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("index.html")]
    public IActionResult Index() => View();

    [HttpGet("profile.html")]
    public IActionResult Profile() => View();

    [HttpGet("supplier-dashboard.html")]
    public IActionResult SupplierDashboard() => View();
}
