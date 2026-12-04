(() => {
    const publicMenu = document.getElementById("menu-publico");
    if (publicMenu) {
        publicMenu.addEventListener("keydown", event => {
            if (event.key !== "Escape" || event.defaultPrevented || !publicMenu.classList.contains("show")) return;
            if (event.target.closest(".dropdown")?.querySelector(".dropdown-menu.show")) return;
            event.preventDefault();
            bootstrap.Collapse.getOrCreateInstance(publicMenu, { toggle: false }).hide();
            document.getElementById("control-menu-publico").focus();
        });
    }

    const sidebar = document.getElementById("menu-municipal");
    if (!sidebar) return;

    const desktopButton = document.getElementById("control-menu-municipal");
    const mobileButton = document.getElementById("control-menu-movil");
    const desktop = window.matchMedia("(min-width: 992px)");
    const key = "mipartida-menu-municipal";
    const links = sidebar.querySelectorAll("[data-portal-nav-link]");
    let compact = false;
    try {
        compact = localStorage.getItem(key) === "plegado";
    } catch {
        // Use the expanded default when storage is unavailable.
    }

    function updateSidebar() {
        const collapsed = compact && desktop.matches;
        document.body.classList.toggle("portal-sidebar-compact", collapsed);
        const label = collapsed ? "Expandir menú municipal" : "Plegar menú municipal";
        desktopButton.setAttribute("aria-expanded", String(!collapsed));
        desktopButton.setAttribute("aria-label", label);
        desktopButton.title = label;
        for (const link of links) {
            if (collapsed)
                bootstrap.Tooltip.getOrCreateInstance(link, {
                    title: link.textContent.trim(), trigger: "hover focus", placement: "right", container: "body",
                    customClass: "portal-sidebar-tooltip"
                });
            else
                bootstrap.Tooltip.getInstance(link)?.dispose();
        }
    }

    updateSidebar();
    desktop.addEventListener("change", updateSidebar);
    desktopButton.addEventListener("click", () => {
        compact = !compact;
        updateSidebar();
        try {
            localStorage.setItem(key, compact ? "plegado" : "expandido");
        } catch {
            // The current page still supports manual folding.
        }
    });
    sidebar.addEventListener("show.bs.offcanvas", () => {
        mobileButton.setAttribute("aria-expanded", "true");
    });
    sidebar.addEventListener("shown.bs.offcanvas", () => {
        sidebar.querySelector(".btn-close").focus();
    });
    sidebar.addEventListener("hidden.bs.offcanvas", () => {
        mobileButton.setAttribute("aria-expanded", "false");
    });
})();
