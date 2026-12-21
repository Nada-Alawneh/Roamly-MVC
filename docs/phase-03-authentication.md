# Phase 03 — Registration and Account Review

| Role | Registration and access |
| --- | --- |
| Traveler | Immediate Identity registration and sign-in. Admin can see the account in Accounts and Approvals. |
| Supplier and Travel Agency | Registration requires a company name and registration or license number. Admin reviews the application. The first sign-in after approval requires a password change. Subscription rules remain in the respective workspace. |
| Local Host | Free self-registration with optional dish information. Admin approval and the first password change are required before the Host workspace opens. |
| Admin | Provisioned separately. Uses the dashboard link to the server-backed account list and approval queue. |

Pending users can check the application by entering their initial credentials. Pending, rejected, and password-change-required responses do not establish an authenticated session. Final review decisions are updated only while pending. Password change and the access flag update are committed together.

Registration and review notifications are recorded and delivered through the configured SMTP sender, with a sent or failed status. Set Smtp:Host, Smtp:Port, Smtp:FromAddress, Smtp:FromName, and Smtp:EnableStartTls for the assigned provider. Set Smtp:UserName and Smtp:Password through user secrets or deployment settings. No mail credentials belong in source control.

Password recovery starts at `/account/password/forgot`. Set `Site:SignInUrl` to the public HTTPS sign-in URL so recovery emails can link back to the deployment. A localhost HTTP URL works for local testing. SQL Server stores delivery state. The worker creates the Identity token when sending and discards unsent recovery requests after one hour. A password reset leaves account approval and first-login requirements in place.

Verification used an isolated SQL Server database and loopback SMTP. The traveler became visible to Admin and signed in immediately. Host, Supplier, and Agency could not enter while pending, could update the password after approval, and subsequently could sign in only with the new password. The Host clarification and rejection paths were tested, including blocking a repeated decision. The real database contains the provisioned accounts; no test accounts were inserted there.

The post-Identity browser regression repeated admin approval through the rendered form for each partner role and verified the five quick sign-in cards at mobile, tablet, and desktop sizes. The host workspace sign-out removes its browser session state and protects the workspace after logout. Gmail inbox checks separately verified branded onboarding and password recovery delivery. Recovery succeeded with a new credential and rejected the old credential. Test registrations used a separate database.
