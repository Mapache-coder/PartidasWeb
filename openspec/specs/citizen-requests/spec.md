# citizen-requests Specification

## Purpose
Permitir solicitar y consultar expedientes ciudadanos sobre actas existentes, garantizando cupos, trazabilidad e integración futura con SAT simulado.

## Requirements

### Requirement: Registrar una solicitud ciudadana sobre un acta existente

M03 SHALL registrar una copia por solicitud con sesión ciudadana completa, confirmación de datos y referencia a un acta indexada elegible, propia o de terceros permitidos. SHALL derivar el solicitante de la sesión, conservar el importe histórico de 13.40 PEN calculado en servidor y evitar modificaciones al catálogo (RF-03/33, RN-01 a RN-06, RN-16/20/21/24).

#### Scenario: Solicitud propia o de tercero permitido

- **WHEN** el ciudadano con sesión completa confirma los datos de un acta elegible y obtiene cupo
- **THEN** se crea un expediente propio en SOL-PENDIENTE-PAGO para una copia, con tarifa de 13.40 PEN y el identificador del acta existente
- **AND** el solicitante se identifica por separado del titular y el alta no crea ni modifica actas

#### Scenario: Acta no elegible

- **WHEN** el acta no existe en el catálogo, no está indexada o está restringida para ese acceso
- **THEN** se rechaza el alta sin crear expediente, reserva ni orden de pago

#### Scenario: Reintento de la misma confirmación

- **WHEN** el ciudadano repite el alta con la misma clave idempotente y los mismos datos
- **THEN** obtiene el expediente ya registrado sin ocupar otro cupo

#### Scenario: Selección de un acta suspendida o de tercero no autorizado

- **WHEN** el ciudadano confirma una selección previa que dejó de ser elegible o intenta solicitar una partida de tercero fuera del ámbito autorizado
- **THEN** el servidor revalida el acceso y la versión al registrar y rechaza la operación sin ocupar cupo ni crear un expediente o una orden
- **AND** la suspensión no cambia el historial, el plazo ni los documentos emitidos de expedientes existentes

#### Scenario: Confirmar datos registrales y tarifa

- **WHEN** el ciudadano con sesión completa selecciona una coincidencia elegible obtenida por tipo, DNI y año del hecho
- **THEN** antes del alta ve tipo, número, año del hecho, año de inscripción, tarifa y nombres autorizados, incluidos ambos contrayentes cuando corresponda
- **AND** el servidor vincula la selección a la cuenta, sesión y acta y revalida las condiciones al confirmar

#### Scenario: Intento sin selección autorizada

- **WHEN** se invoca el alta por número y año registral, por una ruta histórica, con un identificador sin selección válida o con una selección ajena u obsoleta
- **THEN** se rechaza de forma segura sin crear expediente, ocupar cupo ni emitir orden de pago

### Requirement: Reservar y liberar cupos de forma atómica

M03 SHALL limitar a tres los cupos activos totales por ciudadano mediante restricciones SQL, reservando por 15 minutos con retención ante incertidumbre. SHALL impedir en SQL dos solicitudes activas del mismo ciudadano sobre la misma acta y liberar de forma idempotente al cierre definitivo sin pago, publicación durable o devolución cobrada (PD-02, RN-04/14/27).

#### Scenario: Cuarto cupo y altas concurrentes

- **WHEN** se confirma un alta con tres cupos ocupados o dos altas diferentes compiten por el último cupo
- **THEN** se rechazan las altas que excederían el límite
- **AND** cada rechazo deja el estado persistido sin expediente ni reserva parcial

#### Scenario: Duplicidad activa y nueva solicitud después del cierre

- **WHEN** el mismo ciudadano usa claves distintas para solicitar la misma acta, incluso en operaciones concurrentes
- **THEN** solo una solicitud puede quedar activa y las demás reciben un conflicto de negocio
- **AND** después del cierre definitivo puede registrar otra solicitud con una clave nueva si tiene cupo
- **AND** un reintento con la clave y los datos originales devuelve el expediente anterior sin reactivarlo

#### Scenario: Cierre definitivo sin pago

- **WHEN** el proceso automático revisa una reserva vencida con evidencia suficiente de ausencia definitiva de pago
- **THEN** la transición a SOL-CERRADA-SIN-PAGO y la liberación ocurren juntas una sola vez

#### Scenario: Vencimiento con pago incierto

- **WHEN** vence la reserva y falta evidencia suficiente de ausencia de pago o el pago sigue incierto
- **THEN** el cupo se mantiene y la solicitud queda pendiente de conciliación sin avanzar a atención

#### Scenario: Hechos de liberación de otros módulos

- **WHEN** el contrato interno recibe el hecho autorizado de publicación durable de M05 o el hecho autorizado de devolución completada
- **THEN** libera el cupo ocupado una sola vez con la transición autorizada
- **AND** una mera autorización o anulación de devolución sin cobro conserva el cupo
- **AND** la generación del PDF, la aprobación simulada y la primera descarga son hechos distintos de la publicación y no liberan el cupo

