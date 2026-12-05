import { check, sleep } from 'k6';
import exec from 'k6/execution';
import http from 'k6/http';
import { Counter, Rate } from 'k6/metrics';

const portal = 'http://127.0.0.1:15328';
const mailpit = 'http://127.0.0.1:18028';
const perfil = __ENV.MIPARTIDA_PERF_PROFILE || 'humo';
const inesperados = new Rate('fallos_inesperados');
const esperados = new Counter('resultados_esperados');
const operaciones = new Counter('operaciones_portal');
const perfiles = {
    humo: { executor: 'shared-iterations', vus: 1, iterations: 1, maxDuration: '60s', exec: 'humo' },
    lectura: {
        executor: 'ramping-vus', startVUs: 1, exec: 'lectura',
        stages: [
            { target: 1, duration: '30s' }, { target: 10, duration: '30s' }, { target: 10, duration: '1m' },
            { target: 25, duration: '30s' }, { target: 25, duration: '1m' },
            { target: 50, duration: '1m' }, { target: 50, duration: '5m' }, { target: 0, duration: '30s' }
        ]
    },
    escritura: { executor: 'per-vu-iterations', vus: 10, iterations: 1, maxDuration: '90s', exec: 'escritura' },
    concurrencia: { executor: 'shared-iterations', vus: 1, iterations: 1, maxDuration: '60s', exec: 'concurrencia' },
    estres: {
        executor: 'ramping-vus', startVUs: 50, exec: 'lectura',
        stages: [
            { target: 50, duration: '1m' }, { target: 75, duration: '1m' }, { target: 75, duration: '1m' },
            { target: 100, duration: '1m' }, { target: 100, duration: '1m' },
            { target: 0, duration: '30s' }
        ]
    }
};
if (!perfiles[perfil] || !/^Perf!A[a-f0-9]{32}$/.test(__ENV.MIPARTIDA_PERF_PASSWORD || ''))
    throw new Error('Inicia la fixture de rendimiento mediante el lanzador local.');

export const options = {
    scenarios: { [perfil]: perfiles[perfil] },
    maxRedirects: 0,
    noCookiesReset: true,
    systemTags: ['scenario', 'method', 'status', 'name', 'check'],
    summaryTrendStats: ['count', 'p(50)', 'p(95)', 'p(99)', 'max'],
    thresholds: {
        fallos_inesperados: perfil === 'humo' ? ['rate==0'] : ['rate<0.05'],
        ...(perfil === 'lectura' ? {
            'http_req_duration{fase:nominal}': ['p(95)<2000'],
            'fallos_inesperados{fase:nominal}': ['rate<0.01']
        } : {}),
        ...(perfil === 'humo' ? { operaciones_portal: ['count>=10'] } : {})
    }
};

let sesion = false;
let fase = 'preparacion';

function verificar(ok, operacion, resultado) {
    check(ok, { [operacion]: value => value });
    inesperados.add(!ok, { operacion, fase });
    if (ok && resultado) esperados.add(1, { operacion, resultado });
    if (!ok && perfil === 'humo') exec.test.abort(`Falló la comprobación: ${operacion}`);
    return ok;
}

function ruta(path) {
    if (!path.startsWith('/') || path.startsWith('//') || path.includes('\\'))
        exec.test.abort('La ruta no pertenece al portal local.');
    return portal + path;
}

function parametros(operacion) {
    return { timeout: '10s', tags: { name: operacion, operacion, fase } };
}

function peticion(operacion, path, datos) {
    operaciones.add(1, { operacion });
    return datos ? http.post(ruta(path), datos, parametros(operacion))
        : http.get(ruta(path), parametros(operacion));
}

function campo(respuesta, name) {
    return respuesta.html().find(`input[name="${name}"]`).first().attr('value');
}

function formulario(respuesta, datos = {}) {
    return { ...datos, __RequestVerificationToken: campo(respuesta, '__RequestVerificationToken') };
}

