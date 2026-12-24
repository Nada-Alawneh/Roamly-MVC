<p align="center">
  <img src="docs/images/banner.jpg" alt="Roamly: plan, book and enjoy your trip in Jordan" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-111B30?style=flat-square" alt=".NET 10">
  <img src="https://img.shields.io/badge/ASP.NET_Core-MVC-111B30?style=flat-square" alt="ASP.NET Core MVC">
  <img src="https://img.shields.io/badge/SQL_Server-EF_Core_10-111B30?style=flat-square" alt="SQL Server with EF Core 10">
  <img src="https://img.shields.io/badge/AI-Ollama-E5AC4E?style=flat-square" alt="AI with Ollama">
  <img src="https://img.shields.io/badge/Languages-Arabic_and_English-E5AC4E?style=flat-square" alt="Arabic and English">
</p>

<p align="center">
  <a href="#about-roamly">About</a> ·
  <a href="#project-files">Project files</a> ·
  <a href="#how-it-works">How it works</a> ·
  <a href="#run-the-project">Run the project</a> ·
  <a href="#project-status">Status</a> ·
  <a href="#بالعربي">بالعربي</a>
</p>

## About Roamly

**Roamly is a website in Arabic and English for planning and booking trips in Jordan.**

One trip can need a guide, a driver, a hotel, a travel agency and a local family. With separate chats, the price and the last change are easy to lose. Roamly keeps the chat, price, agreement and invoice together with the booking.

![Three ways to travel: a personal plan, a local service or a full package](docs/images/three-ways.png)

## Project files

| Documentation | Presentation |
| :---: | :---: |
| <a href="docs/roamly-docs/Roamly_Documentation.pdf"><img src="docs/images/documentation-cover.jpg" alt="Documentation cover" width="400"></a> | <a href="docs/roamly-docs/Roamly_Presentation.pdf"><img src="docs/images/presentation-cover.jpg" alt="Presentation cover" width="400"></a> |
| The full project report | A short introduction in 11 slides |
| [Read the PDF](docs/roamly-docs/Roamly_Documentation.pdf) · [Word file](docs/roamly-docs/Roamly_Documentation.docx) | [View the PDF](docs/roamly-docs/Roamly_Presentation.pdf) · [PowerPoint file](docs/roamly-docs/Roamly_Presentation.pptx) |

## Five accounts, one website

AI suggests and summarizes. **The person always decides.**

| Account | What they do | How AI helps |
| --- | --- | --- |
| 🧳 **Traveler** | Plans, books, signs and pays | Suggests a plan for each day |
| 🧭 **Supplier** | Offers local services and invites hosts | Helps write a service |
| 🏢 **Travel agency** | Builds full packages, day by day | Reviews the itinerary |
| 🍲 **Local host** | Cooks with guests and receives the full agreed fee | Summarizes the request |
| 🛡️ **Admin** | Checks partners, refunds and booking problems | Summarizes the application |

Everyone can also explore 126 places in Jordan, local food, stories and community posts.

## How it works

Every booking starts in the same way. A service and a package then follow a different order.

![Booking steps: choose, review and reserve, then sign and pay](docs/images/booking-flow.png)

If something must change, the first booking stays in place until the traveler accepts the change.

### Where does the money go?

Two people book a cooking experience for 70 JOD. Roamly takes 20%, and the host receives the full agreed fee.

![70 JOD: supplier 28, local host 28 and Roamly 14](docs/images/payment-share.png)

> [!NOTE]
> **Payment is a simulation.** The checkout uses the JoPACC name, but it is not connected to a bank and no money moves.

## Technology

| Part | Tools |
| --- | --- |
| Pages | Razor, HTML, CSS and JavaScript |
| Server | C# and ASP.NET Core MVC on .NET 10 |
| Accounts | ASP.NET Core Identity |
| Database | SQL Server and Entity Framework Core 10 |
| AI | Ollama with the `gemma3:4b` model |
| Email | SMTP |
| Browser tests | Playwright with Microsoft Edge |

