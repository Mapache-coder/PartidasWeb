# Design

## Context

La carpeta `arquitectura/` contiene vistas iniciales de contexto, enfoque y estilo arquitectonico, todas en Markdown con tablas y Mermaid. El nuevo material debe complementar esas vistas sin duplicar decisiones ni convertir la documentacion en una especificacion de implementacion.

## Goals / Non-Goals

**Goals:**

- Representar el sistema con la progresion C4 C1, C2 y C3.
- Mantener consistencia con los actores, integraciones, modulos y restricciones ya documentados.
- Hacer que cada nivel tenga limites, responsabilidades, relaciones y referencias verificables.
- Permitir validacion automatizada de presencia, tablas, identificadores y bloques Mermaid.

**Non-Goals:**

- No describir clases, namespaces, endpoints ni detalles que obliguen a modificar codigo C#.
- No sustituir los documentos arquitectonicos existentes.
- No agregar nuevos requisitos funcionales o no funcionales.
- No incorporar herramientas de diagramacion externas ni imagenes binarias.

## Decisions

### Organizacion de archivos

Se usara un archivo por nivel: `c1-contexto.md`, `c2-contenedores.md` y `c3-componentes.md`. Esta separacion permite revisar cada nivel de abstraccion de forma independiente y coincide con la estructura solicitada.

Se descarta un unico documento C4 porque mezclaria limites, contenedores y componentes, dificultando la navegacion y la validacion.

### Identificadores documentales

Los elementos C4 usaran identificadores con prefijos `C4-C1`, `C4-C2` y `C4-C3` en las tablas. Las referencias a requisitos existentes conservaran los identificadores `RF`, `RNF`, `AC`, `RC` y `DA`.

### Diagramas

Cada archivo incluira un bloque Mermaid cerrado y una tabla que explique los nodos y relaciones del diagrama. Los diagramas seran descriptivos y no prescribiran clases ni tecnologia adicional.

### Validacion

El validador existente se ampliara para exigir exactamente los tres archivos Markdown de `arquitectura/C4/`, tablas, bloques Mermaid e identificadores unicos dentro del conjunto documental. El README reflejara la nueva carpeta y el comando de validacion existente seguira siendo el punto de entrada.

## Risks / Trade-offs

- [Riesgo] Las vistas C4 pueden duplicar informacion de `arquitectura/` → [Mitigacion] cada documento se limitara a su nivel y enlazara conceptualmente con las vistas existentes.
- [Riesgo] Los componentes documentados pueden confundirse con clases implementadas → [Mitigacion] usar responsabilidades logicas y declarar que no constituyen una estructura C# obligatoria.
- [Riesgo] El validador podria rechazar referencias legitimas nuevas → [Mitigacion] mantener patrones de identificadores acotados y probar casos valido y defectuoso.

## Migration Plan

1. Crear la carpeta y los tres documentos C4.
2. Actualizar README y validador documental.
3. Ejecutar la validacion documental y la validacion estricta de OpenSpec.
4. Confirmar que no existan cambios en archivos C#, `.csproj` ni `.sln`.
5. No aplica migracion ni rollback de runtime; la correccion se limita a archivos Markdown y al validador documental.
