# Roamly flow verification

The supplied flow and written specification define this review. Use only an isolated local database and a loopback SMTP receiver. The deferred payment flow is reviewed with both payment switches off. The older payment regression suite remains available as a separate opt-in suite.

| Area | Implementation status | Source and evidence |
| --- | --- | --- |
| Guest home, Jordan narrative, destinations, offers, packages and plan preview | Implemented | `Areas/Traveler/Controllers/PagesController.cs`, `Controllers/AgencyPackageStudioController.cs`, `Controllers/TravelerJourneyController.cs` |
| Sign-in, role dashboards, traveler registration and admin review | Implemented | `AccountSessionController.cs`, `RegistrationController.cs`, `Areas/Admin/Controllers/AccountReviewController.cs` |
| Pending and rejected partner access and clarification | Implemented | `AccountSessionController.cs`, `InboxController.cs`, `qa/phase-10-e2e.cjs` |
| Approved provider and office onboarding without payment | Implemented | `AccountSessionController.cs`, `PartnerAccess.cs`, `AccountReviewController.cs`. An approved partner receives time-limited access from an admin and must change the password at first sign-in. |
| Plan, offer and package continuations, price and inventory review | Implemented | `TravelerJourneyController.cs`, `wwwroot/shared/js/main.js`. Browser verification pending for the new suggestion-to-booking inputs. |
| Traveler inputs, AI daily draft, published recommendations and first free save | Implemented | `Views/TravelerJourney/Plan.cshtml`, `TravelerAiPlanner.cs`, `TravelerJourneyController.cs` |
| Direct provider services and full office packages | Implemented | `SupplierCatalogController.cs`, `AgencyPackageStudioController.cs`, `TravelerJourneyController.cs` |
| Confirmed booking status without payment | Implemented | `TravelerJourneyController.cs` and `PackageChangeService.cs` confirm valid bookings directly with payment disabled. No payment shares or payouts are created. |
| Provider catalog, team, schedule, office and hostess requests | Implemented | `SupplierCatalogController.cs`, `AgencyPackageStudioController.cs`, `HostingController.cs` |
| Office itinerary, accommodation, transport, bookings and provider requests | Implemented | `AgencyPackageStudioController.cs`, `Views/AgencyPackageStudio` |
| Hostess self-registration, approved access, fee and requests | Implemented | `AccountSessionController.cs`, `HostingController.cs`, `HostingService.cs` |
| Admin monitoring, approval and subscription management | Implemented | `AccountReviewController.cs` and `CasesController.cs` implement monitoring. Approved offices and providers can receive one month or one year of access. |
| AI suggestions and summaries for all five roles | Implemented | `AssistantController.cs`, `RoleAiContext.cs`, `AssistantAnswers.cs`, `TravelerAiPlanner.cs`. Suggestions are read-only. Live hotel inventory is outside the assistant's sources. |
| Traveler/provider, traveler/office, office/provider, provider/hostess and admin/applicant chat | Implemented | `InboxController.cs`, `PackageChangesController.cs`, `AgencyPackageStudioController.cs`, `HostingController.cs` |
| Inquiry preserves pending state; accept or decline is final | Implemented | `HostingService.cs`, `HostingController.cs`, `AccountReviewController.cs`, `AgencyPackageStudioController.cs` |
| Cooking inclusion and full agreed hostess fee | Implemented for agreed terms | `HostingService.cs`, `SupplierCatalogService.cs`. Money transfers are deferred. |
| Proposed replacement, original retained, traveler decision and admin escalation | Implemented | `BookingAlternativesController.cs`, `Views/BookingAlternatives/Detail.cshtml` |
| Brand, RTL, responsive layout, keyboard focus, labels and feedback | Partial verification | Shared layouts and styles under `Views/Shared`, `Views/Hosting`, and `wwwroot/shared`. |
| Authorization, duplicates, refresh/back, expired sessions, stale terms and last-seat races | Partial | Core authorization and inventory locking exist. Last-seat capacity and stale-price handling passed. Back navigation, expiry, and broader replay checks remain open. |
| AI timeout, malformed output and unsupported claims | Partial | Ollama client handles transport and JSON failures. Planner validates day count and rejects explicit prices and external links. Other semantic claims still require review. |
| Build, console and network health | Partial verification | Build and top-level HTTP results passed. Resource requests and console output need separate checks. |

Implementation status alone is not a passing test result. Browser evidence is recorded separately after each run.

## Verification results

