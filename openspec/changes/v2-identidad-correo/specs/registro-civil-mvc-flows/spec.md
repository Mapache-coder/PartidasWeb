# Delta — Flujos MVC de Registro Civil

## MODIFIED Requirements

### Requirement: Gestionar flujo ciudadano

La aplicación SHALL conservar los puntos de entrada ciudadanos de autenticación, búsqueda, solicitud, pago, seguimiento, subsanación y descarga según su disponibilidad y permisos. El acceso ciudadano SHALL requerir una sesión completa conforme a citizen-identity (RF-11/18/19). La solicitud ciudadana SHALL respetar la separación entre trámite y escritura del catálogo registral (RF-12, RN-16, RN-19, RN-34).

#### Scenario: Seleccionar perfil ciudadano

- **WHEN** una persona abre el login y selecciona Ciudadano
- **THEN** ve campos de DNI y contraseña, acceso a registro y recuperación de contraseña

#### Scenario: Buscar y solicitar acta

- **WHEN** el ciudadano selecciona una coincidencia permitida y existe un recorrido de solicitud autorizado que usa el registro existente sin mutar el catálogo
- **THEN** puede crear un expediente propio pendiente de pago

#### Scenario: Solicitud heredada acoplada al alta registral

- **WHEN** tramitar una solicitud ciudadana mediante el recorrido disponible implica registrar o editar un acta
- **THEN** la operación informa indisponibilidad sin crear un acta, modificar el catálogo ni dejar un expediente parcial

#### Scenario: Consultar trámite

- **WHEN** el ciudadano autorizado abre el seguimiento de un expediente propio
- **THEN** accede al estado y a las funciones de seguimiento, avisos y pago habilitadas sobre su expediente

#### Scenario: Descargar documento entregado

- **WHEN** el ciudadano autorizado solicita una emisión propia disponible y el servicio de entrega está habilitado
- **THEN** el acceso al documento se concede solo después de validar propiedad, disponibilidad e integridad según la capacidad de entrega aplicable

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
