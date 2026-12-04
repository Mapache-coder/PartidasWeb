## MODIFIED Requirements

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