#### Scenario: Devolución excepcional de un expediente cerrado

- **WHEN** M04 completa una devolución autorizada de cobro tardío sobre un expediente cerrado
- **THEN** M03 registra el hecho correlacionado sin cambiar el estado terminal, el plazo ni la orden vigente
- **AND** conserva un cupo previamente liberado en ese estado y, si todavía hay un cupo ocupado, lo libera una sola vez dentro de la transacción de devolución

#### Scenario: Devolución excepcional con otro pago ordinario en trámite

- **WHEN** se completa la devolución de un cobro tardío distinto del pago ordinario que mantiene activo el trámite
- **THEN** conserva el cupo del trámite activo y registra el resultado financiero aparte sin reiniciar el plazo

#### Scenario: Cierre tras varias devoluciones excepcionales

- **WHEN** M04 completa una devolución de un expediente con varios cobros tardíos acreditados
- **THEN** M03 conserva el cupo mientras quede un cobro sin resolver y lo libera una sola vez al completar el cierre definitivo permitido
- **AND** conserva los hechos financieros y cualquier estado terminal previo

#### Scenario: Cancelación manual del propietario sin pago definitivo

- **WHEN** el solicitante con sesión completa confirma una cancelación sobre su expediente y M04 acredita ausencia definitiva de pago
- **THEN** se confirma una sola transición a SOL-CERRADA-SIN-PAGO y se libera una sola vez el cupo ocupado dentro de la misma transacción
- **AND** los reintentos recuperan el resultado original y se conservan la orden, el historial y la auditoría

#### Scenario: Cancelación ajena, pagada o incierta

- **WHEN** se intenta cancelar un expediente ajeno, con pago acreditado o sin evidencia suficiente de ausencia de pago
- **THEN** el servidor deniega el cierre, conserva cupo y registros y deja las operaciones inciertas sujetas a conciliación
- **AND** el desistimiento tras pago no da lugar a una devolución

### Requirement: Restringir el seguimiento de solicitudes a su propietario

El seguimiento ciudadano SHALL aplicar sesión completa y control de propiedad en listado, detalle y accesos directos, incluidos expedientes solicitados para terceros (PD-01/05, RF-11/33, RN-16/17).

#### Scenario: Seguimiento propio

- **WHEN** un ciudadano con sesión completa consulta sus solicitudes
- **THEN** obtiene solo los expedientes en los que consta como solicitante con estado, historial y plazo disponibles

#### Scenario: Sesión incompleta o expediente ajeno

- **WHEN** una sesión incompleta o revocada intenta consultar expedientes o el ciudadano accede directamente a un expediente ajeno
- **THEN** el servidor deniega el acceso sin exponer información del expediente

#### Scenario: Titulares visibles con autorización vigente

- **WHEN** el solicitante autorizado abre un trámite propio con autorización vigente para consultar los titulares
- **THEN** el seguimiento muestra los nombres históricos completos permitidos e identifica al solicitante por separado
- **AND** si la autorización sobre los titulares no está vigente, el trámite continúa visible para su propietario sin esos datos

#### Scenario: Mostrar activas, recientes y archivadas

- **WHEN** el solicitante consulta sus trámites en un instante UTC determinado
- **THEN** la vista distingue las activas y recientes de las cerradas sin pago hace al menos 24 horas y las entregadas hace al menos 90 días
- **AND** los umbrales se calculan desde los hechos de cierre definitivo y publicación durable y se conservan historial, avisos y descargas autorizadas en todos los grupos

#### Scenario: Expediente sin fecha fiable u obligación financiera pendiente

- **WHEN** falta evidencia fiable de cierre o publicación en un expediente heredado, o siguen pendientes cupos u obligaciones financieras
- **THEN** el expediente permanece en una vista vigente sin inferir fechas de cierre a partir de la migración o de cambios posteriores
- **AND** una conciliación tardía puede devolver la visibilidad vigente sin reabrir el estado terminal ni recrear cupos

#### Scenario: Cupos, titulares y plazos del propietario

- **WHEN** el ciudadano con sesión completa consulta su seguimiento
- **THEN** se muestran los cupos disponibles a partir de las ocupaciones persistidas, el estado y los nombres autorizados, incluidos ambos contrayentes cuando corresponda
- **AND** se distingue la reserva para pago del tiempo restante del plazo original de 48 horas desde el pago confirmado, con persistencia UTC y presentación en horario peruano

#### Scenario: Consultas automáticas del estado de pago

- **WHEN** el navegador consulta automáticamente el estado del pago virtual
- **THEN** se valida sesión completa y propiedad en cada consulta y se devuelve solo el estado persistido autorizado
- **AND** la consulta no registra actividad ni amplía ni renueva la vigencia de la sesión y cesa al perder autorización

