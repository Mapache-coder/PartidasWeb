# 13. Reglas de negocio — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. Complementa `requerimientos.md`, `03-requisitos-funcionales.md`, `08-casos-de-uso.md`, `09-gestion-de-errores.md` y `10-flujos-de-seguridad.md`. No certifica código existente. Se conservan RN-01 a RN-14; las nuevas reglas detallan su aplicación sin reemplazar decisiones aprobadas.

## 1. Convenciones

- **A:** decisión aprobada por el responsable del proyecto.
- **D:** condición derivada de requisitos v2 y controles de integridad o seguridad; validar durante la revisión de especificaciones.
- **P:** propuesta pendiente; no convertirla en política definitiva sin resolver el PD correspondiente.
- Los parámetros propuestos se usarán solo como candidatos de configuración de pruebas, identificados como tales. La tarifa inicial no es una certificación del TUPA ni un cobro real.
- Cada operación protegida valida permisos y condiciones en servidor; las restricciones no dependen de la interfaz ni del chatbot.

## 2. Reglas generales conservadas

| ID | Regla | Estado | RF asociados | CU asociados |
| --- | --- | --- | --- | --- |
| RN-01 | Búsqueda gratuita de actas indexadas; sin coincidencia elegible no se solicita ni paga. | A | RF-02, RF-03 | CU-01 |
| RN-02 | Ciudadano registrado puede solicitar actas propias o de terceros permitidos; registrar solicitante. | A | RF-33, RF-12 | CU-01 |
| RN-03 | Una partida, una copia y un pago independiente por solicitud. | A | RF-03, RF-04 | CU-01, CU-02 |
| RN-04 | Máximo tres solicitudes activas totales por ciudadano, sin distinción de tipo de acta. | A | RF-03 | CU-01 |
| RN-05 | Tarifa única inicial S/ 13.40; conservar el importe histórico. Configuración administrativa propuesta. | A/P (PD-02) | RF-04, RF-29, RF-32 | CU-02, CU-16, CU-18 |
| RN-06 | Confirmar datos antes de pagar; solo pago confirmado habilita atención. | A | RF-03, RF-04 | CU-01, CU-02 |
| RN-07 | Asignación automática; derivación directa a firma para partida digitalizada, verificada y apta. | A | RF-21, RF-22 | CU-10 |
| RN-08 | Plazo máximo de dos días calendario; entrega posible el mismo día. Cómputo de 48 h desde confirmación propuesto. | A/P (PD-03) | RF-23 | CU-11 |
| RN-09 | Conservar digitalización para pendientes y correcciones, incluso al alcanzar 100 %. | P (PD-06) | RF-20 | CU-08 |
| RN-10 | Devolución excepcional en caja SAT simulada con código de barras de uso único si un trámite pagado no tiene solución. | A | RF-24, RF-25, RF-26 | CU-12, CU-13 |
| RN-11 | Exigir firma digital válida e integridad antes de entregar. | A | RF-06, RF-07 | CU-04 |
| RN-12 | Confirmar correo, verificar acceso en dos pasos por correo y recuperar contraseña mediante correo. | A | RF-01, RF-18, RF-19, RF-34 | CU-09 |
| RN-13 | Evitar duplicado activo del mismo ciudadano para la misma acta; permitir redescarga de emisión anterior sin cobro. | P/D (PD-02) | RF-03, RF-07 | CU-01, CU-04 |
| RN-14 | Reservar cupo al iniciar pago y liberarlo al expirar o finalizar sin rebasar el límite. | P (PD-02) | RF-03, RF-04 | CU-01, CU-02 |

## 3. Identidad, búsqueda y archivo registral

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-15 | Validar DNI y fecha de emisión mediante RENIEC simulado; resultado no coincidente o incierto no acredita identidad. | D | RF-01 | No activar cuenta con datos no coincidentes. |
| RN-16 | Diferenciar identidad del solicitante, titular del acta y usuario institucional. El registro ciudadano no otorga roles internos. | D | RF-12, RF-33 | Un ciudadano no puede asignarse permisos institucionales. |
| RN-17 | No conceder sesión ciudadana completa antes de validar el segundo paso por correo confirmado. | D | RF-11, RF-19 | Contraseña correcta y código incorrecto no permiten acceso protegido. |
| RN-18 | Recuperar contraseña con token temporal de uso único; responder genéricamente y revocar sesiones anteriores conforme a la política. | D | RF-01, RF-34 | Token vencido o usado no restablece contraseña; no revelar existencia de cuenta. |
| RN-19 | Consulta pública limitada a existencia y datos mínimos autorizados; aplicar límites contra enumeración y búsquedas masivas. | D | RF-02, RF-12 | Sin PDF, DNI completo ni acceso a datos protegidos. |
| RN-20 | El acta existe independientemente de solicitudes y usuarios; conservar clave registral única y permitir múltiples trámites históricos. | D | RF-02, RF-17, RF-33 | Dos ciudadanos autorizados pueden solicitar la misma acta sin crear un acta duplicada. |
| RN-21 | Ausencia de coincidencia no demuestra inexistencia física; orientar a Registro Civil sin crear orden de pago. | D | RF-02, RF-03 | Búsqueda sin resultado no genera solicitud pagable. |
| RN-22 | Distinguir indexación, digitalización, verificación y aptitud; conservar versiones y origen del archivo. | D | RF-20, RF-22 | PDF existente pero no verificado no pasa directo a firma. |
| RN-23 | Duplicados exactos se bloquean; similitud de nombres solo alerta para revisión, sin fusionar personas automáticamente. | D | RF-17 | Inserciones concurrentes respetan clave única. |

