# Proposal

## Why

La documentación actual mezcla el dominio de Registro Civil con requisitos de Licencias de Funcionamiento y Zonificación ITSE, además de conservar una complejidad de seguridad, notificaciones e integraciones superior al alcance semestral solicitado. Esta auditoría busca dejar un diseño SDD coherente, acotado y mantenible exclusivamente para actas de nacimiento, matrimonio y defunción.

## What Changes

- **BREAKING** Eliminar de todos los documentos de `analisis-de-sistema/` y `arquitectura/` los módulos, historias, requisitos, actores, referencias, diagramas y trazas asociados a Licencias de Funcionamiento, Zonificación ITSE y SUNAT.
- Actualizar `01-actores.md` para asignar al ACT-02 la digitalización, escaneo y revisión OCR de actas físicas de matrimonio y defunción, y tipificar ACT-05, ACT-06 y ACT-07 como fronteras de servicios interoperables y tercerizados.
- Actualizar `02-historias-de-usuario.md` para validar HU-07 bajo ACT-02 y agregar HU-13 para autoregistro ciudadano y recuperación de contraseña.
- Actualizar `03-requisitos-funcionales.md` manteniendo RF-16 con OCR ejecutado mediante Azure Functions, simplificando RF-11 a RF-13 a autenticación estándar por roles y auditoría básica, y reduciendo RF-15 a alertas en pantalla.
- Incorporar la prevención de duplicidad de actas mediante índice único compuesto `(TipoActa, NumeroActa, Anio)` y coincidencia de titulares/DNI.
- Reescribir `requerimientos.md` para que su catálogo modular solo cubra Registro Civil, sus tres tipos de acta, OCR, pagos, firma, búsqueda, entrega, autenticación estándar y controles documentales.
- Auditar y sincronizar casos de uso, requisitos no funcionales, errores, seguridad, respaldo, almacenamiento, integraciones y vistas C4 para eliminar restos del alcance excluido.
- Actualizar el validador documental, sus identificadores esperados y `README.md` para reflejar el nuevo conjunto limpio, incluyendo HU-13 y los identificadores de duplicidad.
- Mantener alcance exclusivo de documentación y diseño SDD; no modificar archivos `.cs`, `.csproj`, `.sln`, dependencias ni comportamiento ejecutable.

## Capabilities

### New Capabilities

<!-- Cambio exclusivamente documental; no se introduce comportamiento ejecutable. -->

### Modified Capabilities

<!-- No existen especificaciones OpenSpec de comportamiento que deban modificarse. -->

## Impact

- Todos los Markdown de `analisis-de-sistema/`, `arquitectura/` y `arquitectura/C4/`.
- `scripts/validate-analisis-sistema.ps1` y `README.md`.
- Artefactos de este cambio OpenSpec.
- No hay impacto en código C#, proyectos, soluciones, APIs, dependencias ni bases de datos.
