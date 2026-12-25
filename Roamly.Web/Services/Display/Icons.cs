using Microsoft.AspNetCore.Html;

namespace Roamly.Web.Services.Display;

/// <summary>The few line icons the signed-in pages share, drawn in the colour of the text around them.</summary>
public static class Icons
{
    public static IHtmlContent Svg(string name) => new HtmlString(
        $"""<svg class="ico" viewBox="0 0 24 24" aria-hidden="true" focusable="false">{Path(name)}</svg>""");

    private static string Path(string name) => name switch
    {
        "bell" => """<path d="M6 9.5a6 6 0 0 1 12 0c0 5 2 6.5 2 6.5H4s2-1.5 2-6.500M10 19.500a2.2 2.2 0 0 0 4 0"/>""",
        "ticket" => """<path d="M3 8.500V6h18v2.500a3.5 3.5 0 0 0 0 7V18H3v-2.500a3.5 3.5 0 0 0 0-7ZM14 6v2.500m0 2.500v2m0 2.500V18"/>""",
        "message" => """<path d="M4 5h16v11H10l-5 4v-4H4Z M8 9.500h8M8 12.500h5"/>""",
        "money" => """<path d="M3 7h18v11H3ZM3 11h18M7 15h4"/>""",
        "refund" => """<path d="M8 5 4 9l4 4M4 9h10a5.5 5.5 0 0 1 0 11H9"/>""",
        "home" => """<path d="m4 11 8-7 8 7v9h-5.500v-5.500h-5V20H4Z"/>""",
        "people" => """<path d="M9 11a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7ZM2.5 20c0-4 3-6 6.5-6s6.5 2 6.5 6M16 4.500a3.5 3.5 0 0 1 0 6.500M18 14.500c2.2.8 3.5 2.7 3.5 5.5"/>""",
        "plane" => """<path class="ico__solid" d="M21.5 3.200c-1-1-2.7-.7-3.8.400L14 7.2 4.6 4.6 3 6.200l7.6 4.4-3.7 3.7-2.9-.500L2.7 15l3.7 2.400L8.8 21l1.3-1.3-.5-2.9 3.7-3.7 4.4 7.6 1.6-1.600L16.7 9.900l3.7-3.700c1.1-1.1 2-2.1 1.1-3Z"/>""",
        "gear" => """<path d="M12 15.200a3.2 3.2 0 1 0 0-6.400 3.2 3.2 0 0 0 0 6.400ZM12 3v2.800M12 18.200V21M3 12h2.800M18.200 12H21M5.600 5.600l2 2M16.400 16.400l2 2M18.400 5.600l-2 2M7.600 16.400l-2 2"/>""",
        "user" => """<path d="M12 11.500a4 4 0 1 0 0-8 4 4 0 0 0 0 8ZM4.500 20.500c0-4 3.500-6 7.500-6s7.500 2 7.500 6"/>""",
        "globe" => """<path d="M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18ZM3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18"/>""",
        "out" => """<path d="M10 4H5v16h5M10 12h10M16 8l4 4-4 4"/>""",
        "file" => """<path d="M6 3h8l4 4v14H6ZM14 3v4h4M9 12h6M9 16h6"/>""",
        "chart" => """<path d="M4 20V4M4 20h16M8.500 16v-4M12.500 16V8M16.500 16v-6"/>""",
        "steps" => """<path d="M4 4h6v5H4ZM14 15h6v5h-6ZM7 9v8.500h7M10 6.500h7V15"/>""",
        "box" => """<path d="m12 3 8 4v10l-8 4-8-4V7ZM4 7l8 4 8-4M12 11v10"/>""",
        "calendar" => """<path d="M4 6h16v14H4ZM4 10.500h16M8 3.500V7M16 3.500V7"/>""",
        "handshake" => """<path d="M5 4h10l4 4v12H5ZM8 16c1.500-3 2.500-3 3 0 .8-1.800 1.800-1.800 2.500 0H16M8 9h4"/>""",
        "spark" => """<path d="M12 3.500 13.900 10l6.600 2-6.600 2L12 20.500 10.100 14l-6.600-2 6.600-2Z"/>""",
        "card" => """<path d="M3 6h18v12H3ZM3 10h18M7 14.500h3"/>""",
        "trash" => """<path d="M4 7h16M9 7V4h6v3M6.500 7l1 13h9l1-13M10 11v5.500M14 11v5.500"/>""",
        "check" => """<path d="m5 12.5 4.5 4.500L19 7"/>""",
        _ => """<path d="M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18Zm0 7.500V16m0-8.500v.2"/>"""
    };
}
