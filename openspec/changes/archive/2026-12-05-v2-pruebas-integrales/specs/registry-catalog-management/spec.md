## ADDED Requirements

### Requirement: Buscar actas mediante filtros institucionales

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-015).

#### Scenario: Número y año combinados con paginación

- **WHEN** el personal autorizado filtra por número de acta o año de inscripción
- **THEN** la consulta MUST mantener estos criterios durante la paginación SQL y permitir combinarlos con los filtros existentes
