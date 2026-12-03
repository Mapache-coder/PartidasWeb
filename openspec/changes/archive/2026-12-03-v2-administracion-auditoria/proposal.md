# Propuesta

## Why

La aplicación ya registra expedientes, asignaciones, pagos, devoluciones, avisos y auditoría. El incremento reúne consultas administrativas sobre esos registros y completa el control de cuentas municipales y permisos.

## What Changes

- Ampliar los reportes existentes con indicadores calculados sobre los datos persistidos, con fuente, periodo y criterio definidos.
- Completar alta, edición, activación, recuperación, cambios de roles y concesiones, deshabilitación y reactivación de cuentas municipales mediante ASP.NET Core Identity. Proteger al último administrador habilitado y conservar el historial.
- Supervisar expedientes, responsables, plazos y carga. Usar la reasignación vigente con motivo, revisión y su permiso correspondiente.
- Consultar pagos, devoluciones e incidencias de comunicaciones mediante proyecciones de solo lectura. Aplicar autorización por acción, filtros y paginación en servidor.
- Ofrecer una bitácora filtrable por fecha, actor, acción, entidad y resultado. Proteger los eventos contra actualización y eliminación desde la aplicación y excluir secretos y datos personales innecesarios.

## Capabilities

### New Capabilities

- `municipal-administration` cubre gestión de personal y consultas administrativas autorizadas.

### Modified Capabilities

- `registro-civil-mvc-flows` integra navegación y autorización del panel sin ampliar las facultades de otros roles.
- `registro-civil-persistence` incorpora consulta protegida y protección de los eventos existentes de auditoría.

## Impact

- Revalidar el permiso de reportes administrativos en cada acceso. Mantener el informe de trabajador limitado a sus asignaciones.
- Recuperar firmas pendientes cuando su firmante pierda habilitación o permiso. Reutilizar despacho, avisos institucionales y recuperación de publicación sin modificar emisiones entregadas.

- M08 consulta a los módulos propietarios. Reutilizar Identity y las políticas vigentes, `MesaPartes/Reportes`, `Atencion/Supervision`, `Atencion/Reasignar` y el historial existente de auditoría (RF-08/09/12/13/23/29, PER-37 a PER-43, CT-11/23/24/25).
- Mantener .NET 9, EF Core 9, MVC modular, una base física y ambos DbContext e historiales. Quedan fuera el rediseño visual, las mejoras manuales, `v2-mejoras-pagos-virtuales`, la edición financiera, cambios de tarifa y las exportaciones diferidas de RF-10.
