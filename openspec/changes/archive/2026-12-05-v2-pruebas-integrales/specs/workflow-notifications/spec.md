## ADDED Requirements

### Requirement: Avisar de nuevas tareas institucionales

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-016).

#### Scenario: Contador autorizado de bandejas

- **WHEN** un perfil municipal visualiza o revisa una bandeja autorizada
- **THEN** la navegación MUST informar tareas vigentes y resaltar novedades hasta revisar la bandeja sin extender la sesión ni exponer tareas ajenas; debe respetar el movimiento reducido
- **AND** el menú muestra el número de pendientes en un círculo, con énfasis dorado para novedades y una descripción accesible sin etiqueta visual adicional
