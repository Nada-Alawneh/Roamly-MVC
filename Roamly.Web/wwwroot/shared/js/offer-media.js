(() => {
  "use strict";
  let connection;
  function open() {
    if (!connection) {
      connection = new Promise((resolve, reject) => {
        const request = indexedDB.open("roamly-offer-media", 1);
        request.onupgradeneeded = () => request.result.createObjectStore("files");
        request.onsuccess = () => resolve(request.result);
        request.onerror = () => reject(request.error);
      }).catch((error) => { connection = null; throw error; });
    }
    return connection;
  }

  async function transact(mode, action) {
    const db = await open();
    return new Promise((resolve, reject) => {
      const transaction = db.transaction("files", mode);
      const result = action(transaction.objectStore("files"));
      transaction.oncomplete = () => resolve(result?.result);
      transaction.onabort = transaction.onerror = () => reject(transaction.error);
    });
  }

  const save = (items) => transact("readwrite", (store) => {
    for (const {id, file} of items) store.put(file, id);
  });
  const remove = (ids) => transact("readwrite", (store) => {
    for (const id of ids) store.delete(id);
  });

  function attach(host, items) {
    const urls = [];
    let disposed = false;
    for (const item of items) {
      const target = document.createElement("div");
      if (!item.file) {
        host.append(target);
      }
      Promise.resolve(item.file || transact("readonly", (store) => store.get(item.id))).then((file) => {
        if (disposed || !file) { target.remove(); return; }
        const isVideo = file.type.startsWith("video/");
        const media = document.createElement(isVideo ? "video" : "img");
        const url = URL.createObjectURL(file);
        urls.push(url);
        media.src = url;
        if (isVideo) {
          media.controls = true;
          media.preload = "metadata";
          media.playsInline = true;
          media.setAttribute("aria-label", item.name || "Service video");
        } else {
          media.alt = item.name || "Service photo";
          media.loading = "lazy";
        }
        if (item.file) host.append(target);
        target.append(media);
      }).catch(() => target.remove());
    }
    return () => {
      disposed = true;
      for (const url of urls) URL.revokeObjectURL(url);
    };
  }

  window.RoamlyOfferMedia = { save, remove, attach };
})();
