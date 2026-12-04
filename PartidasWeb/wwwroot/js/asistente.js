(() => {
    const widget = document.querySelector("#asistente-informativo");
    if (!widget) return;

    const activador = widget.querySelector(":scope > summary");
    const consulta = widget.querySelector("[data-asistente-consulta]");
    const pregunta = widget.querySelector("#asistente-pregunta");
    const enviar = widget.querySelector("[data-asistente-enviar]");
    const cerrar = widget.querySelector("[data-asistente-cerrar]");
    const respuesta = widget.querySelector("[data-asistente-respuesta]");
    const orientacion = widget.querySelector("[data-asistente-orientacion]").textContent;

    function normalizar(texto) {
        return texto.toLowerCase().normalize("NFD").replace(/\p{M}/gu, "")
            .replace(/[^a-z0-9]+/g, " ").trim();
    }

    const temas = Array.from(widget.querySelectorAll("[data-asistente-claves]"), nodo => ({
        nodo,
        claves: nodo.dataset.asistenteClaves.split("|").map(normalizar)
    }));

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
                    puntaje = Math.max(puntaje, clave.split(" ").length + 1);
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
        const texto = pregunta.value;
        pregunta.value = "";
        const palabras = texto.length <= pregunta.maxLength ? normalizar(texto).split(" ").filter(Boolean) : [];
        const coincidencias = mejoresCoincidencias(palabras);
        if (coincidencias.length === 1) {
            const contenido = coincidencias[0].querySelector(".asistente-tema-respuesta");
            respuesta.replaceChildren(...Array.from(contenido.children, nodo => nodo.cloneNode(true)));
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
            respuesta.replaceChildren(mensaje, lista);
            return;
        }

        respuesta.textContent = texto.trim()
            ? `No encontré un tema que coincida. Revisa las preguntas frecuentes. ${orientacion}`
            : "Escribe una pregunta general o selecciona una pregunta frecuente.";
    }

    function limpiarConsulta() {
        pregunta.value = "";
        respuesta.replaceChildren();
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
    consulta.hidden = false;
    cerrar.hidden = false;
})();
