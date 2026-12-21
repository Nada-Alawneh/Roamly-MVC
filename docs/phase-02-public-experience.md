# Phase 02 — Public Experience Verification

| Item | Verification |
| --- | --- |
| Page coverage | 30 MVC routes were opened at 390, 768, and 1440 px per language. The English and Arabic audits completed 180 route-and-viewport checks without unhandled browser errors, failed local HTTP assets, or horizontal page overflow above 3 px. Root and onboarding guards redirect as expected. |
| Shared theme | Existing Roamly layouts and assets were reviewed. Public and workspace styles and account setup pages now share a keyboard focus rule. The planner font and keyboard focus were verified at 390 and 1440 px. Full component consolidation and a complete accessibility audit remain open. |
| Package and supplier inquiry | After sign-in, the package and party size restore and the supplier inquiry opens for the exact chosen service. The traveler sends the inquiry explicitly. Verified at all three widths. |
| Booking and checkout | Guest service booking retains the planner's date and party size, rechecks service capacity, and resumes on the selected service. The full preview checkout was verified at all three widths. |
| Planner | Origin, destination, date, party size, and budget restore after sign-in. Verified at 390 and 1440 px. |
| Identity regression | After the Identity cutover, the planner restored date, party size, and budget at 390 and 1440 px. A package reopened with the selected party size, and a supplier booking restored date and party size, reached checkout, and retained its preview confirmation after reload. |
| Responsive regression | 34 page routes across the public site and five roles were checked at 390, 768, and 1440 px in English and Arabic. All 204 checks completed without unhandled JavaScript errors, failed local assets, or horizontal overflow above 3 px. |
| Shared components | Traveler pages now use shared Razor navigation and footer partials. The contact page uses the existing email address and links to the service and package catalogs. Unconnected newsletter and social controls were removed from the footer. |
| Translation | Reviewed English and Arabic public-page states, including the package catalog, account recovery, primary controls, and RTL layouts. Contact addresses and source-domain names keep their original spelling. |
| Accessibility and media | Ran axe checks on 18 public routes in both languages at 390 and 1440 px. Reviewed skip-link focus, menu Escape behavior, modal focus return, and reduced motion. Added background playback controls and two caption tracks to the welcome film. The media audit checked image loading and alternative-text attributes, plus the asset credits link. |
| Scope | Browser checks cover the rendered states and selected interactions. Checkout remains a preview and the responsive tests use desktop-browser viewport emulation. |
