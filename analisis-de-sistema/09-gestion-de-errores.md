# 09. Gestion de Errores - MuniHuamanga

Este documento define el tratamiento de errores funcionales, tecnicos y de integracion para actas civiles. No prescribe implementacion ni mensajes que revelen informacion sensible.

| ID | Categoria | Situacion | Respuesta | Auditoria / recuperacion |
| :--- | :--- | :--- | :--- | :--- |
| ERR-01 | Validacion | Datos obligatorios ausentes o inconsistentes. | Informar campos corregibles sin cambiar el estado. | Registrar actor, campos y correlacion. |
| ERR-02 | Autorizacion | El actor no posee el rol requerido. | Denegar y mostrar mensaje generico. | Registrar decision, recurso y actor. |
| ERR-03 | Integracion | RENIEC, SAT o Firma Digital no responde. | Mantener estado previo y permitir reintento controlado. | Registrar servicio, codigo, intento y correlacion. |
| ERR-04 | Duplicidad | El indice unico o la coincidencia de titulares/DNI detecta posible duplicado. | Bloquear confirmacion y mostrar alerta para revision. | Registrar claves, coincidencia y operador. |
| ERR-05 | Archivo | El archivo no cumple formato, integridad o tamano. | Rechazar carga y solicitar nuevo archivo. | Registrar hash, motivo y usuario. |
| ERR-06 | Persistencia | No se puede guardar una transicion o evidencia. | No confirmar la operacion y conservar estado consistente. | Generar alerta operativa y correlacion. |
| ERR-07 | OCR | Azure Functions devuelve resultado incompleto o baja confianza. | Requerir revision manual o nueva digitalizacion. | Conservar resultado, confianza, version y revisor. |

| ID | Regla | Aplicacion | Limite |
| :--- | :--- | :--- | :--- |
| ERR-08 | Idempotencia | Pagos, consultas de identidad y firma usan correlacion. | Nunca duplicar una operacion confirmada. |
| ERR-09 | Reintento | Los fallos transitorios pueden reintentarse con espera creciente. | No reintentar errores funcionales. |

```mermaid
flowchart TD
    operacion[Operacion solicitada] --> validacion{Datos y rol validos?}
    validacion -- No --> funcional[ERR-01 o ERR-02]
    validacion -- Si --> integracion{Servicio disponible?}
    integracion -- No --> transitorio[ERR-03]
    transitorio --> reintento{Reintento permitido?}
    reintento -- Si --> integracion
    reintento -- No --> alerta[Alerta en pantalla y seguimiento]
    integracion -- Si --> duplicidad{Duplicado detectado?}
    duplicidad -- Si --> conflicto[ERR-04 y revision]
    duplicidad -- No --> persistencia{Persistencia confirmada?}
    persistencia -- No --> tecnico[ERR-06]
    persistencia -- Si --> exito[Operacion confirmada y auditada]
```
