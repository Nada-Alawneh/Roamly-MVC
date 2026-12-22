(() => {
    const panel = document.querySelector("[data-hotel-results]");
    if (!panel) return;
    const mapElement = panel.querySelector("[data-hotel-map]");
    const mapStatus = panel.querySelector("[data-hotel-map-status]");
    const list = panel.querySelector("[data-hotel-list]");
    const empty = panel.querySelector("[data-hotel-empty]");
    const fallback = panel.querySelector("[data-hotel-fallback]");
    const translate = text => window.RoamlyI18n?.translate(text) || text;
    const styles = [
        { elementType: "geometry", stylers: [{ color: "#172339" }] },
        { elementType: "labels.text.fill", stylers: [{ color: "#f3dfb0" }] },
        { elementType: "labels.text.stroke", stylers: [{ color: "#101929" }] },
        { featureType: "road", elementType: "geometry", stylers: [{ color: "#526079" }] },
        { featureType: "road.highway", elementType: "geometry", stylers: [{ color: "#bb954f" }] },
        { featureType: "poi", elementType: "geometry", stylers: [{ color: "#263755" }] },
        { featureType: "water", elementType: "geometry", stylers: [{ color: "#0b1326" }] }
    ];
    let loading;
    let revision = 0;
    let map;
    let markers = [];
    function loadMaps() {
        if (window.google?.maps?.Map) return Promise.resolve(window.google.maps);
        if (!loading) {
            loading = new Promise((resolve, reject) => {
                const script = document.createElement("script");
                const timeout = setTimeout(() => reject(new Error("Map timed out")), 10000);
                window.roamlyHotelMapsReady = () => {
                    clearTimeout(timeout);
                    resolve(window.google.maps);
                };
                window.gm_authFailure = () => {
                    clearTimeout(timeout);
                    reject(new Error("Map authorization failed"));
                    mapElement.hidden = true;
                    mapStatus.textContent = translate("Open a hotel on Google Maps to see its location.");
                    mapStatus.hidden = panel.hidden;
                };
                script.onerror = () => { clearTimeout(timeout); reject(new Error("Map unavailable")); };
                script.src = "https://maps.googleapis.com/maps/api/js?" + new URLSearchParams({
                    key: panel.dataset.mapKey, loading: "async", callback: "roamlyHotelMapsReady",
                    language: document.documentElement.lang
                });
                script.async = true;
                document.head.append(script);
            });
        }
        return loading;
    }
    function link(label, href, classes) {
        const anchor = document.createElement("a");
        anchor.className = classes;
        anchor.textContent = translate(label);
        anchor.href = href;
        anchor.target = "_blank";
        anchor.rel = "noopener noreferrer";
        return anchor;
    }
    window.RoamlyAssistantHotels = async (hotels, failedQuery) => {
        const current = ++revision;
        markers.forEach(marker => marker.setMap(null));
        markers = [];
        panel.hidden = !hotels && !failedQuery;
        mapElement.hidden = true;
        mapStatus.hidden = true;
        empty.hidden = !hotels || hotels.length > 0;
        fallback.hidden = !failedQuery;
        list.replaceChildren();
        if (failedQuery) {
            fallback.href = "https://www.google.com/maps/search/?" + new URLSearchParams({
                api: "1", query: (document.documentElement.lang === "ar" ? "فنادق " : "Hotels ") + failedQuery
            });
        }
        if (!hotels?.length) return;
        const cards = hotels.map(hotel => {
            const card = document.createElement("article");
            card.className = "roamly-hotel-card";
            const title = document.createElement("h3");
            title.textContent = hotel.name;
            title.dir = "auto";
            const meta = document.createElement("p");
            meta.dir = "auto";
            meta.textContent = [hotel.address, hotel.rating == null ? null : `★ ${hotel.rating}`].filter(Boolean).join(" · ");
            const actions = document.createElement("div");
            actions.className = "account-workspace__actions";
            actions.append(link("See prices and book", hotel.pricesUrl, "btn btn--primary"),
                link("Open on Google Maps", hotel.mapsUrl, "btn btn--soft"));
            card.append(title, meta, actions);
            hotel.attributions?.forEach(item => {
                if (!item.provider) return;
                const url = URL.canParse(item.providerUri) ? new URL(item.providerUri) : null;
                const credit = document.createElement("small");
                credit.textContent = item.provider;
                if (url?.protocol === "https:" || url?.protocol === "http:") credit.replaceChildren(link(item.provider, url.href, ""));
                card.append(credit);
            });
            list.append(card);
            return card;
        });
        const googleCredit = document.createElement("small");
        googleCredit.className = "roamly-hotel-credit";
        googleCredit.textContent = "Google Maps";
        googleCredit.setAttribute("translate", "no");
        list.append(googleCredit);
        if (!panel.dataset.mapKey) {
            mapStatus.textContent = translate("Open a hotel on Google Maps to see its location.");
            mapStatus.hidden = false;
            return;
        }
        try {
            const maps = await loadMaps();
            if (current !== revision) return;
            mapElement.hidden = false;
            map ??= new maps.Map(mapElement, { styles, mapTypeControl: false, streetViewControl: false });
            const bounds = new maps.LatLngBounds();
            markers = hotels.map((hotel, index) => {
                const position = { lat: hotel.latitude, lng: hotel.longitude };
                bounds.extend(position);
                const marker = new maps.Marker({ map, position, title: hotel.name,
                    icon: { path: maps.SymbolPath.CIRCLE, scale: 9, fillColor: "#e9bd61", fillOpacity: 1,
                        strokeColor: "#111b30", strokeWeight: 2 } });
                marker.addListener("click", () => {
                    cards.forEach(card => card.classList.remove("is-selected"));
                    cards[index].classList.add("is-selected");
                    cards[index].scrollIntoView({ block: "nearest" });
                });
                return marker;
            });
            if (hotels.length === 1) { map.setCenter(bounds.getCenter()); map.setZoom(15); }
            else map.fitBounds(bounds, 48);
        } catch {
            if (current !== revision) return;
            mapElement.hidden = true;
            mapStatus.textContent = translate("Open a hotel on Google Maps to see its location.");
            mapStatus.hidden = false;
        }
    };
})();
