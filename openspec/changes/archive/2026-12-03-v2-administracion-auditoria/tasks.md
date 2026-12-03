# Tareas

- [x] 1.1 Incorporar los criterios aprobados de delegación, aprovisionamiento, ciclo de vida municipal e indicadores, y registrar pagos virtuales en el backlog.
- [x] 1.2 Completar gestión de cuentas municipales y habilitación con las entidades de Identity existentes. Verificar autorización, sesión vigente, separación de funciones y concurrencia del último administrador habilitado.
- [x] 2.1 Ampliar reportes existentes con indicadores calculados y consultas autorizadas, filtradas y paginadas.
- [x] 2.2 Integrar supervisión de expedientes, responsables, carga y plazos, reutilizando la reasignación aprobada.
- [x] 2.3 Habilitar consultas de solo lectura de pagos, devoluciones e incidencias de comunicaciones, con proyecciones y permisos mínimos.
- [x] 2.4 Habilitar la bitácora filtrable, proteger el historial contra modificación o eliminación y verificar privacidad y auditoría de accesos.
- [x] 3.1 Compilar, probar en entornos aislados y validar OpenSpec y documentación. Verificar únicamente las migraciones incrementales necesarias y preservar ambos historiales.

## Evidencia

- `20261203044255_MunicipalStaffV2` y `20261203044257_AdministrativeAuditV2` verificadas con los dos historiales en LocalDB desechable.
- Cuatro pruebas administrativas aprobadas cubren activación, delegación, revocación, reasignación, último administrador bajo concurrencia, indicadores, filtros, inmutabilidad SQL y reversión de cambios sin auditoría. También pasaron tres regresiones de devoluciones, certificación y comunicaciones.
- Compilación limpia, validación estricta OpenSpec, validador documental y `git diff --check` satisfactorios.
- Verificación de cierre: tres pruebas HTTP cubren el permiso vigente de reportes, el alcance de asignaciones y los controles MVC de firma. Tres pruebas LocalDB desechables cubren el relevo tras deshabilitación o revocación, el aviso único sin sustituto, la separación del preparador, la recuperación concurrente de la misma aprobación y PDF, la liberación única del cupo y la conservación del plazo. Los dos ajustes de cierre no necesitan otra migración.
