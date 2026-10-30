# Design

## Context

El directorio `analisis-de-sistema/` ya contiene siete archivos Markdown, pero varios mezclan listas iniciales con tablas posteriores y no existe una validación automática de su integridad. La aplicación es ASP.NET Core MVC sobre .NET 9; este cambio permanece fuera del código de ejecución y se centra en documentación y comprobaciones del repositorio. Véase `proposal.md` para la motivación y `specs/analisis-sistema-documentation/spec.md` para el contrato observable.

## Goals / Non-Goals

**Goals:**

- Convertir cada archivo en una fuente única, tabular y coherente para su categoría.
- Mantener nombres e identificadores trazables entre los siete documentos.
- Incorporar una matriz de cobertura que haga visibles relaciones incompletas.
- Ejecutar la validación sin depender de servicios externos ni de la aplicación desplegada.
- Emitir diagnósticos accionables para facilitar correcciones.

**Non-Goals:**

- Implementar funcionalidades de negocio, persistencia, autenticación, pagos o firma digital.
- Cambiar la arquitectura ASP.NET Core, dependencias NuGet o configuración de despliegue.
- Añadir un octavo documento de análisis o reemplazar Markdown por otra herramienta.

## Decisions

### Fuente única tabular

Se conservará un archivo por cada categoría y se eliminarán las representaciones narrativas duplicadas cuando expresen los mismos registros. Las tablas tendrán columnas específicas por dominio: actores y roles, historias con criterios de aceptación, requisitos con prioridad, atributos con métrica, restricciones con impacto, drivers con objetivo y requisitos no funcionales con categoría y métrica.

**Alternativas consideradas:** mantener listas y tablas en paralelo (rechazado por riesgo de divergencia) o normalizar todo en JSON/YAML (rechazado porque el repositorio y el flujo SDD consumen Markdown).

### Matriz de cobertura explícita

La cobertura se expresará dentro de la documentación tabular mediante referencias a identificadores existentes, preferentemente en columnas de relación de requisitos, atributos, restricciones y drivers. La validación tratará referencias desconocidas como errores y relaciones ausentes como advertencias o errores según la regla definida en la especificación.

**Alternativa considerada:** dejar la trazabilidad en comentarios o texto libre (rechazado porque no es procesable de forma fiable).

### Validador local y determinista

Se añadirá una comprobación ejecutable desde el repositorio, usando únicamente archivos locales y reglas declarativas para los nombres, encabezados, identificadores, referencias y términos compartidos. El resultado deberá incluir archivo y regla para cada fallo y devolver un código de salida distinto de cero cuando no se cumplan los requisitos.

**Alternativas consideradas:** revisión manual únicamente (insuficiente para regresiones) o un servicio CI externo como única fuente de validación (rechazado porque no permite validar localmente antes de publicar).

### Preservación de contexto institucional

La terminología de MuniHuamanga, la Ley N.° 29733, Azure, SQL Server, Redis, PKI y los estados del trámite se conservará, pero se escogerá una forma canónica por concepto y se documentarán equivalencias solo cuando sean necesarias para no perder información existente.

## Risks / Trade-offs

- [Riesgo] La consolidación puede descubrir contradicciones de negocio no resolubles desde los archivos actuales → registrar cada ambigüedad como pendiente explícito y no ocultarla mediante una elección silenciosa.
- [Riesgo] Las reglas del validador pueden ser demasiado rígidas para futuras ampliaciones → separar el conjunto de archivos y reglas configurables de la lógica de diagnóstico, y actualizar la especificación cuando cambie el contrato.
- [Riesgo] La matriz puede quedar obsoleta al añadir requisitos → incluir la validación en el flujo habitual de revisión y exigir que nuevas filas usen identificadores y referencias válidas.

## Migration Plan

1. Normalizar los siete documentos y añadir la matriz de cobertura conforme al contrato.
2. Incorporar el validador local y ejecutarlo sobre la documentación consolidada.
3. Corregir fallos hasta obtener una validación exitosa.
4. Integrar los cambios documentales y el validador juntos para evitar una ventana sin comprobación.
5. Para revertir, restaurar la versión anterior de los siete documentos y retirar el validador; no se requiere migración de datos de ejecución.

## Open Questions

- Ninguna: las decisiones necesarias para el alcance, formato y validación están fijadas por la especificación y este diseño.
