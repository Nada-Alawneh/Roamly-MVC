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
            const chosen = (await Promise.all([...input.files].map(shrink))).filter(Boolean);
            // A file this browser cannot open as a photo is left to the server, which explains what to choose.
            if (chosen.length === 0 && input.hasAttribute("data-photo-submit")) { if (input.files.length) input.form.submit(); return; }
            photos = limit === 1 ? chosen.slice(-1) : [...photos, ...chosen].slice(0, limit);
            keep();
            show();
            if (input.hasAttribute("data-photo-submit") && photos.length) input.form.submit();
        });
    });
})();
