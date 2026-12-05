# registro-civil-mvc-flows Specification

## Purpose

Ofrece flujos MVC accesibles y consistentes para que ciudadanos gestionen solicitudes de actas y operadores de Mesa de Partes revisen, subsanen y validen expedientes desde vistas Razor responsive.

## Requirements

### Requirement: Presentar navegación institucional responsive

La aplicación SHALL presentar navegación en español, adaptable y accesible, diferenciada por perfil de sesión y permisos vigentes (RF-12, RF-30). Los enlaces y accesos rápidos SHALL seguir las políticas de cada destino. El acceso de RF-27 se identifica como «Verificar documento» y conserva el resultado público neutral.

#### Scenario: Visitante del portal

- **WHEN** una persona no autenticada abre el portal
- **THEN** la cabecera muestra Inicio, Consultar partida, Verificar documento, Acceso ciudadano, un acceso institucional discreto y el selector de tema
- **AND** el inicio presenta solicitud, seguimiento y verificación, tarifa vigente por una copia, plazo desde pago confirmado, carácter simulado y pie institucional con recursos autorizados
- **AND** si la búsqueda ciudadana está habilitada, el formulario principal ofrece una consulta binaria por tipo y DNI del catálogo ficticio y exige autenticación para iniciar una solicitud. La búsqueda avanzada pública sigue disponible aunque esa función esté deshabilitada

#### Scenario: Ciudadano autenticado

- **WHEN** el ciudadano abre el portal con una sesión completa vigente
- **THEN** ve Inicio, Solicitar partida cuando está habilitada, Mis trámites, Verificar documento, campana, perfil, cierre de sesión y selector de tema en una cabecera persistente y adaptable

#### Scenario: Operador autenticado

- **WHEN** un trabajador, firmante, cajero SAT o administrador abre el portal con sesión institucional vigente
- **THEN** el menú lateral muestra los destinos institucionales habilitados por sus permisos efectivos y omite enlaces públicos o ciudadanos innecesarios
- **AND** la barra superior incluye control del menú, contexto de navegación, tema, usuario, perfil, cierre de sesión y avisos cuando corresponda
- **AND** el inicio ofrece accesos rápidos y datos reales acotados a sus funciones, y cada pantalla limita las acciones contextuales al estado y ámbito del recurso

#### Scenario: Pantalla pequeña

- **WHEN** la ventana tiene ancho reducido
- **THEN** la cabecera pública o ciudadana agrupa sus opciones en un desplegable accesible y el menú institucional se abre como panel superpuesto operable con teclado, con retorno del foco al cerrarlo
- **AND** en escritorio el menú institucional se presenta expandido al inicio y puede plegarse manualmente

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

#### Scenario: Navegación autenticada en la consulta pública

- **WHEN** un ciudadano o miembro municipal con sesión vigente abre o envía la consulta pública
- **THEN** conserva su sesión y los accesos de navegación y cierre de sesión correspondientes a sus permisos vigentes, mientras el resultado sigue siendo público y neutral
- **AND** el servidor no registra actividad de sesión por consultas públicas o automáticas, incluido el polling, y la sesión ausente, expirada o revocada no habilita accesos privados

#### Scenario: Acceso directo a la solicitud ciudadana

- **WHEN** el ciudadano con sesión completa y búsqueda habilitada selecciona «Solicitar partida» en la cabecera o visita la ruta histórica de solicitud
- **THEN** accede directamente al formulario protegido por tipo, DNI y año del hecho y la consulta pública permanece separada
- **AND** la confirmación y el registro conservan sus controles de servidor, y el DNI queda fuera de URLs, redirecciones y registros técnicos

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

El portal SHALL consultar gratuitamente la existencia indexada por tipo, número normalizado y un año obligatorio, de inscripción o del hecho. La respuesta pública SHALL limitarse a existencia visible u orientación neutral ante ausencia o ambigüedad, separada de la consulta de emisión. El límite inicial SHALL ser configurable con 30 consultas por minuto por IP como valor predeterminado y se comparte entre la consulta rápida y ambos modos de la búsqueda avanzada (RF-02, RN-01/19/21, PER-01, CP-02).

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

- **WHEN** se intenta usar DNI en la búsqueda avanzada o acceder a datos de titulares por una consulta pública, aun con una sesión iniciada
- **THEN** la consulta pública devuelve solo su respuesta mínima para criterios válidos y rechaza criterios ajenos sin exponer información adicional

#### Scenario: Identificar el año del índice

- **WHEN** un visitante abre la búsqueda pública o recibe validación sobre sus criterios
- **THEN** el formulario deja el año vacío al inicio y muestra «Año de inscripción» o la etiqueta «Año de nacimiento», «Año de matrimonio» o «Año de fallecimiento» según el modo y tipo elegidos
- **AND** el servidor acepta solo los criterios del formulario POST y rechaza DNI, nombres y fechas completas

