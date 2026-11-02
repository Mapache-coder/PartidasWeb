# Spec Delta

## MODIFIED Requirements

### Requirement: Presentar navegación institucional responsive

La aplicación SHALL presentar un layout común en español con identidad de MuniHuamanga, Bootstrap 5, tema Flatly, navegación adaptable, alertas, métricas resumidas y enlaces condicionados por autenticación y rol.

#### Scenario: Ciudadano autenticado

- **WHEN** el ciudadano abre cualquier vista protegida
- **THEN** ve navegación hacia búsqueda, solicitudes, seguimiento, alertas y cierre de sesión en una pantalla responsive

#### Scenario: Operador autenticado

- **WHEN** un operador abre el portal
- **THEN** ve enlaces a bandeja, validación, OCR, subsanación, reportes y auditoría según sus permisos

#### Scenario: Visitante del portal

- **WHEN** una persona abre el dashboard principal
- **THEN** ve un hero institucional, tarjetas de acceso y métricas resumidas sin acceder a datos protegidos

### Requirement: Gestionar flujo ciudadano

La aplicación SHALL permitir al ciudadano buscar actas, iniciar una solicitud, consultar el pago, revisar el estado, responder subsanaciones, descargar documentos entregados y gestionar actas mediante vistas CRUD autorizadas.

#### Scenario: Buscar y solicitar acta

- **WHEN** el ciudadano introduce criterios válidos de búsqueda y selecciona una coincidencia autorizada
- **THEN** la vista muestra el resultado y permite crear un expediente en Pendiente de Pago

#### Scenario: Consultar trámite

- **WHEN** el ciudadano abre el seguimiento de un expediente propio
- **THEN** ve estado, alertas, acciones requeridas y datos de pago sin acceder a expedientes ajenos

#### Scenario: Descargar documento entregado

- **WHEN** el expediente está Firmado o Entregado y el ciudadano tiene autorización
- **THEN** la vista ofrece la descarga del PDF/A firmado y su verificación

#### Scenario: Gestionar acta desde CRUD

- **WHEN** un usuario autorizado abre Index, Create, Edit o Details para un acta de nacimiento, matrimonio o defunción
- **THEN** la vista muestra campos específicos, validación, alertas y acciones confirmables sin exponer entidades de persistencia directamente

### Requirement: Gestionar flujo del operador

La aplicación SHALL permitir al Operador de Mesa de Partes consultar su bandeja autorizada, filtrar expedientes, revisar actas, corregir OCR, comparar duplicidades, observar expedientes, registrar decisiones y consultar reportes.

#### Scenario: Validar expediente pagado

- **WHEN** el operador abre un expediente En Revision
- **THEN** ve documentos, datos extraídos, coincidencias potenciales y acciones de aprobar, observar o rechazar

#### Scenario: Revisar OCR

- **WHEN** existe un resultado OCR pendiente de validación humana
- **THEN** el operador ve la previsualización del escaneo, imagen de soporte, campos extraídos, confianza y control para corregir antes de confirmar datos oficiales

#### Scenario: Solicitar subsanación

- **WHEN** el operador detecta una inconsistencia corregible
- **THEN** registra observación, plazo y nota operativa, cambia el expediente a Subsanacion y genera una alerta en pantalla al ciudadano

#### Scenario: Filtrar bandeja

- **WHEN** el operador introduce DNI, número de expediente, estado o rango de fechas
- **THEN** la tabla muestra únicamente los expedientes que cumplen los filtros y conserva badges de estado legibles

#### Scenario: Comparar duplicidad

- **WHEN** el sistema detecta una coincidencia potencial
- **THEN** la vista presenta lado a lado los datos de las actas coincidentes y permite registrar la decisión del operador

### Requirement: Enforzar autorización y errores de interfaz

La aplicación SHALL verificar autenticación y rol en cada operación protegida y SHALL mostrar errores accionables sin filtrar detalles internos.

#### Scenario: Rol insuficiente

- **WHEN** un usuario intenta acceder a una vista o acción no asignada
- **THEN** recibe una respuesta de acceso denegado y el intento queda auditado

#### Scenario: Error de validación

- **WHEN** un formulario contiene datos ausentes, inconsistentes o duplicados
- **THEN** la vista conserva los campos seguros, muestra mensajes claros y no cambia el expediente

#### Scenario: Fallo de integración

- **WHEN** OCR, SAT o firma no responde correctamente
- **THEN** la vista muestra una alerta de estado, conserva el estado seguro y ofrece solo una acción de reintento autorizada

#### Scenario: Confirmar acción destructiva o sensible

- **WHEN** el usuario intenta eliminar, rechazar o cambiar una decisión registrada
- **THEN** la vista solicita confirmación modal y el formulario incluye protección antiforgery
