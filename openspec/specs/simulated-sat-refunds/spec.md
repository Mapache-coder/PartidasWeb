# simulated-sat-refunds Specification

## Purpose
Gestionar devoluciones ficticias de cobros acreditados con autorización separada de caja, uso único, seguimiento privado y trazabilidad.

## Requirements

### Requirement: Evaluar devoluciones con evidencia de cobro

M04 SHALL vincular la evaluación a un cobro simulado acreditado y conservar el expediente, motivo, evidencia privada, beneficiario, importe y moneda históricos. SHALL derivar esos datos en servidor y excluir casos sin cobro demostrado y emisiones incompatibles (RF-24, RN-36, CT-15).

#### Scenario: Solicitud pagada sin solución

- **WHEN** el operador asignado aporta motivo y evidencia de imposibilidad para una solicitud con cobro confirmado y sin emisión incompatible
- **THEN** se registra una evaluación vinculada al cobro, con el beneficiario y el importe histórico

#### Scenario: Cobro tardío pendiente de conciliación

- **WHEN** existe evidencia tardía auténtica vinculada a una orden, incluso histórica, y a su expediente
- **THEN** M04 conserva el caso para conciliación y exige acreditar el cobro y resolver discrepancias antes de autorizar una devolución
- **AND** la evidencia no genera otro cobro, reapertura, sustitución de orden, plazo ni reserva nueva

#### Scenario: Pago no acreditado o evidencia incompatible

- **WHEN** el pago es fallido, incierto o la evidencia no corresponde al cobro, orden, importe, moneda o expediente
- **THEN** no se autoriza la devolución y se conserva la evidencia existente para su revisión

### Requirement: Autorizar separadamente y emitir una orden simulada

M04 SHALL exigir sesión institucional y concesión explícita de administrador para autorizar o denegar con motivo. SHALL emitir al beneficiario autorizado una orden identificada como simulación, por el importe histórico y con Code 128 opaco de uso único. Las escrituras MVC SHALL exigir antifalsificación y revisión vigente (PD-04, RF-24/25, RN-37/39).

#### Scenario: Autorización motivada y consulta de orden

- **WHEN** el administrador autorizado aprueba una evaluación elegible y el beneficiario propietario consulta su orden autorizada con sesión completa
- **THEN** la decisión queda registrada y se entrega la misma orden simulada con referencia opaca, datos mínimos de beneficiario e importe histórico
- **AND** la autorización conserva el cupo que siga ocupado
- **AND** el código vence a los siete días calendario y su vencimiento no cancela la devolución autorizada

#### Scenario: Reimpresión, recuperación y reemisión

- **WHEN** el propietario consulta o imprime nuevamente su orden autorizada
- **THEN** recupera el mismo código y su vencimiento
- **AND** un administrador autorizado puede reemitir solo tras invalidar ese código y verificar que no existe devolución completada ni intento incierto

#### Scenario: Denegación motivada

- **WHEN** el administrador autorizado deniega la evaluación con motivo
- **THEN** persiste la decisión sin habilitar orden, cerrar o reabrir el expediente ni liberar el cupo
- **AND** solo se permite reevaluar con nueva evidencia, conservando la denegación y su historial

#### Scenario: Decisión no autorizada o revisión obsoleta

- **WHEN** se intenta decidir sin el rol y la concesión requeridos, sin motivo, con revisión obsoleta o sin antifalsificación válida
- **THEN** se deniega sin modificar la evaluación ni emitir una orden

### Requirement: Ejecutar una sola devolución autorizada

M04 SHALL exigir un Cajero SAT con concesión de devolución y distinto del aprobador. SHALL validar beneficiario, orden, estado, cobro, importe y moneda en servidor, y consumir la orden junto con el comprobante único y el efecto M03 en una transacción SQL (PD-04, RF-26, RN-37/38, CT-16).

#### Scenario: Caja ejecuta devolución válida

