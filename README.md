<p align="center">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/hero-dark.svg">
  <img src="docs/readme/hero-light.svg" alt="Roamly. From the whole world to Jordan. The letter o in the name is a turning globe, and a plane flies over a desert with the Treasury, a camel and a tent." width="100%">
</picture>
</p>

<h3 align="center">
  <a href="#-one-trip-six-stops">🧳&nbsp;The&nbsp;trip</a> &nbsp;
  <a href="#-meet-the-cast">🎭&nbsp;The&nbsp;cast</a> &nbsp;
  <a href="#-ready-for-takeoff">🚀&nbsp;Run&nbsp;it</a> &nbsp;
  <a href="docs/roamly-docs/Roamly_Documentation.pdf">📘&nbsp;Documentation</a> &nbsp;
  <a href="docs/roamly-docs/Roamly_Presentation.pdf">🎬&nbsp;Presentation</a>
</h3>

**Roamly is a website in Arabic and English for planning and booking trips in Jordan. The traveler, the local supplier, the travel agency and the family that cooks the lunch all work in one place, with an AI that suggests and people who decide.**

Five people, five chats, and nobody remembers the final price? You have planned that trip before. This is the other way to do it.

## 🧳 One trip, six stops

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/journey-dark.svg">
  <img src="docs/readme/journey-light.svg" alt="A plane follows one path past six boarding passes: dream, plan, choose, agree, pay and go. Exploring and planning are free, seats are held for 24 hours, and then the trip is confirmed." width="100%">
</picture>
</p>

Meet **Lina**. She wants to cook maqluba in Ajloun with a friend. She reads about the place, gets a free plan, and picks an evening with **Um Khaled**, a local host. The supplier **Ajloun Trails** sells it for 35 JOD per person. She signs, she pays, she eats.

<sub>Lina, Um Khaled and Ajloun Trails are made up. The steps and the rules are the real ones on the website.</sub>

Real trips have detours. Roamly has a path for each one:

| 🚧 When this happens | 🧭 Roamly does this |
|---|---|
| She wants to go today | The first day is tomorrow, so both sides have time to sign |
| The day she wants is full | It suggests the next free day |
| The whole offer is full | The offer stays in the list, paused and marked "Sold out" |
| The partners have not signed with each other yet | Travelers see "Available soon" and cannot book |
| Nobody signs or pays in time (24 hours, and before 8 in the morning of the trip) | The reservation ends and the seats are free again |
| She wants a trip a little different | The agency or supplier sends a private offer in the chat, made for her |
| A confirmed trip cannot go ahead | One refund request, up to a week after the trip. The admin decides, and a yes returns the full amount |

## 🤝 One agreement, two signatures

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/sign-dark.svg">
  <img src="docs/readme/sign-light.svg" alt="A traveler and a supplier sign the same agreement: date, seats and price. When both signatures are there, payment opens." width="100%">
</picture>
</p>

An agency first asks a supplier and gets a price, then adds that activity to its package. Both sides sign the same words, and Roamly keeps a copy of exactly what they signed. Payment opens after the second signature, never before. Then everyone can see where the money goes:

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/money-dark.svg">
  <img src="docs/readme/money-light.svg" alt="Two guests pay 70 JOD: 28 for the host, 28 for the supplier and 14 for Roamly." width="100%">
</picture>
</p>

Roamly keeps 20%. The traveler pays the listed price, and the host gets her full fee. The supplier sees the profit from a dish before publishing it.

> [!NOTE]
> **Payment is a simulation.** The checkout uses the JoPACC name, but it is not connected to a bank and no money moves.

## 🎭 Meet the cast

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/cast-dark.svg">
  <img src="docs/readme/cast-light.svg" alt="Five 3D people pass one ticket along: a traveler, a supplier, a travel agency, a local host and an admin." width="100%">
</picture>
</p>

| Who | Their superpower | What it costs them |
|---|---|---|
| **Traveler** | Plans, books, signs, pays and shares the story | Nothing but the trip |
| **Supplier** | Offers local services and invites hosts to cook | A plan |
| **Travel agency** | Builds full packages, one day at a time | A plan |
| **Local host** | Opens her kitchen and says yes, or no, to each request | Nothing |
| **Admin** | Checks new partners and decides refunds | Nothing |

A plan is 33 USD once, then 55 USD a month or 550 USD a year. New partners confirm their email, wait for the admin's approval and choose a new password before they start.

<p><img src="docs/readme/trail.svg" alt="" width="100%"></p>

## 👀 Peek inside

First, the departures board. Every offer tells you if there is room, so nobody has to guess.

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/board-dark.svg">
  <img src="docs/readme/board-light.svg" alt="A departures board with four examples: seats left, only 2 seats left, sold out and available soon." width="100%">
</picture>
</p>

Partners and the admin start with a dashboard: what is waiting for them, where every booking is, the coming days on a calendar, the seats in each package and, for the admin, a map of Jordan. Every number comes from a saved record.

And these are the screens behind it:

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/peek-dark.svg">
  <img src="docs/readme/peek-light.svg" alt="Real screens of Roamly, one after another, while a small plane flies from stop to stop: home, a trip plan, local experiences, building a package and the agency dashboard." width="100%">
</picture>
</p>

<p align="center"><sub>Real screens. The accounts and bookings in them are test data.</sub></p>