#### Scenario: Acceso principal a la búsqueda por DNI

- **WHEN** un visitante envía el formulario POST válido con tipo y DNI de ocho dígitos y el catálogo ficticio está habilitado
- **THEN** el portal muestra «Partida encontrada» o «Partida no encontrada» debajo del formulario sin nombres, números de acta, fechas, cantidades, documentos ni el DNI consultado en el resultado
- **AND** ofrece «Solicitar partida» únicamente si hay una coincidencia elegible y la continuación protegida precarga los criterios después de autenticarse durante su vigencia
- **AND** la búsqueda protegida exige el año del hecho, mientras que la consulta rápida conserva los campos válidos ante errores y excluye el DNI de la URL y registros técnicos o de auditoría
- **AND** se usa el límite público de frecuencia por IP, se rechazan datos ajenos al formulario y «Búsqueda avanzada» permanece disponible por número y año
- **AND** la respuesta positiva o negativa recibe el foco inicial en su encabezado después del POST

#### Scenario: Coincidencia pública ambigua por año del hecho

- **WHEN** tipo, número normalizado y año del hecho coinciden con más de un acta visible
- **THEN** el portal ofrece una respuesta neutral y permite refinar por año de inscripción sin mostrar cantidades, datos personales ni resultados individuales

#### Scenario: Acta histórica sin año del hecho

- **WHEN** el acta visible carece de año del hecho
- **THEN** solo puede coincidir por su año de inscripción, que no se usa para inferir el año del hecho

### Requirement: Gestionar bandeja del firmante autorizado

La aplicación SHALL mostrar solo preparaciones pendientes asignadas a un firmante institucional con concesión explícita y SHALL proteger el comando de firma con las guardas de simulated-certification-delivery (PD-07, RF-06/12).

#### Scenario: Bandeja y firma del firmante asignado

- **WHEN** un firmante autorizado consulta su bandeja y pulsa «Firmar documento» en una preparación asignada distinta de la propia
- **THEN** la aplicación valida acceso y antifalsificación y solicita la revalidación vigente de M05

#### Scenario: Acceso directo sin guardas

- **WHEN** una acción MVC se invoca sin concesión, sin asignación o desde la cuenta preparadora
- **THEN** se deniega la vista o mutación sin revelar el documento privado

### Requirement: Consultar catálogos con sesión ciudadana completa

El flujo ciudadano autenticado SHALL buscar solo por tipo, DNI y año del hecho. SHALL comprobar la política de datos ficticios y la autorización antes de mostrar titulares. Los límites SHALL ser configurables, con 10 consultas por minuto y 100 por hora por cuenta de forma predeterminada, y SHALL proteger contra abuso por origen (RF-02/12/13/33).

#### Scenario: Buscar por cualquiera de los contrayentes

- **WHEN** un ciudadano autorizado busca un DNI válido y el año del hecho
- **THEN** puede encontrar coincidencias por cualquiera de los contrayentes y distinguir múltiples actas mediante sus datos autorizados

#### Scenario: Localizar un acta sin DNI por su clave

- **WHEN** un ciudadano intenta buscar por clave registral en el flujo autenticado o iniciar una solicitud sin un DNI que permita encontrar una coincidencia
- **THEN** el servidor rechaza el criterio alternativo sin devolver datos privados ni habilitar una selección o alta
- **AND** la consulta pública neutral y las búsquedas institucionales autorizadas permanecen disponibles según sus propias reglas

#### Scenario: Sesión insuficiente, autorización revocada o límite superado

- **WHEN** la sesión está incompleta, el acceso al titular está denegado o la consulta excede su límite
- **THEN** el servidor restringe la respuesta sin revelar nombres, DNI, referencias privadas ni resultados utilizables para enumeración
- **AND** la bitácora conserva actor, correlación y resultado sin guardar los criterios sensibles

#### Scenario: Selección exclusiva para iniciar una solicitud

- **WHEN** se consulta el formulario ciudadano de nueva solicitud o se intenta preparar o confirmar por acceso directo
- **THEN** solo se permite iniciar desde una coincidencia elegible de tipo, DNI y año del hecho acreditada ante el servidor
- **AND** las rutas antiguas y las consultas por clave no habilitan selección ni alta, y la búsqueda protege datos y límites vigentes
- **AND** los criterios de la búsqueda autenticada se aceptan solo en el cuerpo del formulario POST. El servidor rechaza criterios en la URL y evita incluir el DNI en enlaces, redirecciones, diagnósticos y auditoría

#### Scenario: Año del hecho según el tipo

- **WHEN** el ciudadano selecciona nacimiento, matrimonio o defunción en la búsqueda autenticada para solicitar
- **THEN** la etiqueta indica «Año de nacimiento», «Año de matrimonio» o «Año de defunción», respectivamente, y el campo queda vacío antes de ingresar el dato

