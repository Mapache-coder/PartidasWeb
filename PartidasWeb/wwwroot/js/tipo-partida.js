document.querySelectorAll("[data-tipo-partida]").forEach(tipo => {
    const formulario = tipo.form;
    const anio = formulario.querySelector("[data-anio-hecho]");
    const criterio = formulario.querySelector("[data-criterio-anio]");
    const contrayente = formulario.querySelector("[data-segundo-contrayente]");
    const titular = formulario.elements.namedItem("TitularPrincipal");
    const segundo = formulario.elements.namedItem("TitularSecundario");
    const dniSegundo = formulario.elements.namedItem("DniTitularSecundario");

    const validarNombre = campo => {
        campo.setCustomValidity(campo.required && campo.value.trim() === "" ? campo.dataset.msgRequired : "");
    };

    if (contrayente) {
        for (const campo of [titular, segundo]) {
            campo.addEventListener("input", () => validarNombre(campo));
        }
        if (window.jQuery?.fn.validate) {
            window.jQuery(() => {
                for (const campo of [titular, segundo]) {
                    window.jQuery(campo).rules("add", { normalizer: value => value.trim() });
                }
            });
        }
    }

    const actualizar = () => {
        const matrimonio = tipo.value === tipo.dataset.matrimonio;
        if (anio) {
            const etiquetas = new Map([
                [tipo.dataset.nacimiento, "Año de nacimiento"],
                [tipo.dataset.matrimonio, "Año de matrimonio"],
                [tipo.dataset.defuncion, tipo.dataset.etiquetaDefuncion ?? "Año de defunción"]
            ]);
            anio.textContent = criterio && criterio.value === criterio.dataset.inscripcion
                ? "Año de inscripción" : etiquetas.get(tipo.value) ?? "Año del hecho";
        }
        if (contrayente) {
            contrayente.hidden = !matrimonio;
            contrayente.disabled = !matrimonio;
            segundo.required = matrimonio;
            if (!matrimonio) {
                segundo.value = "";
                dniSegundo.value = "";
            }
            validarNombre(titular);
            validarNombre(segundo);
            formulario.querySelector("[data-primer-participante]").textContent = matrimonio ? "Primer contrayente" : "Titular";
            formulario.querySelector("[data-dni-primer-participante]").textContent = matrimonio ? "DNI del primer contrayente" : "DNI del titular";
        }
    };
    tipo.addEventListener("change", actualizar);
    criterio?.addEventListener("change", actualizar);
    actualizar();
});

const busquedaCiudadana = document.querySelector("[data-busqueda-ciudadana]");
const resultadosRegistro = document.querySelector("[data-resultados-registro]");
if (busquedaCiudadana && resultadosRegistro) {
    const descartarResultados = () => resultadosRegistro.replaceChildren();
    busquedaCiudadana.addEventListener("input", descartarResultados);
    busquedaCiudadana.addEventListener("change", descartarResultados);
}
