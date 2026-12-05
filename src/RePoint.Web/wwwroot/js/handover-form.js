const handoverForm = document.querySelector("[data-handover-form]");

if (handoverForm) {
    const point = handoverForm.querySelector("#CollectionPointId");
    const material = handoverForm.querySelector("#MaterialId");
    const status = handoverForm.querySelector("#material-status");
    const validation = handoverForm.querySelector("#material-validation");
    const submit = handoverForm.querySelector('button[type="submit"]');
    const quantity = handoverForm.querySelector("#EstimatedKg");
    let pendingRequest;

    function validateQuantity() {
        quantity.setCustomValidity("");
        if (quantity.value && !quantity.validity.patternMismatch) {
            const kilograms = Number(quantity.value.replace(",", "."));
            if (kilograms < 0.001 || kilograms > 500) {
                quantity.setCustomValidity("Въведи количество между 0,001 и 500 кг.");
            }
        }
    }

    quantity.addEventListener("input", validateQuantity);
    validateQuantity();

    point.addEventListener("change", async () => {
        pendingRequest?.abort();
        material.replaceChildren(new Option("Избери материал", ""));
        validation.textContent = "";
        material.disabled = false;
        submit.disabled = false;

        if (!point.value) {
            status.textContent = "Първо избери пункт.";
            return;
        }

        const currentRequest = new AbortController();
        pendingRequest = currentRequest;
        material.disabled = true;
        submit.disabled = true;
        status.textContent = "Зареждане на материалите…";

        try {
            const url = new URL(handoverForm.dataset.materialsUrl, window.location.origin);
            url.searchParams.set("pointId", point.value);
            const response = await fetch(url, { signal: currentRequest.signal });
            if (!response.ok) {
                throw new Error("Materials request failed.");
            }

            const items = await response.json();
            if (currentRequest.signal.aborted) {
                return;
            }

            for (const item of items) {
                material.add(new Option(item.text, item.value));
            }

            status.textContent = items.length ? "" : "Този пункт няма активни материали.";
        } catch {
            if (!currentRequest.signal.aborted) {
                status.textContent = "Материалите не се заредиха. Избери отново пункт.";
            }
        } finally {
            if (!currentRequest.signal.aborted) {
                material.disabled = false;
                submit.disabled = false;
            }
        }
    });
}
