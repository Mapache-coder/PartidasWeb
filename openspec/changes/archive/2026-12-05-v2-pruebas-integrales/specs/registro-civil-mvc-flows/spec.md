## ADDED Requirements

### Requirement: Conservar criterios válidos y descartar resultados desactualizados

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-007 a HAL-009).

#### Scenario: Formulario ciudadano con resultados vigentes

- **WHEN** el ciudadano ingresa criterios inválidos, modifica su búsqueda o no obtiene coincidencias
- **THEN** el portal MUST explicar el formato de DNI y año, conservar datos válidos y retirar resultados anteriores cuando cambien los criterios, manteniendo el POST protegido

#### Scenario: Foco en el resultado de la búsqueda ciudadana

- **WHEN** el servidor responde al POST con coincidencias o sin ellas
- **THEN** el foco inicial se dirige al encabezado del resultado
- **AND** los errores de validación conservan su anuncio y asociación con los campos

## MODIFIED Requirements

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
