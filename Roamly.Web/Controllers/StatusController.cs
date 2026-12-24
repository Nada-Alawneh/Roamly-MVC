using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Controllers;

// Themed pages for refused, missing and failed requests, so a browser never shows a blank error.
[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StatusController : Controller
{
    [Route("status/{code:int}")]
    public IActionResult Index(int code)
    {
        if (code is < 400 or > 599) code = 404;
        Response.StatusCode = code;
        return View("Index", code);
    }

    [Route("Account/AccessDenied")]
    public IActionResult Denied() => Index(403);
}
