# 09. Gestión de errores — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. Conserva ERR-01 a ERR-10; ERR-07 se mantiene diferido (OCR). Agrega errores para autenticación, cupos, pagos, documentos, devoluciones, IA y configuración. No define todavía excepciones C# concretas ni garantiza comportamiento del código existente.

## 1. Principios

- Distinguir errores funcionales corregibles, denegaciones de seguridad, conflictos de concurrencia, fallos técnicos e integraciones inciertas. No mostrar stack traces, SQL, rutas privadas, credenciales, PIN, tokens ni datos de terceros.
- La interfaz presenta un mensaje comprensible, acción siguiente y referencia de soporte cuando sea útil. El registro interno conserva correlación, módulo, recurso permitido, resultado, instante UTC y código de error; actor o contexto anónimo minimizado.
- No confirmar una acción si la evidencia necesaria no se guardó. Mantener último estado durable y reconciliar efectos externos inciertos. No confundir fallo al enviar un aviso con fallo del trámite ya confirmado.
- Los pagos y devoluciones son ficticios; no utilizar credenciales, tarjetas o dinero real. Mantener integraciones mediante adaptadores.

## 2. Catálogo de errores y controles

| ID | Categoría / situación | Respuesta al usuario o al operador | Estado, auditoría y recuperación | RF / CU |
| --- | --- | --- | --- | --- |
| ERR-01 | Validación: datos ausentes o inconsistentes | Identificar campos corregibles. | No avanzar; registrar categoría y correlación, no valores sensibles. | RF-01, RF-03; CU-01, CU-09 |
| ERR-02 | Autorización: rol o recurso no permitido | Denegar con mensaje genérico. | Sin cambio ni fuga de existencia de recurso; registrar denegación. | RF-12; CU-04, CU-06 |
| ERR-03 | Integración no disponible o timeout | Informar indisponibilidad y opción de reintento permitido. | Conservar estado confirmado; consultar operación antes de repetir efectos. | RF-01, RF-04, RF-06, RF-34; CU-02, CU-04, CU-09 |
| ERR-04 | Duplicado exacto de clave registral | Impedir confirmar nueva acta. | Restricción persistente y control concurrente; conservar registro existente y motivo. | RF-17; CU-03, CU-08 |
| ERR-05 | Archivo inválido, ilegible, malicioso o excede límites | Solicitar archivo aceptable o nueva digitalización. | Rechazar antes de publicar; no sustituir original vigente; registrar motivo y hash si procede. Límites PD-06/PD-07. | RF-20, RF-06; CU-08, CU-04 |
| ERR-06 | Persistencia o escritura de evidencia fallida | Informar que no se confirmó; ofrecer consulta de estado. | Revertir transacción local si procede; reconciliar SQL, almacenamiento y efectos externos; alerta técnica. | RF-03, RF-04, RF-13, RF-26; CU-01, CU-02, CU-13 |
| ERR-07 | OCR incompleto o de baja confianza (diferido) | Requerir revisión manual o nueva captura. | Si se incorpora, conservar versión, fuente, confianza y revisor; el MVP no depende de OCR. | RF-16; CU-08 |
| ERR-08 | Idempotencia: repetición de operación confirmada | Mostrar resultado anterior cuando corresponda. | Validar identidad, recurso, clave y contenido; no duplicar pago, emisión ni devolución; detectar clave reutilizada con datos distintos. | RF-04, RF-06, RF-26; CU-02, CU-04, CU-13 |
| ERR-09 | Reintentos por fallos transitorios | Reintentar de forma limitada o indicar próxima acción. | Espera creciente acotada, evitar tormentas de reintentos; no repetir errores funcionales ni efectos inciertos sin reconciliar. | RF-04, RF-34; CU-02, CU-09 |
| ERR-10 | Coincidencia potencial con clave distinta | Advertir al operador para revisión. | No fusionar automáticamente; conservar decisión y motivo; minimizar DNI en logs. | RF-17; CU-03, CU-08 |
| ERR-11 | Identidad simulada no coincidente | Indicar que no se pudo verificar los datos. | No activar identidad; respuesta sin revelar registro ajeno; limitar intentos. | RF-01; CU-09 |
| ERR-12 | Correo no confirmado o token inválido/expirado | Solicitar confirmación o reenvío controlado. | No confirmar cuenta ni permitir solicitud; registrar resultado sin token. | RF-18, RF-34; CU-09 |
| ERR-13 | Credenciales o código de segundo paso inválidos, expirados o reutilizados | Mensaje genérico; permitir nuevo intento sujeto a límites. | Sin sesión completa; aplicar política PD-05 y registrar resultado sin código. | RF-11, RF-19; CU-09 |
| ERR-14 | Recuperación: correo inexistente o enlace inválido/usado | Respuesta uniforme de solicitud; enlace inválido permite pedir otro. | No enumerar cuentas; no cambiar contraseña sin token válido; invalidar sesiones anteriores al completar según política. | RF-01; CU-09 |
| ERR-15 | Acta no encontrada, restringida o no elegible | Indicar que no se puede continuar; sugerir revisar datos o contactar Registro Civil. | No crear orden ni cobrar; ausencia del índice no prueba inexistencia física. | RF-02, RF-33; CU-01 |
| ERR-16 | Tres cupos activos o conflicto por último cupo | Mostrar cupos y permitir continuar cuando se libere uno. | Rechazar de forma atómica el exceso; no generar orden adicional. | RF-03; CU-01 |
| ERR-17 | Pago rechazado, incierto, tardío o importe/referencia incorrectos | Mostrar estado real y consultar la orden; no anunciar éxito. | Sin derivación hasta confirmación válida; conciliación y tratamiento de expiración según PD-02. | RF-04, RF-32; CU-02, CU-18 |
| ERR-18 | Sin personal habilitado o conflicto de asignación | Mostrar que el trámite está en cola. | Conservar solicitud pagada, una asignación activa por etapa; reintentar distribución y alertar por plazo. PD-01. | RF-21, RF-23; CU-10, CU-11 |
| ERR-19 | Documento no apto, versión obsoleta o firma observada | Derivar a revisión/corrección con motivo. | No emitir; preservar original y versiones; nueva preparación y revisión requeridas. | RF-20, RF-22, RF-31; CU-03, CU-04, CU-08, CU-10 |
| ERR-20 | PDF incoherente, alterado, obsoleto o irrecuperable al aprobar la emisión simulada | Mostrar fallo al firmante y permitir corrección autorizada. | Bloquear publicación/descarga, registrar resultado mínimo y exigir versión vigente. | RF-06, RF-07, RF-31; CU-04 |
| ERR-21 | Devolución no autorizada, código desconocido/usado o beneficiario no coincide | Rechazar cobro; dirigir a revisión si procede. | Sin segundo cobro; comparar estado e importe histórico y verificar identidad; transacción atómica. | RF-24, RF-25, RF-26; CU-12, CU-13 |
| ERR-22 | Correo o notificación no entregados | Permitir reenvío controlado o mostrar aviso interno. | Correo de seguridad fallido no concede acceso; aviso de trámite fallido no revierte pago ni emisión; registrar sin secretos. | RF-15, RF-34; CU-07, CU-09, CU-11 |
| ERR-23 | IA no disponible o consulta fuera de alcance | Mostrar orientación de respaldo o remitir a atención municipal. | No enviar datos civiles innecesarios ni ejecutar acciones; núcleo sigue operativo. | RF-28; CU-15 |
| ERR-24 | Referencia pública desconocida, anulada o no verificable | Mostrar resultado de verificación no satisfactoria. | No revelar PDF ni datos personales; no equiparar QR con validación criptográfica. | RF-27; CU-14 |
| ERR-25 | Plazo vencido o subsanación fuera de política | Mostrar alerta y derivar a responsable. | No cancelar automáticamente ni cambiar fecha límite sin decisión autorizada; registrar motivo. PD-03. | RF-14, RF-23; CU-07, CU-11 |
| ERR-26 | Configuración inválida o cambio administrativo incompatible | Rechazar cambio e indicar corrección al administrador. | Mantener configuración válida; no cambiar pagos históricos; no activar credenciales reales en demo. | RF-29; CU-16 |