## 4. Trámite, pago y asignación

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-24 | Calcular tarifa en servidor y conservar moneda PEN, importe de la orden y pago confirmado; no aceptar importe del navegador como autoridad. | D | RF-04, RF-32 | Manipulación del precio no confirma el pago. |
| RN-25 | Confirmaciones repetidas de la misma transacción no crean nuevas solicitudes ni pagos. Una solicitud tiene como máximo un pago exitoso; pueden existir intentos fallidos. | D | RF-04 | Repetir confirmación conserva el mismo resultado. |
| RN-26 | Pago pendiente, fallido o incierto no habilita atención. Consultar la orden existente antes de reintentar un cobro incierto. | D | RF-04, RF-32 | Un timeout no se interpreta como fallo definitivo. |
| RN-27 | Verificar el límite de tres cupos mediante control atómico, incluyendo reservas vigentes si se aprueba RN-14. | D/P | RF-03 | Dos solicitudes concurrentes por el último cupo permiten una sola. |
| RN-28 | Asignar solo personal activo, disponible, autorizado; una única asignación activa por etapa y registro histórico. | D | RF-21 | No asignar al personal deshabilitado; sin personal, mantener cola persistente. |
| RN-29 | Menor carga activa, desempate por mayor tiempo sin asignación y prioridad por fecha límite; reasignación administrativa justificada. | P (PD-01) | RF-21, RF-29 | Simular empates y ausencia; registrar motivo de reasignación. |
| RN-30 | Las observaciones subsanables mantienen el vínculo con la solicitud y pago original; no crean un segundo cobro. | D | RF-05, RF-14, RF-31 | Una corrección retorna a revisión. |
| RN-31 | Vencimiento genera alerta y escalamiento, no cancela ni extiende automáticamente la solicitud. | D | RF-23, RF-15 | Trámite vencido conserva historial y posibilidad de atención. |

## 5. Certificación, entrega y devolución

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-32 | Preparar PDF con identificador de emisión y QR antes de firmar; preservar original digitalizado y versión preparada. | D | RF-06, RF-07 | El PDF firmado no se modifica tras firmar. |
| RN-33 | Firmante autorizado revisa y firma con DNIe; clave privada y PIN nunca se entregan al servidor; validar certificado, firma, integridad y correspondencia con el preparado. | D | RF-06, RF-31 | Archivo alterado o no correspondiente bloquea emisión. |
| RN-34 | Solo solicitante autorizado descarga su emisión; el verificador público consulta información mínima por código. | D | RF-07, RF-12, RF-27 | Cambiar identificador no permite descargar archivo ajeno; QR no da acceso al PDF. |
| RN-35 | Disponibilidad del PDF y primera descarga son eventos separados; una redescarga no genera otra emisión ni otro pago. | D | RF-07, RF-23 | Registrar descargas sin modificar importe ni firma. |
| RN-36 | Devolución solo para pago confirmado sin solución, motivada y por importe efectivamente pagado; no coexistir con emisión válida incompatible. | D | RF-24, RF-25 | No devolver pago fallido ni trámite ya emitido sin política excepcional aprobada. |
| RN-37 | Autorización administrativa separada de caja y verificación del beneficiario; código opaco Code 128 candidato. | P (PD-04) | RF-24, RF-25, RF-26 | Cajero no autoriza su propia orden ni altera importe. |
| RN-38 | Registrar uso único de la orden de devolución de forma atómica; código por sí solo no autoriza cobro. | D | RF-26 | Dos cobros concurrentes producen un solo éxito. |
| RN-39 | Documentos, pagos, órdenes y comprobantes de la demo deben indicar condición de prueba y ausencia de valor oficial o monetario. | D | RF-04, RF-06, RF-25 | No emitir como certificación municipal real. |

