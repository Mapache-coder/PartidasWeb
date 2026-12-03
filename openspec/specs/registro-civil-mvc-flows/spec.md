# registro-civil-mvc-flows Specification

## Purpose

Ofrece flujos MVC accesibles y consistentes para que ciudadanos gestionen solicitudes de actas y operadores de Mesa de Partes revisen, subsanen y validen expedientes desde vistas Razor responsive.

## Requirements

### Requirement: Presentar navegación institucional responsive

La aplicación SHALL presentar una navegación común en español, adaptable y accesible, con enlaces condicionados por autenticación, capacidades y permisos (RF-12, RF-30). El acceso público de RF-27 SHALL identificarse como «Consultar emisión» y usar un lenguaje neutral sobre su resultado. La evolución visual de MiPartida Digital se rige por RF-30 y queda para su propio incremento.

#### Scenario: Visitante del portal

- **WHEN** una persona no autenticada abre el portal
- **THEN** ve Inicio, Buscar Acta y Consultar emisión, además de los accesos diferenciados para Ciudadano y Personal Municipal

#### Scenario: Ciudadano autenticado

- **WHEN** el ciudadano abre una vista protegida para la que tiene autorización
- **THEN** ve navegación hacia búsqueda, solicitudes, seguimiento, alertas y cierre de sesión en una pantalla responsive, junto con su nombre y rol

#### Scenario: Operador autenticado

- **WHEN** un trabajador, firmante o administrador abre el portal
- **THEN** ve solo enlaces institucionales de su competencia que correspondan a funciones habilitadas, junto con su nombre y rol

#### Scenario: Pantalla pequeña

- **WHEN** la ventana tiene ancho reducido
- **THEN** la navegación se agrupa en un menú accesible sin ocultar los accesos de autenticación

#### Scenario: Acceso administrativo desde navegación o ruta directa

- **WHEN** se abre un panel, informe, consulta de personal, supervisión, finanzas, comunicaciones o bitácora administrativa
- **THEN** cada acción verifica sesión institucional y su capacidad explícita, tanto para navegación como para acceso directo
- **AND** las consultas de trabajador conservan el ámbito autorizado y el panel no concede facultades de preparación, firma, cobro o ejecución de devolución

#### Scenario: Revocación del acceso a reportes administrativos

- **WHEN** se abre directamente `/MesaPartes/Reportes` o el panel tras revocar `ConsultarPanelAdministrativo` o deshabilitar la cuenta
- **THEN** ambas rutas deniegan el acceso y la navegación oculta el enlace administrativo
- **AND** cualquier reporte de trabajador queda en su ruta de asignaciones vigentes y solo agrega expedientes asignados

#### Scenario: Ciclo de vida municipal desde administración

- **WHEN** se crean, editan, deshabilitan o reactivan cuentas municipales o se solicitan enlaces de acceso
- **THEN** el servidor exige capacidad vigente, motivo y antifalsificación y los cambios de rol o permiso se comprueban en la siguiente operación protegida
- **AND** la activación y recuperación requieren un enlace de un solo uso y el portal público no puede crear cuentas municipales

### Requirement: Gestionar flujo ciudadano

La aplicación SHALL conservar los accesos ciudadanos de autenticación, búsqueda, solicitud, pago, seguimiento, subsanación y descarga según su disponibilidad y permisos. El acceso ciudadano SHALL requerir una sesión completa conforme a citizen-identity (RF-11/18/19). La solicitud SHALL respetar la separación del catálogo (RF-12, RN-16/19/34) y aplicar las guardas de citizen-requests (RF-03/33). La orden SAT y la descarga privada exigen sesión completa y propiedad (RF-04/07/32).

#### Scenario: Seleccionar perfil ciudadano

- **WHEN** una persona abre el login y selecciona Ciudadano
- **THEN** ve campos de DNI y contraseña, acceso a registro y recuperación de contraseña

#### Scenario: Buscar y solicitar acta

- **WHEN** el ciudadano con sesión completa confirma una coincidencia elegible, propia o de tercero permitido, mediante una acción autorizada con antifalsificación válida
- **THEN** puede crear un expediente propio pendiente de pago sobre el acta existente si obtiene cupo, sin mutar el catálogo

#### Scenario: Solicitud heredada acoplada al alta registral

