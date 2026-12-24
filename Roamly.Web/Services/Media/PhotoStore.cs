namespace Roamly.Web.Services.Media;

/// <summary>Profile photos and the photos local hosts add of their food. Files stay outside the public web folder.</summary>
public sealed class PhotoStore(IWebHostEnvironment environment)
{
    public const int MaxFoodPhotos = 6;
    public const long MaxPhotoBytes = 5_000_000;

    private string Root => Path.Combine(environment.ContentRootPath, "App_Data", "photos");
    private string Avatars => Path.Combine(Root, "avatars");
    private string Food(Guid host) => Path.Combine(Root, "food", host.ToString("N"));

    /// <summary>Saves the photo and returns the address to keep on the account, or null when the file is not a photo.</summary>
    public async Task<string?> SaveAvatarAsync(IFormFile photo, CancellationToken ct) =>
        await SaveAsync(Avatars, photo, ct) is { } name ? "/photos/avatars/" + name : null;

    public void DeleteAvatar(string? address)
    {
        if (address?.StartsWith("/photos/avatars/", StringComparison.Ordinal) == true && Find(Avatars, Path.GetFileName(address)) is { } path)
            File.Delete(path);
    }

    public IReadOnlyList<string> FoodPhotos(Guid host) => !Directory.Exists(Food(host)) ? [] :
        Directory.EnumerateFiles(Food(host)).Select(path => Path.GetFileName(path)).Where(IsPhotoName).Order(StringComparer.Ordinal)
            .Select(name => $"/photos/food/{host}/{name}").ToList();

    /// <summary>Adds photos up to the limit and returns how many were saved.</summary>
    public async Task<int> AddFoodAsync(Guid host, IEnumerable<IFormFile>? photos, CancellationToken ct)
    {
        var free = MaxFoodPhotos - FoodPhotos(host).Count;
        var saved = 0;
        foreach (var photo in photos ?? [])
        {
            if (saved >= free) break;
            if (await SaveAsync(Food(host), photo, ct) is not null) saved++;
        }
        return saved;
    }

    public void DeleteFood(Guid host, string? name)
    {
        if (Find(Food(host), name) is { } path) File.Delete(path);
    }

    public string? AvatarPath(string name) => Find(Avatars, name);
    public string? FoodPath(Guid host, string name) => Find(Food(host), name);

    public static string ContentType(string path) => Path.GetExtension(path) switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };

    private static string? Find(string folder, string? name) =>
        name is not null && IsPhotoName(name) && Path.Combine(folder, name) is var path && File.Exists(path) ? path : null;

    // Names are made here: the time keeps the order, the random part keeps them private.
    private static bool IsPhotoName(string name) => System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[0-9]{14}-[0-9a-f]{32}\.(jpg|png|webp)\z");

    private static async Task<string?> SaveAsync(string folder, IFormFile photo, CancellationToken ct)
    {
        if (photo.Length is 0 or > MaxPhotoBytes) return null;
        await using var input = photo.OpenReadStream();
        var header = new byte[12];
        if (await input.ReadAtLeastAsync(header, header.Length, false, ct) != header.Length) return null;
        var type = header.AsSpan(0, 3).SequenceEqual(new byte[] { 0xff, 0xd8, 0xff }) ? "jpg"
            : header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) ? "png"
            : header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8) ? "webp" : null;
        if (type is null) return null;
        Directory.CreateDirectory(folder);
        var name = $"{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}.{type}";
        await using var output = new FileStream(Path.Combine(folder, name), FileMode.CreateNew, FileAccess.Write);
        await output.WriteAsync(header, ct);
        await input.CopyToAsync(output, ct);
        return name;
    }
}
