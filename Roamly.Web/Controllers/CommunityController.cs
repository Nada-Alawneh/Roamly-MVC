using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;

namespace Roamly.Web.Controllers;

[AutoValidateAntiforgeryToken]
[Route("community")]
public sealed class CommunityController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users, IWebHostEnvironment environment) : Controller
{
    public sealed record Media(string Kind, string Url);
    public sealed record Comment(string Author, string Body);
    public sealed record Mention(Guid Id, string Name, string Role, string? Photo);
    public sealed record Post(Guid Id, string Author, string? Photo, string Role, string Body, DateTime Posted, Guid? PartnerId, string? Partner, string? PartnerRole,
        int Likes, bool Liked, List<Media> Media, List<Comment> Comments);
    public sealed record Page(List<Post> Posts, List<Mention> Partners, bool CanPost, bool Reels, Guid? Partner, string? Me, string? MyPhoto);

    // The name shown on a story. Stories shared for friends through the Roamly account keep the friend's name.
    public static string AuthorName(Guid id, string author, string role, IEnumerable<string> media) => id.ToString() switch
    {
        "17bb37d8-71fd-f111-a04c-f89e94f910a9" => "سجى ذيابات",
        "6ef1019a-750b-47e9-82dd-e3377cf00253" => "رغد ذيابات",
        _ when role != "Admin" => author,
        _ => media.Any(url => url is "/shared/assets/video/community/jordan-community-reel-1.mp4" or "/community/media/5ec99cae082b4e86bf09fdd51fc93e66.mp4")
            ? "رحّال الأردن" : "Roamly"
    };

    public static string? ReelCover(string url) => url switch
    {
        "/shared/assets/video/community/jordan-community-reel-1.mp4" => "/shared/assets/video/community/jordan-community-reel-1.jpg",
        "/shared/assets/video/community/jordan-community-reel-2.mp4" => "/shared/assets/video/community/jordan-community-reel-2.jpg",
        _ => null
    };

    [HttpGet("/community")]
    public async Task<IActionResult> Index(bool reels, Guid? partner, CancellationToken ct)
    {
        var actor = await Actor(ct);
        var posts = await db.CommunityPosts.AsNoTracking().Where(row => !row.Author.IsSuspended &&
                (!reels || row.CommunityMedia.Any(media => media.MediaKind == "Video")) &&
                (partner == null || row.PartnerId == partner))
            .OrderByDescending(row => row.CreatedUtc).ThenByDescending(row => row.PostId)
            .Take(50).Select(row => new Post(row.PostId, row.Author.DisplayName, row.Author.AvatarStorageKey, row.Author.RoleCode, row.Body, row.CreatedUtc,
                row.PartnerId, row.Partner != null ? row.Partner.BusinessName : null, row.Partner != null ? row.Partner.Account.RoleCode : null, row.Accounts.Count,
                actor != null && row.Accounts.Any(account => account.AccountId == actor.AccountId),
                row.CommunityMedia.OrderBy(media => media.MediaId).Select(media => new Media(media.MediaKind, media.StorageKey)).ToList(),
                row.CommunityComments.Where(comment => !comment.Author.IsSuspended).OrderByDescending(comment => comment.CommentId).Take(20)
                    .Select(comment => new Comment(comment.Author.DisplayName, comment.Body)).ToList()))
            .ToListAsync(ct);
        var partners = await Partners().OrderBy(row => row.BusinessName)
            .Select(row => new Mention(row.AccountId, row.BusinessName, row.Account.RoleCode, row.Account.AvatarStorageKey)).ToListAsync(ct);
        return View(new Page(posts, partners, actor?.RoleCode == "Traveler", reels, partner, actor?.DisplayName, actor?.AvatarStorageKey));
    }

