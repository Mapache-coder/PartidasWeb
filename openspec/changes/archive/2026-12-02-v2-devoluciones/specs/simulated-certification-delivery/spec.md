# Exclusión entre certificación y devolución

## MODIFIED Requirements

### Requirement: Autorizar la firma simulada y revalidar el original

M05 SHALL habilitar la bandeja y «Firmar documento» solo al firmante asignado con concesión explícita. SHALL exigir separación del preparador humano, POST con antifalsificación y revalidación de pago, revisión, versión, aptitud y SHA-256 de los bytes recuperados al firmar, y comprobar que no haya una devolución incompatible (PD-07, RF-06/12, RN-11/33).

#### Scenario: Aprobar con guardas vigentes

- **WHEN** el firmante asignado y autorizado aprueba una preparación ajena habilitada y la versión exacta sigue apta, vigente e íntegra
- **THEN** se registra aprobación exclusivamente SIMULADA con revisión, actor, correlación e instante UTC

#### Scenario: Firmante indebido o acción falsificada

- **WHEN** se intenta aprobar sin concesión o asignación, desde la cuenta preparadora, sin antifalsificación o con pago o devolución incompatibles
- **THEN** se deniega sin cambiar preparación, emisión ni cupo

#### Scenario: Versión obsoleta o bytes inválidos al firmar

- **WHEN** la versión, aptitud o hash dejan de coincidir antes de la firma o antes de publicar
- **THEN** se bloquean aprobación y publicación del documento afectado, sin perder historial, pago, cupo ni plazo

### Requirement: Generar una copia final y publicarla idempotentemente

La emisión SHALL conservar el original y producir un PDF final privado, versionado e inmutable. SHALL incorporar un QR con identificador público opaco y la leyenda «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL» antes de calcular SHA-256. SHALL publicar una vez y solo tras comprobación de recuperación e integridad (PD-07, RF-06/07, RN-32/35).

#### Scenario: PDF final recuperable

- **WHEN** se comprueba la copia final
- **THEN** contiene la leyenda visible y un QR legible, su SHA-256 corresponde a los bytes almacenados y el original permanece intacto

#### Scenario: Reintento y concurrencia de publicación

- **WHEN** se reintenta una aprobación equivalente o compiten publicaciones para el mismo expediente
- **THEN** se conserva una sola emisión durable con un solo efecto de liberación de cupo y se mantiene el plazo original

#### Scenario: Fallo parcial de almacenamiento o SQL

- **WHEN** falla guardar, recuperar, verificar o confirmar una publicación antes de completarse
- **THEN** no se habilitan consulta pública positiva ni descarga y el cupo permanece ocupado
- **AND** se conserva evidencia para reintento y conciliación sin modificar archivos publicados
- **AND** el reintento reutiliza el archivo solo si coincide con el hash registrado, o guarda una nueva copia privada bajo la misma referencia pública tras revalidar la preparación

#### Scenario: Carrera con una devolución incompatible

- **WHEN** la publicación de una emisión compite con la autorización o ejecución de una devolución incompatible con esa emisión
- **THEN** M03, M04 y M05 revalidan ambas operaciones bajo guardas SQL compartidas para que no se confirmen resultados incompatibles
- **AND** se conservan los documentos y metadatos de cualquier emisión ya publicada y solo el hecho terminal autorizado libera un cupo todavía ocupado
