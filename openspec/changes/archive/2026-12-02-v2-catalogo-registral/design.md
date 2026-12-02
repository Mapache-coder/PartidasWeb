# Diseño — Catálogo registral V2

## Context

`registro-civil-persistence` define la unicidad tipo/número/año y exige una asociación con expediente al registrar o validar el acta. `registro-civil-mvc-flows` protege el mantenimiento y distingue existencia de emisión. La arquitectura objetivo M02 define actas independientes y originales privados, con SQL para metadatos y archivos fuera de la base. Este diseño se funda en documentación y especificaciones vigentes. El esquema físico y los datos heredados deberán inventariarse antes de generar DDL.

## Goals / Non-Goals

**Objetivos.** Resolver por clave la existencia pública indexada y habilitar mantenimiento, digitalización y verificación para personal expresamente autorizado. Mantener las restricciones de seguridad vigentes y verificar la transición en SQL Server desechable.

**Fuera de alcance.** Solicitudes, pagos, firma, OCR, alta de cuentas, correo, recuperación, reestructuración de otros módulos y despliegue en Azure.

## Decisions

### Catálogo y consulta

- M02 conserva el identificador del acta y un índice único relacional sobre `(TipoActa, NumeroActaNormalizado, Anio)`. La clave elimina de los extremos los espacios Unicode reconocidos por `string.Trim()`, incluidos los tabuladores. SQL aplica la misma expresión al diagnóstico previo, la columna calculada y el número consultado, con las reglas de mayúsculas de la base. Los números heredados no se reescriben y los nuevos conservan mayúsculas, minúsculas y caracteres internos del valor capturado. La verificación previa orienta la interfaz y el índice decide conflictos concurrentes. Una coincidencia parcial de titulares o DNI se revisa solo en contexto institucional autorizado. La corrección exige versión vigente y antifalsificación. Los fallos dejan el estado anterior y generan evidencia minimizada.
- RF-02 usa CT-05 y una proyección pública de existencia con tipo, número y año completos. Ante ausencia, restricción o visibilidad sin determinar, informar que no hay coincidencia visible y orientar a Registro Civil. La política aplica una ventana fija por IP de conexión con `RegistryCatalog:QueriesPerMinute`, inicialmente 30, sin confiar en cabeceras de IP que envíe el cliente. Titular, DNI, ubicación física, archivo, hash, URL, identificadores internos y aptitud quedan fuera de la respuesta, aun con cookie. RF-27 conserva su propia ruta y evidencia de emisión.
- Reutilizar la autorización archivada con CT-03, PER-01/21/22 y PER-23/24/25. `CatalogoRegistralLectura` permite consultar originales, `CatalogoRegistralEscritura` habilita mantenimiento y carga, y `CatalogoRegistralAptitud` es una concesión explícita e independiente para evaluar. Cada operación comprueba el recurso, la versión y la antifalsificación cuando corresponde. El rol por sí solo no concede acceso. RF-02 es consulta pública y no renueva la sesión ciudadana.

### Originales y consistencia

- `ActaRegistral` admite cero o más `OriginalDigital`. La indexación es independiente de la existencia del archivo. Cada versión guarda referencia opaca, origen, tamaño, SHA-256 de bytes exactos, versión, estado, vigencia, evidencia de carga y de verificación y motivo cuando aplique. La unicidad acta/versión y una restricción filtrada para la versión vigente serializan sustituciones junto con el control de concurrencia. Los bytes de una versión se conservan inmutables.
- Una carga válida queda en `ORI-CARGADA`. La verificación manual comprueba correspondencia, legibilidad, completitud, metadatos e integridad. Aptitud es una decisión separada de la carga y de la presencia del archivo. Solo una versión vigente, verificada, íntegra y marcada apta se clasifica como apta. Una candidata pendiente u observada no sustituye por sí sola al original vigente. La sustitución verificada conserva la versión anterior como `ORI-SUSTITUIDA`. Si falta el archivo o falla su hash, se bloquea su disponibilidad y uso.
- El almacén local se configura con `RegistryCatalog:PrivateRoot` y por defecto reside en el directorio local de aplicación del usuario, fuera de `wwwroot`. La carga de demo acepta PDF de hasta 10 MiB con cabecera y cierre PDF. La validación básica no sustituye análisis de seguridad de archivos, pendiente para uso institucional. La salida se fuerza como adjunto. Usar referencias opacas, comprobar recuperabilidad e integridad y confirmar metadatos en SQL. Un fallo de SQL puede dejar un objeto privado sin publicar para conciliación autorizada. La lectura requiere autorización, evita caché pública y audita el resultado. Blob privado permanece como alternativa posterior.

### Evolución incremental de persistencia

Mantener .NET 9, EF Core 9 y ASP.NET Core MVC, una base física y ambos DbContext. Los cambios de catálogo pertenecen a `AuditoriaDbContext`. `IdentityDbContext` y ambos historiales se preservan.

El inventario del modelo encontró tres dependencias concretas. El alta MVC creaba un borrador artificial para satisfacer la FK. Las proyecciones del listado y detalle suponían un estado de expediente. El servicio de persistencia exigía un expediente y metadatos de archivo en toda alta. Las rutas de mantenimiento ahora manejan el alta y las proyecciones sin expediente, y la persistencia verifica las referencias históricas cuando están presentes.

