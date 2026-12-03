# Backlog de mejoras de MiPartida Digital V2

Alcances aprobados durante las pruebas manuales y la planificación. Su implementación sigue el [roadmap de 18 incrementos](roadmap-v2.md).

## Catálogo registral y privacidad

- Buscar con sesión ciudadana por DNI y año del hecho o, como alternativa, por número de acta y año registral. Mostrar nombres completos solo con autorización. Mantener la consulta pública sin datos personales.
- Permitir solicitudes propias y de terceros con controles. Diferenciar titular y solicitante. Mostrar los nombres autorizados en «Mis trámites».
- Conservar nombres históricos y admitir actas históricas sin DNI. Permitir dos contrayentes por matrimonio con nombres y DNI cuando existan, buscar por cualquiera y distinguir varias coincidencias.
- Registrar solicitante y fechas de solicitud, pago, emisión y descargas autorizadas, reutilizando los hechos y la auditoría vigentes.
- Exigir capacidad explícita para incorporar actas existentes, corregir metadatos con auditoría, suspender nuevas solicitudes por errores graves y rehabilitar el acta. Conservar historial, solicitudes existentes y emisiones.
- Importar Excel (.xlsx) y CSV con validación previa, confirmación y reporte. Omitir duplicados sin sobrescribir registros. Revisar la aptitud de PDF incorporados.
- Conservar el catálogo ficticio de 134 actas y 100 PDF y mantener el objetivo de 1.000 actas con 75 % digitalizadas. La inscripción de hechos civiles y la rectificación legal quedan fuera del alcance.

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

## Seguridad, interfaz y asistente

- Aplicar inactividad de 60 minutos para ciudadanía y de 30 para personal municipal. Las consultas automáticas no renuevan la sesión. Mantener controles de capacidad, propiedad y asignación vigente.
- Diseñar tema claro verde petróleo y blanco y tema oscuro con morado principal. Conservar la preferencia del usuario y adaptar la interfaz a computadoras, tabletas y celulares.
- Ofrecer vista previa privada de PDF y página de errores sin información sensible. Mostrar fechas en horario peruano y persistir en UTC.
- Comenzar con preguntas frecuentes institucionales. Cualquier proveedor o modelo de IA requiere evaluación posterior.

## Pruebas y despliegue

- Verificar recorridos integrales en un entorno separado y publicar inicialmente desde Visual Studio en Azure App Service mediante Azure for Students, con Azure SQL y PDF privados en Blob Storage.
- Usar Mailpit solo en desarrollo local y correo real autorizado en Azure. Confirmar proveedor de correo y compatibilidad de una versión de .NET con soporte antes del despliegue público.

## Decisiones técnicas por ratificar

- Catálogo. Modelo físico de participantes, control de solicitudes de terceros, plantilla de importación, límites de consultas y archivos y tratamiento de actas suspendidas con trámites activos.
- Otros incrementos. Contrato del adaptador institucional, criterios de aceptación integrales, proveedor de correo y plan de despliegue. Resolver en sus propuestas respectivas.
