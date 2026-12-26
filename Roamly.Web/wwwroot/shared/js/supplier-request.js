// Choosing a service fills the destination it is offered in.
(() => {
    const service = document.querySelector('#ask [name="serviceId"]'), place = document.querySelector('#ask [name="placeId"]');
    if (!service) return;
    const follow = () => {
        const chosen = service.selectedOptions[0]?.dataset.place;
        if (chosen) place.value = chosen;
    };
    service.addEventListener("change", follow);
    document.querySelectorAll("[data-pick-service]").forEach(link => link.addEventListener("click", () => {
        service.value = link.dataset.pickService;
        follow();
    }));
})();
