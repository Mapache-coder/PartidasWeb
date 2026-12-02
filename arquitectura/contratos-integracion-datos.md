# Contratos de Integración de Datos - OCR y SAT

Este documento define contratos lógicos para Azure Functions OCR y la pasarela SAT. No fija transporte, URL, credenciales ni SDK. Todas las operaciones deben registrar correlación y resultado en `AuditoriaLogs`.

## Convenciones comunes

| Campo | Tipo lógico | Obligatorio | Regla |
| :--- | :--- | :---: | :--- |
| `contractVersion` | VARCHAR(20) | Sí | Versión compatible del contrato. |
| `correlationId` | UUID/GUID | Sí | Identifica la operación extremo a extremo. |
| `idempotencyKey` | VARCHAR(100) | Sí en comandos | Repite la misma operación sin crear un efecto adicional. |
| `requestedAtUtc` | DATETIMEOFFSET | Sí | Fecha UTC no futura. |
| `status` | VARCHAR(24) | Sí en respuesta | Estado controlado, nunca inferido por ausencia de datos. |
| `error` | Objeto | Solo si falla | Código, categoría y mensaje seguro sin secretos. |

## Contrato OCR - Azure Functions

### Solicitud `OcrActaRequest`

| Campo | Tipo lógico | Obligatorio | Restricción |
| :--- | :--- | :---: | :--- |
| `contractVersion` | VARCHAR(20) | Sí | Versión soportada por el adaptador. |
| `correlationId` | UUID/GUID | Sí | También se persiste en auditoría. |
| `idempotencyKey` | VARCHAR(100) | Sí | Derivada de expediente, documento y versión. |
| `expedienteId` | UUID/GUID | Sí | Debe existir y estar accesible al operador. |
| `tipoActa` | VARCHAR(20) | Sí | Nacimiento, Matrimonio o Defunción. Los valores del contrato son compatibles con el catálogo técnico. El origen y uso de OCR de cada tipo se rigen por CU-08 y AUD-19. |
| `documentRef` | VARCHAR(300) | Sí | Referencia lógica al archivo; no se envía una credencial. |
| `documentHash` | CHAR(64) | Sí | Hash del archivo enviado o referenciado. |
| `expectedFields` | Lista | Sí | Campos registrales que se desean extraer. |
| `requestedAtUtc` | DATETIMEOFFSET | Sí | Momento de envío. |

### Respuesta `OcrActaResponse`

| Campo | Tipo lógico | Obligatorio | Regla |
| :--- | :--- | :---: | :--- |
| `correlationId` | UUID/GUID | Sí | Debe coincidir con la solicitud. |
| `status` | VARCHAR(24) | Sí | Processed, RequiresReview, Failed o Duplicate. |
| `extractedFields` | Objeto | Si procesa | Campo, valor normalizado, confianza y evidencia de origen. |
| `confidence` | DECIMAL(5,4) | Si procesa | Rango 0 a 1; no convierte el dato en oficial. |
| `modelVersion` | VARCHAR(80) | Si procesa | Versión reproducible del modelo. |
| `warnings` | Lista | Sí | Advertencias de lectura, calidad o ambigüedad. |
| `requiresHumanValidation` | BOOLEAN | Sí | Siempre `true` antes de confirmar datos oficiales. |
| `resultHash` | CHAR(64) | Sí si procesa | Integridad de la respuesta normalizada. |
| `completedAtUtc` | DATETIMEOFFSET | Sí | Momento de finalización. |
| `error` | Objeto | Si falla | Código y categoría segura. |

### Flujo OCR

```mermaid
sequenceDiagram
    participant O as Operador
    participant P as Plataforma
    participant F as Azure Functions
    participant D as AuditoriaDB
    O->>P: Seleccionar acta digitalizada
    P->>F: Enviar referencia, hash, campos y correlacion
    F-->>P: Campos, confianza, version y warnings
    P->>D: Persistir resultado y estado RequiresReview
    O->>P: Revisar y corregir campos
    P->>D: Registrar validacion humana
    P-->>O: Acta validada o rechazada
```

## Contrato SAT

### Solicitud de orden `SatPaymentOrderRequest`

