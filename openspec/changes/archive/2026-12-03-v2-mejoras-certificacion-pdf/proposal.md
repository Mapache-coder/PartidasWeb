# Mejoras de certificación PDF

## Why

La emisión simulada ya preserva originales, verifica SHA-256 y ofrece un QR público de estado mínimo. El generador actual antepone la constancia y los accesos institucionales devuelven el PDF como descarga. El incremento cambia la composición de nuevas emisiones y habilita la lectura privada en el navegador.

## What Changes

- Incorporar todas las páginas originales primero, en su orden, dimensiones, orientación y contenido. Añadir la constancia institucional al final. Una partida de una página dará un PDF de dos páginas, listo para imprimir el original en el anverso y la constancia en el reverso.
- Usar verde petróleo y blanco para una constancia legible en pantalla e impresión. Mostrar el nombre institucional del firmante original o su identificador institucional autorizado, la fecha y hora de aprobación de la firma simulada en horario peruano, referencia y QR con la leyenda «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL». Registrar la publicación efectiva por separado.
- Calcular SHA-256 sobre la copia definitiva, verificar su recuperación e integridad antes de publicar y preservar idempotencia, almacenamiento privado, versiones y recuperación.
- Reutilizar las rutas privadas de trabajadores y firmantes para vista previa con autorización y auditoría. Conservar la descarga privada del ciudadano y la compatibilidad de los QR y PDF previos.

## Capabilities

### New Capabilities

El incremento amplía las capacidades vigentes de certificación y atención.

### Modified Capabilities

- `simulated-certification-delivery` describe composición, constancia, verificación pública compatible y vista previa del firmante.
- `paid-request-processing` describe la vista previa privada del personal asignado.

## Impact

Reutilizar `PdfEmisionSimulada`, `CertificacionSimulada`, `PrivateRegistryFiles`, `AtencionPagadaService`, PDFsharp y ZXing. Mantener .NET 9, EF Core 9, MVC modular, ambos DbContext y una sola base física. Referencias RF-06/07/12/13/27/31, HU-05/06/27/31 y CU-04/14. Quedan fuera la firma criptográfica real, el cambio de emisiones publicadas, la pasarela virtual y el rediseño general.
