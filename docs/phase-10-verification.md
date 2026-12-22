# Phase 10 — Release verification

## Run the five-role browser check

1. Create a local SQL Server database named `RoamlyReleaseCheck_<8 hex digits>`. Apply all EF Core migrations and provision the approved Admin account in that database with the existing local setup. Configure LocalSignIn:Admin for that isolated account. The script registers the other four roles with unique test addresses.
2. Start the web app in Development against that database. Set `Payments__EnableSimulation=true`, `Smtp__Host=127.0.0.1`, `Smtp__Port=2527`, and `Smtp__EnableStartTls=false`. Use the local app URL for links in email.
3. Set `ROAMLY_QA_DATABASE` and `ROAMLY_QA_URL` to the isolated database and local app URL. Make `playwright-core` available to Node, or set `ROAMLY_PLAYWRIGHT` to its local module path. Set `ROAMLY_BROWSER` if Edge is installed outside its standard location. Set a fresh `ROAMLY_QA_RUN` suffix for each run.
4. Run `node qa/phase-10-e2e.cjs`. Set `ROAMLY_QA_SWAP_VIEWPORTS=1` for the second run to exercise both languages at both 390 px and 1440 px. The script runs its own local SMTP receiver.

| Role | Browser evidence |
| --- | --- |
| Traveler | Guest continuation, registration, manual plan save, service and package checkout, signatures, refund record |
| Admin | Partner approval, refund approval and protected workspace |
| Supplier | Registration, approval, simulated subscription before password change, host agreement, experience publishing and booking signature |
| Travel agency | Registration, approval, simulated subscription before password change, itinerary and package publishing, booking signature |
| Local host | Free registration, approval, first-login password change, hosting profile, request acceptance, signature and full fee in earnings |

The closing browser run exercises a role-by-route permissions matrix, visitor redirection, cross-account denial for booking records, missing request verification, two-way hosting messages, and decline of a package alternative with visibility in the Admin cases list. The direct experience charge is reconciled in SQL against the full host fee and all recorded allocations. Checkout and billing are scanned for internal payment-mode terms in both languages.

The account review check requests clarification from a pending host, verifies that the applicant receives the specific note, then approves the application and checks access after the required password change. A separate host application is rejected and remains blocked. Assertions check review notifications against the intended account IDs and reconcile five delivered review messages with the loopback SMTP envelopes for the four applicants in each run.

The latest route audit checked 64 public and role-specific route entries at 390 px and 1440 px in both Arabic and English. The 256 navigations checked the successful response, the expected document language and direction, the main content landmark, and horizontal overflow. The full workflow separately checked all four language and viewport combinations. It includes saving traveler preferences and a paid trip credit to the isolated database. Community posts, hearts and comments were checked after reload against SQL. See [earlier workflow verification](phase-01-to-06-verification.md), [inbox and notifications](phase-07-inbox.md), and [Ollama](phase-08-ollama.md) for their focused test scope.

## Local delivery and deployment

This delivery uses the local JoPACC payment presentation with internal simulation. The browser check verifies one paid record for the booking and reconciles the entire charge to the commission and settled allocations, including the full host fee. The production provider and external sandbox are outside the local delivery. The local walkthrough and public checks used browser viewport emulation. Public deployment and testing on a physical phone require their respective environments.

The [JoPACC notes](phase-09-jopacc.md) document the optional external integration and the requirements for a future live-money release.
