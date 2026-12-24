const fs = require("node:fs");
const assert = require("node:assert/strict");
const { execFileSync } = require("node:child_process");
const net = require("node:net");
const { once } = require("node:events");
const { chromium } = require(process.env.ROAMLY_PLAYWRIGHT || "playwright-core");

const base = process.env.ROAMLY_QA_URL || "http://localhost:5282";
const database = process.env.ROAMLY_QA_DATABASE;
assert.match(base, /^http:\/\/localhost:\d+$/);
assert.match(database || "", /^RoamlyReleaseCheck_[0-9a-f]{8}$/);
const extended = process.env.ROAMLY_QA_EXTENDED === "1";
const deferred = process.env.ROAMLY_QA_DEFERRED === "1";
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

function mailCode(body) {
    const decoded = body + body.replace(/(?:^[A-Za-z0-9+\/]{20,}={0,2}\n?)+/gm, block => Buffer.from(block, "base64").toString("utf8"))
        + body.replace(/=\n/g, "").replace(/=([0-9A-F]{2})/g, (_, hex) => String.fromCharCode(parseInt(hex, 16)));
    return decoded.match(/\):\s*(?:<br\s*\/?>\s*)?(\d{6})\b/)?.[1];
}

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
    const reviewed = await form.getAttribute("data-checkout") !== null;
    const [response] = await Promise.all([
        page.waitForResponse(r => r.url() === url.href && r.request().method() === "POST"),
        form.locator(button || "button[type=submit]").first().click()
            .then(() => reviewed ? page.locator("[data-pay-confirm]").click() : undefined)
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
        const field = form.locator('[name="' + name + '"]:enabled');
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

async function bookingReference(card) {
    const selector = deferred ? 'a[href^="/booking-alternatives/"]' : 'a[href^="/checkout/bookings/"]';
    const id = idFrom(new URL(await card.locator(selector).getAttribute("href"), base));
    assert.match(id, /^[a-f0-9-]{36}$/i);
    if (deferred) assert.equal(await card.locator('a[href^="/checkout/bookings/"]').count(), 0);
    return id;
}

function assertUnpaidConfirmation(id) {
    const count = sql("SELECT COUNT(*) FROM roamly.Bookings b WHERE b.BookingId='" + id + "' AND b.PaymentMode='None' AND b.Status='Confirmed' AND b.ConfirmedUtc IS NOT NULL" +
        " AND NOT EXISTS (SELECT 1 FROM roamly.PaymentShares s WHERE s.BookingId=b.BookingId)" +
        " AND NOT EXISTS (SELECT 1 FROM roamly.BookingPayouts p WHERE p.BookingId=b.BookingId)");
    assert.match(count, /\b1\b/);
}

// A direct service booking can move to another day, but only with free places and the traveler's acceptance.
async function moveServiceDate({ language, suffix, date, traveler, supplier, admin }) {
    const shift = days => new Date(Date.parse(date) + days * 86400000).toISOString().slice(0, 10);
    const title = "Old town walk " + suffix;
    await supplier.goto(base + "/supplierDashboard/catalog");
    const editor = supplier.locator("#new-service form[data-service-editor]");
    await supplier.locator("#new-service > summary").click();
    await editor.locator("details > summary").click();
    await inputs(editor, { title, description: "A guided walk.", placeId: "77", capacity: "2", price: "20",
        titleArabic: "جولة بالبلدة القديمة " + suffix, descriptionArabic: "جولة مع دليل." });
    await editor.locator("[name=branchId]").selectOption({ index: 1 });
    await post(supplier, editor);
    const serviceCard = supplier.locator("article").filter({ has: supplier.locator('h3[data-text-en="' + title + '"]') });
    await post(supplier, serviceCard.locator('form[action$="/publication"]'), 'button[name="publish"][value="true"]');
    const serviceId = sql("SELECT ServiceId FROM roamly.SupplierServices WHERE Title='" + title + "'").match(/[a-f0-9-]{36}/i)[0].toLowerCase();

    const reserve = async (day, party) => {
        await traveler.goto(base + "/jordan/reserve/service/" + serviceId);
        const form = traveler.locator('form[action="/jordan/reserve"]');
        await inputs(form, { date: day, party });
        await post(traveler, form, "button");
        await post(traveler, form, "button");
        return sql("SELECT BookingId FROM roamly.Bookings WHERE ServiceId='" + serviceId + "' AND ServiceDate='" + day + "'").match(/[a-f0-9-]{36}/i)[0].toLowerCase();
    };
    const booking = await reserve(date, "1");
    await sign(traveler, "booking", booking);
    await sign(supplier, "booking", booking);
    await traveler.goto(base + "/checkout/bookings/" + booking);
    await post(traveler, traveler.locator('form[action$="/simulation"]'), "button");
    const total = sql("SELECT GrossMinor FROM roamly.Bookings WHERE BookingId='" + booking + "'");
    await reserve(shift(1), "2");

    const url = base + "/booking-alternatives/" + booking;
    const on = day => assert.match(sql("SELECT COUNT(*) FROM roamly.Bookings WHERE BookingId='" + booking + "' AND ServiceDate='" + day + "' AND Status='Confirmed'"), /\b1\b/, "Booking date should be " + day);
    const pending = () => sql("SELECT COUNT(*) FROM roamly.BookingRevisions WHERE BookingId='" + booking + "' AND Status='Pending'");
    const propose = async day => {
        await supplier.goto(url);
        const form = supplier.locator('form[action$="/propose"]');
        await inputs(form, { reason: "The guide is away that day.", date: day });
        await post(supplier, form, "button");
    };
    await propose(shift(1));
    assert.match(pending(), /\b0\b/, "A full day must not be offered");
    await propose(shift(2));
    assert.match(pending(), /\b1\b/);
    on(date);
    await traveler.goto(url);
    assert.ok((await traveler.locator(".arrangement-comparison").first().innerText()).length);
    await post(traveler, traveler.locator('form[action$="/decide"]'), 'button[value="Declined"]');
    on(date);
    await admin.goto(url);
    assert.equal(await admin.locator('a[href^="/agreements/"]').count(), 0);

    await propose(shift(3));
    await reserve(shift(3), "2");
    await traveler.goto(url);
    await post(traveler, traveler.locator('form[action$="/decide"]'), 'button[value="Accepted"]');
    on(date);
    assert.match(pending(), /\b1\b/, "A day that filled up must leave the proposal undecided");
    await post(traveler, traveler.locator('form[action$="/decide"]'), 'button[value="Declined"]');

    await propose(shift(4));
    await traveler.goto(url);
    await post(traveler, traveler.locator('form[action$="/decide"]'), 'button[value="Accepted"]');
    on(shift(4));
    assert.equal(sql("SELECT GrossMinor FROM roamly.Bookings WHERE BookingId='" + booking + "'"), total);
    await traveler.goto(base + "/agreements/booking/" + booking);
    assert.ok((await traveler.locator(".agreement-terms").getAttribute("data-text-en")).includes(date), "The signed agreement keeps its date");
    const revision = sql("SELECT Id FROM roamly.BookingRevisions WHERE BookingId='" + booking + "' AND Status='Accepted'").match(/[a-f0-9-]{36}/i)[0].toLowerCase();
    await sign(traveler, "replacement", revision);
    await sign(supplier, "replacement", revision);
    assert.ok((await supplier.locator(".agreement-terms").textContent()).includes(language === "ar" ? "التاريخ الجديد" : "New date"));
}

async function cycle(browser, language, width, day) {
    const roles = {
        traveler: "/travelerDashboard/index.html", supplier: "/supplierDashboard/catalog/overview",
        agency: "/agencyDashboard/package-studio", host: "/hosting", admin: "/adminDashboard/account-reviews"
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
        const generation = traveler.waitForResponse(response => response.url() === base + "/jordan/plan/generate" &&
            response.request().method() === "POST", { timeout: 40000 });
        await form.locator("[data-ai-submit]").click({ timeout: 40000 });
        assert.equal((await generation).status(), 200);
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
                await page.waitForURL(base + "/jordan/plan?result=true");
                const restored = page.locator('form[action="/jordan/plan"]');
                assert.equal(await restored.locator("[name=days]").inputValue(), "Release trip " + suffix);
                await post(page, restored, 'button[value="save"]');
                await page.waitForURL(base + "/jordan/my-trips");
                assert.match(sql("SELECT COUNT(*) FROM roamly.TripPlans WHERE TravelerId=(SELECT AccountId FROM roamly.Accounts WHERE Email='" + account.email + "')"), /\b1\b/);
                await page.goto(base + "/travelerDashboard/settings.html");
                await page.waitForURL(base + "/account/preferences#preferences");
                const preferences = page.locator('form[action="/account/preferences"]');
                await inputs(preferences, { homeLocation: "Amman", currency: "JOD", language });
                await post(page, preferences);
                assert.match(sql("SELECT COUNT(*) FROM roamly.Accounts WHERE Email='" + account.email + "' AND HomeLocation='Amman' AND PreferredCurrency='JOD' AND PreferredLanguage='" + language + "'"), /\b1\b/);
                await page.goto(base + "/traveler-plans/traveler-trip");
                const purchase = page.locator('form[action="/traveler-plans/traveler-trip"]');
                if (deferred) {
                    assert.equal(await purchase.count(), 0);
                } else {
                    await post(page, purchase);
                    await page.waitForURL(/\/billing\/subscription\/[0-9a-f-]{36}$/);
                    assert.match(sql("SELECT COUNT(*) FROM roamly.PlanPurchases WHERE AccountId=(SELECT AccountId FROM roamly.Accounts WHERE Email='" + account.email + "') AND PlanCode='traveler-trip' AND Status='Paid' AND CreditsRemaining=1"), /\b1\b/);
                }
                continue;
            }
            await page.waitForURL(/\/account\/email\/verify\?userId=/);
            let otp;
            for (let attempt = 0; attempt < 40 && !otp; attempt++) {
                otp = mail.filter(item => item.recipient.includes(account.email)).map(item => mailCode(item.body)).find(Boolean);
                if (!otp) await new Promise(resolve => setTimeout(resolve, 1000));
            }
            assert.ok(otp, "No verification code reached the applicant");
            const codeForm = page.locator('form[action="/account/email/verify"]');
            if (role === "supplier") {
                await codeForm.locator("[name=code]").fill(otp === "000000" ? "111111" : "000000");
                await codeForm.locator("button").click();
                await page.locator("[role=alert]").waitFor();
            }
            await codeForm.locator("[name=code]").fill(otp);
            await codeForm.locator("button").click();
            await page.waitForURL(base + "/account/email/complete");
            assert.match(sql("SELECT COUNT(*) FROM dbo.AspNetUsers WHERE Email='" + account.email + "' AND EmailConfirmed=1"), /\b1\b/);
            await page.goto(base + "/travelerDashboard/sign-in.html");
            await viewport(page, language);
            await inputs(registration, { email: account.email, password: pass });
            assert.equal((await auth(page, "/account/session")).state, "pending");
            const blocked = await page.request.get(base + roles[role], { maxRedirects: 0 });
            assert.ok([302, 403].includes(blocked.status()));

            await admin.reload();
            const review = admin.locator("article").filter({ has: admin.getByRole("heading", { name: account.name, exact: true }) });
            const decision = review.locator('form[action$="/decision"]');
            if (role === "host") {
                const note = "Confirm the kitchen capacity " + suffix;
                await decision.locator("[name=reason]").fill(note);
                await post(admin, decision, 'button[value="Clarify"]');
                await inputs(registration, { email: account.email, password: pass });
                const pending = await auth(page, "/account/session");
                assert.equal(pending.state, "pending");
                assert.equal(pending.note, note);
                await page.goto(base + "/inbox/notifications");
                await page.locator(".workspace-notification").first().waitFor();
                await page.goto(base + "/travelerDashboard/sign-in.html");
            }
            await post(admin, decision, 'button[value="Approved"]');

            await inputs(registration, { email: account.email, password: pass });
            const first = await auth(page, "/account/session");
            assert.equal(first.state, "changePassword");
            await inputs(registration, { newPassword: next });
            const entered = await auth(page, "/account/session");
            if (role !== "host") {
                if (entered.state !== undefined) assert.equal(entered.state, "subscriptionRequired");
                await page.waitForURL(base + "/subscriptions");
                await viewport(page, language);
                const locked = await page.request.get(base + roles[role], { maxRedirects: 0 });
                assert.ok([302, 403].includes(locked.status()));
                if (deferred) {
                    assert.equal(await page.locator('form[action="/subscriptions"]').count(), 0);
                    const grant = review.locator('form[action$="/partner-access"]');
                    await inputs(grant, { months: "1" });
                    await post(admin, grant);
                    await page.goto(base + "/travelerDashboard/sign-in.html");
                    await inputs(registration, { email: account.email, password: next });
                    assert.equal((await auth(page, "/account/session")).role, role);
                } else {
                    await post(page, page.locator('form[action="/subscriptions"]').first());
                    await page.locator(".pay-success").locator('a[href="' + roles[role] + '"]').click();
                }
            } else assert.equal(entered.role, role);
            await page.waitForURL(base + roles[role]);
            await viewport(page, language);
            const reviewCount = role === "host" ? 2 : 1;
            assert.match(sql("SELECT COUNT(*) FROM roamly.Notifications WHERE Channel='InApp' AND EventKey LIKE 'review:%' AND AccountId=(SELECT AccountId FROM roamly.Accounts WHERE Email='" + account.email + "')"), new RegExp("\\b" + reviewCount + "\\b"));
            await page.goto(base + "/inbox/notifications");
            assert.ok(await page.locator(".workspace-notification").count() >= reviewCount);
        }

        const rejected = await browser.newContext();
        contexts.push(rejected);
        const applicant = await rejected.newPage();
        const rejectedEmail = "release-rejected-" + suffix + "@example.test";
        const rejectedName = "Rejected host " + suffix;
        await applicant.goto(base + "/travelerDashboard/sign-in.html?register=host");
        const rejectedForm = applicant.locator("#roamly-sign-in");
        await inputs(rejectedForm, { fullName: rejectedName, email: rejectedEmail, password: pass, confirmPassword: pass, dishes: "Maqluba" });
        await rejectedForm.locator("[name=terms]").check();
        await auth(applicant, "/account/registration");
        await applicant.waitForURL(/\/account\/email\/verify\?userId=/);
        await applicant.goto(base + "/travelerDashboard/sign-in.html");
        await applicant.waitForFunction(() => document.body.dataset.authMode === "login");
        await admin.reload();
        const rejection = admin.locator("article").filter({ has: admin.getByRole("heading", { name: rejectedName, exact: true }) }).locator('form[action$="/decision"]');
        const rejectionReason = "Registration details could not be confirmed " + suffix;
        await rejection.locator("[name=reason]").fill(rejectionReason);
        await post(admin, rejection, 'button[value="Rejected"]');
        await inputs(rejectedForm, { email: rejectedEmail, password: pass });
        const rejectedDecision = await auth(applicant, "/account/session");
        assert.equal(rejectedDecision.state, "rejected");
        assert.equal(rejectedDecision.note, rejectionReason);
        await denied(applicant, "/hosting", /sign-in/i);
        assert.match(sql("SELECT COUNT(*) FROM roamly.Notifications WHERE Channel='InApp' AND EventKey LIKE 'review:%' AND AccountId=(SELECT AccountId FROM roamly.Accounts WHERE Email='" + rejectedEmail + "')"), /\b1\b/);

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
        await hosted.locator(":scope > summary").click();
        form = hosted.locator('form[action$="/hosting-draft"]');
        await form.locator("details summary").click();
        await inputs(form, { placeId: "77", title: "Maqluba " + suffix,
            description: "Prepare and share maqluba together in Petra.", price: "35",
            titleArabic: "مقلوبة " + suffix, descriptionArabic: "حضّر المقلوبة مع المضيفة في البتراء." });
        await post(supplier, form);
        const listing = supplier.locator("article").filter({ has: supplier.locator('h3[data-text-en="Maqluba ' + suffix + '"]') });
        await post(supplier, listing.locator('form[action$="/publication"]'), 'button[name="publish"][value="true"]');

        await traveler.goto(base + "/experiences/local");
        const catalog = traveler.locator("article").filter({ has: traveler.locator('h2[data-text-en="Maqluba ' + suffix + '"]') });
        await catalog.locator('a[href^="/jordan/reserve/service/"]').click();
        form = traveler.locator('form[action="/jordan/reserve"]');
        await inputs(form, { party: "2" });
        await post(traveler, form, "button");
        await post(traveler, form, "button");
        const reserved = traveler.locator("article").filter({ has: traveler.locator('[data-text-en="Maqluba ' + suffix + '"]') });
        await reserved.getByText((language === "ar" ? "مقلوبة " : "Maqluba ") + suffix, { exact: true }).waitFor();
        const bookingId = deferred ? await bookingReference(reserved) :
            idFrom(new URL(await reserved.locator('a[href^="/agreements/booking/"]').getAttribute("href"), base));
        await denied(agency, "/checkout/bookings/" + bookingId, /accessdenied/i);
        await denied(host, "/agreements/booking/" + bookingId);
        if (deferred) {
            assertUnpaidConfirmation(bookingId);
            await sign(traveler, "booking", bookingId); await sign(supplier, "booking", bookingId);
        } else {
            assert.equal(await reserved.locator('a[href^="/checkout/bookings/"]').count(), 0);
            await traveler.goto(base + "/checkout/bookings/" + bookingId);
            await traveler.waitForURL(base + "/agreements/booking/" + bookingId);
            const token = await traveler.locator('form[data-signature-form] input[name="__RequestVerificationToken"]').inputValue();
            const premature = await traveler.request.post(base + "/checkout/bookings/" + bookingId + "/simulation", {
                form: { scenario: "Success", __RequestVerificationToken: token }, maxRedirects: 0
            });
            assert.equal(premature.status(), 302);
            assert.match(premature.headers().location, /\/agreements\/booking\//);
            assert.match(sql("SELECT COUNT(*) FROM roamly.PaymentShares WHERE BookingId='" + bookingId + "'"), /\b0\b/);
            await supplier.goto(base + "/supplierDashboard/catalog#supplier-bookings-title");
            await supplier.reload();
            const supplierRequest = supplier.locator("article").filter({
                has: supplier.locator('a[href="/agreements/booking/' + bookingId + '"]')
            });
            await supplierRequest.locator('a[href^="/agreements/booking/"]').waitFor();
            await sign(traveler, "booking", bookingId);
            await traveler.goto(base + "/checkout/bookings/" + bookingId);
            await traveler.waitForURL(base + "/agreements/booking/" + bookingId);
            await sign(supplier, "booking", bookingId);
            await traveler.goto(base + "/checkout/bookings/" + bookingId);
            await paymentCopy(traveler);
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
            await supplier.goto(base + "/supplierDashboard/catalog#supplier-bookings-title");
            await supplierRequest.locator('a[href="/booking-alternatives/' + bookingId + '"]').waitFor();
            await supplier.goto(base + "/agreements/booking/" + bookingId);
            assert.equal(await supplier.locator('form[data-signature-form]').count(), 0);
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
            assert.ok(await traveler.locator('details [data-text-en="Maqluba ' + suffix + '"]').count());
        }
        await traveler.goto(base + "/agreements/booking/" + bookingId);
        assert.equal(await traveler.locator("[data-signature-preview]").count(), 2);

        await agency.goto(base + "/agencyDashboard/package-studio");
        form = agency.locator('form[action$="/new"]');
        await form.locator("..").locator("summary").click();
        const packageEnd = extended ? "2099-06-" + (Number(day) + 1) : offerDate;
        await inputs(form, { title: "Petra QA " + suffix, placeId: "77", start: offerDate, end: packageEnd, capacity: "2", price: "120", audience: "Both",
            pickup: "Amman", dropoff: "Amman", description: "A complete day trip to Petra.",
            titleArabic: "رحلة البتراء " + suffix, descriptionArabic: "رحلة يوم كامل إلى البتراء.", pickupArabic: "عمّان", dropoffArabic: "عمّان" });
        await post(agency, form);
        const packageId = idFrom(agency.url());
        const itinerary = agency.locator("form[data-package-day]").first();
        await inputs(itinerary, { destinationId: "77", title: "Petra and local culture", details: "A day in Petra.", transport: "Private minibus", meals: "Lunch",
            titleArabic: "البتراء والثقافة المحلية", detailsArabic: "يوم في البتراء.", transportArabic: "حافلة صغيرة خاصة", mealsArabic: "الغداء" });
        await post(agency, itinerary);

        if (extended) {
            const departure = agency.locator("form[data-package-day]").nth(1);
            await inputs(departure, { destinationId: "77", title: "Return from Petra", details: "Check out and return.",
                transport: "Private car", titleArabic: "العودة من البتراء", detailsArabic: "مغادرة الفندق والعودة.", transportArabic: "سيارة خاصة" });
            await post(agency, departure);
            await post(agency, agency.locator('form[action$="/publish"]'));
            assert.match(sql("SELECT Status FROM roamly.AgencyPackages WHERE PackageId='" + packageId + "'"), /Draft/);
            await itinerary.locator("..").locator("summary").click();
            const hotelSearch = itinerary.locator("[data-hotel-search]");
            assert.match(await hotelSearch.getAttribute("href"), /^https:\/\/www\.google\.com\/maps\/search\//);
            await inputs(itinerary, { hotel: "Petra QA Inn", rooms: "1", reference: "PRIVATE-QA-" + suffix });
            await post(agency, itinerary);

            const request = agency.locator('form[action$="/request"]');
            await request.locator("..").locator("summary").click();
            await inputs(request, { day: "1", supplierId: await request.locator("[name=supplierId] option")
                .filter({ hasText: accounts.supplier.name }).getAttribute("value"), activity: "Petra QA walk " + suffix,
                activityArabic: "جولة البتراء", time: "10:00", details: "Please confirm a guided walk." });
            await post(agency, request);
            const activityCard = agency.locator("article").filter({ hasText: "Petra QA walk " + suffix });
            const activityPath = await activityCard.locator('a[href*="/activity/"]').getAttribute("href");
            const activityId = idFrom(new URL(activityPath, base).href);
            await supplier.goto(base + activityPath);
            const message = supplier.locator('form[action$="/messages"]');
            await inputs(message, { body: "Is a 90-minute walk suitable?" });
            await post(supplier, message);
            await agency.goto(base + activityPath);
            await agency.getByText("Is a 90-minute walk suitable?", { exact: true }).waitFor();
            await inputs(agency.locator('form[action$="/messages"]'), { body: "Yes, 90 minutes is suitable." });
            await post(agency, agency.locator('form[action$="/messages"]'));
            await supplier.goto(base + activityPath);
            await supplier.getByText("Yes, 90 minutes is suitable.", { exact: true }).waitFor();
            await supplier.goto(base + "/agencyDashboard/package-studio/supplier");
            const quote = supplier.locator('form[action$="/' + activityId + '"]');
            await inputs(quote, { price: "30" });
            await post(supplier, quote, 'button[value="Quoted"]');
            await agency.goto(base + "/agencyDashboard/package-studio/" + packageId);
            const agreement = agency.locator('form[action$="/agreement"]')
                .filter({ has: agency.locator('input[value="' + activityId + '"]') });
            await post(agency, agreement);
            assert.match(sql("SELECT Status FROM roamly.CoordinationRequests WHERE RequestId='" + activityId + "'"), /Confirmed/);
            assert.equal(await supplier.request.get(base + "/package-changes", { maxRedirects: 0 }).then(r => r.status()), 302);
        }
        await post(agency, agency.locator('form[action$="/publish"]'));
        await traveler.goto(base + "/jordan/packages");
        const pkg = traveler.locator("article").filter({ has: traveler.locator('h2[data-text-en="Petra QA ' + suffix + '"]') });
        if (extended) {
            assert.match(await pkg.textContent(), /Petra QA Inn/);
            assert.ok(!(await traveler.locator("main").textContent()).includes("PRIVATE-QA-" + suffix));
        }
        await pkg.locator('a[href^="/jordan/reserve/package/"]').click();
        form = traveler.locator('form[action="/jordan/reserve"]');
        if (extended) {
            assert.equal(await form.locator("[name=party]").inputValue(), "2");
            assert.equal(await form.locator("[name=party]").getAttribute("readonly"), "readonly");
        } else await inputs(form, { party: "2" });
        await post(traveler, form, "button");
        await post(traveler, form, "button");
        const packageBooking = traveler.locator("article").filter({ has: traveler.locator('[data-text-en="Petra QA ' + suffix + '"]') });
        const packageReservation = await bookingReference(packageBooking);
        if (deferred) {
            assertUnpaidConfirmation(packageReservation);
        } else {
            await packageBooking.locator('a[href^="/checkout/bookings/"]').click();
            await post(traveler, traveler.locator('form[action$="/simulation"]'), "button");
            if (extended) {
                const payout = sql("SELECT AmountMinor FROM roamly.BookingPayouts WHERE BookingId='" + packageReservation +
                    "' AND Status='Settled' AND TransferKey LIKE 'activity:%'");
                assert.match(payout, /\b30000\b/);
            }
        }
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
        const caseCard = admin.locator("article").filter({ has: admin.locator('[data-text-en="Petra QA ' + suffix + '"]') });
        await caseCard.locator('a[href="/booking-alternatives/' + packageReservation + '"]').waitFor();
        assert.match(sql("SELECT Status FROM roamly.BookingRevisions WHERE BookingId='" + packageReservation + "';"), /Declined/);

        if (deferred) {
            // A declined proposal never becomes the current arrangement. A later one may be accepted.
            await agency.goto(alternativeUrl);
            const secondReplacement = "Meet at the Petra Visitor Centre at 10 AM. " + suffix;
            await inputs(proposal, { reason: "A later pickup is now available.", replacement: secondReplacement });
            await post(agency, proposal, "button");
            await traveler.goto(alternativeUrl);
            await traveler.getByText(secondReplacement, { exact: true }).waitFor();
            assert.match(sql("SELECT COUNT(*) FROM roamly.BookingRevisions WHERE BookingId='" + packageReservation + "' AND Status='Accepted'"), /\b0\b/);
            await post(traveler, traveler.locator('form[action$="/decide"]'), 'button[value="Accepted"]');
            assert.match(sql("SELECT COUNT(*) FROM roamly.BookingRevisions WHERE BookingId='" + packageReservation + "' AND Status='Accepted'"), /\b1\b/);
            await agency.reload();
            await agency.getByText(secondReplacement, { exact: true }).first().waitFor();
        }


        if (extended) {
            await agency.goto(base + "/agencyDashboard/package-studio");
            const newPackage = agency.locator('form[action$="/new"]');
            await newPackage.locator("..").locator("summary").click();
            await inputs(newPackage, { title: "Private offer QA " + suffix, placeId: "77", start: offerDate, end: offerDate,
                capacity: "2", price: "120", audience: "Both", pickup: "Amman", dropoff: "Amman", description: "Petra day trip.",
                titleArabic: "باقة خاصة " + suffix, descriptionArabic: "رحلة إلى البتراء.", pickupArabic: "عمّان", dropoffArabic: "عمّان" });
            await post(agency, newPackage);
            const flexiblePackageId = idFrom(agency.url());
            const flexibleDay = agency.locator("form[data-package-day]").first();
            await inputs(flexibleDay, { destinationId: "77", title: "A day in Petra", details: "A guided walk.", transport: "Private car",
                titleArabic: "يوم في البتراء", detailsArabic: "جولة مع دليل.", transportArabic: "سيارة خاصة" });
            await post(agency, flexibleDay);
            await post(agency, agency.locator('form[action$="/publish"]'));
            await traveler.goto(base + "/package-changes/start/" + flexiblePackageId);
            const inquiry = traveler.locator("main form").first();
            await inputs(inquiry, { body: "Can we meet at a different entrance?" });
            await post(traveler, inquiry);
            const thread = traveler.url();
            await agency.goto(thread);
            await agency.getByText("Can we meet at a different entrance?", { exact: true }).waitFor();
            const offer = agency.locator('form[action$="/offer"]');
            await inputs(offer, { partySize: "1", origin: "Local", total: "136", pickup: "Petra visitor entrance",
                hotel: "Petra QA Inn", transport: "Private car", itinerary: "Meet at the visitor entrance for a guided walk." });
            await post(agency, offer);
            await traveler.reload();
            const accept = traveler.locator('form[action$="/accept"]');
            await post(traveler, accept);
            await post(traveler, traveler.locator('form[action$="/book"]'));
            const privateBooking = idFrom(traveler.url());
            const record = sql("SELECT COUNT(*) FROM roamly.Bookings WHERE BookingId='" + privateBooking + "' AND CustomOfferId IS NOT NULL AND GrossMinor=136000");
            assert.match(record, /\b1\b/);
            if (deferred) assertUnpaidConfirmation(privateBooking);
            else {
                await traveler.goto(base + "/checkout/bookings/" + privateBooking);
                await post(traveler, traveler.locator('form[action$="/simulation"]'), ".jopacc-checkout__button");
                assert.match(sql("SELECT Status FROM roamly.Bookings WHERE BookingId='" + privateBooking + "'"), /Confirmed/);
            }
        }

        if (extended && !deferred) await moveServiceDate({ language, suffix, date, traveler, supplier, admin });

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
                    assert.equal(response.status(), deferred && route.startsWith("/checkout/") ? 302 : 200, role + " could not open " + route);
                    if (deferred && route.startsWith("/checkout/")) assert.match(response.headers().location, /\/jordan\/my-trips/);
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
                if (path === roles[role] && process.env.ROAMLY_QA_SCREENSHOTS) {
                    const folder = process.env.ROAMLY_QA_SCREENSHOTS;
                    fs.mkdirSync(folder, { recursive: true });
                    await page.screenshot({ path: folder + "/" + language + "-" + width + "-" + role + ".png" });
                }
            }
        }
        assert.match(sql("SELECT COUNT(*) FROM roamly.Bookings WHERE BookingId IN ('" + bookingId + "','" + packageReservation + "') AND PackageId IS NOT NULL AND Status='Confirmed';"), /\b1\b/);
        assert.ok(packageId.length === 36);
        if (extended) {
            await traveler.context().clearCookies();
            await denied(traveler, "/jordan/my-trips", /sign-in/i);
            await denied(traveler, "/package-changes/reservation/" + packageReservation, /sign-in/i);
            const expired = await traveler.request.post(base + "/booking-alternatives/" + packageReservation + "/decide", {
                form: { decision: "Accepted" }, maxRedirects: 0
            });
            assert.ok([302, 401, 403].includes(expired.status()), "No expired session may update arrangements");
        }
        const reviewRecipients = [accounts.supplier.email, accounts.agency.email, accounts.host.email, rejectedEmail];
        const recipientList = reviewRecipients.map(email => "'" + email + "'").join(",");
        const delivery = "SELECT COUNT(*) FROM roamly.Notifications n JOIN roamly.Accounts a ON a.AccountId=n.AccountId WHERE n.Channel='Email' AND n.EventKey LIKE 'review:%' AND n.Status='Sent' AND a.Email IN (" + recipientList + ")";
        let reviewMailSent = 0;
        for (let attempt = 0; attempt < 30; attempt++) {
            reviewMailSent = Number(sql(delivery).trim().split(/\r?\n/).at(-1));
            if (reviewMailSent >= 5) break;
            await new Promise(resolve => setTimeout(resolve, 1000));
        }
        assert.equal(reviewMailSent, 5, "Review email delivery count");
        assert.ok(reviewRecipients.every(email => mail.some(item => item.recipient.includes(email))), "Missing SMTP envelope for an applicant");
        console.log(deferred ? language + " " + width + " passed: registration, reviews, manual access, unpaid confirmations, contracts, permissions, chat and local SMTP." : language + " " + width + " passed: five roles, real registration, partner approvals, payment before password change, hosting agreement, service and package simulation, refunds, contracts, workspace permissions, two-way hosting messages and payment wording.");
    } finally {
        await Promise.all(contexts.map(context => context.close()));
    }
}
(async () => {
    smtp.listen(2527, "127.0.0.1"); await once(smtp, "listening");
    const browser = await chromium.launch({ executablePath: process.env.ROAMLY_BROWSER || "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe", headless: true });
    try {
        const only = process.env.ROAMLY_QA_LANG;
        const width = Number(process.env.ROAMLY_QA_WIDTH);
        if (!only || only === "en") await cycle(browser, "en", width || (process.env.ROAMLY_QA_SWAP_VIEWPORTS ? 390 : 1440), "19");
        if (!only || only === "ar") await cycle(browser, "ar", width || (process.env.ROAMLY_QA_SWAP_VIEWPORTS ? 1440 : 390), "20");
        for (let i = 0; i < 35 && !mail.some(item => item.recipient.includes("release-")); i++)
            await new Promise(resolve => setTimeout(resolve, 500));
        assert.ok(mail.some(item => item.recipient.includes("release-")), "No test workflow email reached the local SMTP receiver");
        console.log("Local SMTP accepted release-workflow mail.");
    } finally { await browser.close(); smtp.close(); }
})().catch(error => { console.error(error.stack); process.exit(1); });