#### Scenario: Ocultar el contador cuando ya no se espera emisión

- **WHEN** el propietario consulta una solicitud entregada, declarada no viable, en devolución o devuelta
- **THEN** el seguimiento omite el tiempo restante de emisión y conserva las fechas y hechos históricos sin alterar plazos ni indicadores

### Requirement: Validar transiciones y definir el contrato de pago confirmado

M03 SHALL aceptar solo hechos autorizados con revisión vigente. M04 SHALL acreditar el hecho de pago simulado. El contrato SHALL correlacionar expediente, orden, importe, moneda y confirmación verificable. SHALL fijar 48 horas consecutivas desde la confirmación válida una sola vez, sin ejecutar pagos (PD-03, RF-04/23/32, RN-06/08/24 a RN-26).

#### Scenario: Estado arbitrario o revisión obsoleta

- **WHEN** el navegador intenta imponer un estado o se recibe una transición con revisión obsoleta
- **THEN** el servidor rechaza el cambio sin alterar el estado, cupo ni plazo

#### Scenario: Asociación de orden protegida ante incertidumbre o pago

- **WHEN** se pide una cotización para crear una orden o se intenta asociar una referencia nueva, incluso en carrera con un hecho de incertidumbre
- **THEN** solo se admite sobre una reserva vigente sin orden, sin pago incierto ni conciliación excepcional y, para la asociación, con revisión vigente comprobada bajo el mismo bloqueo SQL
- **AND** un intento rechazado conserva orden, evidencia y cupo, y el reintento idéntico de la asociación devuelve su resultado original sin sustituir una orden pagada

#### Scenario: Desvincular una orden definitivamente anulada

- **WHEN** M04 acredita bajo la transacción compartida que la orden vinculada no fue pagada y se anula definitivamente con la reserva vigente
- **THEN** M03 permite asociar una nueva orden sin modificar el vencimiento de la reserva y M04 conserva el historial de la anterior

#### Scenario: Confirmación válida y repetición

- **WHEN** M04 acredita una confirmación dentro del flujo ordinario de una reserva vigente para una orden asociada, con importe y moneda válidos y expediente en SOL-PENDIENTE-PAGO
- **THEN** M03 pasa a SOL-PAGADA y fijar el vencimiento a 48 horas consecutivas desde el instante UTC confirmado
- **AND** una confirmación repetida, una subsanación o un vencimiento posterior conservan los instantes originales

#### Scenario: Confirmación no acreditada o tardía

- **WHEN** el pago permanece pendiente, fallido o incierto, la evidencia es inválida o se acredita una confirmación tardía incluso tras el cierre
- **THEN** no se habilita atención ni se inicia el plazo
- **AND** la evidencia auténtica tardía se conserva para conciliación excepcional sin reapertura ni reapropiación automática de un cupo

#### Scenario: Carrera entre confirmación y cierre

- **WHEN** el cierre de una reserva compite en SQL con una confirmación de pago
- **THEN** se reevalúan el estado y la evidencia dentro de la transacción sin confirmar simultáneamente el pago ordinario y el cierre sin pago
- **AND** el cierre ya confirmado deriva la confirmación posterior a conciliación excepcional y conserva su evidencia

#### Scenario: Conservación de evidencia de orden histórica

- **WHEN** M04 acredita bajo la transacción compartida un cobro tardío de una orden histórica
- **THEN** M03 conserva el hecho por referencia y marca la conciliación excepcional sin sustituir la orden vigente ni cambiar estado, cupo o plazo

#### Scenario: Acreditación de un nuevo pago virtual

- **WHEN** M04 entrega evidencia acreditada del SAT simulado para un pago virtual ordinario
- **THEN** M03 aplica las mismas guardas de orden, reserva de 15 minutos, una copia, máximo de tres solicitudes activas, estado y cupo
- **AND** conserva la atomicidad del hecho y el plazo único de 48 horas desde la acreditación válida, y mantiene la compatibilidad con órdenes históricas

### Requirement: Auditar operaciones de solicitudes ciudadanas

M03 SHALL auditar altas, consultas, denegaciones, conflictos y transiciones con resultado, actor interno, referencia segura, fecha UTC y correlación, conforme a la política vigente (RF-13, RN-40, RNF-10, DEC-13).

#### Scenario: Resultado efectivo y datos mínimos

- **WHEN** una operación se confirma o se rechaza, incluso antes de la acción MVC
- **THEN** la auditoría refleja su resultado efectivo y omite datos innecesarios del titular, DNI, secretos y evidencia sensible de pago

#### Scenario: Fallo de auditoría

- **WHEN** falla la escritura de auditoría
- **THEN** el fallo queda observable con correlación y datos mínimos, se mantiene la decisión de acceso y el fallo no convierte un rechazo o una escritura no confirmada en éxito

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
