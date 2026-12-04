(() => {
    const resultados = document.querySelector("#resultados-catalogo");
    const filtros = document.querySelector("#filtros-catalogo");
    const estado = document.querySelector("#estado-carga-catalogo");
    const fin = document.querySelector("#fin-catalogo");
    const filas = resultados.querySelector("[data-filas-catalogo]");
    const enlace = resultados.querySelector("[data-siguiente-catalogo]");
    if (!filas || !enlace || !window.fetch) return;

    const ids = new Set(Array.from(filas.rows, fila => fila.dataset.actaId));
    let pendiente;
    let filtrosCambiaron = false;
    let agotado = false;
    const observador = "IntersectionObserver" in window
        ? new IntersectionObserver(entradas => {
            if (entradas.some(entrada => entrada.isIntersecting)) void cargar();
        }, { rootMargin: "0px 0px 160px 0px" })
        : null;

    const cancelar = () => {
        filtrosCambiaron = true;
        observador?.disconnect();
        pendiente?.abort();
        enlace.hidden = true;
        estado.textContent = "Aplica los filtros para actualizar el catálogo.";
    };
    filtros.addEventListener("change", cancelar);
    filtros.addEventListener("submit", cancelar);

    async function cargar() {
        if (pendiente || filtrosCambiaron || agotado) return;
        observador?.disconnect();
        pendiente = new AbortController();
        const url = new URL(enlace.href);
        url.searchParams.set("fragmento", "true");
        resultados.setAttribute("aria-busy", "true");
        estado.textContent = "Cargando actas…";
        let continuar = false;
        try {
            const respuesta = await fetch(url, { signal: pendiente.signal, redirect: "manual", cache: "no-store" });
            if (filtrosCambiaron) return;
            if (respuesta.type === "opaqueredirect" || respuesta.status === 401 || respuesta.status === 403) {
                agotado = true;
                estado.textContent = "Revisa tu sesión y vuelve a abrir el catálogo.";
                return;
            }
            if (!respuesta.ok) throw new Error();
            const html = new DOMParser().parseFromString(await respuesta.text(), "text/html");
            if (filtrosCambiaron) return;
            const nuevasFilas = html.querySelector("[data-filas-catalogo]");
            if (!nuevasFilas && !html.querySelector("[data-catalogo-vacio]")) throw new Error();
            const siguiente = html.querySelector("[data-siguiente-catalogo]");
            const destino = siguiente && new URL(siguiente.getAttribute("href"), location.href);
            if (destino && (destino.origin !== location.origin || destino.href === enlace.href)) throw new Error();

            for (const fila of Array.from(nuevasFilas?.rows ?? [])) {
                const id = fila.dataset.actaId;
                if (!id || ids.has(id)) continue;
                ids.add(id);
                filas.append(fila);
            }
            if (destino) {
                enlace.href = destino;
                estado.textContent = "Se cargaron más actas.";
                continuar = true;
            } else {
                agotado = true;
                estado.textContent = "No hay más actas.";
            }
        } catch (error) {
            if (!filtrosCambiaron && error.name !== "AbortError")
                estado.textContent = "No se pudo cargar la siguiente página. Usa «Cargar más» para reintentar.";
        } finally {
            pendiente = null;
            resultados.removeAttribute("aria-busy");
            if (agotado) {
                if (document.activeElement === enlace) {
                    estado.tabIndex = -1;
                    estado.focus();
                }
                enlace.remove();
            } else if (continuar && !filtrosCambiaron) {
                observador?.observe(fin);
            }
        }
    }

    enlace.addEventListener("click", evento => {
        if (evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey) return;
        evento.preventDefault();
        void cargar();
    });
    observador?.observe(fin);
})();
