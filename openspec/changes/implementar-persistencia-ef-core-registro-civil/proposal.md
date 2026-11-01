# Proposal

## Why

PartidasWeb tiene referencias a EF Core SQL Server, pero aún carece de entidades, `AuditoriaDbContext`, servicios transaccionales y migraciones para el Registro Civil. El Bloque 1 debe implementarse como una unidad independiente y verificable antes de iniciar opciones de integración, controladores o vistas.

## What Changes

- Implementar `Expediente`, `ActaRegistral`, `PagoSat` y `AuditoriaLog` con validaciones, relaciones, estados y concurrencia.
- Crear `AuditoriaDbContext` y configuraciones EF Core para `AuditoriaDB`.
- Crear el índice único `(TipoActa, NumeroActa, Anio)` y la detección complementaria de coincidencias de titulares/DNI.
- Implementar servicios transaccionales para expedientes y actas, con transiciones válidas y conflictos explícitos.
- Implementar persistencia idempotente de pagos SAT y escritura de auditoría para éxitos y fallos.
- Generar la migración inicial y verificar el SQL, el esquema y el índice único en una base de integración no destructiva.
- Crear y ejecutar pruebas unitarias y de integración asociadas a todas las tareas 1.1–1.5.
- Mantener fuera de alcance vistas, controladores, layout, opciones de integración y adaptadores externos reales.

## Capabilities

### New Capabilities

- `registro-civil-persistence`: Persistencia EF Core transaccional, auditable e idempotente para expedientes, actas, pagos y auditoría del Registro Civil.

### Modified Capabilities

<!-- No existen capacidades OpenSpec principales previas. -->

## Impact

- **Código:** entidades y configuraciones bajo `PartidasWeb/Models` y `PartidasWeb/Data` o estructura equivalente; servicios de persistencia y pruebas.
- **Base de datos:** migración inicial para `AuditoriaDB`, incluyendo claves, relaciones, restricciones e índice único registral.
- **Dependencias:** se reutilizarán los paquetes EF Core 9 existentes; cualquier paquete de pruebas se incorporará solo si el proyecto no cuenta con un runner compatible.
- **Configuración:** no se implementarán todavía `OcrSettings`, `SatPaymentSettings` ni `DigitalSignatureSettings`.
- **Alcance estricto:** no se modificarán vistas Razor, `_Layout.cshtml`, controladores MVC ni tareas posteriores del cambio general.
