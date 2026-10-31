# C4 - Nivel C2: Contenedores

Esta vista descompone la plataforma en contenedores logicos de alto nivel. Los contenedores son unidades de responsabilidad documentadas, no proyectos ni clases C# obligatorios.

## Contenedores de la plataforma

| ID | Contenedor | Responsabilidad | Tecnologia de referencia | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| C4-C2-01 | Interfaz web | Presentar busqueda, tramites, pagos, subsanacion, reportes y operaciones administrativas. | Razor Views y Bootstrap | RF-02, RF-08, RF-14, RNF-03 |
| C4-C2-02 | Aplicacion de tramites | Coordinar identidad, expedientes, pagos, validacion, firma, entrega y notificaciones. | ASP.NET Core MVC sobre .NET 9 | RF-03, RF-04, RF-05, RF-15 |
| C4-C2-03 | Servicios de identidad y seguridad | Gestionar sesiones, roles, minimo privilegio, revalidacion contextual y decisiones de acceso. | Servicios internos del monolito modular | RF-01, RF-11, RF-12, RF-13 |
| C4-C2-04 | Servicios de analitica y OCR | Generar indicadores y coordinar extraccion OCR con confianza y revision humana. | Servicios internos e integraciones documentadas | RF-08, RF-09, RF-10, RF-16 |
| C4-C2-05 | Persistencia transaccional | Conservar cuentas, actas, expedientes, pagos, estados y datos de subsanacion. | Entity Framework Core 9.0.0 y SQL Server 2025 | RC-01, RC-03, RNF-04 |
| C4-C2-06 | Auditoria y almacenamiento documental | Registrar eventos, evidencias, versiones, documentos firmados y resultados OCR. | `AuditoriaDB` y almacenamiento documentado | RF-07, RF-13, RF-15, RF-16, RNF-02 |
| C4-C2-07 | Cache y sesiones | Mantener sesiones y acelerar consultas repetidas sin sustituir la persistencia transaccional. | Redis | RNF-01, RNF-03 |
| C4-C2-08 | Pasarela SAT | Confirmar y conciliar operaciones de pago. | Sistema externo municipal | RF-04, RC-02 |

## Dependencias entre contenedores

| ID | Origen | Destino | Responsabilidad del intercambio | Regla |
| :--- | :--- | :--- | :--- | :--- |
| C4-C2-09 | Interfaz web | Aplicacion de tramites | Enviar solicitudes y presentar resultados. | Contratos de aplicacion. |
| C4-C2-10 | Aplicacion de tramites | Identidad y seguridad | Autenticar, autorizar y revalidar operaciones protegidas. | Minimo privilegio y auditoria. |
| C4-C2-11 | Aplicacion de tramites | Persistencia transaccional | Leer y actualizar el ciclo de vida del expediente. | Sin acceso directo desde otros contenedores. |
| C4-C2-12 | Aplicacion de tramites | Analitica y OCR | Solicitar reportes, exportaciones y procesamiento asistido. | Resultados con trazabilidad y revision. |
| C4-C2-13 | Aplicacion de tramites | Auditoria y almacenamiento documental | Guardar evidencias, documentos, eventos y versiones. | Operaciones criticas auditadas. |
| C4-C2-14 | Aplicacion de tramites | Pasarela SAT | Enviar ordenes y recibir confirmaciones de pago. | Frontera explicita con sistema externo. |

## Diagrama C2

```mermaid
flowchart TB
    web[ C4-C2-01 Interfaz web ]
    app[ C4-C2-02 Aplicacion de tramites ]
    seguridad[ C4-C2-03 Identidad y seguridad ]
    analitica[ C4-C2-04 Analitica y OCR ]
    datos[( C4-C2-05 Persistencia transaccional )]
    auditoria[( C4-C2-06 Auditoria y documentos )]
    cache[( C4-C2-07 Cache y sesiones )]
    sat[ C4-C2-08 Pasarela SAT ]
    web --> app
    app --> seguridad
    app --> datos
    app --> analitica
    app --> auditoria
    app --> cache
    app --> sat
```
