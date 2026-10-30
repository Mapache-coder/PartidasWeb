# Design

## Context

El analisis actual esta organizado en ocho archivos Markdown con tablas, identificadores RF-01 a RF-07 y trazabilidad hacia historias, atributos, restricciones y casos de uso. La propuesta y las cuatro especificaciones nuevas definen el comportamiento documental que debe incorporarse, manteniendo el validador y la arquitectura descriptiva como referencias del repositorio.

## Goals / Non-Goals

**Goals:**

- Extender la trazabilidad documental hasta RF-16 sin duplicar identificadores.
- Mantener una sola matriz de cobertura en los requisitos no funcionales.
- Hacer visibles los controles de seguridad, privacidad, auditoria, calidad de datos y operación asociados a los nuevos modulos.
- Conservar el formato tabular y la codificacion ASCII usada por la documentacion existente.

**Non-Goals:**

- No implementar endpoints, servicios, modelos, migraciones, configuracion ni interfaces C#.
- No introducir dependencias, cambios de infraestructura ni decisiones de proveedor para OCR, notificaciones o analitica.
- No cambiar los estados de negocio existentes salvo para documentar el estado de subsanacion como una transicion trazable.

## Decisions

### Identificadores y agrupacion

RF-08 a RF-10 se agruparan bajo Reportes y Analitica; RF-11 a RF-13 bajo Seguridad Zero Trust; RF-14 y RF-15 bajo Subsanacion y Notificaciones; RF-16 bajo OCR con IA. Las nuevas historias HU-07 a HU-12 representaran objetivos de usuario y se referenciaran desde requisitos y casos de uso.

Se considera una alternativa mantener solo HU-01 a HU-06 y agregar referencias a los nuevos RF. Se descarta porque dejaria capacidades relevantes sin una perspectiva de usuario verificable y debilitaria la matriz de cobertura.

### Casos de uso

Se agregaran CU-05 a CU-08 para consultar reportes, evaluar acceso, gestionar subsanacion y validar OCR. Las notificaciones se modelaran dentro de CU-07 y la exportacion dentro de CU-05, evitando casos de uso artificialmente pequenos.

Se considera ampliar solamente los cuatro casos existentes. Se descarta porque los actores, precondiciones y resultados de las nuevas capacidades tienen flujos y criterios de auditoria diferentes.

### Requisitos no funcionales

Se ampliaran RNF-01 a RNF-04 con metricas y referencias para volumen de reportes, revalidacion de acceso, entrega de notificaciones, calidad de OCR y trazabilidad. No se crearan identificadores RNF adicionales para evitar romper la estructura documental vigente.

### Validacion

El validador existente debe seguir aceptando los nuevos identificadores y referencias. La verificacion se realizara con el script documental, una inspeccion de ausencia de archivos C# modificados y la validacion estricta del cambio OpenSpec.

## Risks / Trade-offs

- [Riesgo] Las metricas documentales pueden confundirse con compromisos de implementacion → [Mitigacion] expresarlas como criterios y objetivos verificables, sin prescribir proveedores ni codigo.
- [Riesgo] La matriz puede quedar inconsistente al agregar muchas referencias → [Mitigacion] actualizarla en la misma tarea que los requisitos y ejecutar el validador despues de cada bloque.
- [Riesgo] OCR puede interpretarse como automatizacion sin control humano → [Mitigacion] exigir confianza, revision humana, versionado y auditoria en la especificacion y en la documentacion funcional.

## Migration Plan

1. Actualizar los archivos Markdown de analisis y conservar los identificadores existentes.
2. Ejecutar el validador documental y corregir referencias o tablas incompletas.
3. Confirmar que no hay cambios en `.cs`, `.csproj` o `.sln`.
4. No aplica rollback de runtime; si la revision documental falla, revertir unicamente los archivos Markdown del cambio antes de archivar.
