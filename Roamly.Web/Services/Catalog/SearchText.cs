namespace Roamly.Web.Services.Catalog;

public static class SearchText
{
    // Arabic is often typed without marks or hamzas, so "عمان" has to find "عمّان".
    public static string Normalize(string value) => string.Concat(value.ToLowerInvariant().Where(ch => ch is not (>= '\u064B' and <= '\u0652') and not '\u0640'))
        .Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ة', 'ه').Replace('ى', 'ي');
}
