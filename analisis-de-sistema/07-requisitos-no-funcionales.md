# 07. Requisitos No Funcionales - MuniHuamanga

| ID | Categoria | Descripcion | Metrica / estandar | Atributos / restricciones | Drivers |
| :--- | :--- | :--- | :--- | :--- | :--- |
| RNF-01 | Rendimiento | Las consultas de partidas, bandejas, reportes e indicadores deben responder rapidamente incluso con filtros operativos. | Menos de 2.0 s en el 95% de las peticiones de consulta; exportaciones informan su estado. | AC-02 | DA-01 |
| RNF-02 | Seguridad y auditoria | Registrar transacciones criticas, decisiones Zero Trust, cambios de estado, subsanaciones, notificaciones y revisiones OCR en `AuditoriaDB`. | HTTPS/TLS 1.3, AES-256, minimo privilegio y trazabilidad de usuario, servicio, fecha, IP, correlacion y resultado. | AC-01, AC-04, RC-03, RC-04 | DA-02 |
| RNF-03 | Disponibilidad y portabilidad | Mantener la plataforma accesible en navegadores modernos, permitir escalado en Azure y conservar el estado ante fallos de notificacion. | SLA de disponibilidad del 99.5%; Edge, Chrome, Firefox y Safari; reintentos y seguimiento de entrega. | AC-03, AC-04, RC-02 | DA-04 |
| RNF-04 | Mantenibilidad y recuperabilidad | Mantener codigo desacoplado, respaldos automatizados y trazabilidad de datos extraidos para recuperacion y revision. | ASP.NET Core MVC .NET 9; RPO minimo definido para Azure SQL; version de OCR, confianza, correcciones y revisor conservados. | AC-03, AC-04, RC-01, RC-03, RC-05 | DA-03 |

## Matriz de cobertura

| Historia | Requisitos funcionales | Atributos de calidad | Restricciones | Drivers | Casos de uso |
| :--- | :--- | :--- | :--- | :--- | :--- |
| HU-01 | RF-02 | AC-02, AC-03 | RC-01 | DA-01 | CU-01 |
| HU-02 | RF-03 | AC-01, AC-03 | RC-04 | DA-01 | CU-01 |
| HU-03 | RF-04 | AC-01, AC-03 | RC-02, RC-04 | DA-04 | CU-02 |
| HU-04 | RF-05 | AC-01, AC-04 | RC-03, RC-04 | DA-02 | CU-03 |
| HU-05 | RF-06 | AC-01, AC-04 | RC-04 | DA-03 | CU-04 |
| HU-06 | RF-07 | AC-01, AC-03 | RC-04 | DA-03 | CU-04 |
| HU-07 | RF-08, RF-09, RF-10 | AC-02, AC-04 | RC-03 | DA-01, DA-02 | CU-05 |
| HU-08 | RF-11, RF-12, RF-13 | AC-01, AC-04 | RC-03, RC-04 | DA-02 | CU-06 |
| HU-09 | RF-14, RF-15 | AC-01, AC-03, AC-04 | RC-04 | DA-02, DA-03 | CU-07 |
| HU-10 | RF-14, RF-15 | AC-01, AC-03, AC-04 | RC-04 | DA-02, DA-04 | CU-07 |
| HU-11 | RF-15 | AC-01, AC-03, AC-04 | RC-04 | DA-02, DA-04 | CU-07 |
| HU-12 | RF-16 | AC-01, AC-04 | RC-03, RC-04 | DA-02, DA-03 | CU-08 |
