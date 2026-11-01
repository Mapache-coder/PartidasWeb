# Proposal

## Why

La documentación actual cubre requisitos, arquitectura modular y vistas C4, pero presenta brechas de diseño para un sistema municipal operable: las integraciones con RENIEC y Firma Digital no están modeladas, el almacenamiento documental y sus respaldos no tienen una especificación dedicada, y los flujos de error, seguridad operativa y recuperación son incompletos. Una auditoría documental permite detectar y corregir inconsistencias antes de convertir el diseño SDD en una base de implementación.

## What Changes

- Auditar `analisis-de-sistema/` y `arquitectura/`, incluyendo C1, C2 y C3, contra una matriz de consistencia de identificadores, actores, flujos, integraciones y cualidades.
- Corregir inconsistencias entre requisitos funcionales, casos de uso, matriz de cobertura, módulos y vistas C4.
- Completar el contexto y las fronteras de integración para RENIEC, SAT y Firma Digital, distinguiendo sistemas externos, adaptadores, contratos, errores y auditoría.
- Especificar el almacenamiento de archivos para actas, evidencias, documentos firmados y resultados OCR, incluyendo integridad, metadatos, retención y control de acceso.
- Crear, si la auditoría confirma la brecha, documentos Markdown para gestión de errores, flujos de seguridad, respaldo y recuperación, y contratos de integraciones externas.
- Mantener tablas Markdown, diagramas Mermaid y trazabilidad SDD.
- Ampliar el validador documental y el README solo cuando sea necesario para cubrir los nuevos documentos.
- Mantener alcance exclusivo de documentación y diseño; no modificar código C#, proyectos, soluciones ni dependencias.

## Capabilities

### New Capabilities

<!-- El cambio no introduce comportamiento ejecutable; es exclusivamente documental y de diseño SDD. -->

### Modified Capabilities

<!-- No existen especificaciones principales de comportamiento en el repositorio. -->

## Impact

- Documentos existentes en `analisis-de-sistema/` y `arquitectura/`, incluidas las vistas C4.
- Posibles nuevos documentos Markdown para errores, seguridad operativa, almacenamiento y respaldo, e integraciones externas.
- `scripts/validate-analisis-sistema.ps1` y `README.md`, si la auditoría requiere ampliar el conjunto validado.
- Sin cambios en APIs, modelos, dependencias, archivos `.cs`, `.csproj` o `.sln`.
