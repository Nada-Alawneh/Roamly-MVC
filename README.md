# Roamly MVC

## تشغيل المشروع

افتحي `Roamly.sln` في Visual Studio، اختاري `Roamly.Web` كمشروع التشغيل، واستخدمي ملف التشغيل `http`. رابط التطوير هو `http://localhost:5219`.

لتشغيله من PowerShell من مجلد الحل:

```powershell
dotnet restore
dotnet ef database update --project .\Roamly.Web
dotnet run --project .\Roamly.Web --launch-profile http
```

SQL Server المحلي يستخدم Windows Authentication. القاعدة اللي يستخدمها الحل هي `RoamlyMvc`، وتتعامل معها مهاجرات EF Core. قاعدة `Roamly` السابقة هي قاعدة مراجعة مستقلة. مهاجرات التطوير بتضيف الفئات، فروع الخدمات، مواقع الأردن، الأسعار، وإجراء تسجيل الدفعة المؤكدة. بيانات الاختبار المستعملة للتحقق ما بتنضاف للقاعدة.

## أماكن الكود

| المكان | وظيفته |
| --- | --- |
| `Areas/Admin` | صفحات الأدمن ومراجعة الحسابات. |
| `Areas/Agency` | صفحات المكتب والباقات والتنسيق. |
| `Areas/Supplier` | صفحات المزوّد والموظفين والخدمات. |
| `Areas/Traveler` | الصفحات العامة، السردية، المخطّط، الحساب والدفع. |
| `wwwroot` | ملفات CSS وJavaScript والأصول الأصلية. المسارات السابقة محفوظة عشان الروابط داخل الواجهة تشتغل. |
| `Data/Entities` | موديلات البيانات. |
| `Data/Configurations` | ربط كل موديل بجدوله وقواعده. |
| `Data/Migrations` | تغييرات بنية SQL Server القابلة للتطبيق على قاعدة جديدة. |
| `Services/Catalog` و`DTOs/Catalog` | مثال مربوط فعليًا بقاعدة البيانات، وهو تحميل المواقع الأردنية. |
| `Data/Sql` | قيم البداية المرجعية وإجراء تسجيل دفعة مؤكدة، ضمن مهاجرة البداية. |

### مثال سريع على الفلو

`JordanLocationsController` يستدعي `JordanLocationService`. الخدمة تقرأ `Places` باستخدام `RoamlyDbContext` وترجع `JordanPlaceDto`. نفس القائمة بتوصل لحقول اختيار الموقع بالواجهة وبنفس الصيغة والترتيب القديمين. ممكن معاينة البيانات من `/api/catalog/jordan-locations`.

## حالة النقل

الصفحات الأصلية والأصول نُقلت إلى MVC. الواجهة الحالية تحتفظ بتسجيل الدخول التجريبي للأدوار الأربعة وتجارب الطلبات والحجز والدفع الموجودة في JavaScript. تسجيل الدخول الحالي للتجربة المحلية فقط، ويستخدم بيانات جلسة المتصفح. قبل الاستخدام الفعلي يلزم ربط ASP.NET Core Identity، ونقل تغييرات الحسابات والطلبات والمحادثات والحجوزات لبنية الخادم، ثم تركيب مزوّد دفع وربط الـAI. إجراء SQL الخاص بالدفعات موجود ومختبَر، وربطه بمزوّد دفع يتطلب التحقق من إشعارات المزود على الخادم.

## التحقق

- طابقت 30 صفحة HTML بعد تشغيل MVC و136 ملف أصول مع النسخة الأصلية.
- أجريت 87 مرورًا على الصفحات عبر Edge بمقاسات 390 و768 و1440 بكسل، بما في ذلك تحويلات الحماية المتوقعة في الواجهة الحالية.
- راجعت السردية، دخول المخطّط، إنشاء حساب المسافر، ومساري تسجيل المزوّد والمكتب وموافقة الأدمن والدفع التجريبي وتغيير كلمة المرور.
- اختبرت الدفع الكامل والمقسّم من واجهة المسافر، وتأكيد الحجز بعد اكتمال الحصص.
- في SQL Server، اختبرت تعيين الموظفين، وربط نشاط مزوّد بيوم من الباقة، وتأكيد الدفع بالكامل ومنع احتساب الدفعة المكررة، وحساب عمولة روملي.

## Full Project Roadmap

This roadmap follows the approved five-account Roamly flow. Complete a task when its UI, server behavior, database changes, permissions, and applicable acceptance checks pass. The existing MVC solution, migrated views, and SQL Server schema are the starting point. Browser-based prototype behavior must be replaced and verified in the corresponding phase.

[Phases 01–06 integration verification](docs/phase-01-to-06-verification.md)

### Phase 01 — Product Rules and Database Foundation

