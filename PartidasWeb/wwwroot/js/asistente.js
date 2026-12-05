(() => {
    const widget = document.querySelector("#asistente-informativo");
    if (!widget) return;

    const activador = widget.querySelector(":scope > summary");
    const consulta = widget.querySelector("[data-asistente-consulta]");
    const pregunta = widget.querySelector("#asistente-pregunta");
    const enviar = widget.querySelector("[data-asistente-enviar]");
    const cerrar = widget.querySelector("[data-asistente-cerrar]");
    const respuesta = widget.querySelector("[data-asistente-respuesta]");
    const anuncio = widget.querySelector("[data-asistente-anuncio]");
    const orientacion = widget.querySelector("[data-asistente-orientacion]").textContent;

    function normalizar(texto) {
        return texto.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "")
            .replace(/[^a-z0-9]+/g, " ").trim();
    }

    const temas = Array.from(widget.querySelectorAll("[data-asistente-claves]"), nodo => ({
        nodo,
        claves: nodo.dataset.asistenteClaves.split("|").map(normalizar)
    }));
    const vocabulario = new Set(temas.flatMap(tema =>
        [...tema.claves, normalizar(tema.nodo.querySelector("summary").textContent)].flatMap(frase => frase.split(" "))));
    for (const palabra of "a al algo alguna algunas algun algunos ante como con de del donde el en es esta este esto fue hay la las lo los me mi mis ni no o para pero por puedo puede pueden quiero se si sin sobre su sus te tengo tiene un una unas unos y ya".split(" "))
        vocabulario.add(palabra);

    // Para palabras largas, admitir una inserción, eliminación, sustitución o transposición.
    function admiteErrata(palabra, clave) {
        if (Math.min(palabra.length, clave.length) < 5 || Math.abs(palabra.length - clave.length) > 1)
            return false;
        const corta = palabra.length <= clave.length ? palabra : clave;
        const larga = palabra.length <= clave.length ? clave : palabra;
        const diferencia = [...corta].findIndex((letra, indice) => letra !== larga[indice]);
        if (diferencia === -1) return true;
        if (corta.length < larga.length)
            return corta.slice(diferencia) === larga.slice(diferencia + 1);
        const resto = corta.slice(diferencia + 1);
        return resto === larga.slice(diferencia + 1) ||
            (corta[diferencia] === larga[diferencia + 1] && corta[diferencia + 1] === larga[diferencia] &&
                corta.slice(diferencia + 2) === larga.slice(diferencia + 2));
    }

    function mejoresCoincidencias(palabras) {
        const frase = ` ${palabras.join(" ")} `;
        let mejorPuntaje = 0;
        let mejores = [];
        for (const tema of temas) {
            let puntaje = 0;
            for (const clave of tema.claves) {
                if (frase.includes(` ${clave} `))
                    puntaje = Math.max(puntaje, clave.split(" ").length + 1 +
                        (tema.nodo.dataset.asistentePrioritario === "true" ? 100 : 0));
                else if (!clave.includes(" ") && palabras.some(palabra => admiteErrata(palabra, clave)))
                    puntaje = Math.max(puntaje, 1);
            }
            if (puntaje === 0 || puntaje < mejorPuntaje) continue;
            if (puntaje > mejorPuntaje) mejores = [];
            mejorPuntaje = puntaje;
            mejores.push(tema.nodo);
        }
        return mejores;
    }

    function responder() {
        const texto = pregunta.value.trim();
        pregunta.value = "";
        if (!texto || texto.length > pregunta.maxLength) {
            anuncio.textContent = "Escribe una pregunta general o selecciona una pregunta frecuente.";
            return;
        }
        const turno = document.createElement("div");
        const entrada = document.createElement("p");
        const salida = document.createElement("div");
        const palabras = normalizar(texto).split(" ").filter(Boolean);
        const quedaOculta = /[^\p{L}\p{M}\s¿?¡!,.]/u.test(texto) ||
            palabras.some(palabra => !vocabulario.has(palabra));
        entrada.textContent = quedaOculta ? "Texto de la consulta oculto por privacidad." : texto;
        turno.append(entrada, salida);
        respuesta.append(turno);
        if (respuesta.children.length > 10) respuesta.firstElementChild.remove();
        const publicar = (...nodos) => {
            salida.replaceChildren(...nodos);
            anuncio.textContent = salida.textContent;
            turno.scrollIntoView({ block: "nearest" });
        };
        const coincidencias = mejoresCoincidencias(palabras);
        if (coincidencias.length === 1) {
            const contenido = coincidencias[0].querySelector(".asistente-tema-respuesta");
            publicar(...Array.from(contenido.children, nodo => nodo.cloneNode(true)));
            return;
        }

        if (coincidencias.length > 1) {
            const mensaje = document.createElement("p");
            mensaje.textContent = "Tu consulta coincide con varios temas. Elige una pregunta frecuente:";
            const lista = document.createElement("ul");
            for (const tema of coincidencias) {
                const elemento = document.createElement("li");
                const opcion = document.createElement("button");
                opcion.type = "button";
                opcion.className = "btn btn-link text-start px-0";
                opcion.textContent = tema.querySelector("summary").textContent;
                opcion.addEventListener("click", () => {
                    tema.open = true;
                    tema.querySelector("summary").focus();
                });
                elemento.append(opcion);
                lista.append(elemento);
            }
            publicar(mensaje, lista);
            return;
        }

        publicar(`No encontré un tema que coincida. Revisa las preguntas frecuentes. ${orientacion}`);
    }

    function limpiarConsulta() {
        pregunta.value = "";
        respuesta.replaceChildren();
        anuncio.textContent = "";
        for (const tema of temas) tema.nodo.open = false;
    }

    function cerrarPanel() {
        limpiarConsulta();
        widget.open = false;
        activador.focus();
    }

    enviar.addEventListener("click", responder);
    pregunta.addEventListener("keydown", evento => {
        if (evento.key === "Enter" && !evento.isComposing) {
            evento.preventDefault();
            responder();
        }
    });
    cerrar.addEventListener("click", cerrarPanel);
    widget.addEventListener("keydown", evento => {
        if (evento.key === "Escape" && widget.open) {
            evento.preventDefault();
            cerrarPanel();
        }
    });
    widget.addEventListener("focusout", evento => {
        if (evento.relatedTarget && !widget.contains(evento.relatedTarget)) {
            limpiarConsulta();
            widget.open = false;
        }
    });
    widget.addEventListener("toggle", () => {
        if (widget.open) {
            pregunta.focus();
        } else {
            limpiarConsulta();
        }
    });
    window.addEventListener("pagehide", limpiarConsulta);
    consulta.hidden = false;
    cerrar.hidden = false;
})();
