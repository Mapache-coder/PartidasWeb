# Spec Delta

## MODIFIED Requirements

### Requirement: Presentar las solicitudes propias mediante tarjetas e hitos acreditados

El portal ciudadano SHALL presentar inicio, listado y seguimiento con hechos y acciones autorizados del expediente propio, preservando las reglas vigentes de cupos, propiedad, archivo visual, descarga y plazo (RF-03, RF-07, RF-23, RF-30, PD-02, PD-03).

#### Scenario: Inicio privado y clasificación de trámites propios

- **WHEN** el ciudadano con sesión completa abre Inicio o Mis trámites
- **THEN** el inicio muestra una bienvenida, indicadores compactos de cupos disponibles, trámites activos y partidas entregadas, y accesos autorizados con iconos y descripciones
- **AND** los indicadores se calculan sobre los registros propios persistidos y los trámites activos conservan la clasificación de Mis trámites
- **AND** «Solicitar partida» destaca cuando está disponible y la actividad reciente muestra tipo, fecha de actualización en horario peruano, estado y enlace autorizado al detalle de hasta tres trámites propios
- **AND** Mis trámites presenta tarjetas con tipo, referencia estable y legible, titulares autorizados, estado, fecha, importe y acciones que correspondan
- **AND** las referencias visibles distinguen expedientes distintos y preservan los identificadores, enlaces históricos y controles de propiedad
- **AND** se conservan activas, recientes y archivadas y pueden consultarse entregadas o finalizadas según hechos vigentes, sin cambios a estados o criterios de archivo
- **AND** se muestran los cupos disponibles respecto al máximo vigente y los importes PEN en soles. La referencia completa se puede copiar desde el detalle

#### Scenario: Seguimiento con evidencia completa o incompleta

- **WHEN** el ciudadano consulta su expediente, con historial completo o parcial
- **THEN** la cronología presenta solo hitos, instantes y mensajes autorizados acreditados, con fechas en horario peruano
- **AND** el plazo restante aparece solo mientras corresponda y distingue reserva de pago de atención, sin reiniciar el plazo original ni simular progreso o fechas faltantes
- **AND** los hitos se ordenan por instante registrado y, en caso de empate, la verificación de pago precede a su confirmación. Se muestran las decisiones confirmadas de imposibilidad y los eventos de autorización de devoluciones del expediente propio. Los plazos de atención históricos se identifican como tales
- **AND** «Volver a Mis trámites» y el acceso de la cabecera llevan al listado general propio sin conservar el identificador del expediente abierto

#### Scenario: Entrega, devolución o recurso ajeno

- **WHEN** se consulta un trámite entregado, finalizado, con devolución o de otro titular de la solicitud
- **THEN** el propietario conserva las descargas y acciones aplicables al estado, sin contador de atención en finalizados
- **AND** una consulta ajena o con sesión incompleta no expone tarjetas, titulares, cronología, acciones ni documentos privados