function ciudadano() {
    return { dni: String(96000000 + exec.vu.idInTest), correo: `rendimiento${String(exec.vu.idInTest).padStart(3, '0')}@example.test` };
}

function iniciarSesion(persona) {
    if (sesion) return true;
    const entrada = peticion('acceso_formulario', '/Cuenta/Login');
    const desafio = peticion('acceso_clave', '/Cuenta/Login', formulario(entrada, {
        UserName: persona.dni, Password: __ENV.MIPARTIDA_PERF_PASSWORD, Profile: '0'
    }));
    if (!verificar(desafio.status === 200 && !!campo(desafio, 'Context'), 'desafio_otp')) return false;
    const parametrosMail = { timeout: '5s', tags: { name: 'mailpit_local', fase: 'preparacion' } };
    const bandeja = http.get(`${mailpit}/api/v1/search?query=${encodeURIComponent('to:' + persona.correo)}`, parametrosMail);
    const mensaje = bandeja.status === 200 && bandeja.json('messages')?.[0];
    if (!verificar(!!mensaje?.ID, 'otp_capturado')) return false;
    const correo = http.get(`${mailpit}/api/v1/message/${encodeURIComponent(mensaje.ID)}`, parametrosMail);
    const otp = correo.status === 200 && correo.json('Text')?.match(/^\s*(\d{6})\b/)?.[1];
    if (!verificar(!!otp, 'formato_otp')) return false;
    const resultado = peticion('acceso_otp', '/Cuenta/VerifyCode', formulario(desafio, {
        Context: campo(desafio, 'Context'), Code: otp
    }));
    sesion = verificar(resultado.status === 302, 'sesion_ciudadana');
    return sesion;
}

function publica(dni, existe) {
    const form = peticion('consulta_publica_formulario', '/RegistroCivil/Buscar');
    const res = peticion('consulta_publica', '/RegistroCivil/ConsultarPartida', formulario(form, { Tipo: '0', Dni: dni }));
    const texto = res.html().find('#resultado-consulta-rapida').text();
    return verificar(res.status === 200 && !res.body.includes(dni) &&
        texto.includes(existe ? 'Partida encontrada' : 'Partida no encontrada'), 'consulta_publica', existe ? null : 'sin_coincidencia');
}

function buscar(persona) {
    const form = peticion('busqueda_formulario', '/RegistroCivil/BuscarAutenticada');
    const res = peticion('busqueda_autenticada', '/RegistroCivil/BuscarAutenticada', formulario(form, {
        Tipo: '0', Dni: persona.dni, AnioHecho: '1999'
    }));
    return verificar(res.status === 200 && !!campo(res, 'seleccion'), 'busqueda_autenticada') ? res : null;
}

function prepararSolicitud(persona) {
    const coincidencia = buscar(persona);
    if (!coincidencia) return null;
    const detalle = peticion('seleccion_acta', '/RegistroCivil/SeleccionarActa',
        formulario(coincidencia, { seleccion: campo(coincidencia, 'seleccion') }));
    if (!verificar(detalle.status === 200 && detalle.body.includes('13.40'), 'confirmacion_tarifa')) return null;
    return formulario(detalle, {
        ActaId: campo(detalle, 'ActaId'), Clave: campo(detalle, 'Clave'),
        Seleccion: campo(detalle, 'Seleccion'), Confirmada: 'true'
    });
}

function expedienteRegistrado(res) {
    return res.status === 302 && res.headers.Location?.match(/^\/RegistroCivil\/Seguimiento\/([0-9a-f-]{36})$/i)?.[1];
}

function solicitar(persona) {
    const datos = prepararSolicitud(persona);
    if (!datos) return null;
    const id = expedienteRegistrado(peticion('solicitar', '/RegistroCivil/Solicitar', datos));
    return verificar(!!id, 'solicitud_registrada') ? id : null;
}