[Phase 01 workflow inventory, permissions, and setup](docs/phase-01-foundation.md)

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| FND-01 | Inventory existing pages, prototype features, and missing screens across all five roles. | Every approved flow and existing feature has a target phase. |
| FND-02 | Define permissions, record ownership, chat pairs, decisions, and booking and financial states. | Document every actor and allowed transition, including guest resume, replacements, payments, and refunds. |
| FND-03 | Extend `RoamlyMvc` with EF Core migrations for identity, hosts, workflows, notifications, and financial records. | Migrations pass on fresh and existing databases. Relationships, constraints, and concurrent availability checks are verified. |
| FND-04 | Document local setup and environment configuration for SQL Server, SMTP, AI, and payments. | A clean checkout starts with the documented configuration. |

### Phase 02 — Shared UI and Public Website

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| UI-01 | Shared public, authentication, and dashboard layouts. Standardize navigation, buttons, forms, cards, tables, dialogs, and statuses. | Public pages and the five dashboards use one responsive theme. |
| UI-02 | Homepage, Jordan narrative, destinations, published services and packages, and planner preview. Use approved imagery and real destination content. | Guests can explore, filter, and open published content on desktop and mobile. |
| UI-03 | Arabic RTL, English LTR, keyboard access, focus, validation, and loading, empty, and failure states. | Key screens pass usability checks in both languages and on mobile. |
| UI-04 | Preserve the guest action and selections for saving, chat, or booking through authentication. | The traveler returns to the same item and step after signing in or completing registration. Price and availability are rechecked before confirmation. |

### Phase 03 — Authentication, SMTP, and Admin Onboarding

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| AUTH-01 | ASP.NET Core Identity for registration, email verification, sign-in, logout, password reset, profile settings, and protected routes. | Server sessions and role and ownership checks protect pages and endpoints. |
| AUTH-02 | Traveler self-registration, Supplier and Agency applications, free Local Host self-registration, and owner-provisioned Admin access. | Pending applicants see their status. Admin can approve, reject with reason, or request clarification. Partners receive operational access after approval. |
| AUTH-03 | One SMTP configuration with Arabic and English verification, reset, onboarding, and workflow templates. Store credentials in environment secrets. | Authorized inboxes receive emails. Expiry, resend, and failure recovery work without repeating the underlying action. |
| AUTH-05 | Add role cards below the regular sign-in form, following MS Wand. Use the approved named accounts for Traveler, Supplier, Travel Agency, Local Host, and Admin. | Clicking a card creates a server-authenticated session and opens the correct area in the local Development environment. The shortcuts are blocked on the server outside Development. Normal Identity and SMTP workflows are verified for the approved accounts. |
| AUTH-04 | Admin account review, authorization policies, and audit history. | All five roles pass permission checks. Decisions record the actor and time. |

### Phase 04 — Supplier Services and Local Hosts

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| SUP-01 | Supplier profile, team, categories, media, location, availability, capacity, price, publishing, inbox, and bookings. | An approved Supplier manages its own team and services. The public catalog shows published details. |
| HOST-01 | Free Local Host account for profile, region, dishes, availability, requests, chat, and earnings. | An Admin-approved Host sees only her records and sees her full agreed fee before accepting, with zero account fees or separate commission. |
| HOST-02 | Supplier–Host request with dates, guests, dish, dietary needs, fee, and private meeting details. | Clarification stays in chat and the request remains pending. Reject requires a reason. Acceptance locks terms and closes the provider's reject and withdrawal actions. |
| HOST-03 | Link the accepted hosting request to the bookable cooking experience. | The itinerary reflects the agreed experience. Exact private meeting details are disclosed only to authorized users. |

### Phase 05 — Travel Agency Packages

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| AGY-01 | Agency dashboard and package editor with day-by-day itinerary, media, cost, price, capacity, meals, transport, hotel, and pickup. | The agency can publish packages with local pickup or arrival at a Jordanian airport. Travelers see the inclusions. |
| AGY-02 | Agency–Supplier activity request, quote, chat, acceptance, and package linkage. | Included supplier activities have confirmed arrangements before the package is bookable. Both parties see the agreed activity. |
| AGY-03 | Hotel discovery and confirmation with dates, rooms, price, and booking reference. | Suggestions can be reviewed, and verified hotel arrangements appear in the package. |
| AGY-04 | Package inquiries and custom offers with terms, validity, and traveler acceptance. | A traveler can book the exact accepted version. Expired or changed offers require review. |

