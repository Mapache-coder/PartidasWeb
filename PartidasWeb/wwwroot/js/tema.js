(() => {
    const key = "mipartida-tema";
    const system = window.matchMedia("(prefers-color-scheme: dark)");
    const root = document.documentElement;
    let selected = readPreference();
    let toggle;

    function readPreference() {
        try {
            const value = localStorage.getItem(key);
            return value === "light" || value === "dark" ? value : null;
        } catch {
            return null;
        }
    }

    function applyTheme() {
        const theme = selected ?? (system.matches ? "dark" : "light");
        root.dataset.bsTheme = theme;
        if (toggle) {
            const action = theme === "dark" ? "Activar modo claro" : "Activar modo oscuro";
            toggle.querySelector("span").textContent = action;
            toggle.setAttribute("aria-label", action);
        }
    }

    // Run synchronously from the head, before the browser renders either theme.
    applyTheme();

    system.addEventListener("change", applyTheme);
    window.addEventListener("storage", event => {
        if (event.key === key || event.key === null) {
            selected = readPreference();
            applyTheme();
        }
    });

    document.addEventListener("DOMContentLoaded", () => {
        toggle = document.getElementById("selector-tema");
        if (!toggle) return;

        applyTheme();
        toggle.hidden = false;
        toggle.addEventListener("click", () => {
            selected = root.dataset.bsTheme === "dark" ? "light" : "dark";
            applyTheme();

            try {
                localStorage.setItem(key, selected);
            } catch {
                // Keep the voluntary selection for the current page if storage is unavailable.
            }
        });
    });
})();
