// Makes chosen photos smaller before they are sent and shows them. Without this script the original files are sent.
(() => {
    const longest = 1600;
    async function shrink(file) {
        try {
            const image = await createImageBitmap(file);
            const scale = Math.min(1, longest / Math.max(image.width, image.height));
            const canvas = document.createElement("canvas");
            canvas.width = Math.round(image.width * scale);
            canvas.height = Math.round(image.height * scale);
            const paint = canvas.getContext("2d");
            paint.fillStyle = "#fff";
            paint.fillRect(0, 0, canvas.width, canvas.height);
            paint.drawImage(image, 0, 0, canvas.width, canvas.height);
            const blob = await new Promise(done => canvas.toBlob(done, "image/jpeg", .85));
            return blob ? new File([blob], "photo.jpg", { type: "image/jpeg" }) : null;
        } catch { return null; }
    }
    const isVideo = file => file.type.startsWith("video/");
    // A video is sent as it is; a photo is made smaller first.
    const prepare = file => isVideo(file) ? file : shrink(file);
    const fits = file => file.size <= (isVideo(file) ? 20e6 : 5e6);

    // One photo or video of an offer: what is chosen shows itself before it is saved.
    document.querySelectorAll("[data-media-picker]").forEach(picker => {
        const find = name => picker.querySelector(`[data-media-${name}]`);
        const input = picker.querySelector("input[type=file]"), view = find("view"), remove = find("remove"), removed = find("removed"), error = find("error"), choose = find("choose");
        input.addEventListener("change", async () => {
            const chosen = input.files[0];
            if (!chosen) return;
            // Any picture the browser can open is turned into a small JPG; a video must be one of the named kinds.
            const accepted = input.accept.split(",");
            const known = accepted.includes(chosen.type) || (accepted.includes("image/*") && chosen.type.startsWith("image/"));
            const file = known ? await prepare(chosen) : null;
            error.hidden = Boolean(file && fits(file));
            if (!error.hidden) { input.value = ""; return; }
            const transfer = new DataTransfer();
            transfer.items.add(file);
            input.files = transfer.files;
            const shown = document.createElement(isVideo(file) ? "video" : "img");
            shown.src = URL.createObjectURL(file);
            if (isVideo(file)) shown.controls = true; else shown.alt = "";
            view.replaceChildren(shown);
            view.hidden = remove.hidden = false;
            removed.value = "false";
            choose.textContent = choose.dataset.change;
        });
        remove.addEventListener("click", () => {
            input.value = "";
            view.replaceChildren();
            view.hidden = remove.hidden = true;
            removed.value = "true";
            input.focus();
        });
    });

    document.querySelectorAll("[data-photo-input]").forEach(input => {
        const list = input.dataset.photoList && document.getElementById(input.dataset.photoList);
        const limit = Number(input.dataset.photoLimit) || 1;
        let photos = [];
        function keep() {
            const transfer = new DataTransfer();
            photos.forEach(photo => transfer.items.add(photo));
            input.files = transfer.files;
        }
        function show() {
            if (!list) return;
            list.replaceChildren(...photos.map(photo => {
                const item = document.createElement("li"), image = document.createElement("img"), remove = document.createElement("button");
                image.src = URL.createObjectURL(photo);
                image.alt = "";
                image.onload = () => URL.revokeObjectURL(image.src);
                remove.type = "button";
                remove.textContent = "×";
                remove.setAttribute("aria-label", window.RoamlyI18n?.translate("Remove photo") || "Remove photo");
                remove.addEventListener("click", () => { photos = photos.filter(other => other !== photo); keep(); show(); });
                item.append(image, remove);
                return item;
            }));
        }
        input.addEventListener("change", async () => {
            const chosen = (await Promise.all([...input.files].map(prepare))).filter(Boolean);
            const error = input.form.querySelector("[data-photo-error]");
            if (error) {
                error.hidden = chosen.length > 0 && chosen.every(fits) && chosen.reduce((sum, file) => sum + file.size, 0) < 34e6;
                if (!error.hidden) { input.value = ""; return; }
            }
            // A file this browser cannot open as a photo is left to the server, which explains what to choose.
            if (chosen.length === 0 && input.hasAttribute("data-photo-submit")) { if (input.files.length) input.form.submit(); return; }
            photos = limit === 1 ? chosen.slice(-1) : [...photos, ...chosen].slice(0, limit);
            keep();
            show();
            if (input.hasAttribute("data-photo-submit") && photos.length) input.form.submit();
        });
    });
})();
