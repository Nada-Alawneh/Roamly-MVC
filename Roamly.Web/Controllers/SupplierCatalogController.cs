using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roamly.Web.Data;
using Roamly.Web.Data.Entities;
using Roamly.Web.Services.Catalog;
using Roamly.Web.Services.Hosting;
using Roamly.Web.Services.AI;

namespace Roamly.Web.Controllers;

[Authorize(Roles = "Supplier")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("supplierDashboard/catalog")]
public sealed class SupplierCatalogController(RoamlyDbContext db, UserManager<RoamlyIdentityUser> users,
    SupplierCatalogService catalog, HostingService hosting, ServiceOfferTranslator translator) : Controller
{
    public sealed record TeamRow(Guid Id, string Name, string? Email, string? Phone, bool Active, List<short> Branches);
    public sealed record BookingRow(Guid Id, string Title, string Traveler, DateOnly Date, short PartySize, string Status,
        bool SupplierSigned, bool TravelerSigned);
    public sealed record OverviewPage(string? Business, int Drafts, int Published, int HostingPending, int UpcomingBookings, int AwaitingSignature,
        IReadOnlyList<SignatureTask> SignatureTasks);
    public sealed record SignatureTask(Guid Id, string Title, string Traveler, DateOnly Date);
    public sealed record Workspace(PartnerProfile? Profile, IReadOnlyList<Place> Places, IReadOnlyList<ServiceBranch> Branches,
        IReadOnlyList<SupplierCatalogService.CatalogItem> Services, IReadOnlyList<TeamRow> Team,
        IReadOnlyList<HostingService.RequestCard> AcceptedRequests, IReadOnlyList<ServiceEmployee> Assignments,
        IReadOnlyList<BookingRow> Bookings);
    public sealed record OfferInput(Guid? Id, string? Title, string? Description, int PlaceId, short BranchId,
        short Capacity, string? Price, string? PricingUnit, string? Availability, string? MediaUrl, string? MediaKind,
        string? TitleArabic, string? DescriptionArabic, string? AvailabilityArabic);

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct)
    {
        var supplier = await SupplierAsync(ct);
        if (supplier is null) return Forbid();
        var offers = await catalog.Services(supplier.Value).GroupBy(row => row.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() }).ToDictionaryAsync(row => row.Status, row => row.Count, ct);
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, HostingService.JordanTime));
        var awaiting = db.Bookings.AsNoTracking().Where(row => row.PartnerId == supplier && row.ServiceId != null &&
            row.Status == "PendingPayment" && row.PaymentMode != "None" && row.PaymentExpiresUtc > now &&
            !db.AgreementSignatures.Any(signature => signature.AgreementKind == "booking" &&
                signature.AgreementId == row.BookingId && signature.SignerId == supplier));
        await this.ShowArabicTitles(db, await db.Bookings.Where(row => row.PartnerId == supplier).Select(row => row.BookingId).ToListAsync(ct), ct);
        return View(new OverviewPage(await catalog.Profiles(supplier.Value).Select(row => row.BusinessName).SingleOrDefaultAsync(ct),
            offers.GetValueOrDefault("Draft"), offers.GetValueOrDefault("Published"),
            await db.HostingRequests.CountAsync(row => row.SupplierId == supplier && row.Status == "Pending", ct),
            await db.Bookings.CountAsync(row => row.PartnerId == supplier && row.Status == "Confirmed" && row.ServiceDate >= today, ct),
            await awaiting.CountAsync(ct),
            await awaiting.OrderBy(row => row.PaymentExpiresUtc).ThenBy(row => row.BookingId).Take(5)
                .Select(row => new SignatureTask(row.BookingId, row.OfferTitle, row.Traveler.DisplayName, row.ServiceDate))
                .ToListAsync(ct)));
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var supplierId = await SupplierAsync(ct);
        if (supplierId is null) return Forbid();
        var id = supplierId.Value;
        if (TempData["SupplierOfferDraft"] is string pending)
            ViewData["SupplierOfferDraft"] = JsonSerializer.Deserialize<OfferInput>(pending);
        var requests = await hosting.ListAsync(id, ct);
        var offers = await catalog.ListAsync(id, ct);
        var team = await db.Employees.AsNoTracking().Where(row => row.SupplierId == id).OrderBy(row => row.DisplayName)
            .Select(row => new TeamRow(row.EmployeeId, row.DisplayName, row.WorkEmail, row.WorkPhone, row.IsActive,
                row.EmployeeBranches.Select(branch => branch.BranchId).ToList())).ToListAsync(ct);
        await this.ShowArabicTitles(db, await db.Bookings.Where(row => row.PartnerId == id).Select(row => row.BookingId).ToListAsync(ct), ct);
        return View(new Workspace(await catalog.Profiles(id).AsNoTracking().SingleOrDefaultAsync(ct),
            await NarrativePlaceOptions.Load(db, ct, offers.Select(offer => offer.PlaceId).Distinct().ToArray()),
            await db.ServiceBranches.AsNoTracking().Include(row => row.Category).OrderBy(row => row.CategoryId).ThenBy(row => row.BranchId).ToListAsync(ct),
            offers, team,
            requests.Where(row => row.Status == "Accepted" && row.ServiceId == null && row.StartsUtc > DateTime.UtcNow).ToList(),
            await db.ServiceEmployees.AsNoTracking().Where(row => row.SupplierId == id).ToListAsync(ct),
            await db.Bookings.AsNoTracking().Where(row => row.PartnerId == id && row.ServiceId != null &&
                    (row.ConfirmedUtc != null || (row.Status == "PendingPayment" && row.PaymentMode != "None" && row.PaymentExpiresUtc > DateTime.UtcNow)))
                .OrderByDescending(row => row.Status == "PendingPayment").ThenByDescending(row => row.ServiceDate)
                .Select(row => new BookingRow(row.BookingId, row.OfferTitle, row.Traveler.DisplayName, row.ServiceDate, row.PartySize, row.Status,
                    db.AgreementSignatures.Any(signature => signature.AgreementKind == "booking" && signature.AgreementId == row.BookingId && signature.SignerId == id),
                    db.AgreementSignatures.Any(signature => signature.AgreementKind == "booking" && signature.AgreementId == row.BookingId && signature.SignerId == row.TravelerId)))
                .ToListAsync(ct)));
    }

    [AllowAnonymous]
    [HttpGet("/experiences/local")]
    public async Task<IActionResult> PublicCatalog(CancellationToken ct) => View("PublicCatalog", await catalog.PublicAsync(ct));

    [HttpPost("profile")]
    public async Task<IActionResult> Profile(string? businessName, string? registrationNumber, string? phone, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        businessName = businessName?.Trim();
        registrationNumber = registrationNumber?.Trim();
        phone = phone?.Trim();
        if (businessName is not { Length: > 0 and <= 160 } || phone?.Length > 32)
            return Feedback("Check your business name and contact number.");

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var profile = await db.PartnerProfiles.SingleOrDefaultAsync(row => row.AccountId == id, ct);
        if (profile is null)
        {
            if (registrationNumber is not { Length: > 0 and <= 100 })
                return Feedback("Enter the registration number for your approved supplier account.");
            profile = new PartnerProfile { AccountId = id.Value, RegistrationNumber = registrationNumber, ReviewStatus = "Approved" };
            db.PartnerProfiles.Add(profile);
        }
        if (profile.ReviewStatus != "Approved") return Forbid();
        profile.BusinessName = businessName;
        profile.ContactPhone = phone;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Feedback("Supplier profile saved.", true);
    }

    [HttpPost("team")]
    public async Task<IActionResult> Team(Guid? employeeId, string? name, string? email, string? phone,
        short[]? branches, bool active, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        name = name?.Trim();
        email = email?.Trim();
        phone = phone?.Trim();
        var selected = (branches ?? []).Distinct().ToArray();
        if (name is not { Length: > 0 and <= 120 } || phone?.Length > 32 ||
            (email is { Length: > 0 } && (email.Length > 254 || !new EmailAddressAttribute().IsValid(email))) ||
            selected.Length == 0 || await db.ServiceBranches.CountAsync(row => selected.Contains(row.BranchId), ct) != selected.Length)
            return Feedback("Check the team member's name, contact details and service branches.");
        if (!await catalog.Profiles(id.Value).AnyAsync(ct)) return Feedback("Save your supplier profile first.");

        var employee = employeeId is null ? new Employee { SupplierId = id.Value } :
            await db.Employees.Include(row => row.EmployeeBranches)
                .SingleOrDefaultAsync(row => row.EmployeeId == employeeId && row.SupplierId == id, ct);
        if (employee is null) return NotFound();
        var removed = employee.EmployeeBranches.Where(branch => !selected.Contains(branch.BranchId)).ToList();
        var oldBranches = removed.Select(branch => branch.BranchId).ToArray();
        if (oldBranches.Length > 0 && await db.ServiceEmployees.AnyAsync(row =>
                row.EmployeeId == employee.EmployeeId && oldBranches.Contains(row.BranchId), ct))
            return Feedback("Remove the existing service assignment before removing its branch.");
        db.EmployeeBranches.RemoveRange(removed);
        foreach (var branch in selected.Except(employee.EmployeeBranches.Select(row => row.BranchId)))
            employee.EmployeeBranches.Add(new EmployeeBranch { BranchId = branch });
        employee.DisplayName = name;
        employee.WorkEmail = string.IsNullOrEmpty(email) ? null : email;
        employee.WorkPhone = string.IsNullOrEmpty(phone) ? null : phone;
        employee.IsActive = active;
        if (employeeId is null) db.Employees.Add(employee);
        await db.SaveChangesAsync(ct);
        return Feedback("Team member saved.", true);
    }

    [HttpPost("service")]
    public async Task<IActionResult> Service(OfferInput input, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        var title = input.Title?.Trim();
        var description = input.Description?.Trim();
        var availability = input.Availability?.Trim();
        var mediaUrl = input.MediaUrl?.Trim();
        if (!ModelState.IsValid || title is not { Length: > 0 and <= 160 } ||
            description is not { Length: > 0 and <= 2000 } || availability?.Length > 500 ||
            input.PricingUnit is not ("Person" or "Group" or "Vehicle") || input.Capacity is < 1 or > 100 ||
            !TryPrice(input.Price, out var price) ||
            !SafeMedia(mediaUrl, input.MediaKind) ||
            !await db.Places.AnyAsync(row => row.PlaceId == input.PlaceId && row.IsActive, ct) ||
            !await db.ServiceBranches.AnyAsync(row => row.BranchId == input.BranchId, ct))
            return Feedback("Check the service details, price and media link.");
        if (!await catalog.Profiles(id.Value).AnyAsync(ct)) return Feedback("Save your supplier profile first.");

        var service = input.Id is null ? new SupplierService { ServiceId = Guid.NewGuid(), SupplierId = id.Value, Status = "Draft" } :
            await catalog.Services(id.Value).SingleOrDefaultAsync(row => row.ServiceId == input.Id, ct);
        if (service is null || service.Status == "Archived") return NotFound();
        if (input.Id is not null && await db.HostingRequests.AnyAsync(row => row.ServiceId == input.Id, ct))
            return Feedback("The linked hosting experience keeps its agreed details.");
        if (input.Id is not null && !string.Equals(service.CurrencyCode, "JOD", StringComparison.Ordinal))
            return Feedback("Only JOD offers can be edited in this workspace.");
        if (input.Id is not null && service.BranchId != input.BranchId)
            return Feedback("Create a new draft to use a different service branch.");

        var source = new ServiceOfferTranslator.Text(title, description, availability);
        var sourceArabic = ServiceOfferTranslator.IsArabic(description);
        var existingEnglish = new ServiceOfferTranslator.Text(service.Title, service.Description, service.AvailabilityNotes);
        var existingArabic = new ServiceOfferTranslator.Text(service.TitleArabic!, service.DescriptionArabic!, service.AvailabilityArabic);
        var counterpart = sourceArabic ? existingEnglish : existingArabic;
        var supplied = !sourceArabic &&
            input.TitleArabic?.Trim() is { Length: > 0 and <= 160 } suppliedTitle &&
            input.DescriptionArabic?.Trim() is { Length: > 0 and <= 2000 } suppliedDescription &&
            (string.IsNullOrWhiteSpace(availability) || input.AvailabilityArabic?.Trim() is { Length: > 0 and <= 500 })
            ? new ServiceOfferTranslator.Text(suppliedTitle, suppliedDescription, input.AvailabilityArabic?.Trim())
            : null;
        if (supplied is not null) counterpart = supplied;
        else if (source != (sourceArabic ? existingArabic : existingEnglish) ||
            string.IsNullOrWhiteSpace(counterpart.Title) || string.IsNullOrWhiteSpace(counterpart.Description) ||
            (!string.IsNullOrWhiteSpace(source.Availability) && string.IsNullOrWhiteSpace(counterpart.Availability)))
        {
            counterpart = await translator.TranslateAsync(source, !sourceArabic, ct);
            if (counterpart is null)
            {
                TempData["SupplierOfferDraft"] = JsonSerializer.Serialize(input with
                    { TitleArabic = null, DescriptionArabic = null, AvailabilityArabic = null },
                    new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                TempData["HostingError"] = "Translation is unavailable. Your entries are still in the form. Try saving again shortly.";
                return LocalRedirect(input.Id is Guid serviceId ? $"/supplierDashboard/catalog#service-{serviceId}" : "/supplierDashboard/catalog#new-service");
            }
        }
        var english = sourceArabic ? counterpart : source;
        var arabic = sourceArabic ? source : counterpart;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        service.Title = english.Title;
        service.Description = english.Description;
        service.TitleArabic = arabic.Title;
        service.DescriptionArabic = arabic.Description;
        service.AvailabilityArabic = arabic.Availability;
        service.PlaceId = input.PlaceId;
        service.BranchId = input.BranchId;
        service.Capacity = input.Capacity;
        service.CurrencyCode = "JOD";
        service.PriceMinor = price;
        service.PricingUnit = input.PricingUnit;
        service.AvailabilityNotes = english.Availability;
        service.UpdatedUtc = DateTime.UtcNow;
        if (input.Id is null) db.SupplierServices.Add(service);
        await db.SaveChangesAsync(ct);
        var media = await db.OfferMedia.SingleOrDefaultAsync(row => row.ServiceId == service.ServiceId && row.SortOrder == 0, ct);
        if (string.IsNullOrEmpty(mediaUrl))
        {
            if (media is not null) db.OfferMedia.Remove(media);
        }
        else
        {
            if (media is null)
            {
                media = new OfferMedium { ServiceId = service.ServiceId };
                db.OfferMedia.Add(media);
            }
            media.StorageKey = mediaUrl;
            media.MediaKind = input.MediaKind!;
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["HostingNotice"] = input.Id is null ? "Service saved as a draft." : "Service saved.";
        return LocalRedirect($"/supplierDashboard/catalog#service-{service.ServiceId}");
    }

    [HttpPost("hosting-draft")]
    public async Task<IActionResult> HostingDraft(Guid requestId, int placeId, string? description,
        string? price, string? imageUrl, string? title, string? titleArabic, string? descriptionArabic,
        string? titleEnglish, string? descriptionEnglish, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        description = description?.Trim();
        imageUrl = imageUrl?.Trim();
        if (description is not { Length: > 0 and <= 2000 } || title?.Trim() is not { Length: > 0 and <= 160 } cleanTitle ||
            !TryPrice(price, out var amount) || !SafeMedia(imageUrl, "Image"))
            return Feedback("Check the cooking experience description, price and image link.");
        if (!await db.HostingRequests.AnyAsync(row => row.Id == requestId && row.SupplierId == id && row.Status == "Accepted"
            && row.ServiceId == null && row.StartsUtc > DateTime.UtcNow, ct)) return NotFound();
        var sourceArabic = ServiceOfferTranslator.IsArabic(description);
        var source = new ServiceOfferTranslator.Text(cleanTitle, description, null);
        var manualTitle = sourceArabic ? titleEnglish : titleArabic;
        var manualDescription = sourceArabic ? descriptionEnglish : descriptionArabic;
        var translated = manualTitle?.Trim() is { Length: > 0 and <= 160 } otherTitle &&
            manualDescription?.Trim() is { Length: > 0 and <= 2000 } otherDescription
            ? new ServiceOfferTranslator.Text(otherTitle, otherDescription, null)
            : await translator.TranslateAsync(source, !sourceArabic, ct);
        if (translated is null) return Feedback("Translation is unavailable. Enter the other language under Optional translation and save again.");
        var english = sourceArabic ? translated : source;
        var arabic = sourceArabic ? source : translated;
        var service = await catalog.DraftFromHostingAsync(id.Value, requestId, placeId, english.Description, amount,
            string.IsNullOrEmpty(imageUrl) ? null : imageUrl, ct, arabic.Title, arabic.Description, english.Title);
        return service is not null ? Feedback("Cooking experience linked and saved as a draft.", true) :
            Feedback("Check that the hosting request is accepted and upcoming, and that your supplier profile and area are saved.");
    }

    [HttpPost("assignment")]
    public async Task<IActionResult> Assignment(Guid serviceId, Guid[]? team, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        var selected = (team ?? []).Distinct().ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var service = await catalog.Services(id.Value).AsNoTracking().SingleOrDefaultAsync(row => row.ServiceId == serviceId, ct);
        if (service is null) return NotFound();
        var eligible = await db.Employees.CountAsync(employee => employee.SupplierId == id && employee.IsActive &&
            selected.Contains(employee.EmployeeId) && employee.EmployeeBranches.Any(branch => branch.BranchId == service.BranchId), ct);
        if (eligible != selected.Length) return Feedback("Assign active team members from the matching service branch.");
        var current = await db.ServiceEmployees.Where(row => row.ServiceId == serviceId).ToListAsync(ct);
        db.ServiceEmployees.RemoveRange(current.Where(row => !selected.Contains(row.EmployeeId)));
        var assigned = current.Select(row => row.EmployeeId);
        foreach (var employeeId in selected.Except(assigned))
        {
            db.ServiceEmployees.Add(new ServiceEmployee
            {
                ServiceId = serviceId, SupplierId = id.Value, EmployeeId = employeeId, BranchId = service.BranchId
            });
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Feedback("Service team saved.", true);
    }

    [HttpPost("publication")]
    public async Task<IActionResult> Publication(Guid serviceId, bool publish, CancellationToken ct)
    {
        var id = await SupplierAsync(ct);
        if (id is null) return Forbid();
        return await catalog.SetPublicationAsync(id.Value, serviceId, publish, ct)
            ? Feedback(publish ? "Service published." : "Service unpublished.", true)
            : Feedback("Publishing requires paid registration, an active subscription and an available service.");
    }

    private async Task<Guid?> SupplierAsync(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return null;
        return await db.Accounts.Where(account => account.AccountId == user.AccountId && account.RoleCode == "Supplier" &&
                !account.IsSuspended && db.AccountReviews.Where(row => row.AccountId == account.AccountId)
                    .OrderByDescending(row => row.CreatedUtc).Select(row => row.Status).FirstOrDefault() == "Approved")
            .Select(row => (Guid?)row.AccountId).SingleOrDefaultAsync(ct);
    }

    private IActionResult Feedback(string message, bool saved = false)
    {
        TempData[saved ? "HostingNotice" : "HostingError"] = message;
        return RedirectToAction(nameof(Index));
    }

    private static bool TryPrice(string? input, out long minor)
    {
        minor = 0;
        if (!decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            amount is <= 0 or > 100000 || amount * 1000 != decimal.Truncate(amount * 1000)) return false;
        minor = (long)(amount * 1000);
        return true;
    }

    private static bool SafeMedia(string? url, string? kind) => string.IsNullOrEmpty(url) ||
        (kind is "Image" or "Video" && url.Length <= 450 && Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
         uri.Scheme == "https" && string.IsNullOrEmpty(uri.UserInfo));
}
