# Phase 04 — Supplier Services and Local Hosts

| Surface | Implemented and verified |
| --- | --- |
| Supplier | SQL-backed business profile, team members with service branches, service assignments, service drafts and editing, and confirmed service-booking display. The existing Studio links to Services and team. |
| Local Host | Region, dishes, availability notes, pause for new requests, and accepted fees grouped by currency. The totals represent agreements rather than transfers. |
| Requests and chat | A supplier sends the proposed dish, local Jordan time, party size, agreed fee, dietary notes, and optional private meeting details. Both participants see the chat and current decision. A message leaves the decision pending. Acceptance locks the agreement. Declining requires a reason. |
| Cooking experiences | The supplier can create a linked draft from an accepted request. The draft inherits its dish, capacity, and date. Publishing requires paid registration and an active supplier subscription. The public catalog excludes private meeting details and conversation history. |

Browser verification used separate supplier and host sessions at 1440 and 390 px. An isolated SQL database was used to repeat the request, bidirectional chat, acceptance, rejection with a reason, and supplier-side refresh. Tests also exercised team assignment, service editing, confirmed booking visibility, the publication gate, publishing and unpublishing with test entitlements, and public privacy. SQL Server rejected a change to the private meeting details after acceptance.

The existing accepted maqluba example remains visible in the development database. The real registration and subscription collections, traveler checkout, transfers, and broader inbox integration follow their existing roadmap phases.
