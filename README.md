<p align="center">
  <img src="docs/images/banner.jpg" alt="Roamly: plan, book and enjoy your trip in Jordan" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-101B30?style=flat-square" alt=".NET 10">
  <img src="https://img.shields.io/badge/ASP.NET_Core-MVC-101B30?style=flat-square" alt="ASP.NET Core MVC">
  <img src="https://img.shields.io/badge/SQL_Server-EF_Core_10-101B30?style=flat-square" alt="SQL Server with EF Core 10">
  <img src="https://img.shields.io/badge/AI-Ollama-C49A49?style=flat-square" alt="AI with Ollama">
  <img src="https://img.shields.io/badge/Languages-Arabic_and_English-C49A49?style=flat-square" alt="Arabic and English">
</p>

<p align="center">
  <a href="#the-story">The story</a> ·
  <a href="#who-is-in-the-story">Who is in it</a> ·
  <a href="#the-rules-of-the-road">The rules</a> ·
  <a href="#behind-the-scenes">Behind the scenes</a> ·
  <a href="#run-roamly">Run Roamly</a> ·
  <a href="#read-more">Read more</a>
</p>

**Roamly is a website in Arabic and English for planning and booking trips in Jordan.** This page tells you what it does by following one traveler from the first idea to the last receipt.

<br>

## The story

![One trip, six stops: dream, plan, choose, agree, pay and go](docs/images/journey.png)

> Lina and the other people here are made up. The steps, prices and rules are the real ones on the website.

### Before Roamly

Lina wants to visit Jordan with a friend. She needs a guide, a driver, a hotel and, if she is lucky, a family that will teach her to cook maqluba.

That means five people in five chats. After a week she cannot answer three simple questions. *What is the final price? Who agreed? What changed since yesterday?*

Roamly puts all of them in one place.

### 1. Dream

Lina opens the **Jordanian Narrative**. It tells the country as one story in 15 places, from Amman to Azraq. Each place has its own page with a photo, a short story, three stops to walk and a few tips. One button shows what she can book there.

She also visits **Our food**, with 13 Jordanian dishes, and the **Community**, where people share their own trips. She has not created an account yet, and she does not need one.

### 2. Plan

She answers three short steps: where from, when and with whom, and what she enjoys. AI chooses from a checked list of real places and prepares each day. Lina can change any day and save the trip.

Planning is free. If the AI does not answer, she still gets a basic plan to edit.

### 3. Choose

![Three ways to travel: a personal plan, a local service or a full package](docs/images/three-ways.png)

Lina likes an evening with **Um Khaled**, a local host in Ajloun. The supplier **Ajloun Trails** offers it for 35 JOD per person.

She never has to guess if there is room. Every offer shows its seats.

![Seats left, only 2 seats left, and sold out](docs/images/seats.png)

A full offer stays in the list, but it is paused. If only one day is full, Roamly suggests the next free day.

### 4. Agree

Um Khaled said yes long before Lina arrived. She saw the dish, the date, the number of guests and her full fee, asked a question in the chat, and then accepted.

Now Lina reserves. Her seats are held for 24 hours while she and the supplier sign the same terms. Roamly keeps a copy of exactly what they signed. The partners sign with each other first: the host with the supplier, and the supplier with the travel agency. Until they do, travelers see the offer but cannot book it.

### 5. Pay

Payment opens only after both sides sign. Two guests pay 70 JOD, and everyone can see where it goes.

![Two guests pay 70 JOD: 28 for the host, 28 for the supplier and 14 for Roamly](docs/images/money.png)

> [!NOTE]
> **Payment is a simulation.** The checkout uses the JoPACC name, but it is not connected to a bank and no money moves.

### 6. Go

The booking is confirmed and the invoice is ready to print. All that is left is to turn the pot over and eat.

### And if something goes wrong?

Before payment, either side can cancel and the seats become free.

After a booking is confirmed there is one clear path. The traveler or the provider writes the reason, and the admin decides. If the answer is yes, the booking is cancelled and the full amount is returned. If it is no, the booking stays as it was.

<br>

## Who is in the story

Each person signs in to their own workspace. The assistant suits the role: it explains the steps and opens the right page. **It never accepts, pays or publishes. The person always decides.**

| Account | What they do | How AI helps |
| --- | --- | --- |
| 🧳 **Traveler** | Plans, books, signs and pays | Suggests a plan for each day |
| 🧭 **Supplier** | Offers local services and invites hosts | Helps write a service |
| 🏢 **Travel agency** | Builds full packages, day by day | Reviews the itinerary |
| 🍲 **Local host** | Cooks with guests at home | Summarizes the request |
| 🛡️ **Admin** | Checks partners and decides refunds | Summarizes the application |

