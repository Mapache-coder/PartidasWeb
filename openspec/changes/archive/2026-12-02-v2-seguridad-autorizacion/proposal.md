# Propuesta — Seguridad y autorización V2

## Why

El portal heredado protege el catálogo con una política ciudadana y la consulta pública presenta el estado de OCR como validez de firma. Antes de exponer la demostración, el servidor debe comprobar permisos sobre cada recurso sensible, limitar los datos públicos y dejar evidencia del resultado real.

## What Changes

- **RF-12**. Separar las capacidades de ciudadano, trabajador, firmante y administrador. Exigir permiso explícito de mantenimiento para alta y edición de actas y comprobar propiedad o asignación en las operaciones privadas. Aplicar el control al acceso directo a las acciones MVC, independientemente de la navegación Razor.
- **BREAKING — RF-27**. Retirar la validación pública basada en expediente u OCR. Mientras no exista una fuente confiable de emisiones, responder «No hay una emisión verificable para esta consulta.» La respuesta pública omite datos del titular, datos internos y enlaces privados.
- **RF-13**. Auditar resultados efectivos de accesos protegidos, mutaciones del catálogo y consulta pública de verificación, incluidas las denegaciones previas a una acción MVC. Correlacionar eventos y minimizar los datos registrados.
- Contener la ruta ciudadana heredada que mezcla solicitud y alta registral. La solicitud puede continuar si el recorrido disponible conserva las guardas sin crear ni modificar el catálogo. Si ambas escrituras son inseparables, informar indisponibilidad de la operación y conservar el estado. El flujo V2 completo de solicitud queda en su propio cambio.

| Requisito | Reglas y trazabilidad | Cualidad y decisión | Aceptación de referencia |
| --- | --- | --- | --- |
| RF-12 | RN-02, RN-16, RN-19, RN-34, RN-43. HU-08, HU-17. CU-01, CU-06, CU-09. | RNF-02, RNF-12. DEC-09. | CP-12, SEG-11, PER-21/22 y permisos por recurso. |
| RF-27 | RN-34. HU-27. CU-14. | RNF-02, RNF-07. DEC-03, DEC-09. | CP-27, UI-03, VAL-16. |
| RF-13 | RN-40. HU-08. CU-06. | RNF-02, RNF-10. DEC-13. | CP-13, matriz AUD/EVT. |

RF-02/PER-01 delimitan la minimización si una consulta de existencia ya está expuesta. Los criterios registrales y las restricciones de terceros pendientes de PD-06 se resolverán en la evolución del catálogo.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `registro-civil-mvc-flows` — Autorización por capacidad y recurso, protección del catálogo y respuesta pública de verificación limitada a evidencia de emisión.
- `registro-civil-persistence` — Auditoría de los resultados de autorización y consulta relacionados con el cambio.

## Impact

La implementación futura afecta la composición de políticas, los controladores de Registro Civil y Mesa de Partes, sus servicios y modelos de respuesta, la presentación de errores y el filtro de auditoría. Reutiliza Identity y la tabla de auditoría existente, previa comprobación de sus límites. La evidencia inicial está en `Program.cs`, `RegistroCivilController`, `MesaPartesController`, `MvcWorkflowServices` y `AuditActionFilter`.

Quedan para otros cambios la certificación y entrega completas, el generador PDF, el QR definitivo, los perfiles de autenticación por correo, la transición del catálogo y la reconciliación integral de Flatly, OCR y PDF/A. La modificación de la navegación en este cambio se limita a la semántica del acceso público de verificación. La política fina de mantenimiento registral sigue en PD-06. Se aplicará denegación por defecto sin conceder permisos por inferencia.
