using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Areas.Supplier.Controllers;

[Authorize(Roles = "Supplier")]
[Area("Supplier")]
[Route("supplierDashboard")]
public sealed class PagesController : Controller
{
    [HttpGet("index.html")]
    public IActionResult Index() => LocalRedirect("/supplierDashboard/catalog/overview");

    [HttpGet("profile.html")]
    public IActionResult Profile() => LocalRedirect("/supplierDashboard/catalog#supplier-profile");

    [HttpGet("supplier-dashboard.html")]
    public IActionResult SupplierDashboard() => LocalRedirect("/supplierDashboard/catalog/overview");
}
