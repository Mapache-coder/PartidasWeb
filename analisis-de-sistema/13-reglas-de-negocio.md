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
| RN-05 | Tarifa única inicial S/ 13.40; conservar el importe histórico. La autoridad de cambio sigue pendiente. | A/P (PD-02) | RF-04, RF-29, RF-32 | CU-02, CU-16, CU-18 |
| RN-06 | Confirmar datos antes de pagar; solo pago confirmado habilita atención. | A | RF-03, RF-04 | CU-01, CU-02 |
| RN-07 | Asignación automática; derivación directa a firma para partida digitalizada, verificada y apta. | A | RF-21, RF-22 | CU-10 |
| RN-08 | 48 horas consecutivas desde pago confirmado; fecha límite registrada una vez; alertas a las 24 y 36 horas. | A (PD-03) | RF-23 | CU-11 |
| RN-09 | Conservar digitalización para pendientes y correcciones, incluso al alcanzar 100 %. | P (PD-06) | RF-20 | CU-08 |
| RN-10 | Devolución excepcional en caja SAT simulada con código de barras de uso único si un trámite pagado no tiene solución. | A | RF-24, RF-25, RF-26 | CU-12, CU-13 |
| RN-11 | Exigir aprobación simulada, integridad SHA-256 y recuperabilidad antes de entregar el PDF de prueba. | A (PD-07) | RF-06, RF-07 | CU-04 |
| RN-12 | Confirmar correo, verificar acceso en dos pasos por correo y recuperar contraseña mediante correo. | A | RF-01, RF-18, RF-19, RF-34 | CU-09 |
| RN-13 | La prohibición de duplicado activo para la misma acta sigue como propuesta; la redescarga autorizada no genera cobro. | P/D (PD-02) | RF-03, RF-07 | CU-01, CU-04 |
| RN-14 | Reservar por 15 minutos. Liberar al publicar, cerrar sin pago tras conciliación o completar el cobro simulado de devolución. | A (PD-02) | RF-03, RF-04 | CU-01, CU-02 |

## 3. Identidad, búsqueda y archivo registral

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-15 | Validar DNI y fecha de emisión mediante RENIEC simulado; resultado no coincidente o incierto no acredita identidad. | D | RF-01 | No activar cuenta con datos no coincidentes. |
| RN-16 | Diferenciar identidad del solicitante, titular del acta y usuario institucional. El registro ciudadano no otorga roles internos. | D | RF-12, RF-33 | Un ciudadano no puede asignarse permisos institucionales. |
| RN-17 | No conceder sesión ciudadana completa antes de validar el segundo paso por correo confirmado. | D | RF-11, RF-19 | Contraseña correcta y código incorrecto no permiten acceso protegido. |
| RN-18 | Recuperar contraseña con token temporal de uso único; responder genéricamente y revocar sesiones anteriores conforme a la política. | D | RF-01, RF-34 | Token vencido o usado no restablece contraseña; no revelar existencia de cuenta. |
| RN-19 | Consulta pública limitada a existencia y datos mínimos autorizados; aplicar límites contra enumeración y búsquedas masivas. | D | RF-02, RF-12 | Sin PDF, DNI completo ni acceso a datos protegidos. |
| RN-20 | Acta independiente de trámites y usuarios, con clave única de demo tipo, número y año. | A (PD-06) | RF-02, RF-17, RF-33 | Crear múltiples trámites autorizados sin duplicar acta. |
| RN-21 | Ausencia de coincidencia no demuestra inexistencia física; orientar a Registro Civil sin crear orden de pago. | D | RF-02, RF-03 | Búsqueda sin resultado no genera solicitud pagable. |
| RN-22 | Distinguir indexación, digitalización, verificación y aptitud; conservar versiones y origen del archivo. | D | RF-20, RF-22 | PDF existente pero no verificado no pasa directo a firma. |
| RN-23 | Bloquear duplicados de tipo, número y año; coincidencias parciales requieren revisión, sin fusión automática. | A (PD-06) | RF-17 | Inserciones concurrentes respetan clave única. |

