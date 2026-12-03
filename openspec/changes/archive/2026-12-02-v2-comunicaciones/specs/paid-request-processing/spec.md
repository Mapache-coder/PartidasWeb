# Conservar el plazo y auditar la atención

## MODIFIED Requirements

### Requirement: Conservar el plazo y auditar la atención

M03 SHALL preservar la fecha límite de 48 horas consecutivas y los hitos de 24 y 36 horas calculados desde el pago confirmado, y auditar asignaciones, accesos, revisiones y resultados con correlación y datos mínimos (PD-03, RF-13/23, RN-08/31/40).

#### Scenario: Plazo y hitos tras cambios operativos

- **WHEN** el trámite entra en cola, se asigna, revisa, digitaliza o vence
- **THEN** el plazo y los hitos se calculan desde el instante original y el vencimiento no cancela automáticamente el trámite

#### Scenario: Auditoría de resultado efectivo

- **WHEN** se confirma, deniega o falla una acción de despacho o revisión
- **THEN** la auditoría conserva el resultado, actor, instante y correlación sin datos de titular ni contenido del PDF

#### Scenario: Evaluar hitos sin cambiar la atención

- **WHEN** M06 consulta un hito de una solicitud pagada para generar una alerta o escalamiento
- **THEN** usa la confirmación y el plazo originales de M03, revalida que el expediente siga abierto y deduplica el aviso según `workflow-notifications`
- **AND** ninguna comunicación altera el plazo ni cancela la atención
