const estadoPago = document.getElementById('estado-pago');
const botonPago = document.getElementById('pagar-virtual');
const constanciaPago = document.getElementById('constancia-pago');
const estadosConsultables = ['PENDIENTE', 'PAGO_INCIERTO', 'CONCILIACION_EXCEPCIONAL'];
botonPago.form.addEventListener('submit', () => { botonPago.disabled = true; });

async function consultarPago() {
    try {
        const respuesta = await fetch(estadoPago.dataset.url, { cache: 'no-store', redirect: 'manual' });
        if (!respuesta.ok) return;
        const estado = await respuesta.json();
        estadoPago.textContent = estado.mensaje;
        botonPago.hidden = !estado.puedePagar;
        constanciaPago.hidden = estado.codigo !== 'PAGO_CONFIRMADO';
        if (estadosConsultables.includes(estado.codigo)) window.setTimeout(consultarPago, 10000);
    } catch {
        window.setTimeout(consultarPago, 10000);
    }
}

if (estadosConsultables.includes(estadoPago.dataset.codigo)) window.setTimeout(consultarPago, 10000);
