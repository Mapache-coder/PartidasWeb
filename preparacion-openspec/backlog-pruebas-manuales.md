# Backlog de mejoras de MiPartida Digital V2

Alcances aprobados durante las pruebas manuales y la planificación. Su implementación sigue el [roadmap de 19 incrementos](roadmap-v2.md).

## Catálogo registral y privacidad

- Las nuevas solicitudes se inician exclusivamente por tipo, DNI y año del hecho con una sesión ciudadana completa. «Búsqueda avanzada» conserva la consulta pública neutral por tipo, número y un año del hecho o de inscripción. Permanecen las búsquedas institucionales autorizadas. El procedimiento ciudadano para actas históricas sin DNI queda pendiente. [Propuesta correctiva archivada](../openspec/changes/archive/2026-12-04-v2-correcciones-ronda2/proposal.md)
- Paginar el catálogo autorizado en SQL Server en lotes de 25, con «Cargar más» accesible. Filtrar por tipo, original digital vigente y estado registral habilitado o suspendido, con independencia del expediente. [Diseño correctivo](../openspec/changes/archive/2026-12-04-v2-correcciones-ronda2/design.md)
- Permitir solicitudes propias y de terceros con controles. Diferenciar titular y solicitante. Mostrar los nombres autorizados en «Mis trámites».
- Conservar nombres históricos y admitir actas históricas sin DNI. Permitir dos contrayentes por matrimonio con nombres y DNI cuando existan, buscar por cualquiera y distinguir varias coincidencias.
- Registrar solicitante y fechas de solicitud, pago, emisión y descargas autorizadas, reutilizando los hechos y la auditoría vigentes.
- Exigir capacidad explícita para incorporar actas existentes, corregir metadatos con auditoría, suspender nuevas solicitudes por errores graves y rehabilitar el acta. Conservar historial, solicitudes existentes y emisiones.
- Importar Excel (.xlsx) y CSV con validación previa, confirmación y reporte. Omitir duplicados sin sobrescribir registros. Revisar la aptitud de PDF incorporados.
- Reutilizar el [catálogo inicial](../analisis-de-sistema/19-datos-de-prueba.md#2-perfiles-de-datos-de-prueba) y reservar el perfil de 1.000 actas para capacidad. La inscripción de hechos civiles y la rectificación legal quedan fuera del alcance.

## Solicitudes y atención

- Mantener un máximo de tres solicitudes activas, una partida y copia por solicitud, tarifa única de S/ 13.40 PEN y reserva de 15 minutos.
- Permitir cancelación manual únicamente con ausencia de pago confirmada. Archivar visualmente solicitudes cerradas sin pago tras 24 horas y entregas tras 90 días, conservando historia, registros y descarga autorizada.
- Mostrar cupos, titulares autorizados, estado y horas restantes. Mantener 48 horas consecutivas desde el pago, subsanación interna sin reinicio y cola con aviso al administrador si no hay trabajador disponible.

## Certificación y PDF

- Emitir nuevas copias con el original primero y la constancia de firma simulada con QR al final. Para un original de una página, usar el anverso para el original y el reverso para la constancia.
- Mantener la leyenda sin valor oficial, calcular SHA-256 del PDF final y conservar intactas las emisiones anteriores.

## v2-mejoras-pagos-virtuales

- Sustituir el pago presencial para nuevas solicitudes por una pasarela con botón de pago simulado y confirmación automática desde el servidor mediante el SAT simulado. Reutilizar sus contratos y preparar un adaptador para una integración institucional futura.
- Mantener al administrador como autorizador y al Cajero SAT como ejecutor de devoluciones virtuales. Eliminar la presentación presencial de códigos. El desistimiento después del pago no habilita una devolución.
- Conservar tarifa, reserva, plazo, historial financiero, conciliación, idempotencia, concurrencia y auditoría.
- Conservar las constancias privadas y el catálogo de motivos ratificados. Consultar el [diseño archivado de pagos virtuales](../openspec/changes/archive/2026-12-03-v2-mejoras-pagos-virtuales/design.md#decisiones-ratificadas).

## Seguridad, interfaz y asistente

- Conservar los controles de capacidad, propiedad y asignación vigente. Revisar los límites de inactividad y el tratamiento de consultas automáticas antes del diseño de la interfaz.
- Diseñar tema claro verde petróleo y blanco y tema oscuro con morado principal. Conservar la preferencia del usuario y adaptar la interfaz a computadoras, tabletas y celulares.
- Ofrecer vista previa privada de PDF y página de errores sin información sensible. Mostrar fechas en horario peruano y persistir en UTC.
- Comenzar con preguntas frecuentes institucionales. Cualquier proveedor o modelo de IA requiere evaluación posterior.

### Mejoras visuales de la segunda ronda

- Rediseño institucional adaptable y accesible, con modo oscuro, navegación y formularios consistentes.
- Menús según rol y permisos efectivos, con las opciones públicas innecesarias del personal municipal ocultas.
- Carga automática al desplazarse sobre la paginación existente, con los mismos filtros y «Cargar más». Ambas alternativas quedaron verificadas en el incremento 16.
- Diseño de notificaciones y etiquetas dinámicas de nacimiento, matrimonio y fallecimiento.
- Identificadores de expediente legibles sin cambiar claves internas.
- Tablas administrativas y bandejas con información pertinente, filtros y acciones explícitas.
- Mejor presentación de las constancias de pago y devolución, y correos con diseño institucional y enlaces seguros al portal.
- Mejor presentación de cupos, estados, plazos y trámites históricos.

El [incremento archivado `v2-interfaz-visual`](../openspec/changes/archive/2026-12-04-v2-interfaz-visual/tasks.md#cierre-del-cambio) incorporó estas mejoras en seis fases. Su [diseño](../openspec/changes/archive/2026-12-04-v2-interfaz-visual/design.md) documenta las pantallas, los permisos y los criterios de accesibilidad. El [diseño archivado de la segunda ronda](../openspec/changes/archive/2026-12-04-v2-correcciones-ronda2/design.md) registra la evidencia manual y los cambios funcionales previos. El procedimiento ciudadano para actas históricas sin DNI sigue pendiente de decisión funcional.

## Pruebas y despliegue

- En `v2-pruebas-integrales`, evaluar la accesibilidad integral frente al objetivo WCAG 2.2 AA, con un recorrido con lector de pantalla interactivo, y verificar el alta efectiva de personal municipal con datos ficticios.
- El usuario confirmó manualmente el decremento del contador al leer notificaciones y el flujo completo de solicitud, pago, firma y entrega durante Verify del incremento 17. [Evidencia manual archivada](../openspec/changes/archive/2026-12-04-v2-asistente-inteligente/tasks.md#evidencia-manual-comunicada-por-el-usuario)
- En `v2-pruebas-integrales`, comprobar manualmente «Consultar partida» desde el ingreso anónimo hasta la precarga después del acceso ciudadano y la búsqueda con el año del hecho. Intentar reproducir también el aviso de validación manual cuya causa sigue abierta. [Pendientes del cierre](../openspec/changes/archive/2026-12-04-v2-correcciones-ronda2/tasks.md#pendientes-de-pruebas-integrales)
- Verificar recorridos integrales en un entorno separado y publicar inicialmente desde Visual Studio en Azure App Service mediante Azure for Students, con Azure SQL y PDF privados en Blob Storage.
- Usar Mailpit solo en desarrollo local y correo real autorizado en Azure. Confirmar proveedor de correo y compatibilidad de una versión de .NET con soporte antes del despliegue público.

## Revisión funcional previa al diseño

La [auditoría funcional](revision-funcional-y-segunda-ronda.md) fundamenta el [incremento 15 archivado](../openspec/changes/archive/2026-12-03-v2-cierre-funcional/proposal.md).

| Funcionalidad | Estado | Comprobación pendiente |
| --- | --- | --- |
| Perfil ciudadano y cambio de contraseña | Ausente en la auditoría | Completar las funciones que falten en el cierre funcional, reutilizando Identity y conservando la recuperación vigente. |
| Cambio seguro de correo | Ausente en la auditoría | Incorporar confirmación de nuevo correo en 30 minutos y revocación tras el cambio efectivo. |
| Inactividad municipal de 30 minutos | Ausente en la auditoría | Reutilizar el mecanismo persistente y comprobar el límite y las peticiones automáticas. |
| Inactividad ciudadana de 60 minutos | Implementada | `CitizenSessionStore` controla la expiración en SQL. Verificar que las consultas automáticas nuevas no registren actividad ni renueven sesión. |
| Advertencia de expiración | Implementada en el incremento 15 | Aviso pasivo a dos minutos con continuación voluntaria o cierre. Verificar presentación durante las pruebas integrales. |
| Comunicación de imposibilidad definitiva de emisión | Parcial | Incorporar decisión administrativa, aviso específico y vinculación con la devolución cuando proceda. |
| Línea de tiempo del expediente | Implementada en el incremento 16 | Verificar en recorridos integrales la cronología basada en hechos persistidos y la visibilidad del expediente propio. |
| Avisos del nuevo flujo financiero | Implementado | Conservar avisos vigentes y separar la comunicación de imposibilidad del resultado financiero. |
| Exportación CSV administrativa | Opcional, RF-10 diferido | Ratificar alcance, capacidad, filtros, minimización y auditoría antes de incorporarla. |
| Desacoplamiento de proveedores y almacenamiento | Implementación parcial | Verificar contratos, dependencias y cobertura al cambiar proveedor. Consultar el [inventario de adaptadores](../arquitectura/integraciones-externas.md#9-evolución-de-proveedores). |

## Decisiones técnicas por ratificar

- Catálogo. Modelo físico de participantes, control de solicitudes de terceros, plantilla de importación, límites de consultas y archivos y tratamiento de actas suspendidas con trámites activos.
- Otros incrementos. Contrato del adaptador institucional, criterios de aceptación integrales, proveedor de correo y plan de despliegue. Resolver en sus propuestas respectivas.