## 4. Trámite, pago y asignación

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-24 | Calcular tarifa en servidor y conservar moneda PEN, importe de la orden y pago confirmado; no aceptar importe del navegador como autoridad. | D | RF-04, RF-32 | Manipulación del precio no confirma el pago. |
| RN-25 | Confirmaciones repetidas de la misma transacción no crean nuevas solicitudes ni pagos. Una solicitud tiene como máximo un pago exitoso; pueden existir intentos fallidos. | D | RF-04 | Repetir confirmación conserva el mismo resultado. |
| RN-26 | Pago pendiente, fallido o incierto no habilita atención. Consultar la orden existente antes de reintentar un cobro incierto. | D | RF-04, RF-32 | Un timeout no se interpreta como fallo definitivo. |
| RN-27 | Contar solicitudes activas y reservas vigentes atómicamente. Un pago incierto requiere conciliación; autorización o anulación de devolución sin cobro mantiene el cupo. | A (PD-02) | RF-03 | Dos peticiones por el último cupo permiten una sola. |
| RN-28 | Asignar solo personal activo, disponible, autorizado; una única asignación activa por etapa y registro histórico. | D | RF-21 | No asignar al personal deshabilitado; sin personal, mantener cola persistente. |
| RN-29 | Asignar al personal elegible disponible de menor carga activa; desempatar por mayor tiempo sin asignación y atender por vencimiento. | A (PD-01) | RF-21, RF-29 | Probar empate, concurrencia y cola si falta personal. |
| RN-30 | Las observaciones subsanables mantienen el vínculo con la solicitud y pago original; no crean un segundo cobro. | D | RF-05, RF-14, RF-31 | Una corrección retorna a revisión. |
| RN-31 | Vencimiento genera alerta y escalamiento, no cancela ni extiende automáticamente la solicitud. | D | RF-23, RF-15 | Trámite vencido conserva historial y posibilidad de atención. |

## 5. Certificación, entrega y devolución

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-32 | Preparar PDF ficticio con QR, identificador y leyenda de demostración; preservar original, versión preparada y bytes finales publicados. | A (PD-07) | RF-06, RF-07 | Conservar SHA-256 de bytes finales. |
| RN-33 | Firmante asignado revisa, observa o aprueba con «Firmar documento» en modo SIMULADO. POST autenticado, antifalsificación, versión vigente, pago confirmado y sin devolución incompatible. | A (PD-07) | RF-06, RF-31 | Una emisión privada marcada; registrar evidencia. El hash no acredita firma criptográfica. |
| RN-34 | Descarga solo al solicitante autorizado. El QR muestra estado y modo de emisión sin titular ni PDF. | A (PD-07) | RF-07, RF-12, RF-27 | Código de registro no valida los bytes de un archivo arbitrario. |
| RN-35 | Publicación durable y primera descarga son eventos separados. Publicar libera el cupo; redescargar no crea otra emisión ni pago. | A (PD-07) | RF-07, RF-23 | Auditar descargas sin alterar bytes ni importe. |
| RN-36 | Devolución solo para pago confirmado sin solución, motivada y por importe efectivamente pagado; no coexistir con emisión válida incompatible. | D | RF-24, RF-25 | No devolver pago fallido ni trámite ya emitido sin política excepcional aprobada. |
| RN-37 | Un administrador con permiso explícito autoriza con motivo; caja verifica beneficiario e importe histórico y consume una sola vez el código opaco Code 128. | A (PD-04) | RF-24, RF-25, RF-26 | Separar autorización y caja; excluir emisión incompatible. |
| RN-38 | Registrar uso único de la orden de devolución de forma atómica; código por sí solo no autoriza cobro. | D | RF-26 | Dos cobros concurrentes producen un solo éxito. |
| RN-39 | Documentos, pagos, órdenes y comprobantes de la demo deben indicar condición de prueba y ausencia de valor oficial o monetario. | D | RF-04, RF-06, RF-25 | No emitir como certificación municipal real. |

