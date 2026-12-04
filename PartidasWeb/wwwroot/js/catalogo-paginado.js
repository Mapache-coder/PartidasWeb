(() => {
    const resultados = document.querySelector("#resultados-catalogo");
    const filtros = document.querySelector("#filtros-catalogo");
    const estado = document.querySelector("#estado-carga-catalogo");
    const filas = resultados.querySelector("[data-filas-catalogo]");
    const enlace = resultados.querySelector("[data-siguiente-catalogo]");
    if (!filas || !enlace || !window.fetch) return;

    let pendiente;
    let filtrosCambiaron = false;
    const cancelar = () => {
        filtrosCambiaron = true;
        pendiente?.abort();
        enlace.hidden = true;
        estado.textContent = "Aplica los filtros para actualizar el catálogo.";
    };
    filtros.addEventListener("change", cancelar);
    filtros.addEventListener("submit", cancelar);

    async function cargar() {
        if (pendiente || filtrosCambiaron) return;
        pendiente = new AbortController();
        const url = new URL(enlace.href);
        url.searchParams.set("fragmento", "true");
        resultados.setAttribute("aria-busy", "true");
        estado.textContent = "Cargando actas…";
        try {
            const respuesta = await fetch(url, { signal: pendiente.signal, redirect: "error" });
            if (!respuesta.ok) throw new Error();
            const html = new DOMParser().parseFromString(await respuesta.text(), "text/html");
            if (filtrosCambiaron) return;
            const nuevasFilas = html.querySelector("[data-filas-catalogo]");
            if (nuevasFilas) filas.append(...nuevasFilas.children);
            const siguiente = html.querySelector("[data-siguiente-catalogo]");
            if (siguiente) {
                enlace.href = new URL(siguiente.getAttribute("href"), location.href);
                estado.textContent = "Se cargaron más actas.";
            } else {
                if (document.activeElement === enlace) {
                    estado.tabIndex = -1;
                    estado.focus();
                }
                enlace.remove();
                estado.textContent = "No hay más actas.";
            }
        } catch (error) {
            if (error.name !== "AbortError") {
                estado.textContent = "No se pudo cargar la siguiente página. Usa «Cargar más» para reintentar.";
            }
        } finally {
            pendiente = null;
            resultados.removeAttribute("aria-busy");
        }
    }
    enlace.addEventListener("click", evento => {
        if (evento.ctrlKey || evento.metaKey || evento.shiftKey || evento.altKey || filtrosCambiaron) return;
        evento.preventDefault();
        void cargar();
    });
})();
