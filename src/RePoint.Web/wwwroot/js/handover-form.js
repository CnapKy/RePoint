const handoverForm = document.querySelector("[data-handover-form]");

if (handoverForm) {
    const point = handoverForm.querySelector("#CollectionPointId");
    const material = handoverForm.querySelector("#MaterialId");
    const status = handoverForm.querySelector("#material-status");
    const submit = handoverForm.querySelector('.request-submit button[type="submit"]');
    const quantity = handoverForm.querySelector("#EstimatedKg");
    const retry = handoverForm.querySelector("#retry-materials");
    const submissionStatus = handoverForm.querySelector("#submission-status");
    const review = document.querySelector("#request-review");
    const reviewPoint = review.querySelector("#review-point");
    const reviewMaterial = review.querySelector("#review-material");
    const reviewWeight = review.querySelector("#review-weight");
    const note = handoverForm.querySelector("#Note");
    note.addEventListener("input", updateReview);
    const weightFormat = new Intl.NumberFormat("bg-BG", { maximumFractionDigits: 3 });
    let pendingRequest;
    let submitting = false;

    function updateReview() {
        reviewPoint.textContent = point.value ? point.selectedOptions[0].text : "Избери пункт";
        reviewMaterial.textContent = material.value && !material.disabled ? material.selectedOptions[0].text : "Избери материал";
        reviewWeight.textContent = quantity.validity.valid && quantity.value
            ? weightFormat.format(Number(quantity.value.replace(",", "."))) + " кг"
            : "Въведи количество";
        review.querySelector("#review-note").textContent = note.value.trim() || "Без бележка";
        review.hidden = false;
    }

    function clearError(field) {
        field.classList.remove("input-validation-error");
        field.removeAttribute("aria-invalid");
        field.closest(".form-field").querySelector(".validation").textContent = "";
    }

    function validateQuantity() {
        quantity.setCustomValidity("");
        if (quantity.validity.valueMissing) {
            quantity.setCustomValidity("Въведи количество в килограми.");
        } else if (quantity.validity.patternMismatch) {
            quantity.setCustomValidity("Използвай число с до три знака след запетаята или точката.");
        } else {
            const kilograms = Number(quantity.value.replace(",", "."));
            if (kilograms < 0.001 || kilograms > 500) {
                quantity.setCustomValidity("Въведи количество между 0,001 и 500 кг.");
            }
        }
    }

    quantity.addEventListener("input", () => {
        clearError(quantity);
        validateQuantity();
        updateReview();
    });
    material.addEventListener("change", () => {
        clearError(material);
        updateReview();
    });
    validateQuantity();

    function setMaterialsAvailable(available) {
        material.disabled = !available;
        submit.disabled = !available || submitting;
        updateReview();
    }

    async function refreshMaterials() {
        pendingRequest?.abort();
        const previousMaterial = material.value;
        material.replaceChildren(new Option("Избери материал", ""));
        clearError(point);
        clearError(material);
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
        validateQuantity();
        updateReview();
    });
}