### Requirement: Mostrar resultados y contexto funcional por rol

El portal SHALL presentar mensajes en español sobre el resultado efectivo de las operaciones y mostrar estados, acciones y fechas legibles según el rol y la autorización vigente.

#### Scenario: Resultado de una operación interactiva

- **WHEN** concluye una acción de guardado, edición, importación, evaluación, autorización, suspensión, firma o ejecución de devolución
- **THEN** se muestra el resultado efectivo como éxito, advertencia o error, incluido el resultado incierto cuando proceda, sin exponer evidencia privada ni anunciar como confirmado un cambio pendiente o revertido
- **AND** cada rol ve las acciones autorizadas y comprensibles, con verificación de servidor para accesos directos

#### Scenario: Fechas en horario peruano

- **WHEN** una vista ciudadana o institucional presenta fechas de negocio o devoluciones
- **THEN** se muestran en horario peruano UTC-05:00 y se conserva UTC para persistencia y auditoría técnica

### Requirement: Presentar temas persistentes y componentes accesibles

El portal SHALL ofrecer temas claro y oscuro persistentes en el navegador y componentes operables con teclado, adaptables y perceptibles en ambos temas, con objetivo WCAG 2.2 AA (RF-30, RNF-05, RNF-08, PD-09).

#### Scenario: Restaurar la preferencia visual

- **WHEN** una persona cambia el tema, navega o vuelve a ingresar desde el mismo navegador
- **THEN** se aplica la preferencia antes de mostrar la página y el selector comunica el estado y ofrece un nombre accesible

#### Scenario: Operar formularios, bandejas y menús en ambos temas

- **WHEN** una persona usa teclado, pantalla estrecha o preferencia de movimiento reducido
- **THEN** los controles conservan foco visible sin quedar ocultos, nombres y mensajes comprensibles, contraste suficiente y estados distinguibles por texto además del color
- **AND** los formularios, tablas y visores se adaptan sin desbordar la página y mantienen accesibles las acciones autorizadas

#### Scenario: Presentar contexto y resultados sin anticipar efectos

- **WHEN** un formulario valida participantes, fechas, estados o resultados de una operación
- **THEN** conserva validaciones dinámicas de titulares y del servidor, distingue el año del hecho según el tipo de partida, presenta los instantes en horario peruano con UTC en persistencia y muestra confirmaciones solo por resultados efectivos

#### Scenario: Usar un visor de PDF autorizado

- **WHEN** un usuario autorizado abre un original, una vista previa o una descarga existente desde una pantalla adaptable
- **THEN** conserva el acceso privado con las guardas de capacidad, asignación, versión, integridad o propiedad que apliquen y sigue disponible su acción de descarga autorizada
- **AND** los documentos emitidos previamente, sus hashes y sus QR se preservan, y la verificación pública mantiene los datos mínimos de RF-27

#### Scenario: Presentar degradados institucionales con contraste

- **WHEN** el portal muestra una cabecera pública o municipal, fondo, menú lateral o botón primario en tema claro u oscuro
- **THEN** aplica los degradados del tema mediante variables CSS compartidas y añade una línea inferior dorada de 2 px a las cabeceras
- **AND** conserva el contraste de texto, controles y foco a lo largo de los degradados, la adaptación a pantallas estrechas, las superficies sólidas de tarjetas, tablas y formularios y el borde propio del asistente

#### Scenario: Presentar identidad municipal y orientación de solicitud

- **WHEN** se abre una cabecera, la portada, la pantalla de acceso o el panel administrativo en cualquiera de los temas
- **THEN** las cabeceras muestran el escudo municipal local y acceso y pie presentan el logotipo completo en sus proporciones originales
- **AND** la portada describe los pasos buscar, confirmar, pagar y descargar con texto e iconos. Los indicadores administrativos conservan sus etiquetas y valores junto con iconos decorativos
- **AND** la presentación se adapta a pantallas estrechas y mantiene legible el aviso de demostración académica sin valor oficial

### Requirement: Conservar criterios válidos y descartar resultados desactualizados

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-007 a HAL-009).

#### Scenario: Formulario ciudadano con resultados vigentes

- **WHEN** el ciudadano ingresa criterios inválidos, modifica su búsqueda o no obtiene coincidencias
- **THEN** el portal MUST explicar el formato de DNI y año, conservar datos válidos y retirar resultados anteriores cuando cambien los criterios, manteniendo el POST protegido

#### Scenario: Foco en el resultado de la búsqueda ciudadana

- **WHEN** el servidor responde al POST con coincidencias o sin ellas
- **THEN** el foco inicial se dirige al encabezado del resultado
- **AND** los errores de validación conservan su anuncio y asociación con los campos
