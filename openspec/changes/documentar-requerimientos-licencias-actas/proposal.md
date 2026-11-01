# Proposal

## Why

La documentación actual describe principalmente la emisión de actas de estado civil y mantiene los requisitos funcionales distribuidos entre varios archivos. Se necesita un documento modular que consolide el alcance del sistema municipal, incorpore licencias de funcionamiento y zonificación ITSE, y deje una base extensible para nuevas capacidades sin duplicar ni reemplazar los catálogos existentes.

## What Changes

- Crear `analisis-de-sistema/requerimientos.md` como documento de requisitos de alto nivel y punto de entrada modular para el sistema municipal.
- Documentar requisitos funcionales core para licencias de funcionamiento, zonificación ITSE, pasarela SAT y registro civil.
- Documentar requisitos no funcionales y atributos de calidad con criterios verificables, manteniendo referencias a RNF, AC, RC y DA existentes cuando corresponda.
- Documentar las integraciones con RENIEC, SUNAT, pasarela de pagos y firma digital PKI/ReFirmA, incluyendo responsabilidades, datos, seguridad, errores y auditoría a nivel de diseño.
- Incorporar una sección explícita de control de cambios y futuras extensiones orientada a Spec-Driven Development.
- Mantener la coexistencia con `03-requisitos-funcionales.md`; el nuevo archivo será una consolidación modular de requisitos y no una sustitución ni una renumeración de RF-01 a RF-16.
- Actualizar el validador documental y `README.md` para reconocer el nuevo archivo, sus identificadores y su inclusión en el conjunto oficial.
- Mantener un alcance exclusivo de documentación y diseño SDD; no modificar archivos `.cs`, `.csproj`, `.sln`, APIs, dependencias ni comportamiento ejecutable.

## Capabilities

### New Capabilities

<!-- Cambio exclusivamente documental; no se introduce comportamiento ejecutable. -->

### Modified Capabilities

<!-- No se modifican especificaciones de comportamiento existentes. -->

## Impact

- Nuevo documento `analisis-de-sistema/requerimientos.md`.
- `scripts/validate-analisis-sistema.ps1` y `README.md` para incorporar el archivo y sus reglas de validación.
- Referencias documentales a requisitos funcionales, no funcionales, actores, integraciones y arquitectura existentes.
- Sin impacto en código C#, proyectos, soluciones, dependencias, APIs ni datos persistidos.
