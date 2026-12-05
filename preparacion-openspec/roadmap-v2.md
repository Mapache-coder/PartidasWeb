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
| 13 | [`v2-mejoras-certificacion-pdf`](../openspec/changes/archive/2026-12-03-v2-mejoras-certificacion-pdf/) | Archivado. Composición, escala física y vista previa privada del PDF. La impresión física a doble cara queda para las pruebas integrales. |
| 14 | [`v2-mejoras-pagos-virtuales`](../openspec/changes/archive/2026-12-03-v2-mejoras-pagos-virtuales/) | Archivado. Pago y devolución virtuales simulados, constancias privadas y motivos controlados. |
| 15 | [`v2-cierre-funcional`](../openspec/changes/archive/2026-12-03-v2-cierre-funcional/) | Archivado. Sesiones, perfil, cambios seguros de credenciales e imposibilidad definitiva de emisión. |
| 16 | [`v2-interfaz-visual`](../openspec/changes/archive/2026-12-04-v2-interfaz-visual/tasks.md) | Archivado con 18 tareas y seis deltas consolidados. Temas, navegación por permisos, portal ciudadano y municipal, panel, comunicaciones y carga automática. |
| 17 | [`v2-asistente-inteligente`](../openspec/changes/archive/2026-12-04-v2-asistente-inteligente/tasks.md#cierre-del-cambio) | Archivado. Asistente con clasificación local y refinamientos del portal. Verify aprobado, 6/6 tareas y tres deltas consolidados. |
| 18 | [`v2-pruebas-integrales`](../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/tasks.md) | Completado y archivado. Verify aprobado, 12/12 tareas, 140/140 pruebas y 20/20 combinaciones manuales de Narrador. Las limitaciones se conservan en el [informe técnico](v2-pruebas-integrales-verificacion/informe.md). |
| 19 | `v2-despliegue-azure` | Pendiente. Alcance aprobado para una demo inicial desde Visual Studio en Azure for Students. |

El [backlog aprobado](backlog-pruebas-manuales.md) detalla alcance y decisiones por ratificar. La implementación vigente se consulta en las [especificaciones consolidadas](../openspec/specs/) y el [historial de cambios](../openspec/changes/archive/). La aprobación de planificación queda pendiente de implementación y verificación. En esta etapa se mantienen .NET 9, EF Core 9, el monolito modular MVC de ocho módulos, ambos DbContext y una base física por entorno.

La demostración reutiliza el [catálogo inicial](../analisis-de-sistema/19-datos-de-prueba.md#2-perfiles-de-datos-de-prueba). El perfil de 1.000 actas se reserva para capacidad. Las políticas de [caché local](../arquitectura/enfoque-arquitectonico.md#caché-en-el-proceso) y [proveedores](../arquitectura/integraciones-externas.md#9-evolución-de-proveedores) orientan el diseño de los incrementos pendientes.

## Mantenimiento correctivo

El cambio [`v2-correccion-regresiones`](../openspec/changes/archive/2026-12-03-v2-correccion-regresiones/tasks.md) se archivó como mantenimiento correctivo fuera de los 19 incrementos. Recuperó la cobertura de persistencia, seguridad y comunicaciones y corrigió el guardado del historial de participantes y el rechazo de altas duplicadas. Pasaron las 14 pruebas dirigidas y las 124 pruebas originales, con 0 fallos y 0 omisiones. El TRX integral se conserva fuera del repositorio en la ruta registrada en el cambio.

[`v2-correcciones-ronda2`](../openspec/changes/archive/2026-12-04-v2-correcciones-ronda2/tasks.md) quedó archivado como mantenimiento correctivo previo al incremento 16. La ronda manual confirmó «Cargar más» y el incremento 16 verificó también la carga automática. La verificación manual del último acceso a la consulta por DNI y el aviso de validación se trasladaron a `v2-pruebas-integrales`. El procedimiento para actas históricas sin DNI queda pendiente. Se mantienen los 19 incrementos.
