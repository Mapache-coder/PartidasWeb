# Tasks

## 1. Persistencia EF Core y AuditoriaDB

- [x] 1.1 Crear las entidades `Expediente`, `ActaRegistral`, `PagoSat` y `AuditoriaLog` con propiedades, estados, relaciones, concurrencia y validaciones alineadas con `arquitectura/modelado-base-datos.md`; verificar compilación y nulabilidad sin warnings nuevos.
- [x] 1.2 Crear `AuditoriaDbContext` y las configuraciones `IEntityTypeConfiguration<T>` para tablas, claves, longitudes, precisión decimal, conversiones, comportamiento de borrado e índices; verificar con pruebas de modelo que el índice único `(TipoActa, NumeroActa, Anio)` y las claves foráneas estén presentes.
- [x] 1.3 Implementar el servicio transaccional de expedientes y actas con transiciones válidas, detección de coincidencias de titulares/DNI y traducción explícita de conflictos de unicidad/concurrencia; verificar duplicado exacto, coincidencia potencial y conflicto de versión.
- [x] 1.4 Implementar persistencia idempotente de `PagosSat` y escritura de `AuditoriaLog` para operaciones exitosas y fallidas; verificar que un reintento con la misma clave no cree una segunda operación.
- [x] 1.5 Crear la migración inicial de `AuditoriaDB` y revisar el SQL generado, incluyendo el índice único; verificarla en una base de integración sin ejecutar migraciones destructivas en el arranque.

## 2. Opciones e integraciones

- [x] 2.1 Crear `OcrSettings`, `SatPaymentSettings` y `DigitalSignatureSettings` con validación de URLs, identificadores, timeouts y valores obligatorios; verificar `ValidateOnStart` ante configuración válida e inválida.
- [x] 2.2 Sustituir claves y endpoints dummy de `appsettings.json` por configuración no secreta y documentar User Secrets/variables de entorno por ambiente; verificar que no existan secretos reales ni valores dummy habilitados fuera de desarrollo.
- [x] 2.3 Configurar `Program.cs` con `AuditoriaDbContext`, Options, `HttpClientFactory`, servicios de aplicación y autorización por roles; verificar que la aplicación arranque correctamente con configuración válida y falle explícitamente con configuración inválida.
- [x] 2.4 Implementar interfaces y adaptadores OCR, SAT y Firma Digital con correlación, idempotencia, timeout, clasificación de errores y estados seguros; verificar respuestas exitosas, inválidas, timeout y repetidas sin falsos éxitos.

## 3. Backend MVC y seguridad de flujos

- [x] 3.1 Crear view models y validadores para búsqueda, solicitud, pago, seguimiento, subsanación, revisión, OCR y decisiones de operador; verificar validación de datos requeridos y mensajes localizados en español.
- [x] 3.2 Crear `RegistroCivilController` para búsqueda, creación de expediente, pago, seguimiento, subsanación, alertas y descarga; verificar rutas, antiforgery en POST, autorización de propietario y estados de redirección.
- [x] 3.3 Crear `MesaPartesController` para bandeja, validación, duplicidad, OCR, observaciones, subsanación y reportes; verificar que las acciones requieran `OperadorMesaPartes` u otro rol autorizado.
- [x] 3.4 Implementar respuestas seguras para 403, 404, errores de validación, duplicidad, concurrencia y fallos externos; verificar que no se revelen expedientes ajenos, secretos, documentos ni detalles internos.
- [x] 3.5 Registrar auditoría para autenticación, accesos, cambios de estado, decisiones, descargas e integraciones; verificar correlación, resultado y minimización de datos en cada evento.

## 4. Frontend Razor y tema visual

- [x] 4.1 Actualizar `_Layout.cshtml` con Bootstrap 5 y Bootswatch Flatly versionado, idioma español, navegación responsive, accesibilidad, usuario/rol, alertas y scripts; verificar renderizado en viewport móvil y escritorio.
- [x] 4.2 Crear vistas Razor de Ciudadano para inicio/búsqueda, resultados, solicitud, pago, seguimiento, subsanación, alertas y descarga; verificar que cada vista use view models y muestre estados y errores accionables.
- [x] 4.3 Crear vistas Razor de Operador de Mesa de Partes para bandeja, detalle, validación, OCR, duplicidad, observaciones, subsanación y reportes; verificar que los controles se oculten o denieguen según rol.
- [x] 4.4 Añadir parciales reutilizables para resumen de expediente, línea de estados, alertas, validación y mensajes de error; verificar que no se duplique marcado crítico entre flujos.
- [x] 4.5 Añadir pruebas de renderizado y navegación para layout, vistas ciudadanas y vistas de operador; verificar títulos, enlaces, formularios antiforgery, mensajes y ausencia de errores de Razor.

## 5. Integración y verificación

- [x] 5.1 Ejecutar pruebas unitarias y de integración de persistencia, Options, servicios, controladores y vistas; verificar criterios de aceptación de las tres specs nuevas.
- [x] 5.2 Ejecutar compilación, análisis de formato y validación de migraciones en entorno de prueba; verificar que no haya warnings nuevos, secretos detectables ni cambios destructivos no autorizados.
- [x] 5.3 Actualizar README y documentación de arquitectura con rutas de código, configuración por ambiente, migración controlada y flujos MVC implementados; verificar enlaces y consistencia con los documentos SDD.
- [x] 5.4 Ejecutar `openspec validate --all --strict`, pruebas del proyecto y revisión de `git diff --check`; verificar que el alcance incluya solo la implementación prevista y que los criterios de aceptación estén cubiertos.

## Workflow follow-up

- Revisar la implementación y archivar el cambio con `/opsx-archive` cuando todas las pruebas y criterios hayan sido aceptados.
