# Diseño

## Context

M03 conserva el pago, la preparación, el cupo y el plazo inicial. La referencia preparada entrega la versión exacta y las revisiones observadas. M05 controla la aprobación simulada, la emisión, la publicación y las dos consultas de entrega.

## Goals / Non-Goals

Habilitar firma simulada y entrega privada con evidencia pública mínima. Se excluyen firma criptográfica, DNIe, ReFirma, certificados, OCR y devoluciones operativas.

## Decisions

- **Bandeja y separación.** La bandeja muestra preparaciones pendientes asignadas al firmante con sesión institucional y concesión explícita CT-18/PER-30/32. Reutilizar las guardas de asignación vigentes. Si la preparación tiene trabajador, su identificador debe diferir del firmante. Las acciones directas aplican las mismas guardas y los POST exigen antifalsificación.
- **Revalidación al firmar.** Conservar revisiones de preparación y original. En el comando «Firmar documento», volver a comprobar rol, concesión, asignación, separación, pago ordinario, versión exacta, vigencia, aptitud y SHA-256 de los bytes leídos del almacén privado. Usar los bytes de esa lectura para generar la copia. Antes de confirmar la publicación, reevaluar las revisiones, las guardas financieras y la integridad de la salida. Una versión invalidada impide publicar y conserva el expediente, el plazo y el historial de atención.
- **PDF final.** Reservar una referencia opaca de emisión con unicidad SQL. Usar PDFsharp 6.2.4 (MIT) para importar las páginas originales y añadir una portada visible, y ZXing.Net 0.16.11 (Apache-2.0) para el QR. Configurar `Certificacion__UrlPublicaBase` por entorno con la URL canónica de la aplicación. El QR conduce a `MesaPartes/Validar` y se genera sin confiar en cabeceras de la solicitud. Calcular SHA-256 sobre la copia que ya contiene la portada y el QR. Crear el archivo privado de forma exclusiva, forzar su escritura y verificar recuperación, tamaño e integridad.
- **Publicación recuperable.** Persistir la aprobación reservada, el archivo verificado y la publicación como etapas del mismo intento, vinculadas al expediente, la preparación, la referencia, las revisiones y la clave idempotente. Al reintentar, reutilizar el archivo si conserva el hash registrado. Si falta o está alterado, crear otro archivo privado inmutable con la misma referencia pública después de revalidar el original. Confirmar la publicación y el hecho M03 que libera el cupo en una sola transacción SQL. Mientras esa transacción no se confirme, conservar cupo y plazo y mantener el intento fuera de ambas consultas. Los archivos privados escritos antes de un fallo SQL pueden requerir conciliación operativa.
- **Consultas.** Descargar solo con sesión ciudadana completa, propiedad, publicación durable e integridad comprobada. La respuesta pública usa exclusivamente el identificador opaco y metadatos mínimos del registro de emisión. La verificación de SHA-256 corresponde a bytes comparados con el registro. Un QR por sí solo acredita el estado de la emisión registrada y no afirma autenticidad de una copia arbitraria ni firma criptográfica.
- **Auditoría y persistencia.** Conservar modo SIMULADO, versión, actor interno, correlación y fecha UTC de cada aprobación y publicación. Registrar denegaciones, invalidaciones y descargas con datos mínimos. La migración incremental de AuditoriaDbContext añade `EmisionesSimuladas`, con restricciones de emisión única, versión y referencia. Se mantienen la misma base física y ambos historiales.

## Configuración operativa

Definir la URL pública canónica en cada entorno. Si el catálogo privado contiene archivos huérfanos de intentos interrumpidos, su conciliación debe excluir las referencias verificadas o publicadas.
