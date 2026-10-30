# Proposal

## Why

El análisis actual contiene ocho documentos, incluido `08-casos-de-uso.md`, pero necesita una revisión editorial y de trazabilidad para que todos compartan un formato tabular, terminología consistente y cobertura completa. Además, el repositorio no dispone de una carpeta de arquitectura que explique las decisiones estructurales mediante documentación y diagramas Mermaid, lo que dificulta revisar el diseño sin recurrir al código.

## What Changes

- Revisar y consolidar todos los documentos existentes en `analisis-de-sistema/`, incluyendo los ocho archivos actuales y el documento de casos de uso.
- Corregir formato, codificación, títulos, identificadores, referencias cruzadas y tablas Markdown sin alterar el significado aprobado.
- Añadir o completar la trazabilidad entre actores, historias, requisitos, restricciones, atributos, drivers y casos de uso.
- Crear `arquitectura/` con `arquitectura-inicial.md`, `enfoque-arquitectonico.md` y `estilo-arquitectonico.md`.
- Estructurar los tres documentos arquitectónicos mediante tablas Markdown e incorporar diagramas Mermaid legibles y coherentes con el alcance documental.
- Actualizar la documentación de entrada del repositorio para reflejar los ocho documentos de análisis y los tres documentos de arquitectura.
- Mantener el cambio exclusivamente documental: no modificar archivos C#, proyectos, dependencias, endpoints ni comportamiento de ejecución.

## Capabilities

### New Capabilities

- `analisis-sistema-documentation`: Define el conjunto completo, el formato tabular, la consistencia y la trazabilidad de los documentos de análisis del sistema, incluidos los casos de uso.
- `arquitectura-documentation`: Define la documentación arquitectónica inicial, el enfoque arquitectónico y el estilo arquitectónico mediante tablas y diagramas Mermaid.

### Modified Capabilities

<!-- No existing OpenSpec capabilities are present. -->

## Impact

- Afecta únicamente archivos Markdown de `analisis-de-sistema/`, la nueva carpeta `arquitectura/`, el README y los artefactos de planificación OpenSpec.
- No afecta APIs, modelos, vistas, configuración de .NET, dependencias NuGet ni código C#.
- La validación documental deberá cubrir ambos conjuntos de documentos y detectar referencias o diagramas incompletos sin requerir compilar la aplicación.
