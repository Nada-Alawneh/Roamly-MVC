# Phases 01–06 — Integration verification

| Area | Evidence |
| --- | --- |
| Database and identity | Fresh SQL databases were migrated and the five Identity roles provisioned. The live local database was audited separately. Account tests used isolated records. |
| Traveler continuation | The itinerary and reservation review are backed by expiring SQL records. A browser resumed an edited guest itinerary after the process restarted, signed in, and saved it. Reservation review checks the stored listing, date, party and price against current server data before the hold. |
| Shared inventory | Two separately authenticated travelers attempted the last place at the same time for both a supplier service and a complete package. Each run returned one pending-payment reservation and one capacity warning. |
| Supplier and agency | Regression exercised published services, two-day packages, supplier coordination, and traveler reservations. Package media links and private hotel cost persist through SQL. The traveler sees the published media without the agency's private cost. |
| Account email | A local SMTP server deliberately rejected the first delivery. SQL recorded a retryable failure, then delivery succeeded. The confirmation link set the Identity email flag, and password reset rejected a used link. The Arabic confirmation and reset messages rendered RTL and passed through the same retry and verification flow. Account confirmation leaves the established registration and partner approval flows intact. |
| Localization and accessibility | Ran 92 public route, language, and viewport checks with axe at 390 and 1440 px. The selected rules reported no violations. Ran 36 authenticated workspace checks across five roles, and 20 responsive journey and reservation checks. Test viewports were browser emulation. |

Hotel discovery uses Google Maps and room confirmation stays with the agency. A pending-payment reservation is a hold. The payment gateway and real transfers follow the payment phase.
