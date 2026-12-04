## MODIFIED Requirements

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

#### Scenario: Navegación autenticada en la consulta pública

- **WHEN** un ciudadano o miembro municipal con sesión vigente abre o envía «Buscar acta»
- **THEN** conserva su sesión y los accesos de navegación y cierre de sesión correspondientes a sus permisos vigentes, mientras el resultado sigue siendo público y neutral
- **AND** el servidor no registra actividad de sesión por consultas públicas o automáticas, incluido el polling, y la sesión ausente, expirada o revocada no habilita accesos privados

#### Scenario: Acceso directo a la solicitud ciudadana

- **WHEN** el ciudadano con sesión completa y búsqueda habilitada selecciona «Solicitar partida» en la cabecera o visita la ruta histórica de solicitud
- **THEN** accede directamente al formulario protegido por tipo, DNI y año del hecho y la consulta pública permanece separada
- **AND** la confirmación y el registro conservan sus controles de servidor

### Requirement: Consultar públicamente existencia de actas indexadas

El portal SHALL consultar gratuitamente la existencia indexada por tipo, número normalizado y un año obligatorio, de inscripción o del hecho. La respuesta pública SHALL limitarse a existencia visible u orientación neutral ante ausencia o ambigüedad, separada de la consulta de emisión. El límite inicial SHALL ser configurable con 30 consultas por minuto por IP como valor predeterminado y se aplica conjuntamente a ambos modos (RF-02, RN-01/19/21, PER-01, CP-02).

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

#### Scenario: Identificar el año del índice

- **WHEN** un visitante abre la búsqueda pública o recibe validación sobre sus criterios
- **THEN** el formulario deja el año vacío al inicio y muestra «Año de inscripción» o la etiqueta «Año de nacimiento», «Año de matrimonio» o «Año de fallecimiento» según el modo y tipo elegidos
- **AND** el servidor acepta solo los criterios del formulario POST y rechaza DNI, nombres y fechas completas

#### Scenario: Acceso principal a la búsqueda por DNI

- **WHEN** el visitante pulsa «Consultar partida» con tipo y DNI en el formulario principal
- **THEN** el portal prepara el acceso al formulario autenticado sin consultar el índice ni informar si existen partidas para ese DNI
- **AND** al completar el acceso ciudadano, precarga los datos si la continuación temporal sigue vigente, mantiene el DNI fuera de la URL y exige el año del hecho antes de buscar
- **AND** «Búsqueda avanzada» conserva la consulta pública neutral por número y año

#### Scenario: Coincidencia pública ambigua por año del hecho

- **WHEN** tipo, número normalizado y año del hecho coinciden con más de un acta visible
- **THEN** el portal ofrece una respuesta neutral y permite refinar por año de inscripción sin mostrar cantidades, datos personales ni resultados individuales

#### Scenario: Acta histórica sin año del hecho

- **WHEN** el acta visible carece de año del hecho
- **THEN** solo puede coincidir por su año de inscripción, que no se usa para inferir el año del hecho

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

## ADDED Requirements

### Requirement: Mostrar resultados y contexto funcional por rol

El portal SHALL presentar mensajes en español sobre el resultado efectivo de las operaciones y mostrar estados, acciones y fechas legibles según el rol y la autorización vigente.

#### Scenario: Resultado de una operación interactiva

- **WHEN** concluye una acción de guardado, edición, importación, evaluación, autorización, suspensión, firma o ejecución de devolución
- **THEN** se muestra el resultado efectivo como éxito, advertencia o error, incluido el resultado incierto cuando proceda, sin exponer evidencia privada ni anunciar como confirmado un cambio pendiente o revertido
- **AND** cada rol ve las acciones autorizadas y comprensibles, con verificación de servidor para accesos directos

#### Scenario: Fechas en horario peruano

- **WHEN** una vista ciudadana o institucional presenta fechas de negocio o devoluciones
- **THEN** se muestran en horario peruano UTC-05:00 y se conserva UTC para persistencia y auditoría técnica