## 🤖 The robot helper

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/ai-dark.svg">
  <img src="docs/readme/ai-light.svg" alt="A small robot suggests a day in Petra: morning, midday and evening. A traveler looks at it, and a green check appears. AI suggests, a person decides." width="100%">
</picture>
</p>

- 🗺️ **Plans a trip** from a checked list of real places. The traveler can change any day.
- 💬 **Answers questions** in Arabic and English, and opens the right page for each role.
- ✍️ **Helps partners** write a service, review an itinerary or read a long request quickly.

It never accepts, pays or publishes. The models run on the same computer through [Ollama](https://ollama.com). If they are off, the traveler still gets a basic plan to edit.

## 📍 One story, fifteen places

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/jordan-dark.svg">
  <img src="docs/readme/jordan-light.svg" alt="A map of Jordan with 15 places: Umm Qais, Pella, Ajloun, As-Salt, Dead Sea, Karak, Dana, Petra, Aqaba, Irbid, Jerash, Amman, Madaba, Azraq and Wadi Rum." width="100%">
</picture>
</p>

The **Jordanian Narrative** tells the country as one story. Each place has its own page: a photo, a short story, three stops to walk, and what you can book there. Next to it, **Our food** sets the table with 13 dishes, and the **Community** is where travelers post their own trips.

## 🧩 Pop quiz

Three questions. No looking at the source code.

<details>
<summary><b>Can the traveler pay before the supplier signs?</b></summary>
<br>

No. **Both sides sign first**, then payment opens.

</details>

<details>
<summary><b>Can a host sell her dinner on her own?</b></summary>
<br>

No. She agrees with a **supplier**, who offers it as a service or gives it to a **travel agency** for a package. One of the two, never both.

</details>

<details>
<summary><b>Can the AI book a trip for you?</b></summary>
<br>

No. It suggests and points to the right page. **You** press the button.

</details>

## 🔧 Under the hood

<p>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/readme/parts-dark.svg">
  <img src="docs/readme/parts-light.svg" alt="How the parts connect: a browser talks to the website, built with ASP.NET Core MVC. The website keeps its data in SQL Server and asks the AI models in Ollama. When AI is off, the traveler still gets a basic plan." width="100%">
</picture>
</p>

| Folder | What it holds |
|---|---|
| 🧭 [Controllers](Roamly.Web/Controllers/) | Requests: planning, bookings, hosting, refunds and more |
| ⚙️ [Services](Roamly.Web/Services/) | The rules: seats, agreements, payments, AI and email |
| 🖼️ [Views](Roamly.Web/Views/) and [Areas](Roamly.Web/Areas/) | The pages for the five accounts |
| 🗄️ [Data](Roamly.Web/Data/) | 45 tables, 126 places and the database migrations |
| 🎨 [wwwroot](Roamly.Web/wwwroot/) | Styles, scripts and pictures |
| 📚 [docs](docs/) | The documentation, the presentation and the drawings on this page |

Built with C# on .NET 10, Entity Framework Core 10 and ASP.NET Core Identity. The pages are Razor, HTML, CSS and JavaScript, with a full right-to-left view in Arabic.

<p><img src="docs/readme/trail.svg" alt="" width="100%"></p>

## 🚀 Ready for takeoff

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and SQL Server on `localhost`. Commands are PowerShell.

<details>
<summary><b>🧰 First time only</b></summary>
<br>

```powershell
git clone https://github.com/Nada-Alawneh/Roamly-MVC.git
cd Roamly-MVC
dotnet tool install --global dotnet-ef
dotnet ef database update --project .\Roamly.Web
```

A new database has the places, prices and categories. Offers appear after partners join and publish them.

</details>

<details>
<summary><b>🛫 Every time</b></summary>
<br>

```powershell
dotnet run --project .\Roamly.Web --launch-profile http
```

Then open http://localhost:5219.

</details>

<details>
<summary><b>🤖 Turn on AI (optional)</b></summary>
<br>

Install [Ollama](https://ollama.com), then download the two models: the first for plans and answers, the second for translation and writing help.

```powershell
ollama pull qwen3.5:9b
ollama pull gemma3:4b
```

</details>

<details>
<summary><b>🔑 Settings (optional)</b></summary>
<br>

| Setting | What it controls |
|---|---|
| `ConnectionStrings:Roamly` | The database, if SQL Server is not on `localhost` |
| `Ollama:BaseUrl` | The address of the AI service |
| `Smtp` | Email for codes, decisions and invoices |
| `Payments:EnableSimulation` | The simulated checkout |

Keep private values in [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), never in the source code.

</details>

## 🚧 Still on the runway

The full journey was tested with the five accounts, in Arabic and English, at desktop and phone sizes, from registration and plans to bookings, refunds and their emails. Roamly runs on a local computer today. It has no public address yet, payment is a simulation, and it has not been tried on a real phone, in Safari or in Firefox.

<p align="center">💭 ➜ 🗺️ ➜ 🤝 ➜ 🍲<br><sub>From the whole world to Jordan.</sub></p>

<p align="center"><sub>Photo credits are in <a href="Roamly.Web/wwwroot/shared/assets/img/jordan/CREDITS.md">CREDITS.md</a>. The 3D models on this page were made for Roamly.</sub></p>
