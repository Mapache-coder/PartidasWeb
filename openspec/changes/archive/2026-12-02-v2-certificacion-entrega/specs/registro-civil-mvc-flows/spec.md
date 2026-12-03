# Delta de registro-civil-mvc-flows

## MODIFIED Requirements

### Requirement: Gestionar flujo ciudadano

La aplicación SHALL conservar los puntos de entrada ciudadanos de autenticación, búsqueda, solicitud, pago, seguimiento, subsanación y descarga según su disponibilidad y permisos. El acceso ciudadano SHALL requerir una sesión completa conforme a citizen-identity (RF-11/18/19). La solicitud SHALL respetar la separación del catálogo (RF-12, RN-16/19/34) y aplicar las guardas de citizen-requests (RF-03/33). El acceso a la orden SAT y a la descarga privada exige sesión completa y propiedad (RF-04/07/32).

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

## ADDED Requirements

### Requirement: Gestionar bandeja del firmante autorizado

La aplicación SHALL mostrar solo preparaciones pendientes asignadas a un firmante institucional con concesión explícita y SHALL proteger el comando de firma con las guardas de simulated-certification-delivery (PD-07, RF-06/12).

#### Scenario: Bandeja y firma del firmante asignado

- **WHEN** un firmante autorizado consulta su bandeja y pulsa «Firmar documento» en una preparación asignada distinta de la propia
- **THEN** la aplicación valida acceso y antifalsificación y solicita la revalidación vigente de M05

#### Scenario: Acceso directo sin guardas

- **WHEN** una acción MVC se invoca sin concesión, sin asignación o desde la cuenta preparadora
- **THEN** se deniega la vista o mutación sin revelar el documento privado