## 6. Administración, comunicaciones e IA

| ID | Regla detallada | Estado | RF | Control verificable |
| --- | --- | --- | --- | --- |
| RN-40 | Auditar acciones relevantes, resultado, actor, fecha, recurso y correlación; excluir secretos y datos excesivos. | D | RF-13 | Administrador no modifica ni elimina auditoría por interfaz ordinaria. |
| RN-41 | Fallo de notificación no revierte una operación de negocio confirmada; fallo de correo de acceso no permite omitir verificación. | D | RF-15, RF-34 | Reintento controlado sin duplicar negocio. |
| RN-42 | Chatbot orienta con conocimiento autorizado; no decide, cobra, firma ni consulta libremente datos registrales. | D | RF-28 | Petición de acción privilegiada no modifica estado; fallback informativo. |
| RN-43 | Administrar cuentas y disponibilidad con permisos específicos; la gestión de tarifa sigue pendiente; no obtener por defecto facultades de firmante o cajero. | D | RF-12, RF-29 | Acceso cruzado denegado y cambios auditados. |
| RN-44 | Mostrar indicadores por periodo y fuente; distinguir recaudación simulada de real. | D | RF-08, RF-09 | Totales conciliables con operaciones confirmadas. |

## 7. Parámetros operativos pendientes

Aplican las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md). Los detalles siguientes permanecen pendientes.

| ID | Pendiente residual |
| --- | --- |
| PD-01 | Definición de carga por etapa, último desempate, cadencia y condiciones de reasignación. |
| PD-02 | Pago tardío y reserva incierta, duplicado activo y autoridad tarifaria. |
| PD-03 | Diseño de alertas, escalamiento, calendario de ejecución y tratamiento de casos no emitibles. |
| PD-04 | Caducidad, anulación, reemisión y recuperación del código. |
| PD-05 | Vigencia de confirmación, inactividad, límites acumulados y factor institucional adicional. |
| PD-06 | Distribución por tipo, cantidad de actas aptas, restricciones de terceros, permisos de mantenimiento y criterio de aptitud. |
| PD-07 | Biblioteca PDF/QR, licencia, nombres técnicos y prueba de concepto. |
| PD-08 | Proveedor autorizado de correo, modelo IA, cuotas, región, plan Azure y presupuesto. |
| PD-09 | Mezcla, duración y método de medición; umbrales adicionales de fallos y disponibilidad. |
| PD-10 | Nombres físicos, estrategia de migración y destino efectivo. |

## 8. Invariantes y aceptación transversal

| Prueba | Reglas | Resultado |
| --- | --- | --- |
| Tres solicitudes activas y una nueva | RN-04, RN-27 | Rechazar nueva reserva; no crear orden. |
| Confirmación de pago recibida dos veces | RN-25, RN-26 | Una confirmación y un avance de trámite. |
| Confirmación tardía después de liberar cupo | RN-14, RN-26, RN-27 | Conciliar sin activar cuarta solicitud ni perder el pago; procedimiento exacto PD-02. |
| Acta verificada y apta | RN-07, RN-22 | Preparar y enviar a firmante sin revisión previa del trabajador. |
| Dos solicitudes requieren el mismo original físico | RN-20, RN-22, RN-28 | Coordinar digitalización y reutilizar versión verificada sin duplicar acta. |
| Aprobación inválida, versión obsoleta o archivo observado | RN-11, RN-33 | No habilitar descarga. |
| Orden de devolución ya utilizada | RN-10, RN-38 | Rechazar segundo cobro. |
| Correo no confirmado o segundo paso inválido | RN-12, RN-17 | Acceso completo no concedido. |
| IA caída | RN-42 | Orientación de respaldo; flujo principal continúa. |

Las transiciones definitivas y estados terminales se detallarán en `16-estados-y-transiciones.md`. Los cambios de OpenSpec deberán referenciar RN/RF y verificar las invariantes antes de archivar.
