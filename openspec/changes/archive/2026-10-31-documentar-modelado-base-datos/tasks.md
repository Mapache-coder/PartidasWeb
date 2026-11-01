# Tasks

## 1. Modelo relacional de AuditoriaDB

- [x] 1.1 Crear `arquitectura/modelado-base-datos.md` con tablas Markdown para `Expedientes`, `ActasRegistrales`, `PagosSat` y `AuditoriaLogs`, incluyendo tipos lógicos, nulabilidad, claves primarias/foráneas y cardinalidades; verificar que las cuatro tablas y sus relaciones estén presentes.
- [x] 1.2 Documentar en `modelado-base-datos.md` las restricciones de dominio, estados, importes, fechas, hashes y reglas de borrado; verificar que cada restricción tenga una aplicación y una referencia trazable.
- [x] 1.3 Documentar el índice único `(TipoActa, NumeroActa, Anio)` y la coincidencia complementaria de titulares/DNI; verificar que se distinga el bloqueo de duplicados exactos de la alerta de revisión.
- [x] 1.4 Incorporar un diagrama Mermaid y una matriz de trazabilidad hacia RF-03, RF-04, RF-13, RF-17, ALM y RCV; verificar que los identificadores referenciados existan en la documentación vigente.

## 2. Mapeo EF Core y patrón Options

- [x] 2.1 Crear `arquitectura/mapeo-ef-core.md` con la correspondencia entidad/tabla/columna y tipos CLR/SQL conceptuales; verificar que cubra las cuatro entidades sin prescribir código ejecutable.
- [x] 2.2 Especificar las clases `IEntityTypeConfiguration<T>`, relaciones, longitudes, precisión decimal, enumeraciones, índices, concurrencia y comportamiento de borrado; verificar que cada decisión tenga una tabla de configuración y una justificación.
- [x] 2.3 Documentar el registro de configuraciones mediante el patrón Options y `ApplyConfigurationsFromAssembly` o equivalente, incluyendo validaciones de arranque y extensibilidad; verificar que no se introduzcan nombres de clases C# existentes como si ya estuvieran implementados.
- [x] 2.4 Añadir una matriz de trazabilidad entidad/configuración/restricción/requisito; verificar que el índice único y las claves foráneas estén cubiertos.

## 3. Contratos de OCR y SAT

- [x] 3.1 Crear `arquitectura/contratos-integracion-datos.md` con el contrato de solicitud, respuesta y error para OCR en Azure Functions; verificar correlación, versión, confianza, validación humana, idempotencia y metadatos de auditoría.
- [x] 3.2 Documentar el contrato de creación, consulta, confirmación y conciliación de pagos SAT; verificar importe, expediente, referencia, estados, idempotencia y regla de no avanzar ante timeout o respuesta ambigua.
- [x] 3.3 Definir catálogos de estados, clasificación de errores, reintentos, timeouts y minimización de datos para ambas integraciones; verificar correspondencia con EXT-05 a EXT-12 y `09-gestion-de-errores.md`.
- [x] 3.4 Incorporar diagramas Mermaid de secuencia o flujo y una matriz de trazabilidad hacia RF-04, RF-16, EXT-02, EXT-04 y RF-13; verificar que los diagramas sean sintácticamente válidos y no incluyan secretos ni endpoints reales.

## 4. Integración y validación documental

- [x] 4.1 Revisar `arquitectura/README.md` si existe y añadir los nuevos documentos al índice o, si no existe, actualizar el punto de entrada documental correspondiente; verificar enlaces relativos válidos.
- [x] 4.2 Actualizar referencias cruzadas de almacenamiento, integraciones y C4 solo cuando evite contradicciones; verificar que el alcance siga limitado al Registro Civil y que no aparezcan Licencias, ITSE, SUNAT o Zero Trust.
- [x] 4.3 Ejecutar `scripts/validate-analisis-sistema.ps1`, `openspec validate --all --strict` y `git diff --check`; verificar validación exitosa y ausencia de cambios en `.cs`, `.csproj`, `.sln` o manifiestos de dependencias.

## Workflow follow-up

- Revisar los documentos generados y archivar el cambio con `/opsx-archive` cuando la documentación sea aceptada.
