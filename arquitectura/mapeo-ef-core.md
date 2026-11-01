# Mapeo EF Core - AuditoriaDB

Este documento define el mapeo conceptual para EF Core de las tablas de `AuditoriaDB`. Las clases y configuraciones descritas son un contrato de diseño; no existen como implementación en este cambio.

## Convenciones generales

| Área | Decisión | Justificación |
| :--- | :--- | :--- |
| Entidades | `Expediente`, `ActaRegistral`, `PagoSat`, `AuditoriaLog` | Un tipo de dominio por tabla documentada. |
| Claves | `Guid`/UUID no nulo | Evita colisiones entre instancias y facilita correlación. |
| Columnas | PascalCase lógico con nombres de tabla plural | Alinea modelo conceptual y `AuditoriaDB`. |
| Fechas | `DateTimeOffset` en UTC | Conserva zona y permite auditoría consistente. |
| Texto | `string` con `HasMaxLength` explícito | Impide columnas ilimitadas por convención. |
| Importe | `decimal` con precisión `(12,2)` | Evita errores de punto flotante. |
| Hash | `string` de longitud 64 | Representa SHA-256 hexadecimal sin guardar el archivo. |
| Enumeraciones | Valores persistidos como texto controlado | Facilita inspección y evita dependencia del valor numérico CLR. |
| Concurrencia | `RowVersion` o token equivalente | Protege revisión humana y cambios de estado. |

## Correspondencia entidad/tabla

| Entidad conceptual | Tabla | Propiedades representativas | Tipo CLR conceptual | Tipo SQL lógico |
| :--- | :--- | :--- | :--- | :--- |
| `Expediente` | `Expedientes` | Id, NumeroExpediente, CiudadanoId, TipoActa, Estado, fechas, RowVersion | `Guid`, `string`, `DateTimeOffset`, token | UUID, VARCHAR, DATETIMEOFFSET, BINARY |
| `ActaRegistral` | `ActasRegistrales` | Id, ExpedienteId, identidad registral, titulares, hash, OCR | `Guid`, `string`, `short`, `decimal?` | UUID, VARCHAR, SMALLINT, DECIMAL |
| `PagoSat` | `PagosSat` | Id, ExpedienteId, IdempotencyKey, orden, importe, estado | `Guid`, `string`, `decimal`, `DateTimeOffset` | UUID, VARCHAR, DECIMAL, DATETIMEOFFSET |
| `AuditoriaLog` | `AuditoriaLogs` | Id, ExpedienteId, correlación, actor, operación, resultado | `Guid`, `string`, `DateTimeOffset` | UUID, VARCHAR, DATETIMEOFFSET |

## Configuraciones por entidad

| Configuración conceptual | Tabla | Configuración requerida | Justificación |
| :--- | :--- | :--- | :--- |
| `ExpedienteConfiguration` | `Expedientes` | PK `ExpedienteId`; índice único `NumeroExpediente`; longitudes; `RowVersion`; fechas requeridas. | El expediente es la raíz y debe ser idempotente. |
| `ActaRegistralConfiguration` | `ActasRegistrales` | PK; FK requerida a expediente con `DeleteBehavior.Restrict`; índice único `(TipoActa, NumeroActa, Anio)`; longitudes de titulares y DNI; precisión OCR. | Protege identidad registral y evita pérdida accidental de actas. |
| `PagoSatConfiguration` | `PagosSat` | PK; FK requerida con `Restrict`; índices en expediente y orden; índice único `IdempotencyKey`; importe `(12,2)`. | Evita pagos repetidos y permite conciliación. |
| `AuditoriaLogConfiguration` | `AuditoriaLogs` | PK; FK opcional con `SetNull`; índices en correlación, expediente y fecha; texto acotado. | Conserva eventos aunque el expediente deje de estar disponible. |

## Relaciones y restricciones

