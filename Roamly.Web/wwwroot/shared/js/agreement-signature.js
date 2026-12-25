(() => {
    function draw(canvas, strokes) {
        const context = canvas.getContext("2d");
        context.clearRect(0, 0, canvas.width, canvas.height);
        context.strokeStyle = "#101a2d";
        context.lineWidth = 4;
        context.lineCap = "round";
        context.lineJoin = "round";
        for (const stroke of strokes) {
            if (stroke.length < 2) continue;
            context.beginPath();
            stroke.forEach(({ x, y }, i) => {
                const point = [x * canvas.width / 1000, y * canvas.height / 1000];
                if (i === 0) context.moveTo(...point);
                else context.lineTo(...point);
            });
            context.stroke();
        }
    }

    for (const canvas of document.querySelectorAll("[data-signature-preview]")) {
        try { draw(canvas, JSON.parse(canvas.dataset.signaturePreview)); } catch { /* Keep the signed date visible. */ }
    }

    const form = document.querySelector("[data-signature-form]");
    if (!form) return;
    const canvas = form.querySelector("[data-signature-canvas]");
    const save = form.querySelector("[data-signature-submit]");
    const output = form.elements.ink;
    // The page that signs many agreements together has one box that chooses them all.
    const all = form.querySelector("[data-sign-all]");
    if (all) {
        const items = [...form.querySelectorAll("[name=items]")];
        all.addEventListener("change", () => items.forEach(item => { item.checked = all.checked; }));
        for (const item of items) item.addEventListener("change", () => { all.checked = items.every(row => row.checked); });
    }
    const strokes = [];
    let pointer = null;
    let stroke = null;

    function point(event) {
        const bounds = canvas.getBoundingClientRect();
        const limit = value => Math.round(Math.max(0, Math.min(1000, value)));
        return { x: limit((event.clientX - bounds.left) * 1000 / bounds.width),
            y: limit((event.clientY - bounds.top) * 1000 / bounds.height) };
    }

    canvas.addEventListener("pointerdown", event => {
        if (pointer !== null || event.button !== 0 || strokes.length >= 30 || strokes.flat().length >= 1800) return;
        pointer = event.pointerId;
        canvas.setPointerCapture(pointer);
        stroke = [point(event)];
        strokes.push(stroke);
    });

    canvas.addEventListener("pointermove", event => {
        if (event.pointerId !== pointer || strokes.flat().length >= 1800) return;
        const next = point(event);
        const last = stroke.at(-1);
        if (Math.abs(next.x - last.x) + Math.abs(next.y - last.y) < 3) return;
        stroke.push(next);
        draw(canvas, strokes);
    });

    function finish(event) {
        if (event.pointerId !== pointer) return;
        if (stroke.length < 2) strokes.pop();
        pointer = null;
        stroke = null;
        const usable = strokes.some(line => {
            const xs = line.map(point => point.x);
            const ys = line.map(point => point.y);
            return Math.max(...xs) - Math.min(...xs) >= 10 || Math.max(...ys) - Math.min(...ys) >= 10;
        });
        output.value = usable ? JSON.stringify(strokes) : "";
        save.disabled = !usable;
    }

    for (const name of ["pointerup", "pointercancel", "lostpointercapture"])
        canvas.addEventListener(name, finish);

    form.querySelector("[data-signature-clear]").addEventListener("click", () => {
        strokes.length = 0;
        pointer = null;
        stroke = null;
        output.value = "";
        save.disabled = true;
        draw(canvas, strokes);
    });
})();