- **WHEN** tramitar una solicitud ciudadana mediante el recorrido disponible implica registrar o editar un acta
- **THEN** la operación informa indisponibilidad sin crear un acta, modificar el catálogo ni dejar un expediente parcial

#### Scenario: Consultar trámite

- **WHEN** el ciudadano autorizado abre el seguimiento de un expediente propio
- **THEN** accede al estado y a las funciones de seguimiento, avisos y pago habilitadas sobre su expediente

#### Scenario: Descargar documento entregado

- **WHEN** el ciudadano autorizado solicita una emisión propia disponible y el servicio de entrega está habilitado
- **THEN** el acceso al documento se concede solo después de validar propiedad, disponibilidad e integridad según la capacidad simulated-certification-delivery

#### Scenario: Ver e imprimir orden SAT propia

- **WHEN** el ciudadano con sesión completa consulta la orden de su expediente
- **THEN** puede verla e imprimirla como simulación con la misma referencia

#### Scenario: Acceder a la caja SAT simulada

- **WHEN** un usuario accede a la caja o intenta confirmar un pago mediante una acción MVC directa
- **THEN** el servidor comprueba sesión institucional, concesión explícita de Cajero SAT y antifalsificación en escrituras

#### Scenario: Bandeja ciudadana de notificaciones

- **WHEN** el ciudadano con sesión completa abre alertas desde la navegación o por acceso directo
- **THEN** puede consultar avisos propios leídos y no leídos y marcar los propios mediante la acción protegida de `workflow-notifications`

### Requirement: Gestionar flujo del operador

La aplicación SHALL limitar la bandeja, revisión, duplicidad, observación y decisiones del trabajador a expedientes pagados con asignación vigente para ese trabajador y sus etapas autorizadas (RF-12, RN-16). La revisión OCR corresponde a la capacidad diferida RF-16.

#### Scenario: Seleccionar perfil institucional

- **WHEN** una persona selecciona Personal Municipal en el login
- **THEN** ve campos de usuario institucional, contraseña y un aviso de acceso restringido a personal autorizado

#### Scenario: Validar expediente pagado

- **WHEN** el trabajador autorizado abre un expediente en revisión con asignación vigente y pago confirmado
- **THEN** accede a documentos, coincidencias y acciones habilitadas según su asignación y etapa

#### Scenario: Revisar OCR

- **WHEN** RF-16 se habilita mediante un cambio posterior y existe un resultado pendiente para una asignación autorizada
- **THEN** el trabajador puede revisar campos, confianza y fuente antes de confirmar datos registrales

#### Scenario: Solicitar subsanación

- **WHEN** el trabajador autorizado, asignado al expediente y en la etapa vigente, detecta una inconsistencia corregible
- **THEN** puede registrar la observación mediante el flujo de subsanación habilitado, con plazo, cambio de estado y aviso según la capacidad aplicable

#### Scenario: Recuperar PDF de un expediente asignado

- **WHEN** el trabajador solicita un PDF privado mediante una acción MVC directa
- **THEN** el servidor comprueba permiso, asignación vigente y versión vinculada al expediente antes de recuperar el archivo

### Requirement: Enforzar autorización y errores de interfaz

La aplicación SHALL verificar en servidor la autenticación, la capacidad específica y el permiso sobre el recurso y su estado antes de cada operación protegida. La aplicación SHALL denegar por defecto y ofrecer errores sin filtrar detalles internos (RF-12, RF-13, RN-16, RN-43, SEG-11).

#### Scenario: Acceso anónimo a login

- **WHEN** una persona no autenticada solicita `/Cuenta/Login`
- **THEN** recibe el formulario de autenticación sin información sensible ni errores internos

#### Scenario: Login inválido

- **WHEN** se envían credenciales inválidas o un perfil incompatible
- **THEN** la vista muestra un mensaje genérico, conserva solo el perfil seleccionado y no revela si el usuario existe

#### Scenario: Rol insuficiente

- **WHEN** una cuenta intenta acceder directamente a una acción que excede sus permisos
- **THEN** el servidor deniega la operación sin mostrar datos ni producir efectos y registra el rechazo

#### Scenario: Recurso propio o asignado

- **WHEN** un ciudadano autorizado consulta su trámite o el perfil institucional competente accede a un recurso con la asignación y etapa exigidas
- **THEN** el servidor permite únicamente la operación autorizada sobre ese recurso

