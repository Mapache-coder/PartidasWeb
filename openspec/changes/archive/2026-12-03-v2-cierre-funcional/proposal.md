## Why

La revisión funcional detectó tres brechas que afectan recorridos completos antes de `v2-interfaz-visual`. La sesión municipal aún carece del límite persistente de 30 minutos, la cuenta ciudadana carece de perfil y cambios autenticados, y «Emisión no viable» todavía no comunica una decisión administrativa definitiva. La revisión previa es la fuente principal. [Informe funcional](../../../preparacion-openspec/revision-funcional-y-segunda-ronda.md)

## What Changes

- Extender el control de sesiones vigente al perfil municipal, manteniendo los 60 minutos ciudadanos y la exclusión de consultas automáticas. Mostrar una advertencia pasiva a dos minutos del vencimiento, con continuación voluntaria o cierre.
- Completar, donde falten, consulta privada de perfil y cambio autenticado de contraseña. Proteger DNI y nombres asociados a la verificación registral.
- Incorporar cambio de correo con contraseña vigente, enlace de un solo uso por 30 minutos, verificación concurrente de unicidad, notificación al correo anterior y revocación tras confirmación.
- Completar la decisión administrativa de imposibilidad definitiva y su comunicación al propietario. Reutilizar atención, supervisión, recuperación de certificación, avisos y devolución por cobro acreditado.
- Reservar la presentación de la línea de tiempo y el diseño definitivo para `v2-interfaz-visual`. Dejar el CSV como opción posterior (RF-10). Los nuevos avisos generales de incidencias, el panel de parámetros, la caché, Azure Blob Storage, las integraciones reales y el perfil de 1.000 actas quedan fuera del incremento.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `citizen-identity` — perfil, cambio autenticado de credenciales y revocación.
- `municipal-administration` — inactividad institucional.
- `paid-request-processing` — evaluación de imposibilidad definitiva.
- `simulated-certification-delivery` — exclusión entre cierre por imposibilidad y certificación.
- `simulated-sat-refunds` — vínculo entre decisión definitiva y evaluación de devolución vigente.
- `workflow-notifications` — aviso interno y correo de imposibilidad confirmada.

## Impact

M01, M03, M04, M05, M06 y M08 reutilizan servicios persistentes, contratos y capacidades existentes. Se mantienen .NET 9, EF Core 9, dependencias, monolito MVC de ocho módulos, ambos DbContext, una base física por entorno y el catálogo de 134 actas con 100 PDF. Trazabilidad RF-05/06/12/13/15/18/19/23/24/29/31/34, CU-03/09/12 y RN-08/30/32/36/41/43.
