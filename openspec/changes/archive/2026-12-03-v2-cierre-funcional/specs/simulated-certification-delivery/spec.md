## MODIFIED Requirements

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