| Campo | Tipo lógico | Obligatorio | Restricción |
| :--- | :--- | :---: | :--- |
| `contractVersion` | VARCHAR(20) | Sí | Versión soportada. |
| `correlationId` | UUID/GUID | Sí | Se conserva en orden y auditoría. |
| `idempotencyKey` | VARCHAR(100) | Sí | Única por expediente, concepto y operación. |
| `expedienteId` | UUID/GUID | Sí | Debe existir en la plataforma. |
| `amount` | DECIMAL(12,2) | Sí | Mayor que cero y calculado por la plataforma. |
| `currency` | CHAR(3) | Sí | Moneda institucional. |
| `description` | VARCHAR(160) | Sí | Concepto minimizado, sin datos sensibles innecesarios. |
| `requestedAtUtc` | DATETIMEOFFSET | Sí | Fecha UTC. |

### Respuestas y operaciones SAT

| Operación | Solicitud mínima | Respuesta | Efecto local permitido |
| :--- | :--- | :--- | :--- |
| Crear orden | Expediente, importe, moneda, idempotencia | `orderRef`, estado y correlación | Crear o reutilizar una orden Pendiente. |
| Consultar orden | `orderRef`, correlación | Estado actual, código y fecha | Actualizar solo con respuesta válida. |
| Confirmar pago | Orden, referencia de retorno, idempotencia | Confirmado o Rechazado | Aplicar CU-02. La orden, expediente, importe y moneda deben corresponder al pago confirmado. |
| Conciliar | Periodo o referencia, correlación | Resultado conciliado y código | Marcar Conciliada solo con evidencia SAT. |

### Estados SAT

| Estado externo | Estado local | Regla |
| :--- | :--- | :--- |
| `Created` | Creada | Orden registrada pero no disponible para confirmación. |
| `Pending` | Pendiente | Esperar consulta o retorno válido. |
| `Confirmed` | Confirmada | Habilitar el flujo de revisión según RF-04. |
| `Rejected` | Rechazada | No avanzar; mostrar alerta y registrar motivo. |
| `Reconciled` | Conciliada | Cierre financiero confirmado. |
| Desconocido o ambiguo | Pendiente | No inferir pago; consultar nuevamente de forma controlada. |

### Flujo SAT

```mermaid
sequenceDiagram
    participant C as Ciudadano
    participant P as Plataforma
    participant S as SAT
    participant D as AuditoriaDB
    C->>P: Solicitar pago
    P->>S: Crear orden con idempotencia
    S-->>P: Referencia y estado
    P->>D: Persistir PagosSat
    C->>S: Completar pago
    P->>S: Consultar o confirmar orden
    S-->>P: Confirmado, Rechazado o Pendiente
    P->>D: Registrar respuesta y auditoria
    P-->>C: Mostrar alerta de estado
```

## Errores, reintentos y seguridad

| Categoría | Ejemplos | Reintento | Recuperación |
| :--- | :--- | :---: | :--- |
| Funcional | Acta no legible, importe inválido, orden rechazada | No automático | Mostrar alerta y permitir corrección. |
| Técnico | Servicio no disponible, error interno | Sí, acotado | Mantener estado previo y registrar intento. |
| Timeout | Sin respuesta dentro del límite | Consulta controlada | No confirmar ni duplicar; consultar estado. |
| Respuesta inválida | Contrato incompleto, hash no coincidente | No automático | Marcar error, conservar correlación y escalar. |
| Duplicado | Idempotencia o identidad registral repetida | No | Reutilizar resultado o bloquear según RF-17. |
| Autenticación | Credencial o certificado rechazado | No automático | Alerta operativa sin revelar secreto. |

Los límites concretos de timeout y cantidad de reintentos se configuran fuera del contrato, pero deben estar definidos antes de producción. Cada intento registra sistema, operación, correlación, estado, código y fecha; nunca registra tokens, credenciales ni documentos completos.

## Trazabilidad

| Contrato / control | Referencia |
| :--- | :--- |
| OCR, confianza y validación humana | RF-16, HU-12, ALM-04, EXT-04 |
| Orden, confirmación y conciliación SAT | RF-04, CU-02, EXT-02 |
| Correlación, autenticación e idempotencia | EXT-05, EXT-06, EXT-07 |
| Errores y recuperación | EXT-08, EXT-10, EXT-11, ERR-01, ERR-02 |
| Auditoría de respuestas | RF-13, EXT-09, RNF-02 |