#### Scenario: Recurso ajeno o asignación sin verificar

- **WHEN** la cuenta solicita un expediente, detalle privado, subsanación o documento ajeno, o la asignación exigida es ajena, vencida o no verificable
- **THEN** el servidor deniega sin revelar existencia ni contenido del recurso y conserva su estado

#### Scenario: Facultades institucionales separadas

- **WHEN** un trabajador, firmante o administrador accede a una acción que exige una facultad distinta de las que tiene concedidas
- **THEN** la pertenencia institucional por sí sola no habilita la operación

#### Scenario: Error de validación

- **WHEN** un formulario contiene datos ausentes, inconsistentes o duplicados
- **THEN** la vista conserva los campos seguros, muestra mensajes claros y no cambia el expediente

#### Scenario: Fallo de integración

- **WHEN** una integración habilitada no responde correctamente
- **THEN** la vista muestra una alerta de estado, conserva el estado seguro y ofrece solo una acción de reintento autorizada

#### Scenario: Sesión ciudadana incompleta o revocada

- **WHEN** se accede directamente a una operación ciudadana con segundo paso pendiente o sesión revocada o expirada por inactividad
- **THEN** el servidor deniega antes de acceder al recurso y conserva las guardas de propiedad y auditoría

### Requirement: Restringir el mantenimiento del catálogo registral

La aplicación SHALL exigir una concesión explícita de mantenimiento al personal autorizado para abrir formularios de alta o edición y guardar cambios en el catálogo. Una escritura SHALL requerir protección antifalsificación y permiso vigente sobre la operación, incluso fuera de la navegación visible (RF-12, PER-21, PER-22).

#### Scenario: Mantenimiento de acta autorizado

- **WHEN** el personal con permiso explícito presenta una operación válida dentro de su alcance, con antifalsificación y versión vigente cuando corresponde
- **THEN** el servidor permite el alta o edición y registra el resultado de negocio

#### Scenario: Acceso directo al mantenimiento sin permiso

- **WHEN** un usuario anónimo, un ciudadano o un perfil institucional sin concesión accede directamente al alta o edición
- **THEN** el servidor bloquea formularios y guardados sin leer detalles privados ni mutar el catálogo

#### Scenario: Permiso o versión dejan de ser válidos

- **WHEN** se presenta un guardado después de perder el permiso aplicable o sobre una versión que ya fue modificada
- **THEN** el servidor rechaza la escritura sin sobrescribir cambios confirmados

#### Scenario: Escritura sin antifalsificación válida

- **WHEN** una cuenta con permiso de mantenimiento envía una escritura sin la protección antifalsificación exigida
- **THEN** el servidor rechaza la petición antes de cualquier efecto sobre el catálogo

#### Scenario: Operación sobre un original privado

- **WHEN** se solicita leer, cargar, verificar o sustituir un original
- **THEN** el servidor comprueba el permiso específico y el recurso, exige versión vigente cuando aplica y antifalsificación en escrituras, y deniega sin revelar el archivo cuando falte alguna condición (RF-20, PER-23/24/25)

### Requirement: Consultar públicamente evidencia de emisión

La consulta pública SHALL depender de un registro confiable de emisión y usar una respuesta neutral mientras no exista evidencia verificable. El estado OCR, la existencia de un expediente y la existencia de un acta SHALL quedar fuera del criterio de verificación (RF-27, RN-34, CU-14, UI-03).

#### Scenario: Ausencia de fuente o referencia verificable

- **WHEN** falta una fuente confiable de emisiones o se recibe una referencia vacía, inválida, desconocida o heredada sin emisión verificable
- **THEN** el portal responde «No hay una emisión verificable para esta consulta.» sin confirmar la existencia de actas o expedientes

#### Scenario: OCR validado sin evidencia de emisión

- **WHEN** un acta tiene OCR validado pero carece de emisión verificable
- **THEN** la consulta usa el mismo resultado neutral y no indica firma válida ni presenta equivalencias con certificación oficial

#### Scenario: Consulta minimizada

- **WHEN** una persona, autenticada o anónima, usa la ruta pública
- **THEN** la respuesta y los datos de presentación omiten titular, DNI, identificadores internos, resultado OCR y enlaces a archivos privados, sin habilitar decisiones institucionales desde esa consulta

