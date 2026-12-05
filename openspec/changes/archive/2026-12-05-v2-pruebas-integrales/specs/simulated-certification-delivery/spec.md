## ADDED Requirements

### Requirement: Vincular la constancia con la verificación pública

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-014).

#### Scenario: Enlace y QR apuntan al mismo destino

- **WHEN** se genera una nueva constancia
- **THEN** el enlace PDF MUST ser clicable y compartir la URL pública canónica del QR antes del cálculo de integridad; las emisiones existentes se conservan
