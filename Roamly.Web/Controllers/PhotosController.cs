using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Media;

namespace Roamly.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
[Route("photos")]
public sealed class PhotosController(PhotoStore photos, RoamlyDbContext db, UserManager<RoamlyIdentityUser> users) : Controller
{
    [HttpGet("avatars/{name}")]
    public IActionResult Avatar(string name) => Photo(photos.AvatarPath(name));

    // The photo or video of an offer is public, like the offer itself.
    [HttpGet("offers/{name}")]
    public IActionResult Offer(string name) => Photo(photos.OfferPath(name));

    // Food photos are for the suppliers who choose a host, the team that reviews her, and the host herself.
    [HttpGet("food/{host:guid}/{name}")]
    public async Task<IActionResult> Food(Guid host, string name)
    {
        if (!User.IsInRole("Supplier") && !User.IsInRole("Admin") && (await users.GetUserAsync(User))?.AccountId != host) return NotFound();
        return Photo(photos.FoodPath(host, name));
    }

    /// <summary>Changes the signed-in account's own photo, or removes it when no file is sent.</summary>
    [HttpPost("mine")]
    [RequestSizeLimit(PhotoStore.MaxPhotoBytes + 100_000)]
    public async Task<IActionResult> Mine(IFormFile? photo, string? back, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        var account = user is null ? null : await db.Accounts.SingleOrDefaultAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct);
        if (account is null) return Forbid();
        var saved = photo is null ? null : await photos.SaveAvatarAsync(photo, ct);
        if (photo is not null && saved is null) TempData["HostingError"] = "Choose a JPG, PNG or WebP photo under 5 MB.";
        else
        {
            var previous = account.AvatarStorageKey;
            account.AvatarStorageKey = saved;
            await db.SaveChangesAsync(ct);
            photos.DeleteAvatar(previous);
            TempData["HostingNotice"] = saved is null ? "Your photo was removed." : "Your new photo is saved.";
        }
        return LocalRedirect(Url.IsLocalUrl(back) ? back : "/");
    }

    private IActionResult Photo(string? path)
    {
        if (path is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, max-age=86400";
        return PhysicalFile(path, PhotoStore.ContentType(path), enableRangeProcessing: true);
    }
}
