# Diseño

## Context

M03 registra solicitudes y el pago y plazo vigentes. M04 conserva los hechos financieros y M05 confirma publicación durable. M06 procesa avisos operativos a partir de estos hechos y reusa el transporte SMTP configurado, incluido Mailpit en desarrollo. El contrato de correo de identidad conserva sus propósitos y controles vigentes.

## Goals / Non-Goals

Ofrecer seguimiento y alertas persistentes con recuperación tras reinicios, propiedad y auditoría. Quedan fuera cambios de identidad, integraciones distribuidas y cambios al catálogo, PDF o backlog.

## Decisions

- **Eventos de negocio.** Persistir en la transacción de origen el aviso interno con la referencia estable del hecho y su destinatario. El trabajo SQL de correo se agrega únicamente para pago confirmado, documento disponible y devolución autorizada o completada. Cada decisión de denegación conserva su identidad si se reevalúa el mismo cobro. Documento disponible se registra con publicación durable. Un pago incierto o tardío en conciliación no genera aviso de pago confirmado ordinario.
- **Bandeja.** Persistir un aviso interno por hecho, destinatario y ámbito y un trabajo de correo por aviso elegible. Listado, detalle directo, contador y marcado de lectura institucional comparten el filtro de habilitación y permiso vigentes y, para responsables, de asignación vigente. El ciudadano conserva el acceso por propiedad de la solicitud. El POST exige antifalsificación. La revocación y la reasignación conservan el historial de auditoría.
- **Reloj y cierre.** Revisar al inicio y cada 60 segundos los hitos de 24 y 36 horas y el vencimiento de 48 horas, a partir del pago confirmado y el plazo UTC original. SQL serializa la revisión con el despacho de atención y las transiciones de M03. A las 24 horas se avisa al trabajador o firmante vigente. A las 36 y 48 horas se incluye al supervisor con `SupervisarPlazos`, que también recibe el aviso cuando falta responsable vigente. El marcador de hito conserva la primera expedición. Cada obligación se controla por hito, ámbito y destinatario. Reasignaciones y nuevas concesiones permiten recuperar obligaciones pendientes mientras el expediente siga elegible.
- **Correo durable.** Guardar estado, contador, próximo intento y una reserva SQL de un minuto. Confirmar la reserva antes de invocar el transporte y reconocer una reserva vencida como resultado incierto. Ejecutar SMTP fuera de la transacción de negocio. Se permiten tres intentos como máximo, con esperas de uno y cinco minutos. Un reintento de una entrega SMTP incierta puede producir una copia externa. SQL conserva un único trabajo y registra cada intento y resultado. La aceptación por SMTP no equivale a entrega en buzón.
- **Datos y auditoría.** Resolver el destinatario de correo confirmado con las reglas vigentes del canal. Usar plantillas del servidor con referencia interna mínima y sin PDF, adjuntos, DNI, tokens ni datos del titular. Auditar el resultado efectivo y la correlación sin guardar destinatario, cuerpo, secretos ni enlaces sensibles. Evitar que el correo otorgue acceso por sí mismo.
- **Persistencia.** Verificar ambas migraciones incrementales de `AuditoriaDbContext` y ambos historiales en LocalDB desechable. La migración de obligaciones preserva los avisos institucionales anteriores como historial de auditoría porque su ámbito original no quedó registrado. Los avisos ciudadanos conservan su clasificación y acceso. El transporte sigue configurado por entorno dentro del monolito.

## Configuración operativa

Conceder `SupervisarPlazos` a los administradores designados y habilitar el perfil de correo del entorno. La revisión conserva pendiente un hito que todavía carece de destinatario autorizado.
