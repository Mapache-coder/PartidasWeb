# Proposal

## Why

La documentación de análisis del sistema existe en siete archivos, pero combina listas narrativas y tablas con contenido duplicado e inconsistencias de estructura. Se necesita establecer una fuente documental completa, homogénea y verificable para que el análisis pueda servir como base confiable para el diseño y la implementación.

## What Changes

- Consolidar los siete documentos de `analisis-de-sistema/` como el conjunto oficial del análisis del sistema.
- Estructurar cada documento mediante tablas Markdown consistentes, con identificadores, descripciones y criterios o impactos cuando correspondan.
- Resolver duplicidades y discrepancias entre las secciones narrativas y tabulares, preservando la intención funcional y arquitectónica existente.
- Validar que los siete archivos estén presentes, sean legibles como Markdown y contengan la información mínima esperada para su categoría.
- Documentar una matriz de cobertura que relacione actores, historias de usuario, requisitos, atributos de calidad, restricciones, drivers arquitectónicos y requisitos no funcionales.

## Capabilities

### New Capabilities

- `analisis-sistema-documentation`: Define la estructura, cobertura y criterios de validación de los siete documentos Markdown que constituyen el análisis del sistema.

### Modified Capabilities

<!-- No existing OpenSpec capabilities are present; this change introduces the documentation capability. -->

## Impact

- Afecta exclusivamente la documentación en `analisis-de-sistema/` y los artefactos de especificación OpenSpec que formalicen su contrato.
- No modifica endpoints, modelos, vistas, dependencias ni comportamiento de ejecución de la aplicación ASP.NET Core.
- La validación añadirá comprobaciones reproducibles para detectar archivos faltantes, tablas incompletas, identificadores inconsistentes y referencias sin cobertura.
