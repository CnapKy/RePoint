const handoverForm = document.querySelector("[data-handover-form]");

if (handoverForm) {
    const point = handoverForm.querySelector("#CollectionPointId");
    const material = handoverForm.querySelector("#MaterialId");
    const status = handoverForm.querySelector("#material-status");
    const validation = handoverForm.querySelector("#material-validation");
    const submit = handoverForm.querySelector('button[type="submit"]');
    const quantity = handoverForm.querySelector("#EstimatedKg");
    const retry = handoverForm.querySelector("#retry-materials");
    const submissionStatus = handoverForm.querySelector("#submission-status");
    let pendingRequest;
    let submitting = false;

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

    function setMaterialsAvailable(available) {
        material.disabled = !available;
        submit.disabled = !available || submitting;
    }

    async function refreshMaterials() {
        pendingRequest?.abort();
        const previousMaterial = material.value;
        material.replaceChildren(new Option("Избери материал", ""));
        material.classList.remove("input-validation-error");
        material.removeAttribute("aria-invalid");
        validation.textContent = "";
        retry.hidden = true;
        setMaterialsAvailable(false);

        if (!point.value) {
            status.textContent = "Първо избери пункт.";
            return;
        }

        const currentRequest = new AbortController();
        pendingRequest = currentRequest;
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
                material.add(new Option(item.text, item.value, false, item.value === previousMaterial));
            }

            const hasMaterials = items.length > 0;
            setMaterialsAvailable(hasMaterials);
            status.textContent = hasMaterials ? "" : "Този пункт няма приемани материали.";
        } catch {
            if (!currentRequest.signal.aborted) {
                status.textContent = "Материалите не се заредиха.";
                retry.hidden = false;
            }
        }
    }

    setMaterialsAvailable(material.options.length > 1);
    point.addEventListener("change", refreshMaterials);
    retry.addEventListener("click", refreshMaterials);
    handoverForm.addEventListener("submit", event => {
        if (submitting || submit.disabled) {
            event.preventDefault();
            return;
        }

        submitting = true;
        submit.disabled = true;
        submissionStatus.textContent = "Заявката се изпраща…";
    });
    window.addEventListener("pageshow", () => {
        submitting = false;
        submit.disabled = material.disabled;
        submissionStatus.textContent = "";
    });
}
