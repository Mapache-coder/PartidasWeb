# Design

## Context

El repositorio ya contiene catálogos detallados de actores, historias, requisitos funcionales, atributos de calidad, restricciones, drivers, casos de uso y controles operativos. Este cambio agrega una vista de requisitos modular para un alcance ampliado, sin alterar esos catálogos ni convertir el documento en una especificación de implementación.

La propuesta no introduce comportamiento ejecutable ni una capability OpenSpec; por ello el cambio usa `skip_specs: true`. La validación debe seguir comprobando consistencia documental, referencias y ausencia de cambios en C#.

## Goals / Non-Goals

**Goals:**

- Crear un único punto de entrada para el alcance de requisitos municipales, organizado por módulos funcionales e integraciones.
- Diferenciar requisitos del nuevo dominio de licencias/ITSE de los RF-01 a RF-16 existentes mediante identificadores modulares propios.
- Mantener trazabilidad hacia actores, requisitos, atributos, restricciones, drivers, casos de uso y documentos arquitectónicos.
- Dejar reglas explícitas para versionar, extender y revisar requisitos bajo SDD.
- Hacer que el validador detecte el archivo, tablas, identificadores duplicados y referencias inválidas.

**Non-Goals:**

- No reemplazar ni fusionar físicamente `03-requisitos-funcionales.md`.
- No implementar flujos, endpoints, modelos, integraciones, autenticación ni persistencia.
- No fijar proveedores, endpoints, contratos técnicos concretos, métricas institucionales no aprobadas ni secretos.
- No agregar requisitos ejecutables a OpenSpec; el documento es una pieza de diseño y trazabilidad.

## Decisions

### Documento modular coexistente

Se mantendrá `requerimientos.md` separado de `03-requisitos-funcionales.md`. El nuevo documento funcionará como índice y consolidación de alcance, mientras que los archivos existentes conservarán el detalle histórico y sus identificadores. Se descarta reemplazar el catálogo funcional porque rompería referencias ya trazadas.

### Identificadores por dominio

Los requisitos nuevos usarán prefijos de dominio, por ejemplo `REQ-LIC`, `REQ-ITSE`, `REQ-SAT`, `REQ-RC`, `REQ-NF` e `INT`, con numeración local estable. No se reutilizarán RF, RNF, HU, CU ni otros identificadores existentes. Cada fila incluirá referencias cruzadas cuando describa una capacidad ya cubierta.

### Integraciones como contratos lógicos

RENIEC, SUNAT, la pasarela de pagos y PKI/ReFirmA se describirán como fronteras externas con propósito, datos mínimos, autenticación, correlación, idempotencia, errores, disponibilidad y auditoría. Se usará el mismo nivel conceptual de `arquitectura/integraciones-externas.md`, sin inventar endpoints o proveedores.

### Control de cambios SDD

La sección final establecerá versionado, estado, propietario, impacto, trazabilidad, revisión y criterios de aceptación para futuras extensiones. Las adiciones deberán introducir identificadores nuevos, actualizar matrices afectadas y pasar el validador antes de considerarse aceptadas.

### Validación documental

El validador incorporará `requerimientos.md` a la lista exacta de documentos esperados, reconocerá sus prefijos y validará tablas, referencias y duplicados. Se conservará una prueba negativa controlada para confirmar que el archivo faltante o una referencia inválida producen error.

## Risks / Trade-offs

- [Riesgo] La consolidación puede duplicar contenido de los catálogos existentes → [Mitigación] usar requisitos modulares resumidos y referencias cruzadas, sin renumerar RF-01 a RF-16.
- [Riesgo] El dominio de licencias puede quedar ambiguo frente a procesos institucionales aún no aprobados → [Mitigación] registrar reglas de negocio como decisiones pendientes o restricciones, sin inventar procedimientos operativos.
- [Riesgo] El validador puede rechazar nuevos prefijos o referencias legítimas → [Mitigación] ampliar sus patrones de forma explícita y ejecutar casos positivos y negativos.
- [Riesgo] Nombrar ReFirmA como proveedor puede fijar una decisión prematura → [Mitigación] tratar PKI/ReFirmA como integración compatible y dejar la selección contractual fuera de alcance.

## Migration Plan

1. Crear el documento modular y revisar sus referencias contra los catálogos y la arquitectura existentes.
2. Incorporar el archivo y sus identificadores al validador y actualizar el índice del README.
3. Ejecutar validación positiva, pruebas negativas de documento faltante y referencia inválida, y validación estricta de OpenSpec.
4. No aplica migración de runtime; el rollback consiste en revertir únicamente el nuevo Markdown, el validador, el README y los artefactos de este cambio.
