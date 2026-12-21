const assert = require("node:assert/strict");
const { execFileSync } = require("node:child_process");
const net = require("node:net");
const { once } = require("node:events");
const { chromium } = require(process.env.ROAMLY_PLAYWRIGHT || "playwright-core");

const base = process.env.ROAMLY_QA_URL || "http://localhost:5282";
const database = process.env.ROAMLY_QA_DATABASE;
assert.match(base, /^http:\/\/localhost:\d+$/);
assert.match(database || "", /^RoamlyReleaseCheck_[0-9a-f]{8}$/);
const mail = [];
const smtp = net.createServer(socket => {
    socket.setEncoding("utf8");
    socket.on("error", () => {});
    socket.write("220 local test SMTP\r\n");
    let buffer = "", body = null, recipient = "";
    socket.on("data", chunk => {
        buffer += chunk;
        for (let newline; (newline = buffer.indexOf("\n")) >= 0;) {
            const line = buffer.slice(0, newline).replace(/\r$/, "");
            buffer = buffer.slice(newline + 1);
            if (body) {
                if (line === ".") {
                    mail.push({ recipient, body: body.join("\n") });
                    body = null;
                    socket.write("250 recorded\r\n");
                } else body.push(line);
            } else if (line === "DATA") {
                body = [];
                socket.write("354 send data\r\n");
            } else if (line === "QUIT") socket.end("221 bye\r\n");
            else {
                if (line.startsWith("RCPT TO:")) recipient = line;
                socket.write("250 OK\r\n");
            }
        }
    });
});

function sql(query) {
    return execFileSync("sqlcmd", ["-S", "localhost", "-d", database, "-E", "-C", "-I", "-b", "-W", "-Q", "SET NOCOUNT ON; " + query], { encoding: "utf8" });
}
function idFrom(url) {
    return new URL(url).pathname.split("/").at(-1);
}
async function viewport(page, language) {
    await page.waitForFunction(dir => document.documentElement.dir === dir, language === "ar" ? "rtl" : "ltr");
    assert.ok(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 3), page.url() + " overflows");
}
async function denied(page, path, expectedRedirect) {
    const response = await page.request.get(base + path, { maxRedirects: 0 });
    if (expectedRedirect && [301, 302, 303, 307, 308].includes(response.status())) {
        assert.match(new URL(response.headers().location, base).pathname, expectedRedirect);
        return;
    }
    assert.ok([401, 403, 404].includes(response.status()), path + " was accessible (HTTP " + response.status() + ")");
}

async function paymentCopy(page) {
    assert.doesNotMatch(await page.locator("body").innerText(), /\b(?:demo|simulation|simulated)\b|ديمو|محاكاة|تجريبي/iu,
        "Internal payment mode was visible at " + page.url());
}

async function post(page, form, button) {
    const url = new URL(await form.getAttribute("action"), page.url());
    const [response] = await Promise.all([
        page.waitForResponse(r => r.url() === url.href && r.request().method() === "POST"),
        form.locator(button || "button[type=submit]").first().click()
    ]);
    assert.ok([302, 303].includes(response.status()), url.pathname + " HTTP " + response.status());
}
async function auth(page, endpoint) {
    const [result] = await Promise.all([
        page.waitForResponse(r => r.url() === base + endpoint && r.request().method() === "POST").then(async r => {
            assert.equal(r.status(), 200, endpoint);
            try { return await r.json(); } catch { return {}; }
        }),
        page.locator(".auth-submit").click()
    ]);
    return result;
}
async function inputs(form, entries) {
    for (const [name, value] of Object.entries(entries)) {
        const field = form.locator('[name="' + name + '"]');
        if (await field.evaluate(el => el.tagName === "SELECT")) await field.selectOption(value);
        else await field.fill(value);
    }
}
async function sign(page, kind, id) {
    await page.goto(base + "/agreements/" + kind + "/" + id);
    const form = page.locator("[data-signature-form]");
    const canvas = form.locator("canvas");
    await canvas.scrollIntoViewIfNeeded();
    const { x, y, width, height } = await canvas.boundingBox();
    await page.mouse.move(x + width * .20, y + height * .65);
    await page.mouse.down();
    await page.mouse.move(x + width * .45, y + height * .28, { steps: 6 });
    await page.mouse.move(x + width * .75, y + height * .60, { steps: 6 });
    await page.mouse.up();
    await form.locator("[name=acknowledged]").check();
    await post(page, form, "[data-signature-submit]");
    await page.locator("[data-signature-preview]").first().waitFor();
}

