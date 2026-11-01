# Proposal

## Why

La documentación actual describe almacenamiento e integraciones de forma lógica, pero no ofrece un contrato técnico suficiente para implementar la persistencia del Registro Civil de manera consistente. Se necesita consolidar el modelo de `AuditoriaDB`, el mapeo EF Core y los contratos de OCR y SAT antes de cualquier implementación, manteniendo el alcance en diseño SDD.

## What Changes

- Crear una especificación tabular de `AuditoriaDB` para `Expedientes`, `ActasRegistrales`, `PagosSat` y `AuditoriaLogs`.
- Documentar tipos de datos, claves primarias y foráneas, nulabilidad, restricciones, índices y reglas de integridad.
- Destacar el índice único compuesto `(TipoActa, NumeroActa, Anio)` y la validación complementaria de titulares/DNI para prevenir duplicidad.
- Definir el mapeo conceptual EF Core, convenciones de nombres, relaciones, conversiones y clases de configuración mediante el patrón Options.
- Documentar el contrato lógico del microservicio OCR en Azure Functions: solicitud, respuesta, confianza, validación humana, correlación y errores.
- Documentar el contrato lógico de la pasarela SAT: orden, confirmación, conciliación, idempotencia, estados y errores.
- Actualizar referencias relacionadas de arquitectura si resultan necesarias para mantener trazabilidad.
- Mantener fuera de alcance la modificación de código C#, migraciones, credenciales, endpoints reales y cambios de dependencias.

## Capabilities

### New Capabilities

<!-- No se crean specs: el cambio es documentación y diseño SDD, sin modificación de comportamiento. -->

### Modified Capabilities

<!-- No se modifican capacidades funcionales existentes. -->

## Impact

- **Documentación:** nuevos archivos técnicos en `arquitectura/` y referencias desde la documentación existente cuando corresponda.
- **Persistencia:** contrato de diseño para `AuditoriaDB`; no se crea ni altera una base de datos.
- **Integraciones:** contratos documentales para Azure Functions OCR y SAT; no se conectan servicios ni se exponen secretos.
- **Código y dependencias:** ningún archivo C#, proyecto, solución o manifiesto de paquetes debe modificarse.