#### Scenario: Búsqueda de existencia expuesta

- **WHEN** una búsqueda pública de existencia ya disponible presenta coincidencias permitidas
- **THEN** solo devuelve los campos mínimos autorizados, sin reproducir titulares, DNI, PDF ni enlaces privados

#### Scenario: QR de emisión simulada publicada

- **WHEN** el QR identifica una emisión simulada durable registrada
- **THEN** la respuesta pública muestra solo estado y modo de demostración sin datos personales, archivos ni afirmación de firma criptográfica

### Requirement: Consultar públicamente existencia de actas indexadas

El portal SHALL consultar gratuitamente la existencia indexada por tipo, número y año completos. La respuesta pública SHALL limitarse a existencia visible y orientación, separada de la consulta de emisión. El límite inicial SHALL ser configurable con 30 consultas por minuto por IP como valor predeterminado (RF-02, RN-01/19/21, PER-01, CP-02).

#### Scenario: Coincidencia indexada visible

- **WHEN** una persona presenta un criterio permitido que coincide con un acta indexada y autorizada para consulta
- **THEN** obtiene solo el resultado mínimo, aun si existe un original privado, sin titulares, DNI, ubicación física, estado de aptitud, identificadores internos, archivos ni enlaces privados

#### Scenario: Sin coincidencia visible

- **WHEN** no existe coincidencia indexada visible o el acta está restringida
- **THEN** la misma respuesta orienta a revisar los criterios o contactar a Registro Civil sin afirmar inexistencia física ni iniciar solicitudes o pagos

#### Scenario: Criterios inválidos o consultas masivas

- **WHEN** los criterios son inválidos, incompletos o exceden los límites aplicables
- **THEN** el servidor rechaza la consulta sin suministrar datos registrales privados ni un listado que facilite enumeración

#### Scenario: Búsqueda autenticada aislada de la pública

- **WHEN** se intenta usar DNI o acceder a datos de titulares por la consulta pública, aun con una sesión iniciada
- **THEN** la consulta pública devuelve solo su respuesta mínima para criterios válidos y rechaza criterios ajenos sin exponer información adicional

### Requirement: Gestionar bandeja del firmante autorizado

La aplicación SHALL mostrar solo preparaciones pendientes asignadas a un firmante institucional con concesión explícita y SHALL proteger el comando de firma con las guardas de simulated-certification-delivery (PD-07, RF-06/12).

#### Scenario: Bandeja y firma del firmante asignado

- **WHEN** un firmante autorizado consulta su bandeja y pulsa «Firmar documento» en una preparación asignada distinta de la propia
- **THEN** la aplicación valida acceso y antifalsificación y solicita la revalidación vigente de M05

#### Scenario: Acceso directo sin guardas

- **WHEN** una acción MVC se invoca sin concesión, sin asignación o desde la cuenta preparadora
- **THEN** se deniega la vista o mutación sin revelar el documento privado

### Requirement: Consultar catálogos con sesión ciudadana completa

El flujo autenticado SHALL admitir búsqueda por tipo, DNI y año del hecho o por tipo, número y año registral. SHALL comprobar autorización conforme a la política ficticia antes de mostrar titulares, limitar la búsqueda por DNI a 10 consultas por minuto y 100 por hora por cuenta como valores configurables y proteger contra abuso por origen (RF-02/12/13/33).

#### Scenario: Buscar por cualquiera de los contrayentes

- **WHEN** un ciudadano autorizado busca un DNI válido y el año del hecho
- **THEN** puede encontrar coincidencias por cualquiera de los contrayentes y distinguir múltiples actas mediante sus datos autorizados

#### Scenario: Localizar un acta sin DNI por su clave

- **WHEN** un ciudadano autorizado consulta por tipo, número y año registral
- **THEN** se comprueba la clave normalizada y se proyectan solamente los datos permitidos, incluso para un acta histórica sin DNI

#### Scenario: Sesión insuficiente, autorización revocada o límite superado

- **WHEN** la sesión está incompleta, el acceso al titular está denegado o la consulta excede su límite
- **THEN** el servidor restringe la respuesta sin revelar nombres, DNI, referencias privadas ni resultados utilizables para enumeración
- **AND** la bitácora conserva actor, correlación y resultado sin guardar los criterios sensibles
