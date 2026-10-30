# Design

## Context

El repositorio contiene ocho documentos de análisis ya tabulados, pero requieren revisión de formato, codificación, títulos y cobertura. Existe además un validador documental previo para siete archivos que deberá ampliarse sin convertir este cambio en una modificación de código C#. La solución actual se describe como ASP.NET Core MVC .NET 9, SQL Server, Redis y Azure; esos elementos se documentarán como contexto arquitectónico, no como cambios de implementación. Véase `proposal.md` para la motivación y las especificaciones para el contrato.

## Goals / Non-Goals

**Goals:**

- Revisar los ocho documentos de análisis como un conjunto, incluyendo casos de uso.
- Mantener una fuente tabular única con identificadores y referencias consistentes.
- Crear tres documentos arquitectónicos independientes, cada uno con tablas y Mermaid.
- Extender la validación para cubrir archivos, tablas, referencias y bloques Mermaid.
- Mantener la documentación legible en UTF-8 y verificable localmente.

**Non-Goals:**

- Cambiar la solución ASP.NET Core, archivos C#, proyectos, paquetes o configuración de ejecución.
- Implementar integraciones, módulos, bases de datos, despliegues o decisiones arquitectónicas ejecutables.
- Introducir microservicios, nuevas tecnologías o requisitos de negocio no presentes en el análisis.

## Decisions

### Separar análisis y arquitectura

Se conservará `analisis-de-sistema/` para requisitos y comportamiento del dominio, y se creará `arquitectura/` para contexto, decisiones y estilo. Esta separación permite evolucionar las vistas arquitectónicas sin mezclar contratos funcionales con explicaciones de diseño.

**Alternativa considerada:** un documento arquitectónico único (rechazado por mezclar niveles de decisión y dificultar la revisión incremental).

### Consolidar sin duplicar significado

Cada categoría tendrá una tabla principal y referencias explícitas a otros identificadores. Se conservará la intención de los registros actuales, resolviendo conflictos editoriales mediante una forma canónica y registrando cualquier ambigüedad que no pueda inferirse.

**Alternativa considerada:** conservar listas y tablas en paralelo (rechazado porque permite divergencias).

### Mermaid como representación declarativa

Cada documento arquitectónico incluirá un diagrama Mermaid adecuado a su vista: contexto y límites en la arquitectura inicial, decisiones o flujo en el enfoque, y módulos/dependencias en el estilo. Los nombres de nodos se mantendrán alineados con las tablas y no referenciarán clases o archivos C#.

**Alternativa considerada:** imágenes binarias o diagramas externos (rechazado por falta de versionabilidad y revisión textual).

### Validación documental extendida

El validador existente se ampliará para aceptar ocho documentos de análisis y tres arquitectónicos, comprobar tablas e identificadores, validar referencias cruzadas y exigir un bloque Mermaid por documento arquitectónico. Se conservará la ejecución local mediante PowerShell y se documentará el comando actualizado en README.

**Alternativa considerada:** validación manual exclusiva (rechazada por riesgo de regresiones) o dependencia de un servicio externo (innecesaria para documentación local).

## Risks / Trade-offs

- [Riesgo] La normalización puede revelar discrepancias de contenido entre documentos → priorizar los registros existentes y marcar decisiones no resolubles como pendientes documentados.
- [Riesgo] Mermaid puede renderizarse de forma distinta entre visores → usar sintaxis estándar, diagramas pequeños y nombres consistentes.
- [Riesgo] El validador puede bloquear futuras ampliaciones válidas → centralizar listas y reglas en el script y actualizar la especificación cuando cambie el contrato documental.
- [Riesgo] La documentación arquitectónica se interprete como implementación comprometida → declarar en cada documento su carácter descriptivo y mantener explícito el alcance sin cambios C#.

## Migration Plan

1. Revisar y consolidar los ocho archivos de `analisis-de-sistema/`.
2. Crear los tres archivos de `arquitectura/` con tablas y diagramas Mermaid.
3. Actualizar README y ampliar el validador para ambos conjuntos.
4. Ejecutar validaciones exitosas y casos defectuosos aislados.
5. Si fuera necesario revertir, restaurar los Markdown anteriores y retirar `arquitectura/` y las reglas nuevas del validador; no existe migración de datos de ejecución.

## Open Questions

Ninguna: el alcance, los archivos, el formato y la exclusión de código C# están definidos por la solicitud y las especificaciones.
