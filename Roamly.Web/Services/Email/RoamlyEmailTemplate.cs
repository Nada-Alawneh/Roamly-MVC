using System.Text.Encodings.Web;

namespace Roamly.Web.Services.Email;

internal static class RoamlyEmailTemplate
{
    public static string Render(string title, string message, string? name, string? actionLabel, string? actionUrl, string? language)
    {
        var encode = HtmlEncoder.Default;
        var arabic = language == "ar";
        var lang = arabic ? "ar" : "en";
        var direction = arabic ? "rtl" : "ltr";
        var hello = arabic ? "أهلًا" : "Hi";
        var footer = arabic ? "روملي · رحلة من كل العالم إلى الأردن" : "Roamly · From the whole world to Jordan";
        var greeting = string.IsNullOrWhiteSpace(name) ? "" :
            $"""<p style="margin:0 0 12px">{hello} {encode.Encode(name)}{(arabic ? "،" : ",")}</p>""";
        var button = string.IsNullOrWhiteSpace(actionLabel) || !Uri.TryCreate(actionUrl, UriKind.Absolute, out var destination) ||
            destination.Scheme is not ("http" or "https")
            ? "" :
            $"""<p style="margin:24px 0 0"><a href="{encode.Encode(destination.AbsoluteUri)}" style="display:inline-block;padding:12px 22px;border-radius:8px;background:#e5ac4e;color:#101a2d;font-weight:700;text-decoration:none">{encode.Encode(actionLabel)}</a></p>""";

        return $"""
            <!doctype html>
            <html lang="{lang}" dir="{direction}">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
            <body style="margin:0;padding:0;background:#f2efe7;color:#101a2d;font-family:'Segoe UI',Arial,sans-serif">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f2efe7">
                <tr><td align="center" style="padding:24px 12px">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;background:#fffdf9;border:1px solid #ded5c5;border-radius:16px;overflow:hidden">
                    <tr><td style="background:#101a2d;border-bottom:3px solid #e5ac4e;padding:20px 24px;color:#e5ac4e;font-size:26px;font-weight:800">Roamly</td></tr>
                    <tr><td style="padding:24px;font-size:16px;line-height:1.55">
                      <h1 style="margin:0 0 16px;font-size:24px;line-height:1.25;color:#101a2d">{encode.Encode(title)}</h1>
                      {greeting}
                      <p style="margin:0;white-space:pre-line">{encode.Encode(message)}</p>
                      {button}
                    </td></tr>
                    <tr><td style="padding:14px 24px;background:#f2efe7;font-size:13px;color:#101a2d">{footer}</td></tr>
                  </table>
                </td></tr>
              </table>
            </body>
            </html>
            """;
    }
}