    [Authorize(Roles = "Traveler")]
    [HttpPost("posts")]
    [RequestSizeLimit(22000000)]
    public async Task<IActionResult> Publish(string? body, Guid? partner, string? videoUrl, IFormFile? attachment, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor?.RoleCode != "Traveler") return Forbid();
        if (body?.Trim() is not { Length: > 0 and <= 1200 } text ||
            (partner != null && !await Partners().AnyAsync(row => row.AccountId == partner, ct)))
            return Notice("Enter a story and choose an available mention.", false);
        var post = new CommunityPost { PostId = Guid.NewGuid(), AuthorId = actor.AccountId, PartnerId = partner, Body = text, Kind = "Story" };
        if (!string.IsNullOrWhiteSpace(videoUrl))
        {
            var id = YouTubeId(videoUrl.Trim());
            if (id is null) return Notice("Use a valid YouTube video link.", false);
            post.CommunityMedia.Add(new CommunityMedium { MediaKind = "Video", StorageKey = "https://www.youtube-nocookie.com/embed/" + id });
        }
        string? saved = null;
        var committed = false;
        try
        {
            if (attachment is { Length: > 0 })
            {
                if (attachment.Length > 20_000_000) return Notice("Choose a photo or video under 20 MB.", false);
                await using var input = attachment.OpenReadStream();
                var header = new byte[12];
                if (await input.ReadAtLeastAsync(header, header.Length, false, ct) != header.Length)
                    return Notice("Choose a supported image or video.", false);
                var extension = DetectFormat(header);
                if (extension is null) return Notice("Choose a supported image or video.", false);
                Directory.CreateDirectory(UploadDirectory);
                var name = Guid.NewGuid().ToString("N") + "." + extension;
                saved = Path.Combine(UploadDirectory, name);
                await using (var output = new FileStream(saved, FileMode.CreateNew, FileAccess.Write))
                {
                    await output.WriteAsync(header, ct);
                    await input.CopyToAsync(output, ct);
                }
                post.CommunityMedia.Add(new CommunityMedium
                {
                    MediaKind = extension is "mp4" or "webm" ? "Video" : "Image",
                    StorageKey = "/community/media/" + name
                });
            }
            db.CommunityPosts.Add(post);
            if (partner is Guid mentionedAccount)
            {
                db.Notifications.Add(new Notification
                {
                    Id = Guid.NewGuid(), AccountId = mentionedAccount, EventKey = $"community:{post.PostId:N}",
                    Channel = "InApp", Status = "Pending",
                    PayloadJson = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        title = "A traveler mentioned you in the community.",
                        link = $"/community#post-{post.PostId}"
                    })
                });
            }
            await db.SaveChangesAsync(ct);
            committed = true;
        }
        finally
        {
            if (!committed && saved is not null) System.IO.File.Delete(saved);
        }
        return Notice("Your story was published.", true, post.PostId);
    }

    [Authorize]
    [HttpPost("posts/{id:guid}/like")]
    public async Task<IActionResult> Like(Guid id, bool liked, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var key = $"roamly-community-like:{id:N}:{actor.AccountId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result=sp_getapplock @Resource={key}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=5000;
            IF @result < 0 THROW 51078, 'Like update is busy.', 1;
            """, ct);
        if (!await db.CommunityPosts.AnyAsync(row => row.PostId == id && !row.Author.IsSuspended, ct)) return NotFound();
        var likes = db.Set<Dictionary<string, object>>("CommunityLike");
        if (liked)
        {
            if (await likes.FindAsync([id, actor.AccountId], ct) is null)
                likes.Add(new Dictionary<string, object> { ["PostId"] = id, ["AccountId"] = actor.AccountId });
            await db.SaveChangesAsync(ct);
        }
        else
        {
            await likes.Where(row => EF.Property<Guid>(row, "PostId") == id &&
                                     EF.Property<Guid>(row, "AccountId") == actor.AccountId).ExecuteDeleteAsync(ct);
        }
        await tx.CommitAsync(ct);
        if (Request.GetTypedHeaders().Accept?.Any(type => type.MediaType == "application/json") == true)
        {
            var count = await likes.CountAsync(row => EF.Property<Guid>(row, "PostId") == id, ct);
            return Json(new { liked, count });
        }
        return Back(id);
    }

    [Authorize]
    [HttpPost("posts/{id:guid}/comment")]
    public async Task<IActionResult> CommentOn(Guid id, string? body, CancellationToken ct)
    {
        var actor = await Actor(ct);
        if (actor is null) return Forbid();
        if (body?.Trim() is not { Length: > 0 and <= 750 } text) return Notice("Enter a comment up to 750 characters.", false, id);
        if (!await db.CommunityPosts.AnyAsync(row => row.PostId == id && !row.Author.IsSuspended, ct)) return NotFound();
        db.CommunityComments.Add(new CommunityComment { PostId = id, AuthorId = actor.AccountId, Body = text });
        await db.SaveChangesAsync(ct);
        return Back(id);
    }

    [HttpGet("media/{name}")]
    public IActionResult Attachment(string name)
    {
        var ext = Path.GetExtension(name);
        if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _) || name != Path.GetFileName(name))
            return NotFound();
        var type = ext switch { ".jpg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp",
            ".mp4" => "video/mp4", ".webm" => "video/webm", _ => null };
        var path = Path.Combine(UploadDirectory, name);
        if (type is null || !System.IO.File.Exists(path)) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(path, type, enableRangeProcessing: true);
    }

    private string UploadDirectory => Path.Combine(environment.ContentRootPath, "App_Data", "community");
    private IQueryable<PartnerProfile> Partners() => db.PartnerProfiles.AsNoTracking()
        .Where(row => row.ReviewStatus == "Approved" && !row.Account.IsSuspended &&
            (row.Account.RoleCode == "Supplier" || row.Account.RoleCode == "Agency"));

    private async Task<Account?> Actor(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated != true || await users.GetUserAsync(User) is not { MustChangePassword: false } user) return null;
        var actor = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(row => row.AccountId == user.AccountId && !row.IsSuspended, ct);
        return actor is not null && User.IsInRole(actor.RoleCode) ? actor : null;
    }

    private IActionResult Back(Guid? id = null) => LocalRedirect("/community" + (id is Guid post ? "#post-" + post : ""));
    private IActionResult Notice(string text, bool success, Guid? id = null)
    {
        TempData[success ? "HostingNotice" : "HostingError"] = text;
        return Back(id);
    }

    private static string? DetectFormat(ReadOnlySpan<byte> header)
    {
        if (header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "png";
        if (header[..3].SequenceEqual(new byte[] { 255, 216, 255 })) return "jpg";
        if (header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return "webp";
        if (header[4..8].SequenceEqual("ftyp"u8)) return "mp4";
        return header[..4].SequenceEqual(new byte[] { 26, 69, 223, 163 }) ? "webm" : null;
    }

    private static string? YouTubeId(string value)
    {
        if (value.Length > 300 || !Uri.TryCreate(value, UriKind.Absolute, out var url) || url.Scheme != "https") return null;
        var path = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var id = url.Host switch
        {
            "youtu.be" when path.Length == 1 => path[0],
            "youtube.com" or "www.youtube.com" or "m.youtube.com" when path is ["shorts", var shortId] => shortId,
            "youtube.com" or "www.youtube.com" or "m.youtube.com" when path is ["watch"] =>
                Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(url.Query)["v"].ToString(),
            _ => null
        };
        return id is { Length: 11 } && id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '_' or '-') ? id : null;
    }
}
