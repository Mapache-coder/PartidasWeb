## ADDED Requirements

### Requirement: Evaluar y confirmar una imposibilidad definitiva de emisión

M03 SHALL reutilizar atención, supervisión y subsanación para registrar propuesta, motivo, evidencia privada y evaluación administrativa con capacidad vigente y revisión actual. SHALL distinguir una incidencia subsanable de una imposibilidad definitiva acreditada y persistir esta última como hecho trazable solo tras resolver cualquier incertidumbre de certificación (RF-05/12/13/23/31, CU-03/12, RN-30).

#### Scenario: Incidencia subsanable o evidencia insuficiente

- **WHEN** una incidencia admite subsanación, falta evidencia o la evaluación administrativa se deniega
- **THEN** se conserva el historial y se usa el recorrido de revisión existente. No se declara imposibilidad definitiva ni se generan devolución, cierre financiero ni aviso definitivo

#### Scenario: Decisión definitiva autorizada

- **WHEN** la administración autorizada confirma motivo y evidencia acreditados, con revisión actual, certificación resuelta y sin emisión incompatible
- **THEN** se confirma un hecho durable e idempotente y se conservan plazo original, pago, cupo, historial e integridad documental
- **AND** la propuesta requiere trabajador asignado y uno de los cuatro motivos ordinarios vigentes. La decisión requiere `ResolverImposibilidadEmision`
- **AND** M04 recibe el vínculo si procede una evaluación por cobro acreditado, y M06 recibe el hecho para avisar al propietario. La decisión por sí sola no libera cupos ni autoriza o ejecuta devoluciones

#### Scenario: Confirmación no autorizada u obsoleta

- **WHEN** un actor sin capacidad vigente intenta declarar la imposibilidad o compiten revisiones de la misma propuesta
- **THEN** las guardas de autorización y transacción impiden estados incompatibles y conservan un único resultado definitivo auditable