Suppliers, agencies, hosts and the admin start their day on a dashboard with charts from their own records. Every role also has a flow chart page that shows its journey.

**How an agency joins the story.** It builds a package day by day, asks suppliers for a price on each activity and publishes when everything is ready. If Lina wants something different, she asks for a change and receives a private offer made for her.

<br>

## The rules of the road

![Reserve, sign, pay and confirm, with the paths for cancelling and refunds](docs/images/booking-flow.png)

A service and a package follow the same steps.

| Rule | In short |
| --- | --- |
| **Holding seats** | 24 hours to sign and pay, then the seats are free again |
| **Commission** | Roamly keeps 20% of each booking. The traveler pays the listed price and nothing extra |
| **Host fee** | The host receives the full agreed fee |
| **New partners** | Email code, admin approval, then a new password |
| **Supplier and agency plans** | 33 USD once, then 55 USD a month or 550 USD a year |
| **Travelers and hosts** | No registration fee and no subscription |
| **Privacy** | Only the two people in a chat can read it, and each person opens only their own records |

<br>

## Behind the scenes

| Part | Built with |
| --- | --- |
| Pages | Razor, HTML, CSS and JavaScript, with a full right-to-left Arabic view |
| Server | C# and ASP.NET Core MVC on .NET 10 |
| Accounts | ASP.NET Core Identity |
| Data | SQL Server and Entity Framework Core 10, with 46 Roamly tables and 126 places |
| AI | Ollama on the local computer: `qwen3.5:9b` for plans and answers, `gemma3:4b` for translation and writing help |

```text
Roamly-MVC
├── Roamly.Web
│   ├── Areas         Traveler pages, such as the Jordanian Narrative
│   ├── Controllers   Requests: planning, bookings, hosting, refunds and more
│   ├── Data          Tables, places and database migrations
│   ├── Services      Rules: seats, agreements, payments, AI and email
│   ├── Views         Pages for the five accounts
│   └── wwwroot       Styles, scripts and pictures
└── docs              Report, slides and the pictures on this page
```

<br>

## Run Roamly

**You need** Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and SQL Server on `localhost`.

**1. Get the project and create the database**

```powershell
git clone https://github.com/Nada-Alawneh/Roamly-MVC.git
cd Roamly-MVC
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\Roamly.Web
```

**2. Start the website**

```powershell
dotnet run --project .\Roamly.Web --launch-profile http
```

Then open **http://localhost:5219**. A new database has the places, prices and categories. Offers appear after partners join and publish them.

**3. Turn on AI (optional)**

Install [Ollama](https://ollama.com), then download the two models.

```powershell
ollama pull qwen3.5:9b
ollama pull gemma3:4b
```

**4. Add your settings (optional)**

| Setting | What it controls |
| --- | --- |
| `ConnectionStrings:Roamly` | The database, if SQL Server is not on `localhost` |
| `Ollama:BaseUrl` | The address of the AI service |
| `Smtp` | Email for codes, decisions and invoices |
| `Payments:EnableSimulation` | The test checkout |

Keep private values in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), never in the source code.

<br>

## What works, and what comes next

The full journey was tested with the five accounts, in Arabic and English and on phone and desktop sizes. Roamly runs on a local computer today. Real payments, a public address, tests with real mailboxes and trips with real travelers come next.

<br>

## Read more

| Documentation | Presentation |
| :---: | :---: |
| <a href="docs/roamly-docs/Roamly_Documentation.pdf"><img src="docs/images/documentation-cover.jpg" alt="Documentation cover" width="400"></a> | <a href="docs/roamly-docs/Roamly_Presentation.pdf"><img src="docs/images/presentation-cover.jpg" alt="Presentation cover" width="400"></a> |
| The full project report | A short introduction in 12 slides |
| [Read the PDF](docs/roamly-docs/Roamly_Documentation.pdf) · [Word file](docs/roamly-docs/Roamly_Documentation.docx) | [View the PDF](docs/roamly-docs/Roamly_Presentation.pdf) · [PowerPoint file](docs/roamly-docs/Roamly_Presentation.pptx) |

Photo credits are in [CREDITS.md](Roamly.Web/wwwroot/shared/assets/img/jordan/CREDITS.md).

---

<p align="center"><b>Roamly</b><br>From the whole world to Jordan</p>
