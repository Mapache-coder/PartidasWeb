# Diseño

## Context

Las especificaciones vigentes de identidad y autorización exigen sesión ciudadana completa, control de propiedad y separación del catálogo. Antes de implementar se debe comprobar el archivado de v2-catalogo-registral y reconciliar los deltas contra las especificaciones consolidadas. El expediente referencia un acta existente. Se reutilizan las 134 actas y los 100 PDF del catálogo ficticio.

## Goals / Non-Goals

**Objetivos.** Delimitar el alta y seguimiento en M03, asegurar el cupo en SQL Server y fijar la frontera con M04 y el cálculo del plazo.

**Fuera de alcance.** Cobros, órdenes SAT ejecutables, conciliación operativa, asignaciones, digitalización, firma, devoluciones y programación de alertas. PD-03 conserva los hitos aprobados de 24 y 36 horas para un cambio posterior.

## Decisions

### Alta y consulta

M01 aporta la identidad desde la sesión completa. MVC recibe el identificador del acta, confirmación de datos y clave de idempotencia (CT-08). M03 verifica en servidor mediante CT-06 la existencia y elegibilidad en el catálogo ficticio para actas propias y de terceros (RF-33). El titular procede del catálogo y el solicitante de la sesión. La búsqueda pública solo acredita existencia.

El alta persiste expediente, referencia al acta, solicitante interno, una copia, 13.40 PEN y reserva. Conserva el instante UTC de creación y la revisión. Usa SOL-PENDIENTE-PAGO como estado inicial. La referencia de orden se obtendrá de M04 cuando se implemente el contrato. Listado, detalle y accesos directos aplican la misma comprobación de propiedad. Los POST exigen antifalsificación.

### Persistencia y concurrencia

La propuesta técnica sigue BD-03. En AuditoriaDbContext, cada ocupación enlaza con un expediente y tiene una posición del 1 al 3. Las restricciones SQL aseguran la unicidad de solicitante y posición, y de solicitante y acta entre ocupaciones activas. El cierre definitivo conserva el expediente histórico y retira su ocupación, lo que permite una nueva solicitud sobre el acta. La clave idempotente por solicitante se conserva separadamente para que repetir el alta anterior devuelva su expediente aun después del cierre. Mantener IdentityDbContext y ambos historiales en la única base física por entorno.

Serializar por solicitante el alta, la confirmación y el cierre mediante transacciones SQL locales. Reevaluar ocupación, estado, revisión y evidencia dentro de la transacción (CT-09). La creación del expediente, su reserva y la transición inicial se confirman juntas. La misma clave para la misma operación reutiliza el expediente anterior. Una reutilización con otros datos se rechaza. Una clave nueva sobre la misma acta obtiene un conflicto de negocio mientras esté activa. Verificar carreras con conexiones separadas e inspeccionar el estado confirmado (RNF-06).

La reserva vence a los 15 minutos en UTC. El receptor interno cierra automáticamente al procesar un hecho definitivo de ausencia de pago emitido desde el vencimiento y vinculado con el expediente y su orden si existe. El paso del tiempo, el silencio y un resultado incierto conservan el cupo. El cierre y la liberación quedan en una misma transacción y repetir el hecho no libera una ocupación nueva. La publicación durable y la devolución completada se prueban mediante contratos internos ficticios de liberación. La autorización o anulación de una devolución sin cobro conserva el cupo.

### Contrato con pagos y plazo

| Frontera | Datos y guardas |
| --- | --- |
| M03 → M04, CT-12 | Identificador del expediente, importe histórico, PEN, concepto, clave idempotente y correlación. M04 creará la orden del SAT simulado en un cambio posterior. |
| M04 → M03, CT-13/14 | Hecho verificado asociado a expediente y orden, referencia de transacción, resultado, importe, moneda, instante confirmado UTC y correlación. M04 acredita la autenticidad. |
| M03, CT-09 | Verifica asociación y revisión. Una confirmación válida desde SOL-PENDIENTE-PAGO produce SOL-PAGADA y fija inicio y vencimiento a 48 horas consecutivas una sola vez. El reintento idéntico no tiene un segundo efecto. |

Los resultados pendientes, inciertos o fallidos dejan el expediente sin habilitación para atención y sin inicio de plazo. Si se acredita un pago tardío, conservar su evidencia y correlación de forma idempotente para conciliación excepcional. Mantener el estado y el cupo que correspondían antes del hecho, sin reapertura ni inicio de plazo automáticos. La subsanación y el vencimiento no reinician el plazo ni cancelan el trámite. La confirmación, la ausencia suficiente de pago, la publicación y la devolución se verifican con hechos ficticios internos.

La cotización para crear una orden exige reserva vigente sin orden asociada ni incertidumbre. La asociación vuelve a comprobar esas guardas y la revisión dentro de la transacción SQL. Si prevalece la incertidumbre, se conserva el intento para conciliación aunque aún no se conozca su referencia. La asociación que sí se confirmó admite el reintento idéntico mediante su hecho registrado.

### Auditoría y fallos

Registrar operación, actor interno, referencia interna permitida, correlación, instante UTC y resultado efectivo en altas, consultas, denegaciones, conflictos y transiciones. Omitir DNI, titular, credenciales y evidencia sensible de pago. Conservar la política vigente de seguridad ante fallo de auditoría, incluida la observabilidad correlacionada y la validez de la denegación. Una transacción rechazada o revertida nunca se registra como exitosa.

## Risks / Trade-offs

| Pendiente | Guarda vigente mientras se resuelve |
| --- | --- |
| Conciliación operativa y proveedor SAT | La futura integración deberá definir cómo acredita la ausencia de pago y cómo resuelve excepciones. En este incremento se usan hechos ficticios explícitos y se retiene el cupo ante evidencia insuficiente. |
| Catálogo consolidado | Se usa el criterio de catálogo visible al confirmar la solicitud. Los originales y la aptitud quedan fuera de ese control de alta. |

La migración de AuditoriaDbContext amplía el identificador de ciudadano y agrega metadatos V2, ocupaciones e historial de hechos. Los expedientes anteriores conservan datos y acceso mediante su vínculo verificado. Los expedientes V2 usan el identificador interno de cuenta. La reversión queda bloqueada cuando eliminaría solicitudes nuevas.
