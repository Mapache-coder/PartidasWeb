(() => {
    const resumen = document.getElementById("resumen-permisos");
    const formulario = resumen.closest("form");
    const permisos = [...formulario.querySelectorAll('[name="Permisos"]')];
    const perfil = document.getElementById("selector-perfil");

    function mostrarResumen() {
        const nombres = permisos.filter(campo => campo.checked).map(campo => campo.labels[0].textContent.trim());
        resumen.replaceChildren(...(nombres.length ? nombres : ["Sin permisos seleccionados."]).map(nombre => {
            const item = document.createElement("li");
            item.textContent = nombre;
            return item;
        }));
    }
    formulario.addEventListener("change", evento => {
        if (evento.target.name === "Permisos") mostrarResumen();
        if (perfil && ["Roles", "Permisos"].includes(evento.target.name)) perfil.value = "";
    });
    if (perfil) {
        perfil.closest("[hidden]").hidden = false;
        perfil.addEventListener("change", () => {
            if (!perfil.value) return;
            const caps = perfil.selectedOptions[0].dataset.capacidades.split(" ");
            formulario.querySelectorAll('[name="Roles"]').forEach(campo => campo.checked = campo.value === perfil.value);
            permisos.forEach(campo => campo.checked = caps.includes(campo.value));
            mostrarResumen();
        });
    }
})();
