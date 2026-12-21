# Phase 05 — Agency package creation and publication

| Surface | Implemented and checked |
| --- | --- |
| Package Studio | An approved agency saves its profile and creates a draft with dates, capacity, traveler origin, pickup, drop-off, and price per person. Each itinerary day has a destination, program, transport, and meals. |
| Hotels | The destination picker builds an official Google Maps hotel search. The agency confirms rooms externally and records the property, room count, and private booking reference for each night. Publication requires confirmed accommodation on overnight days. |
| Supplier activities | The agency requests an activity for a saved day. The supplier can ask questions, submit a group quote, or decline with a reason. The agency accepts the current, unexpired quote before the activity is included. Pending or declined requests block publication until resolved or removed from the draft. |
| Traveler catalog | A published package shows the daily program, transport, included hotels and agreed activities. Private booking references, conversations, and supplier quotes are excluded. Publication and visibility require an approved agency with paid registration and an active subscription. |

Browser verification covered a two-day Petra and Wadi Rum package in a separate SQL Server database. The test used an illustrative hotel record and test subscription data. It verified the destination-specific Google Maps search, hotel and transport requirements, bidirectional messages, price acceptance, publication guards, and the traveler view on a 390 px viewport. The workspace does not create external hotel reservations. Browser and SQL checks covered private conversations, superseded offers, traveler acceptance, and a pending-payment reservation with the exact agreed price and terms. Repeat submission reused the reservation.
