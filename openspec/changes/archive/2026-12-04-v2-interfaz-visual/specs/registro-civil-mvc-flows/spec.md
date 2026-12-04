# Spec Delta

## MODIFIED Requirements

### Requirement: Presentar navegación institucional responsive

La aplicación SHALL presentar navegación en español, adaptable y accesible, diferenciada por perfil de sesión y permisos vigentes (RF-12, RF-30). Los enlaces y accesos rápidos SHALL seguir las políticas de cada destino. El acceso de RF-27 se identifica como «Verificar documento» y conserva el resultado público neutral.

#### Scenario: Visitante del portal

- **WHEN** una persona no autenticada abre el portal
- **THEN** la cabecera muestra Inicio, Consultar partida, Verificar documento, Acceso ciudadano, un acceso institucional discreto y el selector de tema
- **AND** el inicio presenta solicitud, seguimiento y verificación, tarifa vigente por una copia, plazo desde pago confirmado, carácter simulado y pie institucional con recursos autorizados
- **AND** si la búsqueda ciudadana está habilitada, el formulario principal recibe tipo y DNI para la continuación protegida, con búsqueda efectiva después de autenticarse. La búsqueda avanzada pública sigue disponible aunque esa función esté deshabilitada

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

## ADDED Requirements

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
