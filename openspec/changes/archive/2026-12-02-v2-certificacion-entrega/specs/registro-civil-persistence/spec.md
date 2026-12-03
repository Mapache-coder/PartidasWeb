# Delta de registro-civil-persistence

## MODIFIED Requirements

### Requirement: Mantener transiciones y concurrencia

El sistema SHALL aceptar únicamente transiciones de estado definidas y SHALL evitar que revisiones concurrentes sobrescriban cambios confirmados. SHALL persistir cola e historial y garantizar una asignación activa por solicitud y etapa (RF-21, RN-28/29).

#### Scenario: Transición inválida

- **WHEN** una solicitud intenta saltar a un estado no permitido
- **THEN** el sistema rechaza la transición y registra el motivo sin cambiar el estado anterior

#### Scenario: Conflicto de revisión

- **WHEN** dos operadores guardan cambios sobre la misma versión de un acta
- **THEN** el segundo guardado recibe un conflicto y debe recargar la versión vigente antes de continuar

#### Scenario: Persistir despacho sin asignación duplicada

- **WHEN** dos operaciones disputan la misma tarea pendiente
- **THEN** la confirmación conserva la unicidad, deja trazabilidad y permite recuperar la cola tras reinicio

#### Scenario: Confirmar publicación durable y liberar cupo

- **WHEN** una única emisión simulada íntegra y recuperable está lista para publicar
- **THEN** se confirma registro y efecto de cupo dentro de la misma transacción, sin modificar el plazo original
- **AND** los intentos incompletos siguen privados y pueden reconciliarse sin duplicar la emisión
