using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet("/")]
    [HttpGet("/index.html")]
    public IActionResult Index() => View();
}