<details>
<summary><b>See how the parts connect</b></summary>
<br>

![Browser, Roamly website, main parts, database and outside services](docs/images/architecture.png)

</details>

## Run the project

**You need:** Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download), SQL Server and, for the AI features, [Ollama](https://ollama.com).

**1. Get the project**

```powershell
git clone https://github.com/Nada-Alawneh/Roamly-MVC.git
cd Roamly-MVC
dotnet restore
```

**2. Create the database**

```powershell
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\Roamly.Web
```

This creates a database named `RoamlyMvc` on the local SQL Server, using your Windows account. If your server has another name, change `ConnectionStrings:Roamly` in your settings.

**3. Start the website**

```powershell
dotnet run --project .\Roamly.Web --launch-profile http
```

Open **http://localhost:5219**. In Visual Studio, open `Roamly.sln`, choose `Roamly.Web` and run the `http` profile.

**4. Turn on AI and email (optional)**

For AI, start Ollama and install the model:

```powershell
ollama pull gemma3:4b
```

If the AI is off, the trip planner gives a basic plan that the traveler can edit. For email, add the `Smtp` settings as described in the [accounts guide](docs/phase-03-authentication.md).

> [!IMPORTANT]
> Keep passwords and keys in .NET user secrets. Do not add them to the source code.

## Project folders

| Folder | What is inside |
| --- | --- |
| [`Roamly.Web/Areas`](Roamly.Web/Areas) | Pages for each type of account |
| [`Roamly.Web/Controllers`](Roamly.Web/Controllers) | The actions behind the pages |
| [`Roamly.Web/Services`](Roamly.Web/Services) | AI, agreements, email, hosting, catalog and payments |
| [`Roamly.Web/Data`](Roamly.Web/Data) | Database tables and migrations |
| [`Roamly.Web/wwwroot`](Roamly.Web/wwwroot) | Styles, scripts, photos and videos |
| [`qa`](qa) | Browser tests |
| [`docs`](docs) | Guides, report and presentation |

## Project status

| Part | Today |
| --- | --- |
| Main steps for the five accounts | ✅ Tested in English on a desktop size and Arabic on a phone size |
| AI trip plans | ✅ Work with Ollama on the local computer |
| Payment | 🟡 Simulation only |
| Two partners paying for a plan at the same moment | 🟠 One may see an error. Needs a fix |
| Public website and mobile app | ⚪ Not available yet |

The last full test was on 24 December 2026.

**More details:** [Roadmap](docs/roadmap.md) · [Test guide](docs/phase-10-verification.md) · [Test checklist](QA_CHECKLIST.md)

## بالعربي

<div dir="rtl">

**روملي موقع بالعربي والإنجليزي لتخطيط وحجز الرحلات في الأردن.**

بيجمع المسافر والمزوّد ومكتب السياحة والمضيفة المحلية والأدمن بمكان واحد. المسافر بيختار خطة شخصية، أو خدمة محلية، أو باقة كاملة. والشات والسعر والاتفاقية والفاتورة بتضل كلها مع الحجز.

- الذكاء الاصطناعي بيقترح وبيلخّص، والقرار دايمًا للشخص.
- المضيفة بتسجّل مجانًا وبتاخد أجرها المتفق عليه كامل.
- أي تغيير على الحجز بيحتاج موافقة المسافر.
- الدفع حاليًا محاكاة، وما في أي مبلغ حقيقي بينخصم.

للتفاصيل: [ملف التوثيق](docs/roamly-docs/Roamly_Documentation.pdf) و[البرزنتيشن](docs/roamly-docs/Roamly_Presentation.pdf).

</div>

---

<p align="center"><b>Roamly</b><br>From the whole world to Jordan · من كل العالم إلى الأردن</p>
