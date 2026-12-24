using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Roamly.Web.Services.Catalog;

/// <summary>Shows a recorded offer title in the selected language, or as written when it has no Arabic title.</summary>
[HtmlTargetElement(Attributes = "offer-title")]
public sealed class OfferTitleTagHelper : TagHelper
{
    public const string ViewDataKey = "ArabicOfferTitles";

    [HtmlAttributeName("offer-title")]
    public string Title { get; set; } = "";

    [HtmlAttributeName("offer-booking")]
    public Guid? Booking { get; set; }

    [HtmlAttributeName("offer-title-arabic")]
    public string? Arabic { get; set; }

    [HtmlAttributeNotBound, ViewContext]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var arabic = Arabic ?? (Booking is Guid id && ViewContext.ViewData[ViewDataKey] is IReadOnlyDictionary<Guid, string> titles
            ? titles.GetValueOrDefault(id) : null);
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Content.SetContent(Title);
        if (string.IsNullOrWhiteSpace(arabic))
        {
            output.Attributes.Add(new TagHelperAttribute("data-user-content"));
            return;
        }
        output.Attributes.SetAttribute("data-text-en", Title);
        output.Attributes.SetAttribute("data-text-ar", arabic);
    }
}