- **WHEN** un cajero autorizado distinto del aprobador registra el uso de la orden autorizada y se acreditan beneficiario y cobro con los datos vigentes
- **THEN** se guarda un comprobante simulado con referencia y fecha UTC, se consume la orden y M03 libera el cupo si sigue ocupado
- **AND** el importe equivale al total acreditado del cobro

#### Scenario: Reintento o ejecución concurrente

- **WHEN** se repite un comando equivalente o dos operaciones compiten por devolver el mismo cobro
- **THEN** el reintento idempotente recupera el resultado original y cualquier intento distinto de duplicarlo se rechaza con un solo efecto financiero y de cupo

#### Scenario: Recuperar el mismo intento desde otra caja

- **WHEN** otro Cajero SAT con permiso vigente y distinto del autorizador recupera un intento incierto, incluso si se revocó el permiso al iniciador o compiten varios cajeros
- **THEN** reanuda la clave original tras verificar al beneficiario y obtiene un único resultado confirmado bajo transacción SQL
- **AND** se preserva el evento del iniciador, se audita por separado al ejecutor final y la reemisión permanece bloqueada mientras el resultado es incierto

#### Scenario: Código insuficiente o separación incumplida

- **WHEN** se presenta solo el código sin verificación del beneficiario, una orden desconocida o no autorizada, datos incompatibles, un cajero sin concesión o el mismo administrador que aprobó
- **THEN** se deniega sin consumir la orden ni liberar cupo

#### Scenario: Devolución de un cobro tardío con expediente cerrado

- **WHEN** se completa una devolución excepcional autorizada para un cobro acreditado cuyo expediente ya está cerrado
- **THEN** se registra el resultado financiero sin reabrir el expediente, recrear un cupo liberado, reiniciar el plazo o alterar documentos emitidos

#### Scenario: Cobro tardío distinto del pago ordinario

- **WHEN** se completa la devolución de un cobro tardío distinto del pago ordinario que financia un trámite activo o entregado
- **THEN** se conserva el pago ordinario y su trámite, incluido el cupo correspondiente si sigue activo o la emisión publicada si ya fue entregado

#### Scenario: Múltiples cobros tardíos acreditados

- **WHEN** un expediente tiene varios cobros tardíos distintos acreditados y elegibles para devolución
- **THEN** se completan una sola vez por cobro y en cualquier orden, conservando todos los registros financieros
- **AND** el cupo se libera una sola vez cuando se resuelve el último cobro pendiente y se cumplen las condiciones de cierre, sin reapertura ni recreación de cupos

#### Scenario: Falla una escritura en la ejecución

- **WHEN** falla el consumo, el registro del comprobante o el efecto sobre M03 antes de confirmar la transacción
- **THEN** no existe devolución completada ni liberación parcial y el reintento puede comprobar el estado persistido antes de ejecutar
- **AND** un intento reservado que sigue incierto impide reemitir y conserva el cupo hasta resolver su ejecución

### Requirement: Restringir seguimiento y conservar auditoría de devolución

El seguimiento ciudadano SHALL exigir sesión completa y propiedad. M04 SHALL conservar el historial y auditar decisiones, accesos, denegaciones, conciliaciones, conflictos y resultados con actor interno, referencia segura, correlación y fecha UTC (RF-13/24–26, RN-40).

#### Scenario: Consulta propia o ajena

- **WHEN** se consulta el estado o la orden por ruta directa
- **THEN** solo el solicitante con sesión completa accede al estado propio y solo el beneficiario autorizado accede a la orden autorizada
- **AND** la denegación no revela datos ni existencia del recurso

#### Scenario: Resultado efectivo y datos mínimos

- **WHEN** una operación se confirma, se deniega, falla o permanece en conciliación
- **THEN** se conserva su resultado efectivo sin incluir DNI, códigos utilizables ni evidencia privada en los registros de auditoría
- **AND** un fallo de auditoría queda observable y no convierte un rechazo o una transacción sin confirmar en éxito
