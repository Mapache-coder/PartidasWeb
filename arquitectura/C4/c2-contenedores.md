# C4 - Nivel C2: Contenedores

Esta vista descompone la plataforma de Registro Civil en contenedores logicos. No prescribe proyectos ni clases.

| ID | Contenedor | Responsabilidad | Tecnologia de referencia | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| C4-C2-01 | Interfaz web | Presentar acceso, busqueda, tramites, alertas y operaciones. | Razor Views y Bootstrap | RF-01, RF-02, RF-15 |
| C4-C2-02 | Aplicacion de tramites | Coordinar expedientes, pagos, validacion, OCR, firma y entrega. | ASP.NET Core MVC .NET 9 | RF-03, RF-04, RF-05, RF-16 |
| C4-C2-03 | Identidad y roles | Gestionar cuentas, sesiones y permisos por rol. | Servicio interno | RF-01, RF-11, RF-12 |
| C4-C2-04 | Reportes y OCR | Generar indicadores y coordinar OCR con revision humana. | Servicios internos y Azure Functions | RF-08, RF-09, RF-10, RF-16 |
| C4-C2-05 | Persistencia transaccional | Conservar cuentas, actas, expedientes, pagos y estados. | Entity Framework Core y SQL Server | RC-01, RC-03, RNF-04 |
| C4-C2-06 | Auditoria y documentos | Conservar eventos, archivos, firmas, versiones y OCR. | `AuditoriaDB` y almacenamiento logico | RF-07, RF-13, RF-16 |
| C4-C2-07 | Cache y sesiones | Mantener sesiones y acelerar consultas repetidas. | Redis | RNF-01, RNF-03 |
| C4-C2-08 | Adaptadores externos | Encapsular SAT, RENIEC, Firma Digital y Azure Functions. | Servicios internos | EXT-01, EXT-02, EXT-03, EXT-04 |

| ID | Origen | Destino | Intercambio | Regla |
| :--- | :--- | :--- | :--- | :--- |
| C4-C2-09 | Interfaz web | Aplicacion | Solicitudes y resultados. | Contratos de aplicacion. |
| C4-C2-10 | Aplicacion | Identidad y roles | Autenticacion y autorizacion. | Roles configurados y auditoria. |
| C4-C2-11 | Aplicacion | Persistencia | Estados y ciclo del expediente. | Sin acceso directo desde otros contenedores. |
| C4-C2-12 | Aplicacion | Reportes y OCR | Indicadores y procesamiento OCR. | Resultados con confianza y revision. |
| C4-C2-13 | Aplicacion | Auditoria y documentos | Eventos, archivos y versiones. | Operaciones criticas auditadas. |
| C4-C2-14 | Aplicacion | Adaptadores externos | Identidad, pagos, firma y OCR. | Correlacion, timeout y errores. |

```mermaid
flowchart TB
    web[C4-C2-01 Interfaz web]
    app[C4-C2-02 Aplicacion de tramites]
    acceso[C4-C2-03 Identidad y roles]
    ocr[C4-C2-04 Reportes y OCR]
    datos[(C4-C2-05 Persistencia)]
    documentos[(C4-C2-06 Auditoria y documentos)]
    cache[(C4-C2-07 Cache)]
    adaptadores[C4-C2-08 Adaptadores externos]
    web --> app
    app --> acceso
    app --> ocr
    app --> datos
    app --> documentos
    app --> cache
    app --> adaptadores
```