| Check | Result | Evidence |
| --- | --- | --- |
| Isolated schema upgrade | Passed | EF Core applied `DeferredPaymentWorkflow` to `RoamlyReleaseCheck_9cd3b7b6`. |
| Build and diff | Passed | `dotnet build -c DeferredVerified --no-restore` reported zero warnings and errors. `git diff --check` returned success. |
| Five-account browser regression | Passed in six runs | Edge/Playwright passed Arabic and English at 360, 768, and 1440 px using `qa/phase-10-e2e.cjs` with `ROAMLY_QA_DEFERRED=1`. Checks include guest plan resumption after sign-up, admin clarification, approval and rejection, partner activation and password change, two-way hosting messages, service and package bookings, contracts, alternative decline and admin visibility, and role boundaries. |
| Deferred payment invariant | Passed | SQL asserted that direct service and package bookings were confirmed with `PaymentMode='None'` and zero payment shares or payouts. Checkout redirected the booking owner to My Trips. |
| Email workflow | Passed locally | Five review messages per workflow reached the expected test recipients through loopback SMTP. The notification records were marked sent in the isolated database. |
| Layout sweep | Passed for the measured checks | 384 browser navigations across the public and authenticated route inventory, in both languages and all three widths. The sweep checked HTTP success, page-level horizontal overflow, one main landmark, direction, and unexpected access redirects. |
| Ollama role data | Passed for ten queries | For each of five roles, an English and an Arabic query returned the expected facts from the selected account record. The Arabic supplier result retained the Latin suffix of the seeded offer name. |
| Ollama traveler planning | Passed on two samples | As a guest, the itinerary fields appeared only after generation. One-day plans returned in the selected language for an Amman departure and Petra destination. This sample did not establish that all generated place claims are correct. |
| Concurrent last seat | Passed | Two signed-in travelers submitted reviewed reservations for a package with one place left. One reached My Trips with a new reservation. SQL confirmed the seat count equaled capacity. |
| Alternative approval | Passed | Playwright exercised a second proposal after rejection. Only the traveler could approve, and SQL recorded exactly one accepted revision. Verified in both languages at 1440 px. |
| Guest reservation and stale price | Passed | Reload retained the reviewed party size. After a guest continued to sign-in and the QA price changed, the app returned to the same booking selection, preserved the party size, and required a review showing the new total. |
| Screenshots | Captured | Five role dashboards, Arabic and English, at each viewport. Local folder: `Desktop/Roamly QA Screenshots`. |

## Remaining verification

- The layout sweep did not exhaustively check keyboard order, contrast, control-level clipping, console output, or failed resource requests.
- Separate browser cases are still needed for session expiry, back navigation during checkout-free reservation, invalid dates, replay, and the suggestion-to-reservation handoff. The last-seat check used a local fixture and is not yet part of the repository Playwright runner.
- Office-to-provider negotiation, custom package offers, and live hotel inventory are not fully exercised by this run.
- Malformed, timed-out, or fabricated Ollama responses need explicit failure-injection tests. The price and URL guard checks explicit patterns, not the truth of every place or activity claim.
- No production data, external mail delivery, deployment, payment capture, or money transfer was exercised.

## Extended verification with checkout simulation

Run the extended suite against a loopback development instance on an isolated QA database with `ROAMLY_QA_EXTENDED=1`. Leave `ROAMLY_QA_DEFERRED` unset for the simulated checkout run. Development defaults to the locally simulated JoPACC-branded checkout. The external sandbox is disabled by default, and simulation is restricted to loopback development.

| Check | Evidence |
| --- | --- |
| Office and supplier negotiation | Office requested an activity for an itinerary day. Both parties exchanged clarification messages. Supplier quoted JOD 30.000. Office accepted the quote before publishing. The simulated payment settled the supplier allocation in SQL. |
| Hotel workflow | Publication was blocked with a missing overnight confirmation. The workspace provided a destination-specific Google Maps link. After the office recorded the hotel, room count and reference, the published itinerary showed the hotel and kept the private reference out of the catalog. Live hotel inventory is unavailable. |
| Private offer | Traveler requested a change. Office issued a JOD 136.000 offer with revised pickup, lodging, transport and itinerary. Traveler accepted, booked and used the simulated checkout. SQL confirmed the booking retained the offer ID and price. |
| Lost session | Removed the traveler cookie and verified that trip and private-reservation routes required sign-in and the protected decision POST could not proceed. This exercises missing-session behavior, without advancing the server clock to expire a valid ticket. |
| AI failures | `qa/ai-failure-e2e.cjs` exercised HTTP 503, malformed JSON, an invented priced hotel offer, and a stalled response through a loopback Ollama stub. Each case displayed an error and preserved the manual preview. |
| Simulated payment | The checkout flow recorded one paid share for the hosted service and the full JOD 28.000 hostess payout, balanced the booking allocation, and exercised refunds and partner/traveler plan purchases. No external payment request or money transfer was made. |