## 6. Administración, comunicaciones e IA

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-40 | Auditar acciones relevantes, resultado, actor, fecha, recurso y correlación; excluir secretos y datos excesivos. | D | RF-13 | Administrador no modifica ni elimina auditoría por interfaz ordinaria. |
| RN-41 | Fallo de notificación no revierte una operación de negocio confirmada; fallo de correo de acceso no permite omitir verificación. | D | RF-15, RF-34 | Reintento controlado sin duplicar negocio. |
| RN-42 | Chatbot orienta con conocimiento autorizado; no decide, cobra, firma ni consulta libremente datos registrales. | D | RF-28 | Petición de acción privilegiada no modifica estado; fallback informativo. |
| RN-43 | Administrar cuentas, disponibilidad y tarifa con permisos específicos; no obtener por defecto facultades de firmante o cajero. | D | RF-12, RF-29 | Acceso cruzado denegado y cambios auditados. |
| RN-44 | Mostrar indicadores por periodo y fuente; distinguir recaudación simulada de real. | D | RF-08, RF-09 | Totales conciliables con operaciones confirmadas. |

## 7. Parámetros operativos pendientes

| Decisión | Candidato para demo | Pendiente de cierre |
| --- | --- | --- |
| PD-01 | Menor carga activa; empate por última asignación más antigua; orden por fecha límite. | Definir qué cuenta como carga, frecuencia de despacho, reasignación y transacción de selección. |
| PD-02 | Reserva 15 minutos; bloquear duplicado activo de mismo ciudadano y acta; liberar cupo al emitir o finalizar rechazo/cancelación según estado. | Definir expiración, confirmación tardía y terminal exacto; no perder pago tardío ni sobrepasar cupo. |
| PD-03 | 48 horas consecutivas desde confirmación; alertas a 24 y 36 h, vencimiento a 48 h; UTC y presentación America/Lima. | Confirmar cómputo exacto, subsanaciones y atención fines de semana. |
| PD-04 | Autorización administrativa, Code 128 opaco, comprobación de beneficiario en caja. | Definir caducidad, anulación, reemisión sin duplicar derecho y conciliación. |
| PD-05 | OTP 6 dígitos, 5 min, 5 intentos, reenvío 60 s; recuperación 30 min; confirmación 24 h; contraseña 12 caracteres; inactividad 60/30 min ciudadano/institucional. | Validar implementación de uso único, límites por cuenta y origen, factor institucional, recuperación y proveedor. |
| PD-06 | Índice de prueba, 75 % digitalizado, clave compuesta candidata por oficina/tipo/año/libro/acta según catálogo. | Confirmar campos, visibilidad, excepciones de actas antiguas, formato y tamaño de archivo. |
| PD-07 | Firma real local de PDF ficticio y carga controlada del firmado. | Seleccionar herramienta, certificado, confianza/revocación, formato y mecanismo de correspondencia. |
| PD-08 | Azure AI con fallback; correo autorizado y Blob privado. | Modelo, cuota, región y servicios disponibles. |
| PD-09 | Objetivos p95, 50 VU, RPO/RTO de documentos 04, 07 y 11. | Ratificar metas y probar. |
| PD-10 | Conservar solución y revisar implementación heredada. | Migraciones, DbContext, contratos y límites físicos. |

La tarifa internacional no tiene campo de selección, cálculo ni flujo en el MVP. Los datos son ficticios, el SAT y RENIEC son simulados y el ámbito es una municipalidad. No incorporar funcionalidades diferidas como OCR y exportación obligatoria.

## 8. Invariantes y aceptación transversal

| Prueba | Reglas | Resultado |
| --- | --- | --- |
| Tres solicitudes activas y una nueva | RN-04, RN-27 | Rechazar nueva reserva; no crear orden. |
| Confirmación de pago recibida dos veces | RN-25, RN-26 | Una confirmación y un avance de trámite. |
| Confirmación tardía después de liberar cupo | RN-14, RN-26, RN-27 | Conciliar sin activar cuarta solicitud ni perder el pago; procedimiento exacto PD-02. |
| Acta verificada y apta | RN-07, RN-22 | Preparar y enviar a firmante sin revisión previa del trabajador. |
| Dos solicitudes requieren el mismo original físico | RN-20, RN-22, RN-28 | Coordinar digitalización y reutilizar versión verificada sin duplicar acta. |
| Firma inválida o archivo observado | RN-11, RN-33 | No habilitar descarga. |
| Orden de devolución ya utilizada | RN-10, RN-38 | Rechazar segundo cobro. |
| Correo no confirmado o segundo paso inválido | RN-12, RN-17 | Acceso completo no concedido. |
| IA caída | RN-42 | Orientación de respaldo; flujo principal continúa. |

Las transiciones definitivas y estados terminales se detallarán en `16-estados-y-transiciones.md`. Los cambios de OpenSpec deberán referenciar RN/RF y verificar las invariantes antes de archivar.
