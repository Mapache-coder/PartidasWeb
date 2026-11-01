# Design

## Context

PartidasWeb es una aplicación ASP.NET Core MVC sobre .NET 9 con `AddControllersWithViews`, EF Core SQL Server 9 y un `Program.cs` mínimo. La configuración actual contiene bloques para OCR, SAT y Firma Digital, pero mezcla valores de desarrollo con credenciales de ejemplo; las vistas son las del template y no existe todavía una capa de persistencia del Registro Civil.

La arquitectura documental ya define las tablas lógicas de `AuditoriaDB`, el índice único registral, los contratos de integración, los roles, los estados de expediente y las responsabilidades de Ciudadano y Operador de Mesa de Partes. Este cambio implementa la primera vertical de esos contratos.

## Goals / Non-Goals

**Goals:**

- Crear una persistencia EF Core coherente con el modelo documental y preparada para migraciones.
- Validar opciones al arranque y separar configuración sensible por entorno.
- Exponer servicios de aplicación que coordinen persistencia, auditoría y adaptadores externos.
- Crear controladores y vistas MVC en español para los flujos prioritarios de ciudadano y operador.
- Mantener autorización por roles, antiforgery en mutaciones, validación de entrada y errores seguros.
- Establecer pruebas automatizadas para el índice único, Options, rutas y vistas principales.

**Non-Goals:**

- Implementar todavía el motor real de OCR, la API productiva del SAT o el proveedor de Firma Digital.
- Incorporar una SPA, una API pública separada o cambiar MVC por Blazor.
- Resolver administración completa de usuarios, identidad externa o recuperación de contraseña en este cambio.
- Ejecutar migraciones destructivas o modificar datos existentes automáticamente.
- Persistir secretos, certificados o API keys en el repositorio.

## Decisions

### 1. Separación por capas dentro de la aplicación MVC

Se organizará el código en `Models` para entidades y view models, `Data` para `AuditoriaDbContext` y configuraciones EF Core, `Options` para opciones tipadas, `Services` para casos de uso/adaptadores y `Controllers`/`Views` para HTTP y presentación.

Los controladores no construirán consultas EF Core directamente: delegarán en servicios de aplicación que devuelvan resultados tipados y errores de dominio. Esto permite probar reglas de duplicidad, estados e idempotencia sin renderizar una vista.

### 2. Modelo EF Core y transacciones

`AuditoriaDbContext` mapeará `Expedientes`, `ActasRegistrales`, `PagosSat` y `AuditoriaLogs` con `IEntityTypeConfiguration<T>`. El índice único se definirá en la base y en el modelo EF Core. Las transiciones de estado y la auditoría se guardarán en una unidad transaccional; los conflictos de concurrencia se traducirán a un resultado recuperable para el operador.

Las migraciones serán explícitas y revisables. El arranque no ejecutará `Database.Migrate()` automáticamente en producción; la aplicación validará el modelo y el despliegue ejecutará migraciones con un procedimiento controlado.

### 3. Options con validación al arranque

Se crearán `OcrSettings`, `SatPaymentSettings` y `DigitalSignatureSettings` con `IValidateOptions<T>` o validación equivalente de `ValidateOnStart`. Los endpoints deberán ser URLs válidas, los timeouts positivos y los identificadores obligatorios. Las claves se leerán de User Secrets, variables de entorno o un proveedor seguro.

Los valores dummy de `appsettings.json` se reemplazarán por marcadores no utilizables o por configuración no secreta. El código de la aplicación no registrará valores completos de claves ni encabezados sensibles.

### 4. Adaptadores externos detrás de contratos internos

Los servicios OCR, SAT y Firma Digital dependerán de interfaces internas con operaciones correlacionadas e idempotentes. Los adaptadores HTTP se configurarán con `HttpClientFactory`, timeouts explícitos y clasificación de errores. La primera vertical puede incluir implementaciones stub o de sandbox, pero nunca deberá presentar éxito ante una respuesta inválida o ausente.

### 5. MVC y vistas Razor por flujo

Se usarán controladores separados por contexto funcional, por ejemplo `RegistroCivilController` para ciudadano y `MesaPartesController` para operador. Cada POST usará antiforgery, model binding validado y redirección después de éxito. Las vistas recibirán view models específicos, no entidades EF Core.

`_Layout.cshtml` será el punto común de navegación, alertas, identidad de usuario y accesibilidad. Bootstrap 5 se conservará como base y Bootswatch Flatly se incorporará como tema versionado con una dependencia reproducible, evitando estilos duplicados en cada vista.

### 6. Seguridad y observabilidad

Las acciones se protegerán por autenticación y roles (`Ciudadano`, `OperadorMesaPartes`, `Registrador`, `Administrador`). Las respuestas 403/404 no revelarán existencia de expedientes ajenos. Cada operación crítica emitirá un evento `AuditoriaLog` con correlación y resultado; los logs de aplicación excluirán DNI completo, documentos y secretos.

## Risks / Trade-offs

- **[Modelo inicial diverge de una base existente]** → Comparar esquema antes de aplicar migraciones y exigir revisión de migración en entorno no productivo.
- **[Claves de ejemplo ya comprometidas]** → Retirarlas de archivos versionados, invalidarlas y exigir secretos por entorno antes de habilitar integraciones.
- **[Controladores demasiado grandes]** → Mantener casos de uso en servicios y limitar los controladores a autorización, binding y respuesta HTTP.
- **[Tema externo no disponible]** → Versionar la dependencia visual y conservar una hoja base de Bootstrap como fallback probado.
- **[Errores externos dejan estados ambiguos]** → Usar idempotencia, consulta de estado y estados pendientes; nunca avanzar por timeout.
- **[Datos sensibles en auditoría]** → Aplicar una política de minimización y pruebas que inspeccionen payloads de log.

## Migration Plan

1. Añadir entidades, configuraciones y `AuditoriaDbContext` sin activar todavía operaciones destructivas.
2. Introducir opciones y validación en desarrollo con User Secrets/variables de entorno; eliminar valores dummy antes de desplegar.
3. Generar y revisar la migración inicial en una rama o entorno de integración; validar el índice único con datos representativos.
4. Registrar servicios, controladores y vistas; ejecutar pruebas automatizadas y una prueba manual de cada flujo.
5. Desplegar primero en entorno no productivo, aplicar migración controlada y verificar auditoría, autorización y errores.
6. Revertir retirando rutas nuevas y desplegando el esquema anterior; no eliminar tablas ni datos como parte del rollback automático.

## Open Questions

- Se adopta formalmente el esquema de autenticación y roles local de ASP.NET Core Identity para la primera versión funcional, operando con los perfiles predefinidos (Ciudadano, OperadorMesaPartes, Registrador, Administrador), aplazando integraciones de directorio externo para fases posteriores.

- Se utilizará el CDN oficial versionado (Bootstrap 5.3.3 / Bootswatch Flatly) para garantizar un despliegue web ágil y limpio, manteniendo los archivos minimizados estáticos como respaldo en wwwroot para escenarios sin conexión a internet.
