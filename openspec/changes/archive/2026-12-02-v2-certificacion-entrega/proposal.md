# Propuesta

## Why

La atención pagada ya entrega una referencia preparada y revalidada para firma. Los expedientes necesitan una aprobación simulada, una publicación durable y dos consultas diferenciadas para descarga privada y verificación pública.

## What Changes

- Habilitar una bandeja para firmantes asignados con permiso explícito. Separar al firmante del trabajador que preparó el expediente y revalidar asignación, pago, versión, aptitud y bytes al pulsar «Firmar documento».
- Generar un PDF final independiente, privado e inmutable con QR de identificador público opaco y la leyenda «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL». Incorporar QR y leyenda antes de calcular SHA-256.
- Publicar una sola vez, con reintentos idempotentes y recuperación de fallos de archivo o SQL. Liberar el cupo únicamente tras publicación durable. Conservar el plazo original.
- Permitir descarga únicamente al solicitante autorizado. La consulta pública por QR muestra estado y modo de demostración sin datos personales ni descarga. La comprobación del hash acredita integridad respecto del registro.
- Auditar operaciones, denegaciones y resultados. Quedan fuera firma criptográfica, DNIe, ReFirma, certificados, OCR y devoluciones operativas.

## Capabilities

### New Capabilities

- `simulated-certification-delivery` cubre la aprobación, el PDF final, la publicación, la descarga y la consulta de emisión.

### Modified Capabilities

- `registro-civil-mvc-flows` habilita bandeja de firma, descarga privada y consulta pública de emisión.
- `registro-civil-persistence` añade las guardas de concurrencia y recuperación de publicación durable.
- `citizen-requests` vincula la liberación idempotente por publicación al hecho autorizado de M05.

## Impact

- Usar los contratos CT-17/18/19/26 sobre M03, M05 y el almacén privado. Conservar .NET 9, EF Core 9, monolito ASP.NET Core MVC, una base física por entorno y ambos DbContext e historiales.
- Añadir una migración incremental en AuditoriaDbContext y configurar el origen canónico del QR por entorno. Usar PDFsharp para la copia y ZXing.Net para el QR.
- Reutilizar el catálogo archivado de 134 actas y 100 PDF. Trazabilidad RF-06/07/12/13/23/27/31, RN-11/32–35/39/40, HU-05/06/27/31, CU-04/14, CP-06/07/23/27/31 y PD-01/03/07.
