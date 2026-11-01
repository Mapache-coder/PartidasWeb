# Modelado de Base de Datos - AuditoriaDB

Este documento define el modelo lógico de persistencia del módulo de Registro Civil. Es una especificación SDD: no crea migraciones ni prescribe SQL ejecutable. Los tipos físicos deben conservar las equivalencias indicadas al seleccionar el proveedor.

## Alcance y principios

| Principio | Aplicación | Referencia |
| :--- | :--- | :--- |
| Raíz del trámite | `Expedientes` identifica la solicitud y su ciclo de vida. | RF-03, RC-03 |
| Integridad registral | `ActasRegistrales` conserva la partida fuente, datos validados y control de duplicidad. | RF-05, RF-17, ALM-01 |
| Pago trazable | `PagosSat` conserva referencias y estados, nunca secretos de integración. | RF-04, EXT-02 |
| Auditoría básica | `AuditoriaLogs` registra actor, operación, recurso, resultado y correlación. | RF-13, RNF-02 |
| Minimización | Se almacenan datos necesarios para trámite, integridad y trazabilidad. | EXT-09, RC-04 |

## Entidades y relaciones

| Entidad | Tabla | Clave primaria lógica | Relación | Propósito |
| :--- | :--- | :--- | :--- | :--- |
| Expediente | `Expedientes` | `ExpedienteId` | Raíz | Gestionar solicitud, ciudadano, estado y fechas del trámite. |
| Acta registral | `ActasRegistrales` | `ActaRegistralId` | N:1 con `Expedientes` | Identificar el acta, titulares, DNI, origen digital y datos OCR validados. |
| Pago SAT | `PagosSat` | `PagoSatId` | N:1 con `Expedientes` | Persistir orden, importe, resultado y conciliación del pago. |
| Registro de auditoría | `AuditoriaLogs` | `AuditoriaLogId` | N:1 opcional con `Expedientes` | Registrar eventos de seguridad, trámite, integración y datos. |

```mermaid
erDiagram
    EXPEDIENTES ||--o{ ACTAS_REGISTRALES : contiene
    EXPEDIENTES ||--o{ PAGOS_SAT : registra
    EXPEDIENTES ||--o{ AUDITORIA_LOGS : origina
    EXPEDIENTES {
        uuid ExpedienteId PK
        string NumeroExpediente UK
        string Estado
        string TipoActa
        datetime FechaCreacion
    }
    ACTAS_REGISTRALES {
        uuid ActaRegistralId PK
        uuid ExpedienteId FK
        string TipoActa
        string NumeroActa
        int Anio
    }
    PAGOS_SAT {
        uuid PagoSatId PK
        uuid ExpedienteId FK
        string IdempotencyKey UK
        decimal Importe
        string Estado
    }
    AUDITORIA_LOGS {
        uuid AuditoriaLogId PK
        uuid ExpedienteId FK
        string ActorId
        string Operacion
        datetime FechaUtc
    }
```

## Tabla `Expedientes`

| Columna | Tipo lógico | Nulo | Clave / restricción | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `ExpedienteId` | UUID/GUID | No | PK | Identificador interno estable. |
| `NumeroExpediente` | VARCHAR(40) | No | Único | Número visible e idempotente del trámite. |
| `CiudadanoId` | VARCHAR(20) | No | Índice | DNI/CE del solicitante, normalizado y minimizado. |
| `CorreoContacto` | VARCHAR(254) | Sí | Formato válido si existe | Medio de recuperación o contacto registrado; no implica notificación externa. |
| `TipoActa` | VARCHAR(20) | No | Dominio: Nacimiento, Matrimonio, Defunción | Tipo solicitado. |
| `Estado` | VARCHAR(24) | No | Catálogo de estados | Borrador, PendientePago, EnRevision, Subsanacion, Firmado o Entregado. |
| `FechaCreacionUtc` | DATETIMEOFFSET | No | No futura | Fecha de creación en UTC. |
| `FechaActualizacionUtc` | DATETIMEOFFSET | No | No anterior a creación | Última transición persistida. |
| `RowVersion` | BINARY/UUID | No | Concurrencia | Token para evitar actualizaciones perdidas. |

## Tabla `ActasRegistrales`

| Columna | Tipo lógico | Nulo | Clave / restricción | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `ActaRegistralId` | UUID/GUID | No | PK | Identificador interno del registro. |
| `ExpedienteId` | UUID/GUID | No | FK a `Expedientes`; RESTRICT | Expediente al que pertenece. |
| `TipoActa` | VARCHAR(20) | No | Parte del índice único | Nacimiento, Matrimonio o Defunción. |
| `NumeroActa` | VARCHAR(40) | No | Parte del índice único | Número registral normalizado. |
| `Anio` | SMALLINT | No | Rango institucional válido | Año registral de cuatro dígitos. |
| `TitularPrincipal` | VARCHAR(200) | No | Normalizado | Nombre del titular principal. |
| `TitularSecundario` | VARCHAR(200) | Sí | Normalizado si existe | Segundo titular, por ejemplo en matrimonio. |
| `DniTitularPrincipal` | VARCHAR(20) | Sí | Índice de búsqueda | DNI/CE si está disponible en el acta. |
| `DniTitularSecundario` | VARCHAR(20) | Sí | Índice de búsqueda | DNI/CE del segundo titular si corresponde. |
| `DocumentoFuenteHash` | CHAR(64) | No | Hash hexadecimal | Integridad del escaneo o archivo fuente. |
| `DocumentoFuenteRef` | VARCHAR(300) | No | Referencia no secreta | Ubicación lógica del documento, sin contenido binario en la tabla. |
| `OcrEstado` | VARCHAR(24) | Sí | Pendiente, Procesado, Validado, Rechazado | Estado del procesamiento OCR. |
| `OcrConfianza` | DECIMAL(5,4) | Sí | 0 a 1 | Confianza informada por Azure Functions. |
| `OcrVersion` | VARCHAR(80) | Sí | Requerida si hay OCR | Versión del modelo o servicio. |
| `OcrValidadoPor` | VARCHAR(20) | Sí | Requerido antes de oficializar | Actor que confirmó los datos extraídos. |
| `OcrValidadoUtc` | DATETIMEOFFSET | Sí | Requerida si está validada | Fecha de validación humana. |
| `FechaRegistroUtc` | DATETIMEOFFSET | No | No futura | Fecha de alta del registro. |

