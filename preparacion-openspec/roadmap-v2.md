# Roadmap de MiPartida Digital V2

| N.º | Incremento | Estado y alcance |
| --- | --- | --- |
| 1 | `v2-seguridad-autorizacion` | Archivado. Capacidad, propiedad y asignación. |
| 2 | `v2-identidad-correo` | Archivado. Identidad ciudadana y correo transaccional. |
| 3 | `v2-catalogo-registral` | Archivado. Catálogo, originales privados y consulta pública. |
| 4 | `v2-solicitudes-cupos` | Archivado. Solicitudes y reservas concurrentes. |
| 5 | `v2-pagos-sat` | Archivado. Pago simulado, conciliación y plazo. |
| 6 | `v2-asignacion-digitalizacion` | Archivado. Asignación y preparación de originales. |
| 7 | `v2-certificacion-entrega` | Archivado. Firma simulada, emisión y entrega. |
| 8 | `v2-devoluciones` | Archivado. Autorización, ejecución y conciliación por cobro. |
| 9 | `v2-comunicaciones` | Archivado. Avisos, hitos y reintentos SMTP. |
| 10 | `v2-administracion-auditoria` | Archivado. Personal municipal, indicadores y bitácora. |
| 11 | [`v2-mejoras-catalogo-registral`](../openspec/changes/archive/2026-12-03-v2-mejoras-catalogo-registral/) | Archivado. Titulares, búsquedas autenticadas, administración e importación. |
| 12 | [`v2-mejoras-solicitudes`](../openspec/changes/archive/2026-12-03-v2-mejoras-solicitudes/) | Archivado. Cupos visibles, cancelación, archivo visual y subsanación. |
| 13 | [`v2-mejoras-certificacion-pdf`](../openspec/changes/v2-mejoras-certificacion-pdf/) | Propuesto. Composición y vista previa privada del PDF. |
| 14 | `v2-mejoras-pagos-virtuales` | Alcance aprobado. Pago y devolución virtuales simulados. |
| 15 | `v2-interfaz-visual` | Alcance aprobado. Temas, vista previa, fechas y errores. |
| 16 | `v2-asistente-inteligente` | Alcance aprobado. Primera versión con preguntas frecuentes institucionales. |
| 17 | `v2-pruebas-integrales` | Pendiente. Recorridos de extremo a extremo, seguridad y compatibilidad. |
| 18 | `v2-despliegue-azure` | Alcance aprobado. Demo inicial desde Visual Studio en Azure for Students. |

El [backlog aprobado](backlog-pruebas-manuales.md) detalla alcance y decisiones por ratificar. La implementación vigente se consulta en las [especificaciones consolidadas](../openspec/specs/) y el [historial de cambios](../openspec/changes/archive/). La aprobación de planificación queda pendiente de implementación y verificación. En esta etapa se mantienen .NET 9, EF Core 9, el monolito modular MVC de ocho módulos, ambos DbContext y una base física por entorno.
