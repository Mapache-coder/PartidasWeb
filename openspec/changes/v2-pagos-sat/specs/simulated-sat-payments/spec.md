# Pagos SAT simulados

## Purpose

Emitir órdenes simuladas imprimibles y acreditar pagos una sola vez en caja, con acceso autorizado y trazabilidad financiera.

## ADDED Requirements

### Requirement: Emitir y mostrar una orden SAT simulada

M04 SHALL emitir o recuperar una orden por solicitud elegible con una copia, tarifa histórica de 13.40 PEN y referencia única representada mediante Code 128 válido. SHALL exigir sesión ciudadana completa y propiedad al mostrar, imprimir o consultar la orden (RF-04/32, RN-03/05/24).

#### Scenario: Orden válida e impresión

- **WHEN** el ciudadano propietario solicita una orden para un expediente con cotización vigente y guardas satisfechas
- **THEN** recibe la orden simulada con la tarifa histórica, referencia legible y Code 128 verificable, imprimible sin cambiar la referencia
- **AND** el código representa solo una referencia opaca y la impresión está marcada como simulación

#### Scenario: Consulta ajena o no autenticada

- **WHEN** una sesión incompleta o un ciudadano ajeno intenta abrir, imprimir o consultar una orden
- **THEN** se deniega sin exponer su existencia ni datos

#### Scenario: Repetición o carrera de emisión

- **WHEN** se repite la emisión o dos peticiones compiten por crear orden para el mismo expediente
- **THEN** se conserva una sola orden asociada y los reintentos equivalentes recuperan el resultado original

### Requirement: Registrar pago simulado en caja autorizada

M04 SHALL exigir sesión institucional y concesión de pago de Cajero SAT, antifalsificación en escrituras MVC y comprobación en servidor de orden, expediente, importe y moneda. SHALL persistir un solo pago confirmado por orden y expediente con referencia única y fecha UTC (RF-04/13/32, RN-24/25).

#### Scenario: Cajero autorizado confirma un pago válido

- **WHEN** el cajero con concesión presenta una orden elegible y M04 valida los datos y el resultado simulado
- **THEN** M04 conserva el pago una sola vez y correlaciona el hecho verificado que recibe M03
- **AND** M03 inicia una sola vez las 48 horas consecutivas desde el instante confirmado en UTC

#### Scenario: Acceso directo o datos incompatibles

- **WHEN** se intenta confirmar sin permiso vigente, sin antifalsificación válida o con orden, expediente, importe o moneda incompatibles
- **THEN** el servidor rechaza la operación y no confirma un pago ni inicia el plazo

#### Scenario: Confirmaciones repetidas o concurrentes

- **WHEN** se repite una confirmación válida o se intenta otro pago concurrente contra la misma orden o expediente
- **THEN** se aplica un solo efecto financiero y de trámite, y el reintento equivalente obtiene la confirmación original

### Requirement: Conservar incertidumbre y evidencia tardía

M04 SHALL conservar la referencia, intento y resultado incierto, consultar la misma orden antes de cualquier reintento y entregar a M03 solo hechos acreditados. SHALL preservar evidencia auténtica tardía para conciliación excepcional sin reapertura ni recuperación automática de cupo (PD-02, RN-14/26/27).

#### Scenario: Incertidumbre al vencer

- **WHEN** el resultado es incierto y pasa el vencimiento de la reserva
- **THEN** se conserva la orden y el cupo y la solicitud sigue sin plazo ni habilitación para atención
- **AND** ninguna orden nueva sustituye la referencia pendiente

#### Scenario: Cierre con evidencia suficiente

- **WHEN** una reserva vencida cuenta con ausencia definitiva de pago acreditada por el contrato
- **THEN** la transición de cierre y la liberación ocurren juntas una vez

#### Scenario: Pago tardío verificado

- **WHEN** llega evidencia auténtica tardía, incluso después del cierre
- **THEN** se conserva la evidencia correlacionada para conciliación excepcional sin reabrir el expediente ni habilitar atención automáticamente

### Requirement: Auditar la operación financiera simulada

El sistema SHALL auditar emisión, consulta, preparación para impresión, intentos, confirmaciones, denegaciones y conciliación con actor interno, correlación, resultado y fecha UTC, bajo las garantías vigentes de auditoría (RF-13, RN-40, RNF-10).

#### Scenario: Resultado efectivo y ausencia de datos innecesarios

- **WHEN** una operación se confirma, rechaza, queda incierta o falla antes de concluir
- **THEN** la auditoría refleja el resultado efectivo sin DNI, credenciales ni evidencia financiera completa
- **AND** un fallo de escritura queda observable con correlación y no altera la decisión de acceso