## 3. Respuestas HTTP orientativas (no contrato definitivo)

| Situación | Respuesta propuesta |
| --- | --- |
| Entrada inválida | 400 o validación de formulario MVC; conservar entradas no sensibles. |
| Sin autenticación | 401 en API o redirección segura al acceso en MVC. |
| Sin autorización | 403 o 404 si se requiere evitar enumeración de recursos. |
| Recurso público no encontrado | Respuesta genérica de consulta; 404 cuando corresponda al contrato. |
| Conflicto de cupo, duplicidad, versión o devolución | 409; no reintentar automáticamente como nueva operación. |
| Exceso de intentos | 429 o mensaje de espera equivalente, según política. |
| Servicio no disponible | 503 cuando corresponda; informar estado confirmado previo. |
| Fallo inesperado | 500 con referencia de correlación, sin detalle técnico público. |

## 4. Recuperación de efectos parciales

| Caso | Recuperación esperada |
| --- | --- |
| SAT confirma, pero falla escritura local | Consultar la misma orden; reconciliar referencia, importe y moneda; aplicar un único efecto. Pago tardío con cupo expirado requiere política PD-02, sin superar tres activas. |
| PDF guardado, pero falla su asociación en SQL | Mantenerlo privado y no publicarlo; identificar archivo pendiente o huérfano por correlación; reanudar o limpiar de forma controlada. |
| Aprobación registrada, pero falla la publicación | No declarar emisión hasta verificar y asociar artefacto final; recuperar misma versión, mantener el PDF de prueba asociado. |
| Dos cajeros cobran simultáneamente | Solo una transición de orden disponible a consumida puede confirmarse; el otro recibe ERR-21. |
| Notificación falla tras confirmar trámite | Conservar transición; regenerar aviso de forma idempotente; seguimiento sigue accesible. |
| Servicio IA falla | Mantener búsqueda, pagos, firma y demás operaciones; mostrar información aprobada de respaldo. |

