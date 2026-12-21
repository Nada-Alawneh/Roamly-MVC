# Phase 07 — Unified inbox, notifications, and case overview

| Workflow | Browser verification |
| --- | --- |
| Traveler and Supplier | Opened a conversation from a published experience. Both accounts sent and replied. An unrelated agency could not open the thread. |
| Traveler and Agency | Opened a package inquiry from the listing. Messages sent in the package workflow appeared in the same inbox thread. |
| Agency and Supplier | Used the activity request and sent replies in both directions. |
| Supplier and Local Host | Created a cooking request and exchanged messages in the linked thread. |
| Admin and Applicant | A pending host signed in with a restricted session, opened the application conversation and exchanged messages with Admin. The pending session could not open the Host workspace. |

Each route verified an unread count of one after sending and zero after opening the message. The notification link opened the correct thread and marked the notification as read. Existing messages and workflow changes write in-app notifications within their database transaction. Notification payloads do not include private message text. Admin can review workflow statuses and filter cases. Admin's inbox contains the threads in which Admin participates.

The Inbox and Notifications views passed desktop and mobile width checks in Arabic RTL and English LTR. The tests used an isolated database with local account copies. The transactional outbox adds email for hosting and supplier activity requests and decisions, booking updates, and booking alternatives. Private package offer and payout status also have email routing. The account-review notices use the same SMTP delivery worker. Repeating the same clarification or saving the same status does not enqueue another email.

A local SMTP receiver accepted 17 messages, including 13 workflow messages. The test matched recipients against the database, verified one delivery per queued event after repeated saves, checked the Arabic RTL template and inbox link, and confirmed private decision text stayed out of workflow emails. The booking-confirmation fixture changed state directly in the isolated SQL database. Payments and payouts through external providers were outside this test.
