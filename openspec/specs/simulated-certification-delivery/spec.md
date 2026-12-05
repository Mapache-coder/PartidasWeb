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

#### Scenario: Vista previa privada de la preparación asignada

- **WHEN** el firmante pide una vista previa de la preparación vigente a su cargo
- **THEN** el servidor revalida concesión, asignación, versión, aptitud e integridad y sirve el original preparado dentro del portal con controles de respuesta privada
- **AND** la vista no constituye aprobación, publicación, entrega ni liberación de cupo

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

#### Scenario: Original primero y constancia institucional al final

- **WHEN** se genera una nueva copia simulada de una o más páginas
- **THEN** todas las páginas originales preceden a la constancia, conservando orden, dimensiones, orientación y contenido
- **AND** la constancia final presenta verde petróleo y blanco para impresión y muestra nombre institucional del firmante o un identificador institucional autorizado, la fecha y hora de aprobación identificadas como tales en horario peruano, referencia, QR y la leyenda «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL»
- **AND** la hora de publicación efectiva queda registrada por separado del instante impreso de aprobación
- **AND** para un original de una página, la primera y segunda página corresponden al anverso y al reverso al imprimir a doble cara

#### Scenario: Datos estables de la constancia al recuperar un intento

- **WHEN** una nueva emisión requiere recuperación o cambia su responsable antes de publicarse
- **THEN** se conservan la identidad, el instante y la referencia durables de esa constancia
- **AND** se verifica SHA-256 sobre todos los bytes finales, incluida la constancia y el QR, antes de publicar

#### Scenario: Escala física conservada en cada página

- **WHEN** una página original contiene un `/UserUnit` admitido
- **THEN** la copia conserva ese valor, su MediaBox, CropBox y rotación en la posición original y declara PDF 1.6 o posterior
- **AND** un original convencional conserva su escala predeterminada y, si el original tiene una sola página, la constancia conserva el mismo tamaño físico en su orientación efectiva

#### Scenario: Escala no admitida o ausente en una copia pendiente

- **WHEN** la escala del original es inválida o el visor admitido no la soporta
- **THEN** el sistema deriva la versión a revisión y audita el rechazo sin publicar ni liberar el cupo o reiniciar el plazo
- **AND** si el original es válido y la escala falta en una copia aún pendiente, la recuperación guarda una copia conforme conservando la identidad, el instante de aprobación y la referencia pública, sin modificar emisiones publicadas

#### Scenario: Imposibilidad definitiva concurrente con certificación

- **WHEN** se evalúa una imposibilidad definitiva y existe un intento de aprobación, firma simulada o publicación pendiente o incierto
- **THEN** M03 y M05 serializan la recuperación y la decisión con las guardas SQL compartidas. La decisión definitiva espera a que el intento tenga un resultado verificable
- **AND** si existe una emisión publicada durable se conserva y se deniega la decisión incompatible. Confirmada la decisión de imposibilidad, los intentos incompatibles quedan bloqueados con historial e integridad intactos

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

#### Scenario: Compatibilidad con publicaciones anteriores

- **WHEN** el propietario descarga una publicación existente o se escanea su QR tras el cambio de composición
- **THEN** se conservan los bytes, el hash, la referencia y la consulta pública mínima anteriores
- **AND** los datos nuevos de la constancia quedan sujetos al control de acceso del PDF privado

### Requirement: Auditar certificación y entrega

El sistema SHALL auditar aprobaciones, denegaciones, observaciones, publicación, consulta y descargas con resultado, actor permitido o contexto anónimo, instante UTC y correlación, bajo la política vigente (RF-13, RN-40, RNF-10).

#### Scenario: Resultado y recuperación auditables

- **WHEN** una acción resulta exitosa, se deniega o falla el archivo o la escritura
- **THEN** se refleja el resultado efectivo sin datos personales ni contenido privado, y un fallo de auditoría queda observable sin alterar el control de acceso

#### Scenario: Resultado de una vista previa institucional

- **WHEN** se solicita una vista previa del original preparado
- **THEN** se audita el acceso autorizado o denegado con actor, instante UTC, resultado y correlación, sin registrar el PDF ni su referencia privada

### Requirement: Vincular la constancia con la verificación pública

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-014).

#### Scenario: Enlace y QR apuntan al mismo destino

- **WHEN** se genera una nueva constancia
- **THEN** el enlace PDF MUST ser clicable y compartir la URL pública canónica del QR antes del cálculo de integridad; las emisiones existentes se conservan
