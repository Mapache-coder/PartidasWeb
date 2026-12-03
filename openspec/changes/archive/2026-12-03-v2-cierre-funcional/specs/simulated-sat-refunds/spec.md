## MODIFIED Requirements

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
