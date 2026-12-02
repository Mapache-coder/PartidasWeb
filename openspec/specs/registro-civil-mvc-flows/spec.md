# registro-civil-mvc-flows Specification

## Purpose

Ofrece flujos MVC accesibles y consistentes para que ciudadanos gestionen solicitudes de actas y operadores de Mesa de Partes revisen, subsanen y validen expedientes desde vistas Razor responsive.

## Requirements

### Requirement: Presentar navegación institucional responsive

La aplicación SHALL presentar un layout común en español con identidad de MuniHuamanga, Bootstrap 5, tema Flatly, navegación adaptable y enlaces condicionados por autenticación y rol.

#### Scenario: Visitante del portal

- **WHEN** una persona no autenticada abre el portal
- **THEN** ve Inicio, Buscar Acta y Validar Firma, además de botones diferenciados para Acceso Ciudadano y Acceso Institucional / Intranet

#### Scenario: Ciudadano autenticado

- **WHEN** el ciudadano abre cualquier vista protegida
- **THEN** ve navegación hacia búsqueda, solicitudes, seguimiento, alertas y cierre de sesión en una pantalla responsive, junto con su nombre y rol

#### Scenario: Operador autenticado

- **WHEN** un operador, registrador o administrador abre el portal
- **THEN** ve enlaces a bandeja, validación, OCR, subsanación, reportes y auditoría según sus permisos, junto con su nombre y rol

#### Scenario: Pantalla pequeña

- **WHEN** la ventana tiene ancho reducido
- **THEN** la navegación se agrupa en un menú accesible sin ocultar los accesos de autenticación

### Requirement: Gestionar flujo ciudadano

La aplicación SHALL permitir al ciudadano autenticarse o registrarse, buscar actas, iniciar una solicitud, consultar el pago, revisar el estado, responder subsanaciones y descargar documentos entregados.

#### Scenario: Seleccionar perfil ciudadano

- **WHEN** una persona abre el login y selecciona Ciudadano
- **THEN** ve campos de DNI o identificador ciudadano, contraseña, acceso a registro y recuperación de contraseña

#### Scenario: Buscar y solicitar acta

- **WHEN** el ciudadano introduce criterios válidos de búsqueda y selecciona una coincidencia autorizada
- **THEN** la vista muestra el resultado y permite crear un expediente en Pendiente de Pago

#### Scenario: Consultar trámite

- **WHEN** el ciudadano abre el seguimiento de un expediente propio
- **THEN** ve estado, alertas, acciones requeridas y datos de pago sin acceder a expedientes ajenos

#### Scenario: Descargar documento entregado

- **WHEN** el expediente está Firmado o Entregado y el ciudadano tiene autorización
- **THEN** la vista ofrece la descarga del PDF/A firmado y su verificación

### Requirement: Gestionar flujo del operador

La aplicación SHALL permitir al Operador de Mesa de Partes consultar su bandeja autorizada, revisar actas, corregir OCR, detectar duplicidad, observar expedientes y registrar decisiones.

#### Scenario: Seleccionar perfil institucional

- **WHEN** una persona abre el login y selecciona Personal Municipal
- **THEN** ve campos de usuario institucional, contraseña y un aviso de acceso restringido a personal autorizado

#### Scenario: Validar expediente pagado

- **WHEN** el operador abre un expediente En Revision
- **THEN** ve documentos, datos extraídos, coincidencias potenciales y acciones de aprobar, observar o rechazar

#### Scenario: Revisar OCR

- **WHEN** existe un resultado OCR pendiente de validación humana
- **THEN** el operador ve campos, confianza, fuente y control para corregir antes de confirmar datos oficiales

#### Scenario: Solicitar subsanación

- **WHEN** el operador detecta una inconsistencia corregible
- **THEN** registra observación y plazo, cambia el expediente a Subsanacion y genera una alerta en pantalla al ciudadano

### Requirement: Enforzar autorización y errores de interfaz

La aplicación SHALL verificar autenticación y rol en cada operación protegida y SHALL mostrar errores accionables sin filtrar detalles internos.

#### Scenario: Acceso anónimo a login

- **WHEN** una persona no autenticada solicita `/Cuenta/Login`
- **THEN** recibe el formulario de autenticación sin información sensible ni errores internos

#### Scenario: Login inválido

- **WHEN** se envían credenciales inválidas o un perfil incompatible
- **THEN** la vista muestra un mensaje genérico, conserva solo el perfil seleccionado y no revela si el usuario existe

#### Scenario: Rol insuficiente

- **WHEN** un usuario intenta acceder a una vista o acción no asignada
- **THEN** recibe una respuesta de acceso denegado y el intento queda auditado

#### Scenario: Error de validación

- **WHEN** un formulario contiene datos ausentes, inconsistentes o duplicados
- **THEN** la vista conserva los campos seguros, muestra mensajes claros y no cambia el expediente

#### Scenario: Fallo de integración

- **WHEN** OCR, SAT o firma no responde correctamente
- **THEN** la vista muestra una alerta de estado, conserva el estado seguro y ofrece solo una acción de reintento autorizada
