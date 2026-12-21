using Microsoft.AspNetCore.Mvc;

namespace Roamly.Web.Controllers;

public sealed class JordanGuideController : Controller
{
    public sealed record Stop(string Name, string ArabicName, string Image, string Description, string ArabicDescription, string Source);

    public static IReadOnlyList<Stop> Stops { get; } =
    [
        new("As-Salt", "السلط", "salt.jpg",
            "Walk along Hammam Street past the old limestone buildings and discover the hospitality that earned As-Salt a place on the UNESCO World Heritage List.",
            "تمشَّ في شارع الحمّام بين بيوت الحجر القديمة وتعرّف إلى روح الضيافة التي جعلت السلط جزءًا من قائمة اليونسكو للتراث العالمي.",
            "https://international.visitjordan.com/wheretogo/as-salt/"),
        new("Ajloun", "عجلون", "ajloun.jpg",
            "Pair a visit to Ajloun Castle, built under the Ayyubids, with a forest walk. In nearby Orjan and Rasun, local workshops share traditions such as soap-making and calligraphy.",
            "اجمع بين زيارة قلعة عجلون الأيوبية والمشي بين الأشجار. وفي عرجان وراسون القريبتين، تعرّف إلى ورش محلية مثل صناعة الصابون والخط العربي.",
            "https://international.visitjordan.com/wheretogo/ajloun/"),
        new("Petra", "البتراء", "petra.jpg",
            "Walk through the Siq to the Treasury, then visit Petra Museum to learn how the Nabataeans built and supplied their city.",
            "امشِ عبر السيق وصولًا إلى الخزنة، ثم زر متحف البتراء لتتعرف إلى طريقة بناء الأنباط لمدينتهم وكيف أمّنوا لها المياه.",
            "https://international.visitjordan.com/wheretogo/petra/"),
        new("Wadi Rum", "وادي رم", "wadi-rum.jpg",
            "Explore the protected desert landscape, learn about Bedouin hospitality and leave time for the night sky.",
            "استكشف المشهد الصحراوي في محمية وادي رم، وتعرّف إلى الضيافة البدوية واترك وقتًا لتأمّل سماء الليل.",
            "https://international.visitjordan.com/wheretogo/wadi-rum/")
    ];

    [HttpGet("/jordan/guide")]
    public IActionResult Index() => View(Stops);
}