function solicitudesSimultaneas(operacion, formularios, creadas, motivo, resultado) {
    if (formularios.some(datos => !datos)) return null;
    operaciones.add(formularios.length, { operacion });
    const opciones = { ...parametros(operacion), responseCallback: http.expectedStatuses(302, 409) };
    const respuestas = http.batch(formularios.map(datos =>
        ['POST', ruta('/RegistroCivil/Solicitar'), datos, opciones]));
    const ids = [];
    let rechazos = 0;
    for (const res of respuestas) {
        const id = expedienteRegistrado(res);
        const rechazo = res.status === 409 && res.body.includes(motivo);
        verificar(!!id || rechazo, operacion, rechazo ? resultado : null);
        if (id) ids.push(id);
        if (rechazo) rechazos++;
    }
    return verificar(ids.length === creadas && new Set(ids).size === creadas &&
        rechazos === formularios.length - creadas, operacion + '_invariante') ? ids : null;
}

function pagar(id, simultaneo) {
    const orden = peticion('orden_pago', '/PagosSat/Orden/' + id);
    const datos = formulario(orden, { clave: campo(orden, 'clave') });
    const path = '/PagosSat/Pagar/' + id;
    let resultados;
    if (simultaneo) {
        operaciones.add(2, { operacion: 'pago_concurrente' });
        resultados = http.batch(Array.from({ length: 2 }, () =>
            ['POST', ruta(path), datos, parametros('pago_concurrente')]));
    } else {
        resultados = [peticion('pago_simulado', path, datos)];
    }
    if (!verificar(resultados.every(res => res.status === 302), 'redireccion_pago')) return;
    const estado = peticion('estado_pago', '/PagosSat/EstadoVirtual/' + id);
    verificar(estado.status === 200 && estado.json('codigo') === 'PAGO_CONFIRMADO', 'pago_acreditado');
    seguimiento(id);
}

function seguimiento(id) {
    const res = peticion('seguimiento', '/RegistroCivil/Seguimiento' + (id ? '/' + id : ''));
    verificar(res.status === 200 && (!id || res.body.includes(id)), 'seguimiento');
}

export function humo() {
    fase = 'humo';
    const persona = ciudadano();
    publica(persona.dni, true);
    publica('96999999', false);
    if (iniciarSesion(persona)) {
        const id = solicitar(persona);
        if (id) pagar(id, false);
    }
}

export function escritura() {
    if (iniciarSesion(ciudadano())) {
        fase = 'escritura';
        const id = solicitar(ciudadano());
        if (id) pagar(id, false);
    }
}

export function concurrencia() {
    const persona = ciudadano();
    if (!iniciarSesion(persona)) return;
    fase = 'concurrencia';
    const duplicados = solicitudesSimultaneas('carrera_duplicidad',
        [prepararSolicitud(persona), prepararSolicitud(persona)], 1,
        'Ya tienes una solicitud activa para esta acta.', 'duplicado');
    if (!duplicados) return;
    const cupos = solicitudesSimultaneas('carrera_cupos',
        [2, 3, 4].map(i => prepararSolicitud({ dni: String(96000000 + i) })), 2,
        'Ya tienes tres solicitudes activas.', 'cupo_agotado');
    if (!cupos) return;
    pagar(duplicados[0], true);
    cupos.forEach(id => seguimiento(id));
}

export function lectura() {
    if (exec.vu.iterationInInstance === 0) sleep(exec.vu.idInTest % 65);
    fase = 'preparacion';
    if (!iniciarSesion(ciudadano())) return;
    const segundos = (Date.now() - exec.scenario.startTime) / 1000;
    fase = perfil === 'lectura' && segundos >= 270 && segundos < 570 ? 'nominal' : 'rampa';
    const turno = (exec.vu.idInTest + exec.vu.iterationInInstance) % 10;
    if (turno < 2) publica(ciudadano().dni, true);
    else if (turno === 2) buscar(ciudadano());
    else seguimiento();
    sleep(perfil === 'estres' ? 66 : 34);
}
