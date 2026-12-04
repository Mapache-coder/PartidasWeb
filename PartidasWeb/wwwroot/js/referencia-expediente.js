(() => {
    const button = document.querySelector("[data-copy-reference]");
    if (!button) return;
    const reference = document.getElementById(button.dataset.copyReference);
    const status = document.getElementById("copia-referencia");

    button.hidden = false;
    button.addEventListener("click", async () => {
        try {
            await navigator.clipboard.writeText(reference.textContent.trim());
            status.textContent = "Referencia copiada.";
        } catch {
            const range = document.createRange();
            range.selectNodeContents(reference);
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            status.textContent = "Referencia seleccionada. Usa el comando de copiar de tu dispositivo.";
        }
    });
})();
