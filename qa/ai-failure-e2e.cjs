const assert = require("node:assert/strict");
const http = require("node:http");
const { once } = require("node:events");
const { chromium } = require(process.env.ROAMLY_PLAYWRIGHT || "playwright-core");

const base = process.env.ROAMLY_QA_AI_URL || "http://localhost:5334";
assert.match(base, /^http:\/\/localhost:\d+$/);
const modes = {
    offline: (_, response) => response.writeHead(503).end(),
    malformed: (_, response) => response.end("{bad json"),
    invented: (_, response) => response.end(JSON.stringify({ message: {
        content: JSON.stringify({ days: ["Book a room at the Imaginary Inn for 30 JOD."] })
    } })),
    timeout: () => {}
};

(async () => {
    let mode;
    let requests = 0;
    const server = http.createServer((request, response) => {
        assert.equal(request.url, "/api/chat");
        requests++;
        request.resume();
        modes[mode](request, response);
    });
    server.listen(5335, "127.0.0.1");
    await once(server, "listening");
    const browser = await chromium.launch({ channel: "msedge" });
    try {
        for (mode of Object.keys(modes)) {
            const page = await browser.newPage();
            await page.goto(base + "/jordan/plan");
            const form = page.locator('form[action="/jordan/plan"]');
            await form.locator('select[name=arrival]:enabled').selectOption("Amman");
            await form.locator('[name=placeId]').selectOption("77");
            await form.locator('[name=start]').fill("2099-06-19");
            await form.locator('[name=end]').fill("2099-06-19");
            const before = requests;
            await form.locator("[data-ai-submit]").click({ timeout: 75000 });
            await page.getByText("AI couldn't complete your itinerary. You can edit and save this basic plan.", {
                exact: true
            }).waitFor({ timeout: 75000 });
            assert.equal(requests, before + 1);
            assert.equal(await form.locator('textarea[name=days]').count(), 1);
            assert.match(await form.locator('textarea[name=days]').inputValue(), /Amman/);
            assert.equal(await form.locator('button[value="preview"]').count(), 0);
            assert.ok(await form.locator('button[value="save"]').isEnabled());
            console.log(mode + ": produced an editable basic itinerary after rejecting the AI response");
            await page.close();
        }
    } finally {
        await browser.close();
        server.close();
        server.closeAllConnections();
    }
})().catch(error => { console.error(error); process.exitCode = 1; });
