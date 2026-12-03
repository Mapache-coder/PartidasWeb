# simulated-certification-delivery Specification

## Purpose
Aprobar, publicar y entregar copias simuladas con integridad verificable, control de propiedad y consulta pública mínima.

## Requirements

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

### Requirement: Descargar en privado y consultar emisión en público

M05 SHALL comprobar sesión completa, propiedad, publicación durable e integridad antes de descargar. El QR público SHALL mostrar solo estado y modo simulado, con una respuesta neutral ante ausencia de evidencia, sin datos personales ni enlaces de descarga (RF-07/27, RN-11/34/35).

#### Scenario: Descarga y redescarga del solicitante

- **WHEN** el solicitante autenticado accede a su emisión durable recuperable y con hash válido
- **THEN** descarga los mismos bytes, sin crear emisión ni alterar pago, plazo o cupo

#### Scenario: Acceso ajeno o archivo alterado

- **WHEN** un usuario ajeno o con sesión incompleta pide el archivo, o la recuperación o integridad falla
- **THEN** se deniega sin revelar el archivo ni su referencia privada

#### Scenario: Consulta por QR y alcance de la integridad

- **WHEN** se consulta el identificador público de una emisión registrada
- **THEN** se muestra estado y modo de demostración sin identificar al titular o solicitante y sin descarga
- **AND** la consulta distingue la existencia de emisión de la comprobación de bytes y de una firma criptográfica

### Requirement: Auditar certificación y entrega

El sistema SHALL auditar aprobaciones, denegaciones, observaciones, publicación, consulta y descargas con resultado, actor permitido o contexto anónimo, instante UTC y correlación, bajo la política vigente (RF-13, RN-40, RNF-10).

#### Scenario: Resultado y recuperación auditables

- **WHEN** una acción resulta exitosa, se deniega o falla el archivo o la escritura
- **THEN** se refleja el resultado efectivo sin datos personales ni contenido privado, y un fallo de auditoría queda observable sin alterar el control de acceso