1. **Preflight.** Inventariar índices y restricciones, asociaciones, cardinalidades, referencias de originales, valores de visibilidad y hashes. Medir duplicados y ausencias bajo la normalización propuesta. Conservar copia consistente de SQL y archivos y probar restauración aislada. Colisiones y vínculos ambiguos se resuelven mediante revisión autorizada. El cambio no asigna actas por inferencia.
2. **Expansión.** `RegistryCatalogV2` agrega visibilidad privada por defecto, la columna calculada de número normalizado y la tabla de originales. Preserva referencias e identificadores históricos. Las referencias heredadas no se convierten automáticamente en originales ni habilitan visibilidad o aptitud.
3. **Desacoplamiento.** La misma migración transaccional vuelve opcional la FK histórica y admite nulos en metadatos fuente sin archivo. Mantiene ambos enlaces sin cascada. La FK opcional y no única `Expediente.ActaRegistralId` admite varias referencias futuras sin inferir ninguna ni cambiar los vínculos históricos.
4. **Corte y recuperación.** Validar catálogos, cardinalidades, huérfanos, clave única e historiales antes y después en LocalDB desechable. Hacer explícito el límite de reversibilidad. Con actas independientes o versiones nuevas, regresar al esquema obligatorio requiere restauración verificada o reconciliación autorizada. Evitar borrar filas o crear expedientes ficticios para forzar un `Down`. Generar SQL revisable durante Apply y autorizar aparte cualquier transición de una base existente.

### Dataset reproducible

La prueba relacional de catálogo genera y carga la fixture en un LocalDB nuevo. Usa claves reservadas por tipo y categoría. La repetición verifica el corpus y los hashes sin sobrescribir archivos. Las filas, sus PDF ficticios marcados «SIN VALOR OFICIAL» y el almacén temporal se usan exclusivamente durante la prueba aislada. El perfil predeterminado es `initial`. Para ampliar de forma explícita la fixture aislada se puede usar `PARTIDAS_REGISTRY_DEMO_PROFILE=1000`. Las claves e identificadores del perfil inicial quedan incluidos en el ampliado con la misma clasificación.

| Tipo de acta | Total | Digitalizadas aptas | Digitalizadas no aptas | Físicas sin archivo |
| --- | ---: | ---: | ---: | ---: |
| Nacimiento | 94 | 65 | 5 | 24 |
| Matrimonio | 20 | 14 | 1 | 5 |
| Defunción | 20 | 14 | 1 | 5 |
| **Total inicial** | **134** | **93** | **7** | **34** |

El reparto inicial por tipo aproxima las proporciones anteriores y conserva los tres tipos en cada categoría. El perfil de ampliación retiene la distribución anterior de 490/35/175 nacimientos, 105/8/37 matrimonios y 105/7/38 defunciones. Las cargas sin revisar se prueban por separado. La fixture no crea cuentas, expedientes, pagos ni emisiones.

### Diagnóstico previo de solo lectura

Sobre una copia autorizada del esquema anterior, comprobar primero servidor e historiales. La siguiente consulta devuelve agregados. Los vínculos múltiples se conservan y requieren resolución antes de intentar una conversión automática.

~~~sql
SELECT DB_NAME() AS Catalogo,
       CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS Servidor;
SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT MigrationId FROM dbo.__IdentityMigrationsHistory ORDER BY MigrationId;
SELECT COUNT_BIG(*) AS ClavesNormalizadasEnColision FROM (
    SELECT 1 AS Colision FROM dbo.ActasRegistrales
    GROUP BY TipoActa, UPPER(TRIM(
        NCHAR(9) + NCHAR(10) + NCHAR(11) + NCHAR(12) + NCHAR(13) + NCHAR(32) +
        NCHAR(133) + NCHAR(160) + NCHAR(5760) +
        NCHAR(8192) + NCHAR(8193) + NCHAR(8194) + NCHAR(8195) + NCHAR(8196) +
        NCHAR(8197) + NCHAR(8198) + NCHAR(8199) + NCHAR(8200) + NCHAR(8201) + NCHAR(8202) +
        NCHAR(8232) + NCHAR(8233) + NCHAR(8239) + NCHAR(8287) + NCHAR(12288)
        FROM NumeroActa COLLATE Latin1_General_100_BIN2
    ) COLLATE DATABASE_DEFAULT), Anio
    HAVING COUNT_BIG(*) > 1
) AS c;
SELECT COUNT_BIG(*) AS ExpedientesConVariasActas FROM (
    SELECT ExpedienteId FROM dbo.ActasRegistrales
    GROUP BY ExpedienteId HAVING COUNT_BIG(*) > 1
) AS v;
SELECT COUNT_BIG(*) AS ReferenciasARevisar FROM dbo.ActasRegistrales
WHERE NULLIF(LTRIM(RTRIM(DocumentoFuenteRef)), '') IS NULL OR DocumentoFuenteRef = 'pendiente'
    OR NULLIF(LTRIM(RTRIM(DocumentoFuenteHash)), '') IS NULL OR DocumentoFuenteHash = REPLICATE('0', 64);
~~~

Para un corte futuro, detener escrituras y conservar en el mismo punto de recuperación el respaldo de SQL y un inventario protegido de originales con referencia, tamaño y SHA-256. Restaurar ambos en un destino aislado, comparar historiales y comprobar recuperabilidad y hashes antes de autorizar un corte. El `Down` bloquea la reversión si perdería vínculos nuevos, visibilidad u originales, o si hay actas incompatibles con las columnas obligatorias anteriores.

## Risks / Trade-offs

- **Relaciones heredadas.** La FK opcional preserva los vínculos existentes y permite independencia operativa. Retirar la FK o invertirla sin inventario puede perder asociaciones.
- **Visibilidad y abuso.** La configuración inicial cuenta por IP de conexión dentro del host. Una política para clientes detrás de proxies o para varias instancias requerirá definir el límite de confianza. Sigue pendiente la revisión de visibilidad de filas heredadas y la clave histórica fuera de la demo.
- **SQL y archivos.** No hay commit común. Probar fallos de ambos lados, integridad en la restauración y reconciliación de objetos no publicados. Conservar las reglas de retención existentes.
