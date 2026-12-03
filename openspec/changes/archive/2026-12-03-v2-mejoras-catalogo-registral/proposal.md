# Mejoras del catálogo registral

## Why

La consulta pública mínima y el catálogo independiente ya existen. La búsqueda autenticada y el mantenimiento de actas históricas requieren controles de titularidad, autorización y trazabilidad que conserven esas garantías.

## What Changes

- Representar los participantes registrados por acta con nombre histórico y DNI opcional. Admitir dos contrayentes y distinguir múltiples coincidencias.
- Permitir consulta autenticada por DNI y año del hecho y una alternativa por tipo, número y año registral. Mostrar nombres en resultados y trámites únicamente cuando el acceso esté autorizado.
- Incorporar actas existentes, editar metadatos, suspender y rehabilitar con capacidad explícita y auditoría. Importar Excel `.xlsx` y CSV mediante validación, confirmación y reporte. Omitir duplicados y revisar la aptitud de PDF incorporados.
- Bloquear solicitudes, cobros y nuevas emisiones incompatibles con una suspensión. Cerrar impagadas solo por ausencia definitiva acreditada y conservar pagadas, inciertas y sus mecanismos de revisión y conciliación.
- Conservar identificadores, relaciones, cupos, pagos, documentos emitidos y el catálogo ficticio de 134 actas y 100 PDF. Mantener el objetivo configurable de 1.000 actas con 75 % digitalizadas.

## Capabilities

### New Capabilities

- `registry-catalog-management` define participantes, mantenimiento, importación y auditoría del catálogo.

### Modified Capabilities

- `registro-civil-mvc-flows` agrega la consulta autenticada separada de la pública.
- `citizen-requests` exige elegibilidad vigente para nuevas solicitudes y protege los datos de titulares en el seguimiento.

## Impact

Reutilizar `ActaRegistral`, `RegistryKey`, `MvcWorkflowServices`, `RegistryOriginals`, permisos del catálogo y los servicios de auditoría y solicitudes. Mantener .NET 9, EF Core 9, el monolito modular MVC, los ocho módulos, los dos DbContext y una base física por entorno. RF-02, RF-03, RF-13, RF-17, RF-20 y RF-33. Fuera del alcance quedan inscripción de hechos civiles, rectificación legal, rediseño, cambios de pago y modificaciones a documentos emitidos.
