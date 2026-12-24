(() => {
    const hero = document.querySelector("[data-food-carousel]");
    if (!hero) return;
    const stories = [...document.querySelectorAll("[data-food-story]")];
    const plates = [...hero.querySelectorAll("[data-food-plate]")];
    const current = hero.querySelector("[data-food-current]");
    const subtitle = hero.querySelector("[data-food-subtitle]");
    const toggle = hero.querySelector("[data-food-toggle]");
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    const arabic = () => document.documentElement.lang === "ar";
    const local = (ar, en) => arabic() ? ar : en;
    const dishName = story => local(story.dataset.foodName, story.dataset.foodEnglish);
    const englishStories = [
        ["A feast that brings everyone together", "When the warm jameed goes over the rice and lamb, chairs draw closer and family stories begin.", "Lamb · jameed · rice and shrak bread"],
        ["A cup after the feast", "The brass dallah makes its way around the guests. Cardamom reaches you before the cup, and every pour of dark, unsweetened coffee gives the conversation a little longer before dessert.", "Dark coffee · cardamom · no sugar"],
        ["A sweet end to the gathering", "After mansaf and coffee comes warm knafeh. Pistachios dot the golden crust, and the people who ask for a small piece usually come back for seconds.", "Cheese · syrup · pistachios"],
        ["Wait for the flip", "Eggplant, cauliflower and rice cook in layers. When the pot turns over, all eyes are on the platter. Serve it with cold yogurt, and give the first bite to whoever waited for the flip.", "Rice · vegetables · chicken"],
        ["A bowl of warmth", "Lentils, cracked wheat and yogurt simmer slowly. Fried onions on top make it especially welcome around the family table on a cold day.", "Lentils · cracked wheat · yogurt"],
        ["A desert lunch, slow-cooked", "In Wadi Rum, meat and vegetables cook in an oven beneath the sand. Hours later, the smell of roasting greets everyone as the lid comes off.", "Underground roasting · meat and vegetables"],
        ["Sumac and olive oil", "Taboon bread soaks up olive oil, onions and sumac under roast chicken. This Palestinian dish is also shared at many tables in Jordan.", "Taboon bread · sumac · onions"],
        ["A simple dish with a royal story", "Tomatoes and peppers simmer slowly in oil, ready to scoop up with bread. King Abdullah II recalled sharing his favourite dish with fellow soldiers beside a tank.", "Tomatoes · olive oil · bread"],
        ["Breakfast on the go", "Crisp, spiced falafel is just as good dipped in hummus as tucked into warm bread with pickles for the morning walk.", "Chickpeas · spices · pickles"],
        ["The first bowl on the breakfast table", "Chickpeas, tahini and lemon meet a drizzle of olive oil. Set the bowl in the middle and let everyone scoop up their own bite.", "Chickpeas · tahini · olive oil"],
        ["Layers from the kitchens of northern Jordan", "Thin dough wraps layers of onion, chicken and olive oil. When the browned edges are cut, the sweet smell of onions rises from inside.", "Dough · onions · chicken"],
        ["Each dumpling folded by hand", "Small meat-filled dumplings simmer in yogurt. Folding them takes time and gives everyone around the table a chance to talk.", "Dough · meat · yogurt"],
        ["The scent of the bakery", "Split warm sesame kaak and fill it with za’atar or cheese. With a cup of tea, it makes a good pause on a morning walk.", "Bread · sesame · za’atar"]
    ];
    const arabicStories = stories.map(story => [...story.querySelectorAll(".food-story__text > p")].slice(0, 3).map(p => p.textContent));
    let active = 0;
    let running = !reducedMotion.matches;
    let visible = false;
    let startX = null;
    const wrap = x => (x + stories.length) % stories.length;

    function move(step) {
        active = wrap(active + step);
        plates.forEach((plate, i) => plate.dataset.position =
            i === active ? "active" : i === wrap(active - 1) ? "previous" : i === wrap(active + 1) ? "next" : "off");
        current.textContent = dishName(stories[active]);
        current.href = "#" + stories[active].id;
        subtitle.textContent = local(stories[active].dataset.foodSubtitle, englishStories[active][0]);
    }

    function updateToggle() {
        toggle.textContent = running ? local("وقّف الحركة", "Pause carousel") : local("شغّل الحركة", "Play carousel");
        toggle.setAttribute("aria-pressed", String(!running));
    }

    hero.querySelectorAll("[data-food-step]").forEach(button => button.addEventListener("click", () => move(Number(button.dataset.foodStep))));
    toggle.addEventListener("click", () => { running = !running; updateToggle(); });
    reducedMotion.addEventListener("change", event => { running = !event.matches; updateToggle(); });
    hero.addEventListener("keydown", event => {
        if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") return;
        event.preventDefault();
        move(event.key === "ArrowLeft" ? 1 : -1);
    });
    hero.addEventListener("touchstart", event => { startX = event.touches[0].clientX; }, { passive:true });
    hero.addEventListener("touchend", event => {
        if (startX === null) return;
        const delta = event.changedTouches[0].clientX - startX;
        if (Math.abs(delta) > 50) move(delta < 0 ? 1 : -1);
        startX = null;
    }, { passive:true });
    new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; }, { threshold:.3 }).observe(hero);
    setInterval(() => {
        if (running && visible && !document.hidden && !hero.matches(":focus-within")) move(1);
    }, 2000);
    updateToggle();

    const tray = document.querySelector("[data-food-tray]");
    const count = document.querySelector("[data-food-count]");
    const picks = [...document.querySelectorAll("[data-food-pick]")];
    let selected = new Set();
    try {
        const saved = JSON.parse(localStorage.getItem("roamlyFoodTable") || "[]");
        if (Array.isArray(saved)) selected = new Set(saved.filter(id => stories.some(story => story.id === id)));
    } catch { /* Optional local storage. */ }

    function render() {
        tray.replaceChildren();
        for (const story of stories) {
            if (!selected.has(story.id)) continue;
            const item = document.createElement("li");
            const button = document.createElement("button");
            button.type = "button";
            button.setAttribute("aria-label", local("شيل " + dishName(story) + " من السفرة", "Remove " + dishName(story) + " from the table"));
            const plate = story.querySelector(".food-plate").cloneNode();
            plate.classList.remove("food-story__plate");
            plate.removeAttribute("role");
            plate.removeAttribute("aria-label");
            plate.setAttribute("aria-hidden", "true");
            button.append(plate, dishName(story));
            button.addEventListener("click", () => {
                selected.delete(story.id);
                render();
                (tray.querySelector("button") || query).focus();
            });
            item.append(button);
            tray.append(item);
        }
        picks.forEach(button => {
            const isSelected = selected.has(button.dataset.foodPick);
            button.setAttribute("aria-pressed", String(isSelected));
            button.textContent = isSelected ? local("شيل من السفرة", "Remove from table") : local("أضف للسفرة", "Add to table");
        });
        count.textContent = selected.size ? local("الأكلات على سفرتك: ", "On your table: ") + selected.size.toLocaleString(local("ar-JO", "en")) : local("سفرتك لسه فاضية.", "Your table is empty.");
        try { localStorage.setItem("roamlyFoodTable", JSON.stringify([...selected])); } catch { /* Optional local storage. */ }
    }

    const query = document.querySelector("[data-food-query]");
    const options = document.querySelector("[data-food-options]");
    const searchStatus = document.querySelector("[data-food-search-status]");
    const alternate = {
        "jordan-coffee": ["قهوة", "القهوة", "قهوة سادة", "قهوة أردنية", "القهوة الأردنية", "qahwa", "coffee", "black coffee", "Arabic coffee"],
        kunafa: ["kunafa", "knafa", "kunafeh", "kanafeh", "knefeh"],
        maqluba: ["maqlouba", "maklouba", "makloubeh"],
        rashoof: ["rashouf", "rashuf"],
        musakhan: ["msakhan", "mussakhan"],
        galayet: ["galayet", "galayet bandoura", "galayet bandora", "tomato skillet", "قلاية بندورة", "قلاية"],
        makmoura: ["makmora", "makmourah"],
        "shish-barak": ["shishbarak", "shish barak"],
        kaak: ["kaak", "ka'ak", "كعك"]
    };
    function normalize(input) {
        return input.toLowerCase().normalize("NFKD").replace(/\p{M}|ـ/gu, "")
            .replace(/[أإآٱ]/g, "ا").replace(/ى/g, "ي").replace(/ة/g, "ه")
            .replace(/[^\p{L}\p{N}]+/gu, " ").trim().replace(/(^| )ال(?=\S)/g, "$1");
    }
    const searchEntries = stories.map(story => ({
        story,
        names: [story.dataset.foodName, story.dataset.foodEnglish, ...(alternate[story.id] || [])].map(normalize)
    }));
    function addFromSearch(story) {
        const existed = selected.has(story.id);
        selected.add(story.id);
        render();
        searchStatus.textContent = dishName(story) + (existed ? local(" موجودة على السفرة.", " is already on the table.") : local(" انضافت للسفرة.", " was added to the table."));
    }
    function updateOptions(complete = false) {
        options.replaceChildren();
        const term = normalize(query.value);
        if (!term) { searchStatus.textContent = ""; return; }
        const exact = searchEntries.find(entry => entry.names.includes(term));
        const matches = searchEntries.filter(entry => entry.names.some(name => name.startsWith(term)));
        const choice = exact || (complete && matches.length === 1 ? matches[0] : null);
        if (choice) {
            addFromSearch(choice.story);
            if (complete) query.value = "";
            return;
        }
        searchStatus.textContent = matches.length ? local("اختاري أكلة من الاقتراحات.", "Choose a dish from the suggestions.") : local("ما لقينا أكلة بهالاسم.", "No dish matched that name.");
        for (const { story } of matches.slice(0, 4)) {
            const suggestion = document.createElement("button");
            suggestion.type = "button";
            suggestion.className = "btn btn--soft";
            suggestion.textContent = dishName(story);
            suggestion.addEventListener("click", () => {
                addFromSearch(story);
                query.value = "";
                options.replaceChildren();
                query.focus();
            });
            options.append(suggestion);
        }
    }
    query.addEventListener("input", (event) => { if (!event.isComposing) updateOptions(); });
    query.addEventListener("compositionend", () => updateOptions());
    query.addEventListener("keydown", event => {
        if (event.key !== "Enter" || event.isComposing) return;
        event.preventDefault();
        updateOptions(true);
    });

    picks.forEach(button => button.addEventListener("click", () => {
        const id = button.dataset.foodPick;
        if (selected.has(id)) selected.delete(id);
        else selected.add(id);
        render();
    }));
    document.querySelector("[data-food-clear]").addEventListener("click", () => { selected.clear(); render(); });
    const page = hero.closest(".food-page");
    const labels = {
        ".food-kicker": "From Jordan’s kitchens",
        "#food-title": "Our Food",
        ".food-hero__copy > p:last-child": "From the first dip of bread to the last bite of dessert, every dish has a story.",
        "#food-stories": "Every dish has a story.",
        "#food-table-title": "What’s on your table?",
        ".food-table h2 + p": "Pick dishes to try on your trip. Your choices are saved on this device.",
        "label[for=food-table-query]": "Type a dish name",
        ".food-table a": "Explore food experiences in Jordan",
        "[data-food-clear]": "Clear the table",
        ".food-controls|aria-label": "Browse dishes",
        "[data-food-step='-1']|aria-label": "Previous dish",
        "[data-food-step='1']|aria-label": "Next dish",
        ".food-index|aria-label": "Dish index",
        ".food-table-search|aria-label": "Find a dish for your table",
        "[data-food-query]|placeholder": "For example, Mansaf",
        "[data-food-tray]|aria-label": "Selected dishes"
    };
    const copy = Object.entries(labels).map(([key, english]) => {
        const [selector, attribute] = key.split("|");
        const element = page.querySelector(selector);
        return { element, english, attribute, original: attribute ? element.getAttribute(attribute) : element.textContent };
    });
    function updateLanguage() {
        page.lang = local("ar", "en");
        page.dir = local("rtl", "ltr");
        document.title = local(page.dataset.pageTitleAr, page.dataset.pageTitle);
        for (const { element, english, attribute, original } of copy) {
            if (attribute) element.setAttribute(attribute, local(original, english));
            else element.textContent = local(original, english);
        }
        stories.forEach((story, index) => {
            const name = dishName(story);
            story.querySelector("h2").textContent = name;
            story.querySelector(".food-story__watermark").textContent = name;
            story.querySelector("[role=img]").setAttribute("aria-label", name);
            page.querySelector('.food-index a[href="#' + story.id + '"]').textContent = name;
            [...story.querySelectorAll(".food-story__text > p")].slice(0, 3).forEach((paragraph, part) => {
                paragraph.textContent = local(arabicStories[index][part], englishStories[index][part]);
            });
            const source = story.querySelector(".food-story__text a");
            if (!source) return;
            if (story.id === "galayet") {
                source.textContent = local("اقرأ مقابلة جلالة الملك", "Read the interview with His Majesty");
                source.href = "https://rhc.jo/" + local("ar", "en") + "/media/view/king-talks-life-family-and-jordan-interview-university-students";
            } else {
                source.textContent = local("اقرأ حكاية المنسف لدى اليونسكو", "Read UNESCO’s story of mansaf");
            }
        });
        // These two buttons are added by page-flow.js.
        page.querySelectorAll(".tab-steps button").forEach((button, index) =>
            button.textContent = index ? local("الطبق التالي", "Next dish") : local("الطبق السابق", "Previous dish"));
        move(0);
        updateToggle();
        render();
        options.replaceChildren();
        searchStatus.textContent = "";
    }
    document.addEventListener("roamly:languagechange", updateLanguage);
    updateLanguage();
})();