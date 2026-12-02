# Propuesta

## Why

La especificación MVC vigente condiciona el alta del trámite a un recorrido autorizado que reutilice el acta. M03 necesita ese recorrido y una garantía persistente de cupos para que el ciudadano pueda solicitar partidas y darles seguimiento sin escribir en el catálogo.

## What Changes

- Registrar solicitudes de una copia sobre actas indexadas elegibles, propias o de terceros permitidos. Conservar por separado al solicitante y al titular. Fijar en servidor la tarifa nacional única de S/ 13.40 (PEN) y conservar el importe histórico.
- Reservar cupo por 15 minutos y limitar a tres el total por ciudadano entre reservas vigentes, reservas retenidas por incertidumbre y trámites activos. Impedir mediante restricciones persistentes las solicitudes activas simultáneas del mismo ciudadano sobre una misma acta. Admitir otra solicitud después del cierre definitivo con una clave nueva.
- Autorizar el alta y seguimiento con sesión ciudadana completa, limitar listado y detalle a los expedientes propios y auditar resultados. Validar cada transición mediante un hecho y una versión autorizados.
- Preparar el contrato M03–M04 para SAT simulado y el plazo de 48 horas consecutivas desde la confirmación verificable. Quedan fuera el procesamiento de pagos, la asignación, la digitalización, la firma, las devoluciones y la ejecución de alertas.
- Cerrar automáticamente una reserva vencida solo con evidencia suficiente de ausencia de pago. Retener el cupo ante incertidumbre y conservar la evidencia de confirmaciones tardías para conciliación excepcional, sin reapertura automática. Probar mediante hechos ficticios internos la confirmación y las tres causas de liberación (publicación durable, cierre definitivo sin pago y devolución completada).

## Capabilities

### New Capabilities

- `citizen-requests` cubre el alta ciudadana, propiedad, cupos, transiciones, auditoría y el contrato de plazo con M04.

### Modified Capabilities

- `registro-civil-mvc-flows` habilita el alta sobre un acta existente y conserva las guardas de seguimiento y entrega.
- `registro-civil-persistence` precisa el alta ciudadana en `SOL-PENDIENTE-PAGO` y la referencia a un acta existente. Conserva la vinculación registral expresa cuando corresponda.

## Impact

- M03 concentra el flujo, cupos y seguimiento MVC. Depende de M01 para la sesión completa, M02 para resolver el identificador estable y la elegibilidad del acta, M08 para auditoría y M04 para el futuro hecho verificado de pago. La implementación requiere el archivado de v2-catalogo-registral y reutiliza sus 134 actas y 100 PDF.
- Se mantienen ASP.NET Core MVC, .NET 9, EF Core 9 y una base física por entorno con los dos DbContext y sus historiales. La persistencia incremental se plantea en el diseño para una implementación posterior.
- Trazabilidad de la matriz 20 por RF-03/13/23/33, HU-02/17/21, CU-01/11 y CP-03/23/33. RF-04/32, HU-03/32, CU-02/18 y CP-04 aplican al contrato. PD-01/02/03/05/06, RNF-06/10 y DEC-13 conservan las garantías de autorización, concurrencia y auditoría.
