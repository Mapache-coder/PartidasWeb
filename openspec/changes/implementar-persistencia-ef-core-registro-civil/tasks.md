# Tasks

## 1. Persistencia EF Core y AuditoriaDB

- [x] 1.1 Crear `Expediente`, `ActaRegistral`, `PagoSat` y `AuditoriaLog` con propiedades, estados, relaciones, validaciones, fechas UTC y tokens de concurrencia alineados con `arquitectura/modelado-base-datos.md`; añadir pruebas unitarias de validación, normalización y transiciones, y verificar compilación sin warnings nuevos.
- [x] 1.2 Crear `AuditoriaDbContext` y configuraciones `IEntityTypeConfiguration<T>` para tablas, claves, longitudes, precisión decimal, conversiones, FKs, borrado e índices, incluido `(TipoActa, NumeroActa, Anio)`; añadir pruebas de modelo/integración que inspeccionen el índice y relaciones contra SQL Server, y verificar que compilen y pasen.
- [x] 1.3 Implementar el servicio transaccional de expedientes y actas con transiciones válidas, coincidencias de titulares/DNI y traducción explícita de conflictos de unicidad/concurrencia; añadir pruebas unitarias y de integración para duplicado exacto, coincidencia potencial, rollback y conflicto de versión, y verificar que todas pasen.
- [x] 1.4 Implementar persistencia idempotente de `PagosSat` y escritura de `AuditoriaLog` para operaciones exitosas y fallidas; añadir pruebas unitarias y de integración para primera solicitud, reintento concurrente, error de relación y auditoría minimizada, y verificar que ninguna prueba dependa de vistas o controladores.
- [x] 1.5 Generar la migración inicial de `AuditoriaDB`, revisar el script SQL y aplicarla en una base SQL Server de integración aislada sin migración automática destructiva; ejecutar la suite completa asociada al Bloque 1, verificar tablas/FKs/índice único y confirmar que no se modificaron vistas, controladores ni configuración de integración.

## Workflow follow-up

- Revisar los cinco resultados del Bloque 1 y archivar el cambio con `/opsx-archive` cuando todas las pruebas unitarias y de integración sean exitosas.
