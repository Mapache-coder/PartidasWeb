(() => {
    const menu = document.querySelector("[data-tareas-url]");
    const enlaces = menu?.querySelectorAll("[data-tareas-contador]");
    if (!enlaces?.length) return;

    const clave = "portal-tareas-revisadas";
    let revision;
    let temporizador;
    let pendiente = false;
    let primeraLectura = true;
    try { revision = JSON.parse(sessionStorage.getItem(clave)); } catch { /* Almacenamiento opcional. */ }

    function mostrar(contador, actuales, nuevas) {
        const enlace = contador.closest("a");
        contador.hidden = actuales === 0;
        contador.textContent = actuales;
        enlace.classList.toggle("portal-tareas-nuevas", nuevas);
        enlace.querySelector("[data-tareas-aviso]").textContent = actuales
            ? ` · ${actuales} ${actuales === 1 ? "tarea pendiente" : "tareas pendientes"}${nuevas ? ", hay nuevas tareas" : ""}`
            : "";
    }

    async function actualizar() {
        if (pendiente || document.hidden) return;
        clearTimeout(temporizador);
        pendiente = true;
        try {
            const respuesta = await fetch(menu.dataset.tareasUrl, {
                cache: "no-store", redirect: "manual", headers: { Accept: "application/json" }
            });
            if (respuesta.status === 401 || respuesta.status === 403 || respuesta.type === "opaqueredirect") {
                enlaces.forEach(enlace => mostrar(enlace, 0, false));
                return;
            }
            if (!respuesta.ok) return;
            const { ambito, bandejas } = await respuesta.json();
            if (revision?.ambito !== ambito) revision = { ambito, vistas: {} };
            for (const contador of enlaces) {
                const enlace = contador.closest("a");
                const modulo = enlace.dataset.tareasModulo;
                const actuales = bandejas[modulo] ?? [];
                const revisadas = new Set(revision.vistas[modulo]);
                revision.vistas[modulo] = primeraLectura && enlace.getAttribute("aria-current") === "page"
                    ? actuales
                    : actuales.filter(tarea => revisadas.has(tarea));
                mostrar(contador, actuales.length, actuales.length > revision.vistas[modulo].length);
            }
            primeraLectura = false;
            try { sessionStorage.setItem(clave, JSON.stringify(revision)); } catch { /* Almacenamiento opcional. */ }
        } catch {
            // Se volverá a intentar cuando la pestaña esté visible.
        } finally {
            pendiente = false;
            if (!document.hidden) temporizador = setTimeout(actualizar, 60000);
        }
    }

    document.addEventListener("visibilitychange", () => {
        clearTimeout(temporizador);
        if (!document.hidden) actualizar();
    });
    actualizar();
})();
