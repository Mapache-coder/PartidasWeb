const sessionWarning = document.getElementById('aviso-sesion');
const continueSession = document.getElementById('continuar-sesion');
const sessionMessage = document.getElementById('mensaje-sesion');
const newAccess = document.getElementById('nuevo-acceso');
let deadline;
let requestVersion = 0;

function renderSessionStatus() {
    if (deadline === undefined) return;
    const remaining = deadline - Date.now();
    sessionWarning.hidden = remaining > 120000;
    continueSession.hidden = remaining <= 0;
    newAccess.hidden = remaining > 0;
    sessionMessage.textContent = remaining > 0
        ? 'Tu sesión vence en menos de dos minutos. Puedes continuar o cerrar sesión.'
        : 'Tu sesión terminó. Vuelve a iniciar sesión.';
}

async function checkSession(url, options) {
    const version = ++requestVersion;
    try {
        const response = await fetch(url, { ...options, cache: 'no-store', redirect: 'manual' });
        if (version !== requestVersion) return;
        if (response.status === 401 || response.type === 'opaqueredirect') {
            deadline = Date.now();
        } else if (response.ok) {
            const state = await response.json();
            deadline = Date.now() + (state.restante ?? 0) * 1000;
        }
        renderSessionStatus();
    } catch {
        renderSessionStatus();
    }
}

continueSession.addEventListener('submit', event => {
    event.preventDefault();
    checkSession(continueSession.action, { method: 'POST', body: new FormData(continueSession) });
});
const updateDeadline = () => checkSession(continueSession.dataset.estado);
updateDeadline();
window.setInterval(updateDeadline, 30000);
window.setInterval(renderSessionStatus, 1000);
