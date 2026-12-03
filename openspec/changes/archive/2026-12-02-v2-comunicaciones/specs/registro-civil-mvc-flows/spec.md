# Gestionar flujo ciudadano

## MODIFIED Requirements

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