### Phase 06 — Traveler Planning, Bookings, and Replacements

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| TRV-01 | Planner inputs for origin or arrival, dates, party size, budget, interests, and travel style. Support preview, edit, save, and My Trips. | A traveler can resume and save a plan without creating a booking. |
| TRV-02 | Complete self-guided itinerary, individual supplier experience, and full agency package paths. | All paths work through the UI and show the applicable dates, party size, price, inclusions, and status. |
| TRV-03 | Server validation, capacity and reservation expiry, and booking snapshots. | Concurrent checkouts cannot claim the same last place. Changes in price or availability trigger review. |
| TRV-04 | Supplier or Agency proposes a replacement when agreed execution becomes impossible. Keep the original agreement and decision history. | The traveler sees the differences and explicitly accepts or declines. Only acceptance applies changes. Unresolved cases go to Admin. |

### Phase 07 — Chat, Notifications, and Administration

[Inbox, permissions, and browser verification](docs/phase-07-inbox.md)

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| COM-01 | Persistent Traveler–Supplier, Traveler–Agency, Agency–Supplier, Supplier–Host, and Admin–Applicant chat linked to the relevant record. | Authorized participants can send and read messages. History and unread state persist. |
| COM-02 | In-app and email notices for requests, clarifications, decisions, bookings, replacements, payments, and payouts. | Each event reaches the intended recipients without duplicate notifications or disclosure of private data. |
| ADM-01 | Admin views for accounts, applications, catalog, requests, bookings, replacements, payments, and payouts. Include filters and history. | Admin can trace each case to the original request, decisions, and financial references. |

### Phase 08 — AI for All Five Accounts

[Ollama integration and verification](docs/phase-08-ollama.md)

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| AI-01 | Server-side Ollama integration. Start with the installed `qwen3.5:9b` and evaluate Arabic and English behavior. | Responses are validated. Timeouts and invalid outputs have a usable fallback. Evaluation determines whether another model is needed. |
| AI-02 | Traveler itinerary and matching offers grounded in real Jordan destinations and published availability. | The traveler can open suggested listings, edit or regenerate the plan, and save it. |
| AI-03 | Supplier description drafting and Agency itinerary and hotel suggestions. | Owners review drafts before applying them. The agency verifies hotel availability and price. |
| AI-04 | Host request summaries and draft replies, plus Admin application summaries and missing information. | AI sees only authorized data. Users review and send replies or make decisions themselves. |

### Phase 09 — Checkout, Subscriptions, Payouts, and Refunds

[JoPACC sandbox and settlement verification](docs/phase-09-jopacc.md)

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| PAY-01 | Integrate JoPACC using the supplied Jopacc.zip ASP.NET Core reference. Validate the checkout and payment verification in the assigned environment and confirm support for one charge, automatic distribution, individual Host recipients, currency, settlement timing, and refunds. | Checkout and verified payment status work in the assigned JoPACC environment. Confirm the mechanism and support for distribution and refunds separately before marking those tasks complete. |
| PAY-02 | One charge for the traveler, with server-calculated totals and verified payment events. | Success, failure, abandonment, expiry, and repeated notifications are tested. A successful payment confirms the booking once. |
| PAY-03 | Automatically distribute the agreed amounts to eligible parties and track each transfer. Pay the Host her full agreed fee. | The allocations and fees reconcile to the charge. Each transfer can be retried independently without paying twice. |
| PAY-04 | Supplier and Agency subscription activation, renewal, expiry, and publishing access. | Both roles can manage subscriptions. Existing bookings stay accessible after expiry. Host accounts remain free. |
| PAY-05 | Refund and transfer reversal rules for failed fulfillment, accepted changes, and already settled payouts. | Traveler, partner, and Admin see the appropriate status, and amounts reconcile to the original payment. |

### Phase 10 — End-to-End Testing, Deployment, and Handover

[Phase 10 verification and browser test setup](docs/phase-10-verification.md).

| ID | Deliverable | Acceptance criteria |
| --- | --- | --- |
| QA-01 | End-to-end tests across all five roles using accounts created through the real UI or authorized Admin setup. | Guest resume, host approval, supplier and agency bookings, locked approvals, replacements, checkout, payouts, and refunds pass. |
| QA-02 | Test authorization, concurrent bookings, duplicate payment events, email and AI failures, media, and Arabic and English layouts on mobile and desktop. | Release-blocking issues are resolved and verified on the deployment environment. |
| REL-01 | Deploy MVC, SQL Server, media storage, SMTP, AI, and payments. Verify HTTPS, secrets, backups, and logs. | Deployment is reproducible, recovery is verified, and the deployed system passes smoke tests. |
| REL-02 | Provide setup and operations documentation and a walkthrough for the five roles. | The project owner can run each approved flow and locate the responsible area, service, and data records. |

**Project completion:** All ten phases and their acceptance checks pass. For the local project delivery, verify one charge and the matching recipient distributions using the internal JoPACC simulation. Public deployment and live-money operation have separate environment acceptance checks.
