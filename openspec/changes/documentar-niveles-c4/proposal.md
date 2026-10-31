# Proposal

## Why

La arquitectura actual documenta el contexto general y el monolito modular, pero no ofrece vistas C4 separadas para comunicar el sistema desde el contexto hasta sus componentes internos. Crear las vistas C1, C2 y C3 mejora la comprensión, revisión y trazabilidad arquitectonica sin introducir cambios ejecutables.

## What Changes

- Crear `arquitectura/C4/` como espacio documental para las vistas C4.
- Crear `c1-contexto.md` con actores, sistemas externos, limites y relaciones del sistema.
- Crear `c2-contenedores.md` con contenedores logicos, responsabilidades, tecnologias de referencia y dependencias.
- Crear `c3-componentes.md` con componentes principales dentro de los contenedores y sus relaciones.
- Incorporar al menos un diagrama Mermaid en cada documento.
- Mantener tablas Markdown, referencias a requisitos y una distincion explicita entre arquitectura documentada e implementacion.
- Actualizar la estructura documental y el validador para reconocer los tres documentos C4.
- Mantener un alcance exclusivo de documentacion; no se modificaran archivos C#, proyectos, soluciones ni dependencias.

## Capabilities

### New Capabilities

<!-- No se introducen capacidades de comportamiento; el cambio es exclusivamente documental. -->

### Modified Capabilities

<!-- No existen especificaciones principales de comportamiento afectadas. -->

## Impact

- Documentacion: nuevos archivos Markdown bajo `arquitectura/C4/`.
- Validacion: posible ampliacion de `scripts/validate-analisis-sistema.ps1` para comprobar los archivos y diagramas C4.
- README: actualizacion de la estructura arquitectonica documentada.
- Sin impacto en APIs, modelos, dependencias, codigo C#, `.csproj` o `.sln`.
