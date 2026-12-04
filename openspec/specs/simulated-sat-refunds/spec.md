# simulated-sat-refunds Specification

## Purpose
Gestionar devoluciones ficticias de cobros acreditados con autorización separada de caja, uso único, seguimiento privado y trazabilidad.

## Requirements

### Requirement: Evaluar devoluciones con evidencia de cobro

M04 SHALL vincular la evaluación a un cobro simulado acreditado y conservar el expediente, motivo, evidencia privada, beneficiario, importe y moneda históricos. SHALL derivar esos datos en servidor y excluir casos sin cobro demostrado y emisiones incompatibles (RF-24, RN-36, CT-15).

#### Scenario: Solicitud pagada sin solución

- **WHEN** el operador asignado aporta motivo y evidencia de imposibilidad para una solicitud con cobro confirmado y sin emisión incompatible
- **THEN** el motivo y la evidencia alimentan la evaluación existente. La evaluación ordinaria que se basa en imposibilidad definitiva exige la decisión administrativa acreditada en M03 y se vincula una sola vez al cobro, con el beneficiario y el importe histórico

#### Scenario: Cobro tardío pendiente de conciliación

- **WHEN** existe evidencia tardía auténtica vinculada a una orden, incluso histórica, y a su expediente
- **THEN** M04 conserva el caso para conciliación y exige acreditar el cobro y resolver discrepancias antes de autorizar una devolución
- **AND** la evidencia no genera otro cobro, reapertura, sustitución de orden, plazo ni reserva nueva

#### Scenario: Pago no acreditado o evidencia incompatible

- **WHEN** el pago es fallido, incierto o la evidencia no corresponde al cobro, orden, importe, moneda o expediente
- **THEN** no se autoriza la devolución y se conserva la evidencia existente para su revisión

#### Scenario: Desistimiento o vencimiento del plazo de atención

- **WHEN** el ciudadano desiste después del pago o transcurren las 48 horas
- **THEN** esos hechos por sí solos no autorizan ni ejecutan una devolución
- **AND** cualquier evaluación requiere el cobro acreditado, motivo, evidencia y guardas de elegibilidad vigentes

#### Scenario: Motivos controlados y evidencia de devolución

- **WHEN** se inicia una nueva evaluación
- **THEN** se exige justificación, evidencia y un motivo del catálogo aprobado, sea documento físico irrecuperable, documento ilegible no subsanable, inconsistencia registral no subsanable, imposibilidad definitiva de emisión acreditada, cobro duplicado acreditado o cobro tardío sobre solicitud cerrada
- **AND** el servidor verifica la elegibilidad, excluye observaciones subsanables y devoluciones ordinarias de emisiones correctas y exige evidencia de un cobro distinto para clasificar un duplicado
- **AND** el historial conserva las categorías y evidencias anteriores

#### Scenario: Motivo excepcional revalidado con evidencia persistida

- **WHEN** se evalúa, autoriza o ejecuta una devolución excepcional nueva
- **THEN** «Cobro tardío sobre solicitud cerrada» requiere un hecho durable de cierre definitivo con fecha UTC estrictamente anterior a la del cobro acreditado
- **AND** «Cobro duplicado acreditado» requiere otro cobro distinto acreditado en el expediente y permite conciliar el adicional en un trámite activo conservando su pago ordinario, estado, plazo y cupo
- **AND** se rechaza una categoría incompatible con los hechos, se preserva el historial y se conserva la compatibilidad de evaluaciones históricas sin categoría

#### Scenario: Vinculación de la decisión definitiva con la devolución vigente

- **WHEN** llega una decisión definitiva de imposibilidad y las guardas financieras vigentes acreditan un cobro elegible
- **THEN** se reutiliza el expediente y la evaluación por cobro, preservando la separación de roles, idempotencia y condiciones de liberación de cupo
- **AND** si falta un cobro elegible, la decisión no genera devolución automática ni una segunda evaluación equivalente. La conciliación excepcional conserva sus reglas y evidencia

### Requirement: Autorizar separadamente y emitir una orden simulada

M04 SHALL exigir sesión institucional y concesión explícita de administrador para autorizar o denegar con motivo. Para órdenes históricas SHALL conservar Code 128 de uso único e importe histórico para el beneficiario autorizado. Las nuevas autorizaciones SHALL quedar disponibles para ejecución virtual sin entrega presencial de código. Las escrituras MVC SHALL exigir antifalsificación y revisión vigente (PD-04, RF-24/25, RN-37/39).

