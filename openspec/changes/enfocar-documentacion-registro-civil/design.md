# Design

## Context

El repositorio contiene un catálogo de Registro Civil ampliado con RF-01 a RF-16, HU-01 a HU-12, documentos operativos y vistas C4. La incorporación reciente de requisitos modulares agregó Licencias, Zonificación ITSE y SUNAT, por lo que existen referencias cruzadas y fronteras arquitectónicas que deben eliminarse, no solo ocultarse en un documento índice.

El cambio es documental y de diseño SDD. La fuente de verdad será el conjunto actual de archivos Markdown y el validador PowerShell; el código C# queda fuera de alcance. Se conservarán SAT, RENIEC y Firma Digital como servicios externos interoperables, mientras que Azure Functions se documentará como mecanismo de ejecución para OCR sin convertir esta propuesta en una implementación.

## Goals / Non-Goals

**Goals:**

- Dejar un único alcance de Registro Civil para actas de nacimiento, matrimonio y defunción.
- Eliminar referencias a Licencias, ITSE y SUNAT en texto, tablas, identificadores, diagramas y trazabilidad.
- Ajustar actores, historias y requisitos a un flujo operativo semestral y acotado.
- Mantener RF-16 como OCR con validación humana y Azure Functions.
- Establecer autenticación por roles, auditoría básica y alertas en pantalla como controles proporcionales al alcance.
- Documentar la prevención de duplicados con índice único compuesto y coincidencia de titulares/DNI.
- Mantener consistencia entre análisis, arquitectura, integraciones, almacenamiento, C4 y validador.

**Non-Goals:**

- No implementar autenticación, OCR, índices, pagos, firma, notificaciones ni endpoints.
- No eliminar SAT, RENIEC o Firma Digital; se simplifican y tipifican como fronteras tercerizadas/interoperables.
- No diseñar Zero Trust, MFA, contexto de dispositivo/red ni canales de notificación externos.
- No introducir actas o trámites distintos de nacimiento, matrimonio y defunción.
- No modificar código C#, proyectos, soluciones, dependencias ni migraciones de base de datos.

## Decisions

### Depuración por inventario y referencias

Se revisarán todos los Markdown de análisis y arquitectura mediante búsquedas de términos, identificadores y referencias. Se eliminarán las filas y párrafos de Licencias/ITSE/SUNAT y se corregirán diagramas y matrices para que no queden enlaces huérfanos. Se descarta limitar el cambio a `requerimientos.md`, porque el validador y las vistas C4 deben representar el mismo alcance.

### Identificadores y compatibilidad

Se conservarán RF-01 a RF-16, HU-01 a HU-12, ACT-01 a ACT-07 y los identificadores de arquitectura que sigan siendo pertinentes. HU-13 será el nuevo identificador de autoregistro y recuperación. Los requisitos modulares `REQ-LIC-*`, `REQ-ITSE-*`, `INT-SUNAT-*` y equivalentes se eliminarán; los identificadores conservados se reescribirán sin renumeración salvo que una referencia quede sin significado.

### Seguridad proporcional

RF-11 describirá autenticación de cuentas; RF-12 autorización por roles; RF-13 auditoría básica de operaciones relevantes. Se eliminarán términos y controles propios de Zero Trust. Esta opción se prefiere a mantener controles avanzados porque el alcance solicitado es documental, semestral y acotado, y evita prometer capacidades no requeridas.

### OCR y digitalización

ACT-02 será responsable operativo de digitalizar y escanear actas físicas de matrimonio y defunción, iniciar OCR y validar/corregir sus resultados. RF-16 conservará la revisión humana y especificará Azure Functions como servicio de ejecución conceptual. Se mantendrá la evidencia de original, resultado, confianza, corrección y revisor.

### Prevención de duplicidad

El catálogo documentará dos controles complementarios: índice único `(TipoActa, NumeroActa, Anio)` para impedir duplicados exactos y comparación de titulares/DNI para detectar coincidencias potenciales antes de registrar o confirmar un acta. La documentación no inventará nombres de tablas, migraciones ni consultas C#.

### Integraciones externas

SAT, RENIEC y Firma Digital se conservarán como fronteras de servicios interoperables y tercerizados. Sus contratos se reducirán a propósito, datos mínimos, autenticación del servicio, correlación, errores y auditoría básica. SUNAT se eliminará completamente por pertenecer al alcance excluido.

### Validación

El validador debe verificar el nuevo conjunto de documentos, HU-13, identificadores únicos, referencias válidas y ausencia de términos o identificadores excluidos. Se añadirán pruebas positivas y negativas para documento faltante, referencia inválida y rastro de Licencias/ITSE/SUNAT.

## Risks / Trade-offs

- [Riesgo] Eliminar identificadores modulares puede dejar enlaces históricos → [Mitigación] actualizar referencias en todos los documentos y validar identificadores huérfanos.
- [Riesgo] Simplificar seguridad puede hacer que documentos antiguos con lenguaje Zero Trust queden inconsistentes → [Mitigación] revisar RF, historias, RNF, flujos y C4 como una sola matriz.
- [Riesgo] El índice y la coincidencia de titulares/DNI podrían confundirse con una implementación concreta → [Mitigación] documentarlos como regla funcional y criterio de integridad, sin código ni esquema físico.
- [Riesgo] Azure Functions podría interpretarse como proveedor ya contratado → [Mitigación] describirlo como servicio tecnológico de ejecución OCR y mantener fuera endpoints, credenciales y despliegue.

## Migration Plan

1. Levantar inventario de referencias excluidas y definir el catálogo final de identificadores conservados.
2. Actualizar actores, historias, requisitos y requerimientos modulares.
3. Sincronizar seguridad, errores, almacenamiento, integraciones, arquitectura inicial, enfoque, estilo y C4.
4. Actualizar el validador y README, y ejecutar validaciones positivas y negativas.
5. Confirmar con `git diff` que no existan cambios en C#, proyectos, soluciones o dependencias.
6. No aplica migración de runtime; el rollback consiste en revertir los Markdown, validador, README y artefactos de este cambio.
