# Delta de persistencia del Registro Civil

## MODIFIED Requirements

### Requirement: Persistir expedientes y actas registrales

El sistema SHALL guardar expedientes y actas con identificadores estables, tipo de acta, estado, titulares, fechas y referencias al documento fuente. Para solicitudes ciudadanas, SHALL conservar el vínculo desde el expediente al acta existente y admitir varios expedientes por acta con unicidad de ocupación activa por solicitante y acta (RF-03/33, RN-20, PD-02).

#### Scenario: Crear expediente

- **WHEN** un ciudadano confirma una solicitud válida y obtiene cupo
- **THEN** el sistema crea un expediente único en SOL-PENDIENTE-PAGO, conserva la fecha UTC de creación y referencia el acta existente sin crearla ni modificarla

#### Scenario: Asociar acta a expediente

- **WHEN** un operador autorizado registra o valida un acta y corresponde vincularla a un expediente
- **THEN** el vínculo apunta a un expediente existente y la operación rechaza referencias inexistentes
