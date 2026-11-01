# Proposal

## Why

PartidasWeb contiene únicamente el esqueleto MVC de ASP.NET Core: el proyecto ya referencia EF Core SQL Server y expone una configuración preliminar, pero aún no implementa el modelo de Registro Civil, `AuditoriaDbContext`, las opciones de integración ni los flujos de usuario. Esta base debe evolucionar hacia una primera vertical funcional que permita persistir expedientes y actas, preparar OCR/SAT/Firma Digital y ofrecer una navegación coherente para ciudadanos y operadores.

## What Changes

- Implementar las entidades EF Core de `AuditoriaDB`: `Expediente`, `ActaRegistral`, `PagoSat` y `AuditoriaLog`, con relaciones, restricciones, concurrencia e índice único `(TipoActa, NumeroActa, Anio)`.
- Crear `AuditoriaDbContext`, sus configuraciones `IEntityTypeConfiguration<T>` y el registro de persistencia en `Program.cs`.
- Configurar `OcrSettings`, `SatPaymentSettings` y `DigitalSignatureSettings` mediante el patrón Options, con validación de configuración y secretos fuera del código fuente.
- Completar la canalización ASP.NET Core MVC para servicios, controladores, autorización por roles y auditoría básica.
- Rediseñar `_Layout.cshtml` con Bootstrap 5 y tema Bootswatch Flatly, navegación responsive, alertas y puntos de extensión Razor.
- Crear la estructura de vistas Razor para los flujos de Ciudadano: búsqueda, solicitud, pago, seguimiento, subsanación, alertas y descarga.
- Crear la estructura de vistas Razor para el Operador de Mesa de Partes: bandeja, validación, OCR, duplicidad, observaciones y reportes.
- Mantener los contratos documentados para OCR Azure Functions, SAT y Firma Digital; los adaptadores reales se implementarán con límites de timeout, correlación, idempotencia y errores explícitos.
- Incorporar pruebas de persistencia, configuración, rutas/controladores y renderizado de vistas.
- **BREAKING:** sustituir la configuración de desarrollo con claves o endpoints incrustados por opciones validadas y secretos provistos por configuración segura.

## Capabilities

### New Capabilities

- `registro-civil-persistence`: Persistencia EF Core de expedientes, actas, pagos y auditoría con integridad registral y prevención de duplicados.
- `integration-options`: Configuración tipada y validada para OCR, SAT y Firma Digital mediante el patrón Options.
- `registro-civil-mvc-flows`: Flujos MVC y vistas Razor para Ciudadano y Operador de Mesa de Partes con navegación Bootstrap.

### Modified Capabilities

<!-- No existen specs principales previas; el proyecto no tenía capacidades OpenSpec registradas. -->

## Impact

- **Código:** `PartidasWeb/Models`, nueva capa `Data`/`Persistence`, configuraciones, servicios, controladores, vistas Razor, recursos estáticos y pruebas.
- **Configuración:** `Program.cs`, `appsettings*.json` y configuración segura por entorno; no se deben conservar secretos reales en el repositorio.
- **Dependencias:** posible incorporación de paquetes Bootstrap/Bootswatch y testing solo si no existe una alternativa ya disponible; cualquier cambio deberá quedar explícito en el proyecto.
- **Base de datos:** diseño para `AuditoriaDB`, migración inicial y validación del índice único; la aplicación no debe borrar datos existentes automáticamente.
- **UX:** navegación y vistas en español, responsive y consistente con los roles documentados.
- **Integraciones:** contratos de OCR, SAT y Firma Digital; los fallos deben conservar estados seguros y auditoría.