| Relación / índice | Mapeo EF Core esperado | Regla |
| :--- | :--- | :--- |
| Expediente-Actas | `HasMany(...).WithOne(...).HasForeignKey(...).OnDelete(Restrict)` | Una acta pertenece a un expediente y no se elimina en cascada. |
| Expediente-Pagos | `HasMany(...).WithOne(...).HasForeignKey(...).OnDelete(Restrict)` | El historial de pagos no se elimina al cerrar el expediente. |
| Expediente-Auditoría | `HasMany(...).WithOne(...).HasForeignKey(...).OnDelete(SetNull)` | Un evento puede conservarse sin retener la FK. |
| Identidad registral | `HasIndex(x => new { x.TipoActa, x.NumeroActa, x.Anio }).IsUnique()` | Bloquea duplicados exactos. |
| Idempotencia SAT | `HasIndex(x => x.IdempotencyKey).IsUnique()` | Impide crear dos operaciones locales para la misma solicitud. |
| Concurrencia | Marcar `RowVersion` como token de concurrencia | Evita sobrescritura silenciosa durante revisión. |
| Datos financieros | Configurar precisión `(12,2)` | Mantiene importe exacto y comparable. |

## Enumeraciones y conversiones

| Valor | Persistencia | Validación |
| :--- | :--- | :--- |
| `TipoActa` | Texto normalizado | Solo Nacimiento, Matrimonio o Defunción. |
| `EstadoExpediente` | Texto normalizado | Borrador, PendientePago, EnRevision, Subsanacion, Firmado, Entregado. |
| `EstadoPagoSat` | Texto normalizado | Creada, Pendiente, Confirmada, Rechazada, Conciliada. |
| `EstadoOcr` | Texto normalizado | Pendiente, Procesado, Validado, Rechazado. |
| `ResultadoAuditoria` | Texto normalizado | Exito, Rechazo, Error, Pendiente. |

La conversión debe rechazar valores desconocidos durante lectura o validación de entrada. No se debe aceptar silenciosamente un valor por defecto.

## Patrón Options y registro

| Elemento | Responsabilidad | Regla de diseño |
| :--- | :--- | :--- |
| Opciones de persistencia | Exponer cadena, proveedor y nombre lógico de `AuditoriaDB` fuera de entidades. | Las credenciales se obtienen de configuración segura, nunca de código o documentación. |
| Registro de contexto | Aplicar proveedor y configuraciones de entidad en el arranque. | Validar opciones obligatorias antes de abrir conexiones. |
| Descubrimiento | Usar `ApplyConfigurationsFromAssembly` o un registro explícito equivalente. | Toda entidad debe tener configuración detectable y verificable. |
| Validación de modelo | Ejecutar comprobaciones de claves, índices, precisión y relaciones. | Fallar explícitamente ante un modelo incompleto. |
| Extensibilidad | Permitir configuraciones adicionales por módulo sin modificar las existentes. | Las nuevas tablas deben agregar configuración y trazabilidad propia. |

El patrón Options documenta la frontera de configuración, no un nombre de clase implementado. El futuro `DbContext` debe permanecer desacoplado de secretos y aceptar la configuración desde el contenedor de dependencias.

```mermaid
flowchart LR
    options[Opciones de persistencia] --> contexto[Contexto AuditoriaDB]
    contexto --> descubrimiento[Descubrimiento de configuraciones]
    descubrimiento --> entidades[Entidades y relaciones]
    entidades --> indices[Indices y restricciones]
    indices --> validacion[Validacion del modelo]
```

## Matriz de trazabilidad

| Entidad / configuración | Restricción cubierta | Referencia |
| :--- | :--- | :--- |
| `ExpedienteConfiguration` | PK, número único, estados y concurrencia | RF-03, RC-03 |
| `ActaRegistralConfiguration` | FK, índice único registral y OCR validado | RF-16, RF-17, ALM-04 |
| `PagoSatConfiguration` | FK, importe, idempotencia y estado | RF-04, EXT-02 |
| `AuditoriaLogConfiguration` | Correlación, resultado, fecha e inmutabilidad lógica | RF-13, RNF-02 |
