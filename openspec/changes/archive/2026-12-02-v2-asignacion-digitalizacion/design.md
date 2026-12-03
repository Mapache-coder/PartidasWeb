# Diseño

## Context

El estado pagado ordinario y los instantes UTC pertenecen a M03. El resultado autorizado de M04 distingue pago confirmado, incertidumbre y conciliación excepcional. M02 ya conserva versiones privadas, su verificación y aptitud. El catálogo ficticio vigente contiene 134 actas y 100 PDF.

## Goals / Non-Goals

Enrutar, asignar, revisar documentos y preparar una versión para firma. Quedan fuera OCR, firma, publicación, entrega, devoluciones y envío de avisos. Los hitos de alerta se conservan como datos de seguimiento.

## Decisions

- **Enrutamiento.** Consumir CT-09/14 para aceptar solo una solicitud con pago ordinario confirmado y plazo inicial persistido. Obtener por CT-06 el estado del acta y la versión vigente. Enviar a SOL-PREPARACION si el original recuperable está verificado y apto. Enviar a atención manual actas físicas y digitalizadas no aptas o sin verificación suficiente. Una pérdida de acceso, revisión obsoleta o fallo de integridad impide preparar la entrega.
- **Cola y despacho.** Persistir etapa, estado, asignado si existe, historial y revisión. Despachar tras confirmar el pago y revisar cada 60 segundos. Ordenar por fecha límite original ascendente. Elegir a quien tenga menos expedientes asignados sin preparación finalizada, mayor tiempo sin asignación y, finalmente, menor identificador interno en orden ordinal. Si no hay candidato, la tarea permanece en cola.
- **Concurrencia.** Usar una transacción SQL para reclamar la tarea y reevaluar carga, candidato y revisión, con restricción única de asignación activa por solicitud y etapa. Serializar la selección sobre el conjunto de candidatos correspondiente para que despachos concurrentes vean las cargas confirmadas. Registrar historial y permitir reintentos sin duplicar tareas. Proponer una migración incremental en AuditoriaDbContext preservando ambas historias en la misma base.
- **Acceso y documentos.** Aplicar sesión institucional, concesión y asignación vigente en listado, detalle, recuperación, carga y revisión. Exigir antifalsificación en mutaciones y comprobar la revisión. Usar CT-07/26 y el almacenamiento privado vigente. Valorar aptitud con los criterios autorizados de M02 y versionar sin sobrescribir. Si se guarda el archivo y falla SQL, mantenerlo fuera de las referencias activas para conciliación controlada.
- **Preparación.** Fijar identificador de expediente, acta y versión de original con hash y referencia privada recuperable. Conservar una nueva versión si cambia el insumo y verificar elegibilidad al prepararla. Entregar esos datos al futuro M05 mediante la frontera CT-17. La preparación por sí sola no genera una emisión.
- **Revalidación.** Serializar la recuperación con el despacho y la preparación. La transacción SQL mantiene la lectura de la versión exacta mientras se verifican su vigencia, aptitud y SHA-256 de los bytes. El resultado entrega las revisiones observadas para que el consumidor vuelva a comprobarlas al firmar. Una referencia inválida queda bloqueada y el expediente regresa a cola. El historial registra la versión invalidada y la causa. El pago, el cupo y el plazo no cambian.
- **Plazo y auditoría.** Reutilizar la fecha límite de 48 horas desde el pago confirmado y proyectar hitos de 24 y 36 horas sin reiniciarlos al reasignar, observar o digitalizar. El vencimiento no cancela el expediente. Auditar acciones y resultados con actor, instante UTC, correlación y referencias mínimas.

## Operación aprobada

- La disponibilidad es persistente y requiere una cuenta habilitada, el rol OperadorMesaPartes y la concesión AtenderExpediente. El trabajador declara disponibilidad en su bandeja. Cambiarla afecta las asignaciones futuras.
- Reasignar un expediente ya asignado requiere rol Administrador, concesión ReasignarExpediente, revisión vigente, destino habilitado y disponible y un motivo obligatorio. La reasignación conserva estado documental, historial y plazo.
- AtenderExpediente habilita la revisión únicamente sobre el expediente asignado. Confirmar aptitud exige dejar constancia de que el PDF es legible, completo y corresponde al acta. La validación previa comprueba extensión, cabecera, fin, referencia interna y límite configurable en AtencionDigital:MaxPdfBytes. El valor inicial es 10 MiB y el máximo técnico en MVC es 25 MiB.
- El pago ordinario queda confirmado antes del despacho. Si un fallo impide el despacho inmediato, la revisión periódica recupera tanto expedientes pagados aún sin tarea como la cola persistida. Se conserva la evidencia original y el plazo.
