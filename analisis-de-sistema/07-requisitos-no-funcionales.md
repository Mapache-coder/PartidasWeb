# Requisitos No Funcionales (RNF) - MuniHuamanga

| ID | Categoría | Descripción | Métrica / estándar | Atributos / restricciones | Drivers |
| :--- | :--- | :--- | :--- | :--- | :--- |
| RNF-01 | Rendimiento | Las consultas de partidas y el historial de trámites deben responder rápidamente. | Menos de 2.0 s en el 95% de las peticiones. | AC-02 | DA-01 |
| RNF-02 | Seguridad y auditoría | Registrar transacciones críticas, cambios de estado y accesos de operadores en `AuditoriaDB`. | HTTPS/TLS 1.3, AES-256 y trazabilidad de usuario, fecha e IP. | AC-01, RC-03, RC-04 | DA-02 |
| RNF-03 | Disponibilidad y portabilidad | Mantener la plataforma accesible en navegadores modernos sin plugins y permitir escalado en Azure. | SLA de disponibilidad del 99.5%; Edge, Chrome, Firefox y Safari. | AC-03, RC-02 | DA-04 |
| RNF-04 | Mantenibilidad y recuperabilidad | Mantener código desacoplado y respaldos automatizados para recuperación ante incidentes. | ASP.NET Core MVC .NET 9; RPO mínimo definido para Azure SQL. | AC-03, AC-04, RC-01, RC-03, RC-05 | DA-03 |

## Matriz de cobertura

| Historia | Requisitos funcionales | Atributos de calidad | Restricciones | Drivers |
| :--- | :--- | :--- | :--- | :--- |
| HU-01 | RF-02 | AC-02, AC-03 | RC-01 | DA-01 |
| HU-02 | RF-03 | AC-01, AC-03 | RC-04 | DA-01 |
| HU-03 | RF-04 | AC-01, AC-03 | RC-02, RC-04 | DA-04 |
| HU-04 | RF-05 | AC-01, AC-04 | RC-03, RC-04 | DA-02 |
| HU-05 | RF-06 | AC-01, AC-04 | RC-04 | DA-03 |
| HU-06 | RF-07 | AC-01, AC-03 | RC-04 | DA-03 |