## 5. Flujo general de tratamiento

```mermaid
flowchart TD
    A[Operacion solicitada] --> B{Datos y permisos validos?}
    B -- No --> C[Denegar o corregir sin cambiar estado]
    B -- Si --> D{Operacion ya confirmada?}
    D -- Si --> E[Devolver resultado autorizado sin duplicar]
    D -- No --> F{Reglas y precondiciones cumplidas?}
    F -- No --> G[Informar conflicto o derivar a revision]
    F -- Si --> H[Ejecutar operacion controlada]
    H --> I{Resultado y evidencia confirmados?}
    I -- Si --> J[Confirmar estado y auditar]
    I -- No --> K{Efecto externo incierto?}
    K -- Si --> L[Conciliar antes de repetir]
    K -- No --> M[Conservar estado y evaluar reintento]
    L --> N[Registrar incidente y seguimiento]
    M --> N
```

## 6. Pruebas mínimas y decisiones pendientes

- Validar cada error del catálogo con el caso de uso vinculado. Incluir prueba de respuesta visible, persistencia, autorización y ausencia de secretos en logs.
- Ejecutar carreras de último cupo, confirmación de pago y devolución; simular interrupción entre escritura de archivo y confirmación SQL; manipular PDF y referencias de descarga.
- PD-01: reintentos de asignación y escalamiento; PD-02: expiración, conciliación tardía; PD-03: vencimiento/subsanación; PD-04: código y autorización de devolución; PD-05: tiempos, intentos y correo; PD-06/PD-07: límites de archivos y verificación; PD-08/PD-09: cuotas, reintentos y recuperación.
- La matriz de auditoría (12), flujos de seguridad (10), respaldo (11) y estados (16) deberán completar las evidencias y políticas. No usar los contratos heredados de OCR/SAT como obligación vigente sin reconciliación.