The coordinated package booking now uses the agreed activity group size. Private offer creation and booking check the agreed activity dates and group size, and the traveler planner excludes coordinated packages configured for a different group size.

## Single-action traveler planner

The traveler planner now has one generation button. It attempts Ollama and keeps the same selected inputs and matching catalog offers when falling back to a clearly labeled, editable basic itinerary. A three-day Petra trip with all interests selected returned live Ollama output in English and Arabic in about 13 and 12 seconds respectively. The failure suite passed HTTP 503, malformed JSON, an invented priced offer and a stalled model response. All four cases returned a usable basic itinerary through the same button.

## Verification on 2026-12-23

Run on an isolated QA database with the simulated checkout. The primary database was only read.

| Check | Result |
| --- | --- |
| Full five-role flow | Passed in English and Arabic at 390 px and 1440 px with `qa/phase-10-e2e.cjs`. |
| Alternative that moves the date | Passed in the same runs. A supplier can propose a new date for a direct service. A full day is refused, declining keeps the date, a day that fills before acceptance leaves the proposal pending, and acceptance moves the date with the total unchanged. The first agreement keeps its date and both parties sign the replacement. |
| Limits of an alternative | Group size and total stay fixed for every booking. Package dates stay fixed because they belong to the whole group. |
| Page sweep | 37 to 60 pages per role in both languages and widths: no HTTP or console errors, page overflow or broken images. |
| AI failures | Passed: unavailable, malformed, invented and stalled responses keep an editable plan. |
| Live AI answers | Checked for the guest and all five roles in both languages. Price and availability in a service draft are kept only when the supplier stated them. |
| Guest resume and language switch | Passed on a service reservation at 390 px: date and group size survive both. |

Not verified: hotel search and maps with Google keys, delivery to a real mailbox, live JoPACC settlement, and a physical phone.

## Verification on 2026-12-23, second pass

| Check | Result |
| --- | --- |
| Primary database | Already on the latest migration (16 of 16). A copy-only backup `RoamlyMvc_before_20261223.bak` is in the SQL Server backup folder. |
| Full five-role flow | Passed in all four language and width combinations after the changes below. |
| Nearby hotels | Keyless Google Maps embed in the package day form and the agency chat. Prices open on Google in a new tab. |
| Invoices | Printable invoice per payment, transfer, refund and subscription; another account gets 404. An invoice email is queued with each new record. |
| Assistant | Full-page chat. Account questions are answered from the database, scoped to the signed-in account. |
| Real SMTP | One contact-form message was accepted by the configured server. Inbox arrival is for the owner to confirm. |

Email verification now uses a 6-digit code instead of a link, and local email buttons follow the port the app is serving. The full flow passed after this change, including a rejected wrong code.

## Payment order and status pages (2026-12-23)

- Approved partners set their new password first, then choose a plan and pay. A partner that never paid cannot open a workspace.
- Booking, partner subscription and traveler plan payments show the steps, a confirmation window and a result with the invoice.
- Refused, missing, expired and failed requests show a Roamly page instead of a blank browser error.
- The five-role flow passed in Arabic and English at 390 and 1440 px. A sweep of each role's pages found no failed requests or script errors.
- Each account's landing page shows its next steps and what is waiting for it, read from its own records. The menu follows the working order. The flow passed after this change.
- QA pass (2026-12-23): 264 page visits and 154 empty or invalid form submissions across the five roles gave no server errors. Plan buttons now show only to the matching account type.
- Unpaid reservations can now be cancelled by the traveler, and a supplier can decline a service request. Verified: places are released, the other side is notified, a stranger gets 404, a cancelled booking cannot be paid, a paid booking is untouched, and overbooking is refused.
- Traveler plans (2026-12-23): Single Trip, Monthly Unlimited and Annual Unlimited share one wording; My Trips shows the current plan. Walked through free save, block, credit, monthly and annual on the QA database.
- Cleanup (2026-12-23): removed 14 view files that only redirect and their orphaned scripts/styles (old URLs still redirect), removed duplicate buttons, monthly traveler plan is 4.99 USD. Full flow (en 1440, ar 390) and page sweep passed.
