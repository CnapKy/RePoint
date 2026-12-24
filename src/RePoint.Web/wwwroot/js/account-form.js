const password = document.querySelector("#Input_Password");
const confirmation = document.querySelector("#Input_ConfirmPassword");

for (const field of document.querySelectorAll('.account-card input[type="password"]')) {
    const wrapper = document.createElement("div");
    wrapper.className = "password-field";
    const toggle = document.createElement("button");
    toggle.type = "button";
    toggle.className = "password-toggle";
    toggle.setAttribute("aria-label", field === confirmation ? "Покажи повторената парола" : "Покажи паролата");
    toggle.setAttribute("aria-controls", field.id);
    toggle.setAttribute("aria-pressed", "false");
    const icon = document.createElement("span");
    icon.className = "icon";
    icon.setAttribute("aria-hidden", "true");
    toggle.append(icon);
    field.before(wrapper);
    wrapper.append(field, toggle);

    function setVisible(visible) {
        field.type = visible ? "text" : "password";
        toggle.setAttribute("aria-pressed", String(visible));
    }

    toggle.addEventListener("click", () => setVisible(field.type === "password"));
    window.addEventListener("pagehide", () => setVisible(false));
}

if (confirmation) {
    function validateConfirmation() {
        const mismatch = confirmation.value && confirmation.value !== password.value;
        confirmation.setCustomValidity(mismatch ? "Паролите не съвпадат." : "");
    }

    password.addEventListener("input", validateConfirmation);
    confirmation.addEventListener("input", validateConfirmation);
}
