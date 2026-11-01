# Design

## Context

El proyecto ASP.NET Core MVC ya referencia EF Core 9 para SQL Server, pero no contiene entidades de dominio, `DbContext`, configuraciones ni un proyecto de pruebas. La documentación arquitectónica existente define las cuatro tablas lógicas y sus restricciones; este cambio implementa solo ese contrato y las pruebas asociadas.

El cambio general `implementar-backend-frontend-registro-civil` contiene tareas posteriores para Options, adaptadores, controladores y vistas. Esas áreas quedan explícitamente fuera de este cambio para que el Bloque 1 pueda verificarse de forma independiente.

## Goals / Non-Goals

**Goals:**

- Crear entidades y configuraciones EF Core con nombres y restricciones coherentes con `AuditoriaDB`.
- Exponer un `AuditoriaDbContext` registrable por la aplicación sin modificar todavía controladores o vistas.
- Encapsular reglas de duplicidad, coincidencias, estados, transacciones, concurrencia, idempotencia y auditoría en servicios testeables.
- Crear una migración inicial revisable y una estrategia de verificación contra SQL Server.
- Crear pruebas unitarias y de integración que compilen y pasen para las cinco tareas del bloque.

**Non-Goals:**

- Implementar `Program.cs` completo, Options, HttpClientFactory, OCR, SAT o Firma Digital.
- Crear o modificar Razor, `_Layout.cshtml`, controladores MVC o navegación.
- Ejecutar migraciones automáticamente en producción.
- Usar una base de datos real compartida o credenciales almacenadas en el repositorio.
- Implementar autenticación, usuarios o roles; los servicios recibirán el actor/correlación necesarios para auditar.

## Decisions

### 1. Entidades y configuraciones separadas

Las entidades vivirán en `Models` o una subcarpeta de dominio, y cada tabla tendrá una configuración `IEntityTypeConfiguration<T>` bajo `Data/Configurations`. Esta separación permite inspeccionar el modelo, probar índices y mantener el `DbContext` pequeño. Se evitará configurar todo mediante convenciones implícitas.

### 2. `AuditoriaDbContext` como frontera de persistencia

El contexto expondrá `DbSet` para las cuatro entidades, aplicará configuraciones del ensamblado y definirá el comportamiento de concurrencia. No se registrará automáticamente en el contenedor en esta fase si hacerlo exige cambiar `Program.cs`; se dejará preparado para el siguiente bloque o se añadirá solo el registro mínimo requerido por las pruebas.

### 3. Proveedores de prueba

Las pruebas unitarias cubrirán validadores, normalización, transiciones y clasificación de errores sin depender de una base. Las pruebas de integración usarán SQL Server LocalDB o una instancia de integración indicada por configuración; si el entorno no dispone de SQL Server, deberán fallar explícitamente y explicar el requisito, no sustituir silenciosamente el proveedor cuando se esté verificando SQL Server.

Para pruebas aisladas de servicios que no requieran SQL específico podrá usarse SQLite en memoria, pero la prueba del índice único y de la migración debe ejecutarse contra el mismo proveedor SQL Server previsto para producción.

### 4. Servicios transaccionales

Los servicios recibirán el contexto y una fábrica de correlación/actor, validarán estados antes de escribir y envolverán cambios relacionados en una transacción explícita. Los errores de índice único y concurrencia se traducirán a resultados tipados; no se devolverán éxitos parciales.

### 5. Idempotencia y auditoría

`PagosSat` tendrá una clave de idempotencia única. El servicio buscará primero una operación existente y mantendrá una restricción de base como defensa final frente a carreras. Cada resultado relevante escribirá `AuditoriaLog` dentro de la misma transacción cuando la operación alcance la base; los fallos previos a abrir una transacción se registrarán mediante el mecanismo disponible sin ocultar el error.

### 6. Migración controlada

La migración inicial se generará con las herramientas EF Core y se revisará mediante script SQL. La aplicación no llamará a `Database.Migrate()` automáticamente en producción. La prueba de integración creará una base aislada o un esquema controlado, aplicará la migración, inspeccionará el índice y limpiará únicamente sus recursos de prueba.

## Risks / Trade-offs

- **[SQL Server no disponible en el entorno]** → Mantener pruebas unitarias ejecutables y marcar la integración como bloqueada con error explícito; no declarar éxito con un proveedor incompatible.
- **[Diferencia entre modelo y migración]** → Generar script de migración y validar tablas, FKs, precisión e índices en CI o entorno de integración.
- **[Carreras en duplicidad o idempotencia]** → Conservar restricciones únicas en base y traducir conflictos después de reconsultar el registro existente.
- **[Auditoría incompleta ante errores de infraestructura]** → Registrar el fallo técnico en el logger seguro además de la auditoría transaccional cuando la base esté disponible.
- **[Acoplamiento accidental con MVC]** → Prohibir cambios en `Controllers`, `Views`, `_Layout.cshtml` y archivos de frontend en las tareas del bloque.

## Migration Plan

1. Añadir entidades, configuraciones, contexto y servicios.
2. Añadir el proyecto o estructura de pruebas y configurar la conexión de integración fuera del repositorio.
3. Generar la migración inicial y el script SQL; revisar el índice único y las relaciones.
4. Ejecutar pruebas unitarias y de integración contra una base aislada.
5. Si la migración requiere ajustes, modificar el modelo antes de aplicar a cualquier base compartida.
6. El rollback del cambio elimina solo el código/migración creada en esta rama; no ejecuta `DROP` sobre bases existentes.

## Open Questions

- La ubicación exacta del proyecto de pruebas puede seguir la convención futura del repositorio; si no existe una convención, se usará `PartidasWeb.Tests` con xUnit y el proveedor SQL Server configurado por entorno.
