# Phase 09 — JoPACC sandbox and settlement simulation

| Workflow | Verified behavior |
| --- | --- |
| Hosting agreement | The supplier enters the Jordan date and time, group size, and fee. The host reviews the terms. A stale approval fails after the supplier changes the terms. The accepted agreement is locked. |
| Direct experience | A single simulated capture confirmed the booking. The host received JOD 45 in the simulated ledger, the supplier JOD 44.60, and Roamly JOD 22.40 out of JOD 112. |
| Complete package | The supplier linked an accepted hosting agreement to the activity quote. A JOD 200 simulated payment allocated JOD 45 to the host, JOD 25 to the supplier, JOD 90 to the agency, and JOD 40 commission. |
| Error paths | Decline, abandonment, amount mismatch, expiry, an unauthorized user, duplicate completion, and retry of a failed simulated transfer were checked. |
| JoPACC | The supplied PIS sandbox accepted initiation and returned the matching instruction from the status endpoint. Accepted initiation did not establish cleared funds. No external beneficiary transfer was performed. |

The external sandbox and local simulation have separate switches in Development. Set `Payments__EnableJoPaccSandbox=true` for real sandbox initiation and polling. Local Development enables payment simulation and disables external sandbox requests by default. Use an isolated SQL Server database for automated tests. Sandbox requests and simulated captures cannot be mixed on the same booking. Simulation records use explicit demo references.

Real confirmation and beneficiary transfers require the provider's settlement evidence, payout API, and beneficiary onboarding contract. The current reference documents initiation, lookup, and a generic confirmation endpoint. It does not show how to interpret a settled capture or dispatch marketplace payouts.


## Subscription and refund simulation

| Workflow | Browser and SQL verification |
| --- | --- |
| Supplier and Agency | Simulated first payment records registration once and activates a paid plan. Renewal extends the last paid period without overlap. Duplicate checkout and a decline add no purchase. The billing page shows registration and subscription receipts with simulation labels. |
| Subscription expiry | Published experiences and packages disappeared from the public catalog after expiry. The partner kept access to subscription management and the traveler retained earlier bookings. |
| Full booking refund | Traveler or selling partner can request a refund of a confirmed simulated full payment. Admin reviews a reason and approves or declines. Approving refunds the recorded total, reverses settled simulated transfers, cancels unpaid transfers, and cancels the booking. Declining keeps the payment, booking, and transfers in place. |
| Billing and agreements | Verified a refund receipt for the traveler, reversed transfer records for beneficiaries, and reversal of recorded commission in Admin billing. Signed booking terms and both signatures remained accessible after cancellation, with signing closed. Replaying a review did not issue another refund. |

Simulated subscription collection and refund processing require the same loopback-only Development toggle. Real collections and refunds require an approved provider contract and verified processor responses.
## Production handoff to the acquiring provider

The supplied archive contains the PIS initiation, status lookup and an instruction-confirmation forwarding example. Its checkout sends one domestic CliQ instruction. It provides no sample or contract for a settled shopper payment with separate disbursements, approved individual beneficiaries, or a marketplace refund.

Ask the provider for these deliverables before enabling production.

| Deliverable | Required evidence |
| --- | --- |
| Merchant activation | Approved Roamly merchant account, production and sandbox endpoints, authentication provisioning and the required HTTPS return and notification URLs. Share the documentation and non-secret identifiers with the development team. Provision keys and certificates directly in the deployment's secret store. |
| Customer payment | One checkout with a verified final settlement event or status that includes a unique payment reference, matching amount and currency, and the destination merchant. Confirm how shoppers outside Jordan may pay. |
| Marketplace payouts | Native split settlement or an authorized payout API triggered as soon as payment settles. Confirm onboarding for agencies, suppliers and individual hosts with a Jordanian account or wallet, each transfer's delivery status, idempotency, retry rules, fees and limits. Hosts must receive their full agreed fee. |
| Refunds and reconciliation | Refund and payout reversal endpoints, references linking captures to payouts, and a way to reconcile failed or delayed transfers. |

Acceptance test: use one JOD 200 package payment and verify one provider capture, four reconciled allocations (JOD 45 host, JOD 25 supplier, JOD 90 agency, JOD 40 Roamly), and evidence each external beneficiary received its own share. Duplicate callbacks and payout retries must preserve the original charge and successful transfer records. The allocation excludes external processing fees and assumes the documented package terms.