async function cycle(browser, language, width, day) {
    const roles = {
        traveler: "/travelerDashboard/index.html", supplier: "/supplierDashboard/index.html",
        agency: "/agencyDashboard/index.html", host: "/hosting", admin: "/adminDashboard/account-reviews"
    };
    const pass = "Roamly-QA-First!24", next = "Roamly-QA-Changed!24";
    const suffix = language + width + (process.env.ROAMLY_QA_RUN || "");
    const accounts = {};
    const pages = {};
    const contexts = [];
    try {
        for (const role of Object.keys(roles)) {
            const context = await browser.newContext({ viewport: { width, height: 900 }, reducedMotion: "reduce", hasTouch: width < 500 });
            contexts.push(context);
            await context.addInitScript(lang => localStorage.setItem("roamlyLanguage", lang), language);
            pages[role] = await context.newPage();
            pages[role].setDefaultTimeout(22000);
            accounts[role] = { name: "Release " + role + " " + suffix, email: "release-" + role + "-" + suffix + "@example.test" };
        }

        const { traveler, supplier, agency, host, admin } = pages;
        for (const path of ["/adminDashboard/account-reviews", "/billing", "/inbox", "/hosting"])
            await denied(traveler, path, /sign-in/i);
        await admin.goto(base + "/travelerDashboard/sign-in.html");
        await Promise.all([admin.waitForURL(base + roles.admin), admin.locator('[data-quick-role="Admin"]').click()]);
        await viewport(admin, language);
        const date = "2099-05-" + day, offerDate = "2099-06-" + day;
        await traveler.goto(base + "/jordan/plan");
        let form = traveler.locator('form[action="/jordan/plan"]');
        await inputs(form, { arrival: "Amman", placeId: "77", start: date, end: date, travelers: "2", budget: "240" });
        await post(traveler, form, 'button[value="preview"]');
        await form.locator("[name=days]").fill("Release trip " + suffix);
        await post(traveler, form, 'button[value="save"]');
        await traveler.waitForURL(/sign-in\.html\?next=jordan-plan/);

        for (const [role, page] of Object.entries({ traveler, supplier, agency, host })) {
            if (role !== "traveler") await page.goto(base + "/travelerDashboard/sign-in.html?register=" + role);
            else await page.locator("[data-auth-switch]").click();
            await viewport(page, language);
            const registration = page.locator("#roamly-sign-in");
            const account = accounts[role];
            await inputs(registration, { fullName: account.name, email: account.email, password: pass, confirmPassword: pass });
            if (role === "supplier" || role === "agency") await inputs(registration, { company: account.name,
                [role === "supplier" ? "supplierRegistration" : "agencyLicense"]: "QA-" + role + "-" + suffix });
            if (role === "host") await inputs(registration, { dishes: "Maqluba" });
            await registration.locator("[name=terms]").check();
            const result = await auth(page, "/account/registration");
            if (role === "traveler") {
                assert.equal(result.role, "traveler");
                await page.waitForURL(base + "/jordan/plan");
                const restored = page.locator('form[action="/jordan/plan"]');
                assert.equal(await restored.locator("[name=days]").inputValue(), "Release trip " + suffix);
                await post(page, restored, 'button[value="save"]');
                await page.waitForURL(base + "/jordan/my-trips");
                assert.match(sql("SELECT COUNT(*) FROM roamly.TripPlans WHERE TravelerId=(SELECT AccountId FROM roamly.Accounts WHERE Email='" + account.email + "')"), /\b1\b/);
                continue;
            }
            assert.equal(result.pending, true);
            await page.waitForFunction(() => document.body.dataset.authMode === "login");
            await inputs(registration, { email: account.email, password: pass });
            assert.equal((await auth(page, "/account/session")).state, "pending");
            const blocked = await page.request.get(base + roles[role], { maxRedirects: 0 });
            assert.ok([302, 403].includes(blocked.status()));

            await admin.reload();
            const review = admin.locator("article").filter({ has: admin.getByRole("heading", { name: account.name, exact: true }) });
            const decision = review.locator('form[action$="/decision"]');
            await post(admin, decision, 'button[value="Approved"]');

            await inputs(registration, { email: account.email, password: pass });
            const first = await auth(page, "/account/session");
            if (role === "host") assert.equal(first.state, "changePassword");
            else {
                if (first.state !== undefined) assert.equal(first.state, "subscriptionRequired");
                await page.waitForURL(base + "/subscriptions");
                await viewport(page, language);

                const locked = await page.request.get(base + roles[role], { maxRedirects: 0 });
                assert.ok([302,403].includes(locked.status()));
                await post(page, page.locator('form[action="/subscriptions"]').first());
                await page.locator('a[href="/travelerDashboard/sign-in.html"]').filter({ hasText: /password|كلمة/ }).first().click();
                await inputs(registration, { email: account.email, password: pass });
                assert.equal((await auth(page, "/account/session")).state, "changePassword");
            }
            await inputs(registration, { newPassword: next });
            assert.equal((await auth(page, "/account/session")).role, role);
            await page.waitForURL(base + roles[role]);
            await viewport(page, language);
        }

        await host.goto(base + "/hosting");
        form = host.locator('form[action="/hosting/profile"]');
        await form.locator("..").locator("summary").click();
        await inputs(form, { placeId: "77", dishes: "Maqluba", availability: "Afternoons" });
        await post(host, form);
        await supplier.goto(base + "/hosting");
        form = supplier.locator('form[action="/hosting/new"]');
        const hostId = sql("SELECT AccountId FROM roamly.Accounts WHERE Email='" + accounts.host.email + "'").match(/[a-f0-9-]{36}/i)[0].toLowerCase();
        await inputs(form, { hostId, dish: "Maqluba " + suffix, startsLocal: date + "T13:30", partySize: "2", fee: "28" });
        await post(supplier, form);
        const hostingId = idFrom(supplier.url());
        await host.goto(base + "/hosting/" + hostingId);
        await denied(agency, "/hosting/" + hostingId, /accessdenied/i);
        let chat = host.locator('form[action$="/messages"]');
        await inputs(chat, { body: "Do guests have any food preferences? " + suffix });
        await post(host, chat);
        await supplier.goto(base + "/hosting/" + hostingId);
        await supplier.getByText("Do guests have any food preferences? " + suffix, { exact: true }).waitFor();
        chat = supplier.locator('form[action$="/messages"]');
        await inputs(chat, { body: "The group requested vegetarian maqluba. " + suffix });
        await post(supplier, chat);
        await host.reload();
        await host.getByText("The group requested vegetarian maqluba. " + suffix, { exact: true }).waitFor();
        await post(host, host.locator('form[action$="/decision"]'), 'button[value="Accepted"]');
        await sign(host, "hosting", hostingId); await sign(supplier, "hosting", hostingId);
        await supplier.goto(base + "/supplierDashboard/catalog");
        const hosted = supplier.locator("details").filter({ has: supplier.locator("summary").filter({ hasText: "Maqluba " + suffix }) }).first();
        await hosted.locator("summary").click();
        form = hosted.locator('form[action$="/hosting-draft"]');
        await inputs(form, { placeId: "77", description: "Prepare and share maqluba together in Petra.", price: "35" });
        await post(supplier, form);
        const listing = supplier.locator("article").filter({ has: supplier.getByRole("heading", { name: "Maqluba " + suffix, exact: true }) });
        await post(supplier, listing.locator('form[action$="/publication"]'), 'button[name="publish"][value="true"]');

        await traveler.goto(base + "/experiences/local");
        const catalog = traveler.locator("article").filter({ has: traveler.getByRole("heading", { name: "Maqluba " + suffix, exact: true }) });
        await catalog.locator('a[href^="/jordan/reserve/service/"]').click();
        form = traveler.locator('form[action="/jordan/reserve"]');
        await inputs(form, { party: "2" });
        await post(traveler, form, "button");
        await post(traveler, form, "button");
        const reserved = traveler.locator("article").filter({ has: traveler.getByRole("heading", { name: "Maqluba " + suffix, exact: true }) });
        await reserved.locator('a[href^="/checkout/bookings/"]').click();
        const bookingId = idFrom(traveler.url());
        await paymentCopy(traveler);
        await denied(agency, "/checkout/bookings/" + bookingId, /accessdenied/i);
        await denied(host, "/agreements/booking/" + bookingId);
        await post(traveler, traveler.locator('form[action$="/simulation"]'), "button");
        const settledDirect = sql(`SELECT COUNT(*) FROM roamly.Bookings b
            WHERE b.BookingId='${bookingId}' AND b.Status='Confirmed'
              AND (SELECT COUNT(*) FROM roamly.PaymentShares s WHERE s.BookingId=b.BookingId) = 1
              AND EXISTS (SELECT 1 FROM roamly.PaymentShares s WHERE s.BookingId=b.BookingId
                          AND s.PaidUtc IS NOT NULL AND s.AmountMinor=b.GrossMinor)
              AND EXISTS (SELECT 1 FROM roamly.BookingPayouts p WHERE p.BookingId=b.BookingId
                          AND p.BeneficiaryId='${hostId}' AND p.AmountMinor=28000 AND p.Status='Settled')
              AND b.GrossMinor=b.CommissionMinor + (SELECT SUM(p.AmountMinor)
                    FROM roamly.BookingPayouts p WHERE p.BookingId=b.BookingId AND p.Status='Settled');`);
        assert.match(settledDirect, /\b1\b/, "One captured payment must match all settled shares and the full host fee");
        await sign(traveler, "booking", bookingId); await sign(supplier, "booking", bookingId);
        await host.goto(base + "/earnings");
        assert.ok(await host.locator("article").filter({ hasText: /28\.000|٢٨\.٠٠٠/ }).count());
        await traveler.goto(base + "/refunds/" + bookingId);
        form = traveler.locator('form[action$="/request"]');
        await inputs(form, { reason: "Release verification refund." });
        await post(traveler, form);
        await denied(agency, "/refunds/" + bookingId);
        await denied(traveler, "/adminDashboard/account-reviews", /accessdenied/i);
        const csrf = await traveler.request.post(base + "/refunds/" + bookingId + "/request", {
            form: { reason: "Missing request verification token" }, maxRedirects: 0
        });
        assert.equal(csrf.status(), 400);
        await admin.goto(base + "/refunds/" + bookingId);
        form = admin.locator('form[action$="/review"]');
        await inputs(form, { note: "Release verification complete." });
        await post(admin, form, 'button[value="Approve"]');
        await traveler.goto(base + "/billing?type=refund");
        assert.ok(await traveler.locator("details").filter({ hasText: "Maqluba " + suffix }).count());
        await traveler.goto(base + "/agreements/booking/" + bookingId);
        assert.equal(await traveler.locator("[data-signature-preview]").count(), 2);

        await agency.goto(base + "/agencyDashboard/package-studio");
        form = agency.locator('form[action$="/new"]');
        await form.locator("..").locator("summary").click();
        await inputs(form, { title: "Petra QA " + suffix, placeId: "77", start: offerDate, end: offerDate, capacity: "2", price: "120", audience: "Both",
            pickup: "Amman", dropoff: "Amman", description: "A complete day trip to Petra." });
        await post(agency, form);
        const packageId = idFrom(agency.url());
        const itinerary = agency.locator("form[data-package-day]").first();
        await inputs(itinerary, { destinationId: "77", title: "Petra and local culture", details: "A day in Petra.", transport: "Private minibus", meals: "Lunch" });
        await post(agency, itinerary);
        await post(agency, agency.locator('form[action$="/publish"]'));
        await traveler.goto(base + "/jordan/packages");
        const pkg = traveler.locator("article").filter({ has: traveler.getByRole("heading", { name: "Petra QA " + suffix, exact: true }) });
        await pkg.locator('a[href^="/jordan/reserve/package/"]').click();
        form = traveler.locator('form[action="/jordan/reserve"]');
        await inputs(form, { party: "2" });
        await post(traveler, form, "button");
        await post(traveler, form, "button");
        const packageBooking = traveler.locator("article").filter({ has: traveler.getByRole("heading", { name: "Petra QA " + suffix, exact: true }) });
        await packageBooking.locator('a[href^="/checkout/bookings/"]').click();
        const packageReservation = idFrom(traveler.url());
        await post(traveler, traveler.locator('form[action$="/simulation"]'), "button");
        await sign(traveler, "booking", packageReservation);await sign(agency, "booking", packageReservation);

        const alternativeUrl = base + "/booking-alternatives/" + packageReservation;
        await agency.goto(alternativeUrl);
        const proposal = agency.locator('form[action$="/propose"]');
        const replacement = "Meet at Petra Visitor Centre at 9 AM. " + suffix;
        await inputs(proposal, { reason: "The original meeting point is closed.", replacement });
        await post(agency, proposal, "button");
        await traveler.goto(alternativeUrl);
        await traveler.getByText(replacement, { exact: true }).waitFor();
        await post(traveler, traveler.locator('form[action$="/decide"]'), 'button[value="Declined"]');
        await admin.goto(base + "/booking-alternatives");
        const caseCard = admin.locator("article").filter({ hasText: "Petra QA " + suffix });
        await caseCard.locator('a[href="/booking-alternatives/' + packageReservation + '"]').waitFor();
        assert.match(sql("SELECT Status FROM roamly.BookingRevisions WHERE BookingId='" + packageReservation + "';"), /Declined/);

        const restrictedPages = [
            ["/adminDashboard/account-reviews", ["admin"]],
            ["/supplierDashboard/catalog", ["supplier"]],
            ["/agencyDashboard/package-studio", ["agency"]],
            ["/hosting", ["supplier", "host"]],
            ["/checkout/bookings/" + packageReservation, ["traveler"]]
        ];
        for (const [route, allowedRoles] of restrictedPages) {
            for (const [role, page] of Object.entries(pages)) {
                if (allowedRoles.includes(role)) {
                    const response = await page.request.get(base + route, { maxRedirects: 0 });
                    assert.equal(response.status(), 200, role + " could not open " + route);
                } else {
                    await denied(page, route, /accessdenied/i);
                }
            }
        }

        for (const [role, page] of Object.entries(pages)) {
            for (const path of [roles[role], "/billing", "/inbox", "/inbox/notifications", "/assistant"]) {
                const response = await page.goto(base + path, { waitUntil: "domcontentloaded" });
                assert.equal(response.status(), 200, role + " " + path);
                await viewport(page, language);
                if (path === "/billing") await paymentCopy(page);
            }
        }
        assert.match(sql("SELECT COUNT(*) FROM roamly.Bookings WHERE BookingId IN ('" + bookingId + "','" + packageReservation + "') AND PackageId IS NOT NULL AND Status='Confirmed';"), /\b1\b/);
        assert.ok(packageId.length === 36);
        console.log(language + " " + width + " passed: five roles, real registration, partner approvals, payment before password change, hosting agreement, service and package simulation, refunds, contracts, workspace permissions, two-way hosting messages and payment wording.");
    } finally {
        await Promise.all(contexts.map(context => context.close()));
    }
}
(async () => {
    smtp.listen(2527, "127.0.0.1"); await once(smtp, "listening");
    const browser = await chromium.launch({ executablePath: process.env.ROAMLY_BROWSER || "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe", headless: true });
    try {
        const only = process.env.ROAMLY_QA_LANG;
        if (!only || only === "en") await cycle(browser, "en", process.env.ROAMLY_QA_SWAP_VIEWPORTS ? 390 : 1440, "19");
        if (!only || only === "ar") await cycle(browser, "ar", process.env.ROAMLY_QA_SWAP_VIEWPORTS ? 1440 : 390, "20");
        for (let i = 0; i < 35 && !mail.some(item => item.recipient.includes("release-")); i++)
            await new Promise(resolve => setTimeout(resolve, 500));
        assert.ok(mail.some(item => item.recipient.includes("release-")), "No test workflow email reached the local SMTP receiver");
        console.log("Local SMTP accepted release-workflow mail.");
    } finally { await browser.close(); smtp.close(); }
})().catch(error => { console.error(error.stack); process.exit(1); });
