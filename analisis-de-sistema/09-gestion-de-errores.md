# 09. Gestion de Errores - MuniHuamanga

Este documento define el tratamiento de errores funcionales, tecnicos y de integracion para actas civiles. No prescribe implementacion ni mensajes que revelen informacion sensible.

| ID | Categoria | Situacion | Respuesta | Auditoria / recuperacion |
| :--- | :--- | :--- | :--- | :--- |
| ERR-01 | Validacion | Datos obligatorios ausentes o inconsistentes. | Informar campos corregibles sin cambiar el estado. | Registrar actor, campos y correlacion. |
| ERR-02 | Autorizacion | El actor no posee el rol requerido. | Denegar y mostrar mensaje generico. | Registrar decision, recurso y actor. |
| ERR-03 | Integracion | RENIEC, SAT o Firma Digital no responde. | Mantener estado previo y permitir reintento controlado. | Registrar servicio, codigo, intento y correlacion. |
| ERR-04 | Duplicado exacto | Ya existe un acta con la misma clave registral de RF-17. | Bloquear la confirmación, aun ante registros concurrentes. | Registrar referencia del recurso, resultado, motivo y operador. |
| ERR-05 | Archivo | El archivo no cumple formato, integridad o tamano. | Rechazar carga y solicitar nuevo archivo. | Registrar hash, motivo y usuario. |
| ERR-06 | Persistencia | No se puede guardar una transicion o evidencia. | No confirmar la operacion y conservar estado consistente. | Generar alerta operativa y correlacion. |
| ERR-07 | OCR | Azure Functions devuelve resultado incompleto o baja confianza. | Requerir revision manual o nueva digitalizacion. | Conservar resultado, confianza, version y revisor. |

| ID | Regla | Aplicacion | Limite |
| :--- | :--- | :--- | :--- |
| ERR-08 | Idempotencia | Pagos, consultas de identidad y firma usan correlacion. | Nunca duplicar una operacion confirmada. |
| ERR-09 | Reintento | Los fallos transitorios pueden reintentarse con espera creciente. | No reintentar errores funcionales. |
| ERR-10 | Coincidencia potencial | La clave registral difiere y coincide un titular o DNI normalizado. | Mostrar alerta para revisión. El operador puede continuar si confirma que son actas distintas. | Registrar decisión y motivo, con referencia a la coincidencia y sin reproducir identificadores completos en auditoría. |

La [especificación de persistencia](../openspec/specs/registro-civil-persistence/spec.md) distingue ambos resultados. AUD-15 registra la validación pendiente sobre libros y procedencias, y la diferencia entre la cobertura de coincidencias de esa especificación y la búsqueda actual del servicio.

```mermaid
flowchart TD
    operacion[Operacion solicitada] --> validacion{Datos y rol validos?}
    validacion -- No --> funcional[ERR-01 o ERR-02]
    validacion -- Si --> integracion{Servicio disponible?}
    integracion -- No --> transitorio[ERR-03]
    transitorio --> reintento{Reintento permitido?}
    reintento -- Si --> integracion
    reintento -- No --> alerta[Alerta en pantalla y seguimiento]
    integracion -- Si --> duplicidad{Misma clave registral?}
    duplicidad -- Si --> conflicto[ERR-04 y bloqueo]
    duplicidad -- No --> coincidencia{Coincide titular o DNI?}
    coincidencia -- Si --> revision{ERR-10 el operador confirma actas distintas?}
    revision -- Si --> persistencia{Persistencia confirmada?}
    revision -- No --> investigar[Registrar decision y revisar]
    coincidencia -- No --> persistencia
    persistencia -- No --> tecnico[ERR-06]
    persistencia -- Si --> exito[Operacion confirmada y auditada]
```
