# simulated-sat-payments Specification

## Purpose
Emitir órdenes simuladas imprimibles y acreditar pagos una sola vez en caja, con acceso autorizado y trazabilidad financiera.

## Requirements

### Requirement: Emitir y mostrar una orden SAT simulada

Para las solicitudes históricas gestionadas en caja, M04 SHALL recuperar o emitir conforme al flujo histórico una sola orden sin anular por solicitud elegible, hasta el vencimiento original, una copia, 13.40 PEN y referencia única representada mediante Code 128 válido. SHALL exigir sesión completa y propiedad al mostrar, imprimir o consultar. Las nuevas solicitudes usan exclusivamente el pago virtual (RF-04/32, RN-03/05/24).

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

#### Scenario: Reemisión con la misma reserva

- **WHEN** se solicita otra orden después de anular definitivamente la anterior con ausencia de pago y la reserva aún está vigente
- **THEN** se emite una nueva referencia conservando el vencimiento original y el historial de la anterior
- **AND** una reserva vencida, una orden pagada o una incertidumbre sin conciliar bloquean la reemisión

#### Scenario: Anulación con evidencia suficiente

- **WHEN** la caja autorizada solicita la anulación
- **THEN** solo cambia el estado si el simulador acredita ausencia definitiva de cobro

### Requirement: Registrar pago simulado en caja autorizada

Para órdenes del flujo histórico, M04 SHALL exigir sesión institucional y concesión de pago de Cajero SAT, antifalsificación en escrituras MVC y comprobación en servidor de orden, expediente, importe y moneda. SHALL persistir un solo pago confirmado por orden y expediente con referencia única y fecha UTC (RF-04/13/32, RN-24/25).

#### Scenario: Cajero autorizado confirma un pago válido

- **WHEN** el cajero con concesión presenta una orden elegible y M04 valida los datos y el resultado simulado
- **THEN** M04 conserva el pago una sola vez y correlaciona el hecho verificado que recibe M03
- **AND** M03 inicia una sola vez las 48 horas consecutivas desde el instante confirmado en UTC

#### Scenario: Escanear o ingresar una referencia

- **WHEN** el cajero autorizado escanea el Code 128 o introduce manualmente la misma referencia
- **THEN** la caja obtiene la misma orden del servidor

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
- **AND** cuando se acredita un cobro tardío M04 entrega a la conciliación de devoluciones su evidencia persistida y el vínculo verificable con el cobro acreditado

#### Scenario: Evidencia auténtica para una orden histórica

- **WHEN** caja con concesión presenta un comprobante protegido por el SAT simulado tras el vencimiento, anulación o cierre
- **THEN** se contrastan origen, orden histórica, expediente, referencia, importe, moneda e instante UTC y se conserva la evidencia una sola vez
- **AND** una repetición equivalente recupera el resultado, una referencia incompatible se rechaza y la orden actual, el estado, el cupo y el plazo permanecen intactos
- **AND** no se registra otro cobro y la solicitud queda identificada para conciliación excepcional

#### Scenario: Entregar evidencia a conciliación de devoluciones

- **WHEN** M04 evalúa la devolución de un cobro tardío acreditado incluso sobre una orden histórica
- **THEN** usa el importe, moneda, orden y expediente del registro financiero de origen y conserva esa evidencia con su resultado de conciliación
- **AND** la mera incertidumbre sin cobro acreditado permanece pendiente y no genera una devolución ni un nuevo cobro

#### Scenario: Cancelación concurrente con pago o vencimiento

- **WHEN** M03 solicita verificar una cancelación autorizada por el propietario, incluso en carrera con confirmación, vencimiento o asociación de orden
- **THEN** M04 revalida estado y evidencia financiera bajo los mismos bloqueos SQL y emite un hecho de ausencia definitiva solo cuando la acredita
- **AND** una confirmación previa o incierta conserva sus registros y el cupo correspondiente, y un cobro tardío acreditado queda en conciliación sin reabrir el cierre confirmado

#### Scenario: Recuperación del intento virtual tras una interrupción

- **WHEN** el intento virtual queda persistido con resultado incierto y se interrumpe el proceso
- **THEN** al reanudar se consulta al proveedor simulado por la misma referencia y se conserva el cupo hasta obtener evidencia suficiente
- **AND** solo un resultado definitivo compatible con la reserva permite otro intento y una acreditación tardía se deriva a conciliación, conservando evidencia sin reabrir ni reiniciar plazos

### Requirement: Auditar la operación financiera simulada

El sistema SHALL auditar emisión, consulta, preparación para impresión, intentos, confirmaciones, denegaciones y conciliación con actor interno, correlación, resultado y fecha UTC, bajo las garantías vigentes de auditoría (RF-13, RN-40, RNF-10).

#### Scenario: Resultado efectivo y ausencia de datos innecesarios

- **WHEN** una operación se confirma, rechaza, queda incierta o falla antes de concluir
- **THEN** la auditoría refleja el resultado efectivo sin DNI, credenciales ni evidencia financiera completa
- **AND** un fallo de escritura queda observable con correlación y no altera la decisión de acceso

### Requirement: Confirmar pagos virtuales simulados desde el servidor

Para nuevas solicitudes M04 SHALL ofrecer «Pagar S/ 13.40 (simulado)» al ciudadano propietario con sesión completa. SHALL validar antifalsificación, elegibilidad vigente del acta, reserva, orden, expediente, importe, moneda y evidencia del SAT simulado. SHALL mantener una copia por solicitud, 13.40 PEN y las guardas vigentes de cupo y estado (RF-03/04/13/32, RN-03/05/24–27).

#### Scenario: Pago virtual válido y acreditación atómica

- **WHEN** el propietario confirma por el botón dentro de la reserva de 15 minutos, con cargo autorizado por el SAT simulado y guardas vigentes
- **THEN** M04 registra la referencia y la fecha UTC acreditadas, y confirma de forma atómica con M03 el pago y el plazo de 48 horas
- **AND** el flujo no solicita tarjetas, cuentas ni información financiera real ni exige comparecencia en caja

#### Scenario: Pago virtual denegado

- **WHEN** falta autorización, antifalsificación o vigencia, el acta está suspendida o el cliente intenta imponer el importe, la moneda o el estado
- **THEN** la operación se rechaza sin generar cobro, modificar cupo ni iniciar plazo
- **AND** se admiten únicamente los campos de identificación de la solicitud y antifalsificación y, aun con un token válido, el rechazo de campos adicionales ocurre antes de invocar al SAT y conserva estado y asignaciones

#### Scenario: Idempotencia y concurrencia del pago virtual

- **WHEN** se repite la orden de pago o hay una carrera con otra confirmación, suspensión, cancelación o vencimiento
- **THEN** se revalida el estado persistido en las guardas SQL compartidas y solo se confirma un efecto financiero ordinario
- **AND** se auditan confirmaciones, reintentos, denegaciones e incertidumbre con la correlación del intento

#### Scenario: Constancia de pago acreditado

- **WHEN** el propietario con sesión completa solicita la constancia de un pago ordinario acreditado y confirmado
- **THEN** obtiene un PDF privado con expediente, referencia financiera, concepto, importe, estado definitivo, fecha y hora peruana y la leyenda «OPERACIÓN SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR TRIBUTARIO»
- **AND** se audita la descarga, se deniega acceso ajeno y un fallo de generación no repite ni invalida el pago
