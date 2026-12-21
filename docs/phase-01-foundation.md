# Phase 01 — Product Rules and Database Foundation

## FND-01 — Page and workflow inventory

| Surface | Existing pages and behavior | Delivery phase |
| --- | --- | --- |
| Public site | Home, About, Contact, Deals, Destinations, Jordan Narrative, Booking Guide, Pricing, Terms, Privacy, and the service and package catalogs. MVC views and existing assets are present. The Jordan location picker reads SQL Server. | Phase 02 standardizes and verifies the public experience. |
| Traveler | Sign-in, profile, settings, trip, itineraries, planner, marketplace, community, and checkout. Multiple actions currently use browser persistence and preview payment. | Phases 03, 06, 07, 08, and 09 connect the workflows to the server. |
| Supplier | Dashboard and profile include the team, offers, requests, and booking tools. | Phase 04 connects management and Local Host requests. Phases 07 and 09 connect messages and financial records. |
| Travel Agency | Dashboard, package pages, and supplier coordination views exist. | Phase 05 connects package and coordination workflows. Phases 07–09 cover messaging, AI, and finance. |
| Local Host | The fifth role, profile, approval record, request, and conversation references are represented in SQL. | Phase 03 connects application and approval. Phase 04 delivers the dashboard and hosting request UI. |
| Admin | Dashboard and profile exist. | Phases 03 and 07 connect account review and project operations. |
| Checkout and subscriptions | Existing SQL booking and payment-share tables and the payment confirmation procedure provide the baseline. | Phase 09 replaces preview checkout and implements JoPACC, subscription, distribution, and refund workflows. |

## FND-02 — Ownership and decisions

| Workflow | Participants and authority | State rule |
| --- | --- | --- |
| Account review | Applicant and Admin for that review. Admin makes the decision. | Pending → approved or rejected with reason. Clarification through the review conversation leaves the application pending. |
| Traveler inquiries | Traveler and the supplier of that service, or the agency of that package. | The conversation stays scoped to its offer or booking. |
| Agency activity | Agency and requested supplier. | The authorized parties review the quote and terms. Once agreed, a change follows the replacement or revision workflow. |
| Hosting | Supplier and approved Local Host. The Host decides. | Pending → accepted or rejected with reason. Chat can clarify while pending. After the decision the record is immutable. Hosting is free and the fee is recorded in full. |
| Booking replacement | The responsible supplier or agency proposes the replacement. Only the traveler on that booking accepts or declines it. | The original agreement is retained. The accepted revision becomes the current terms through the booking application service. |
| Guest continuation | The initiating guest browser and the traveler who resumes the action. | The continuation is temporary and single-use. The server resolves the action and rechecks the referenced offer and availability. |
| Settlement | Traveler pays once. Authorized parties see their own allocations. Admin can reconcile all records. | Recording a payout allocation and settling it are separate states. Gateway state is changed only from verified provider events. |

Server authorization, review notifications, and current booking revision selection are wired in their implementation phases. SQL enforces relevant record relationships and immutable host and revision decisions. The booking service will enforce shared inventory and concurrent checkout in Phase 06.

## FND-03 — SQL Server foundation

- EF Core adds the ASP.NET Core Identity schema and links identity users to Roamly accounts. Credentials are provisioned in Phase 03.
- Account reviews, Local Host profiles, and hosting requests support the fifth role. New conversations can reference a hosting or account review directly.
- Booking revisions preserve the proposed terms and decision. The existing booking snapshot remains the original agreement.
- Expiring traveler continuations, notifications, and per-beneficiary payout allocations are stored separately.
- The migration corrects the optional package reference for normal service and coordination conversations.

## FND-04 — Development setup

| Dependency | Configuration |
| --- | --- |
| MVC | Open `Roamly.sln` and run the `http` profile, or use the commands in the README. |
| SQL Server | `ConnectionStrings:Roamly` points at the local `RoamlyMvc` development database. Override through `ConnectionStrings__Roamly` when using another environment. Run `dotnet ef database update --project .\Roamly.Web`. |
| Identity and SMTP | Phase 03 configures the account flows and email transport. Store the sender and SMTP credentials in .NET user secrets locally and the deployment secret store elsewhere. |
| AI | Phase 08 configures the local Ollama URL and the approved model in server settings. |
| Payments | Phase 09 uses the supplied JoPACC reference and the assigned environment. Keep the gateway configuration and credentials in secrets. |

To verify migrations independently, point EF at a disposable database using its `--connection` option. The reference data is loaded through the migrations.