### Regla de duplicidad

| Control | Regla | Resultado |
| :--- | :--- | :--- |
| Bloqueo exacto | Índice único compuesto `UX_ActasRegistrales_Tipo_Numero_Anio` sobre `(TipoActa, NumeroActa, Anio)`. | La persistencia rechaza un segundo registro con la misma identidad registral. |
| Alerta potencial | Comparar `TitularPrincipal`, titulares secundarios y DNI normalizados contra coincidencias existentes. | El operador revisa la coincidencia antes de confirmar; no sustituye al índice único. |
| Concurrencia | Usar `RowVersion` o equivalente en actualizaciones del acta. | Evita que dos revisiones sobrescriban la validación humana. |

## Tabla `PagosSat`

| Columna | Tipo lógico | Nulo | Clave / restricción | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `PagoSatId` | UUID/GUID | No | PK | Identificador interno. |
| `ExpedienteId` | UUID/GUID | No | FK a `Expedientes`; RESTRICT | Expediente pagado. |
| `IdempotencyKey` | VARCHAR(100) | No | Único | Clave estable de la operación SAT. |
| `OrdenSatRef` | VARCHAR(100) | No | Índice | Referencia de orden devuelta por SAT. |
| `Importe` | DECIMAL(12,2) | No | Mayor que cero | Importe solicitado y confirmado. |
| `Moneda` | CHAR(3) | No | Catálogo institucional | Moneda de la tasa. |
| `Estado` | VARCHAR(24) | No | Creada, Pendiente, Confirmada, Rechazada, Conciliada | Estado local de pago. |
| `CodigoRespuesta` | VARCHAR(40) | Sí | Sin secreto | Código funcional o técnico devuelto. |
| `FechaOperacionUtc` | DATETIMEOFFSET | No | No futura | Momento de la última respuesta aceptada. |
| `FechaConciliacionUtc` | DATETIMEOFFSET | Sí | Requerida si Conciliada | Momento de conciliación. |
| `RespuestaHash` | CHAR(64) | Sí | Integridad | Hash de la respuesta minimizada almacenada. |

## Tabla `AuditoriaLogs`

| Columna | Tipo lógico | Nulo | Clave / restricción | Descripción |
| :--- | :--- | :---: | :--- | :--- |
| `AuditoriaLogId` | UUID/GUID | No | PK | Identificador del evento. |
| `ExpedienteId` | UUID/GUID | Sí | FK a `Expedientes`; SET NULL | Expediente relacionado, si aplica. |
| `CorrelationId` | UUID/GUID | No | Índice | Correlación de la operación o integración. |
| `ActorId` | VARCHAR(20) | Sí | Minimizado | Usuario, rol o sistema que origina el evento. |
| `Operacion` | VARCHAR(80) | No | Catálogo extensible | Acción registrada. |
| `Recurso` | VARCHAR(120) | No | Sin payload sensible | Recurso afectado. |
| `Resultado` | VARCHAR(24) | No | Exito, Rechazo, Error, Pendiente | Resultado observable. |
| `CodigoError` | VARCHAR(40) | Sí | Catálogo de errores | Código sin credenciales ni datos personales innecesarios. |
| `DetalleHash` | CHAR(64) | Sí | Integridad | Hash del detalle minimizado, no el secreto o documento completo. |
| `FechaUtc` | DATETIMEOFFSET | No | No futura | Momento del evento en UTC. |

## Integridad y retención

| Regla | Aplicación | Referencia |
| :--- | :--- | :--- |
| Claves foráneas | No eliminar un expediente con actas o pagos; conservar auditoría según política institucional. | RF-03, RCV-03 |
| Estados | Rechazar transiciones no definidas y registrar toda transición aceptada. | RF-03, RF-13 |
| Fechas | Persistir UTC; impedir fechas futuras y actualizaciones anteriores a la creación. | RNF-02 |
| Hashes | Calcular y conservar hash para archivos, OCR y respuestas integrables. | ALM-06, EXT-09 |
| Auditoría | No modificar eventos confirmados; aplicar retención institucional y respaldos. | RF-13, RCV-03 |
| Privacidad | No guardar credenciales, tokens, secretos ni contenido innecesario de respuestas externas. | EXT-05, EXT-09 |

## Trazabilidad

| Elemento | Requisito / arquitectura |
| :--- | :--- |
| Ciclo del expediente | RF-03, HU-02, CU-01 |
| Pago y conciliación | RF-04, EXT-02, CU-02 |
| Auditoría | RF-13, RNF-02, CU-06 |
| Duplicidad registral | RF-17, CU-03, ALM-06 |
| Archivos y OCR | RF-16, ALM-01, ALM-04, CU-08 |
| Respaldo y recuperación | RCV-01, RCV-03, RCV-07 |
