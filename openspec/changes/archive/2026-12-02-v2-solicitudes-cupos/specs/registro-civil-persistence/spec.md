# Delta de persistencia del Registro Civil

## MODIFIED Requirements

### Requirement: Persistir expedientes y actas registrales

El sistema SHALL conservar identificadores estables, tipo, estado, titulares, fechas y referencia fuente cuando exista. El acta SHALL persistir independientemente del expediente, admitir actas físicas sin archivo y preservar relaciones históricas verificadas (RF-02/20, RN-20, PD-06/10). La solicitud SHALL referenciar un acta existente y admitir múltiples expedientes por acta con unicidad de ocupación activa por solicitante y acta (RF-03/33, PD-02).

#### Scenario: Crear expediente

- **WHEN** un ciudadano confirma una solicitud válida y obtiene cupo
- **THEN** el sistema crea un expediente único en SOL-PENDIENTE-PAGO, conserva la fecha UTC de creación y referencia el acta existente sin crearla ni modificarla

#### Scenario: Asociar acta a expediente

- **WHEN** se conserva o registra un vínculo permitido entre un acta y un expediente
- **THEN** ambos recursos existen, el vínculo conserva sus identificadores y se rechazan referencias inexistentes

#### Scenario: Indexar un acta física independiente

- **WHEN** el personal con concesión registra un acta física con clave válida y sin archivo ni expediente
- **THEN** se guarda un registro indexado independiente y queda disponible para consulta según su visibilidad

#### Scenario: Preservar datos en la transición

- **WHEN** se migra un catálogo heredado con actas y expedientes asociados
- **THEN** se conservan los identificadores, asociaciones verificadas y los historiales de ambos contextos, y las colisiones o asociaciones ambiguas requieren revisión antes de consolidar el cambio