#### Scenario: Autorización motivada y consulta de orden

- **WHEN** el administrador autorizado aprueba una evaluación elegible del flujo histórico y el beneficiario propietario consulta su orden autorizada con sesión completa
- **THEN** la decisión queda registrada y se entrega la misma orden simulada con referencia opaca, datos mínimos de beneficiario e importe histórico
- **AND** la autorización conserva el cupo que siga ocupado
- **AND** el código vence a los siete días calendario y su vencimiento no cancela la devolución autorizada

#### Scenario: Reimpresión, recuperación y reemisión

- **WHEN** el propietario consulta o imprime nuevamente su orden histórica autorizada
- **THEN** recupera el mismo código y su vencimiento
- **AND** un administrador autorizado puede reemitir solo tras invalidar ese código y verificar que no existe devolución completada ni intento incierto

#### Scenario: Denegación motivada

- **WHEN** el administrador autorizado deniega la evaluación con motivo
- **THEN** persiste la decisión sin habilitar orden, cerrar o reabrir el expediente ni liberar el cupo
- **AND** solo se permite reevaluar con nueva evidencia, conservando la denegación y su historial

#### Scenario: Decisión no autorizada o revisión obsoleta

- **WHEN** se intenta decidir sin el rol y la concesión requeridos, sin motivo, con revisión obsoleta o sin antifalsificación válida
- **THEN** se deniega sin modificar la evaluación ni emitir una orden

#### Scenario: Autorización virtual y bandeja privada de ejecución

- **WHEN** un administrador autorizado aprueba una nueva devolución elegible con motivo y evidencia
- **THEN** se registra la decisión, el propietario consulta únicamente su propio estado y la operación queda en la bandeja de Cajeros SAT con concesión vigente
- **AND** el autorizador queda excluido de la ejecución, no se emite código de presentación y un cupo todavía ocupado se conserva mientras corresponda

### Requirement: Ejecutar una sola devolución autorizada

M04 SHALL exigir un Cajero SAT con concesión vigente y distinto del aprobador. SHALL validar beneficiario, autorización u orden histórica, estado, cobro, importe y moneda en servidor. SHALL persistir el efecto financiero único y su efecto M03 en una transacción SQL, consumiendo el código únicamente si corresponde al flujo histórico (PD-04, RF-26, RN-37/38, CT-16).

#### Scenario: Caja ejecuta devolución válida

- **WHEN** un cajero autorizado distinto del aprobador registra el uso de la orden histórica autorizada y se acreditan beneficiario y cobro con los datos vigentes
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

#### Scenario: Ejecución virtual y recuperación desde la bandeja

- **WHEN** un Cajero SAT elegible y distinto del aprobador ejecuta o recupera una devolución virtual autorizada
- **THEN** valida el vínculo y los datos vigentes en servidor sin usar código presencial y devuelve únicamente el importe íntegro del cobro acreditado
- **AND** un intento incierto se recupera con la clave original y como máximo se consolida un comprobante por cobro, aun con concurrencia o cambio de cajero
- **AND** el cupo solo se libera una vez si todavía está ocupado y se satisfacen las condiciones de cierre, y se conserva el historial sin reabrir expedientes cerrados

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

#### Scenario: Mostrar acciones del caso de devolución propio

- **WHEN** el ciudadano consulta un trámite propio
- **THEN** solo ve «Consultar devolución» si hay un caso asociado, incluidos los casos excepcionales de cobros tardíos o adicionales, con independencia del estado principal del expediente
- **AND** solo ve «Descargar constancia de devolución» para cada caso completado y acreditado, con las mismas guardas de servidor en accesos directos

### Requirement: Descargar una constancia privada de devolución completada

M04 SHALL habilitar la constancia únicamente para el propietario con sesión completa y una devolución completada y acreditada. SHALL generar el PDF a partir de la evidencia persistida, auditar el acceso y conservar el resultado financiero ante un fallo de generación (RF-13/25/26).

#### Scenario: Descargar comprobante definitivo de devolución

- **WHEN** el propietario solicita una constancia de devolución completada
- **THEN** obtiene un PDF privado con expediente, referencia financiera, concepto, importe, estado definitivo, fecha y hora peruana y la leyenda «OPERACIÓN SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR TRIBUTARIO»
- **AND** se deniega el acceso ajeno o previo al cierre y el PDF no incluye nueva firma ni QR
