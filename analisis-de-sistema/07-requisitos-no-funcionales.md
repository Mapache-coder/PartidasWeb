# 07. Requisitos No Funcionales - MuniHuamanga

| ID | Categoria | Descripcion | Metrica / estandar | Atributos / restricciones | Drivers |
| :--- | :--- | :--- | :--- | :--- | :--- |
| RNF-01 | Rendimiento | Las consultas de actas, bandejas, reportes e indicadores responden rapidamente. | Menos de 2.0 s en el 95% de consultas normales. | AC-02 | DA-01 |
| RNF-02 | Seguridad y auditoria | Registrar autenticacion, roles, cambios de estado, accesos, OCR, pagos y firma. | HTTPS, cifrado, actor, fecha, recurso, resultado y correlacion. | AC-01, RC-03, RC-04 | DA-02 |
| RNF-03 | Disponibilidad y portabilidad | Mantener la plataforma accesible y conservar estados ante fallos transitorios. | Disponibilidad objetivo 99.5%; navegadores modernos. | AC-03, RC-02 | DA-04 |
| RNF-04 | Mantenibilidad y recuperabilidad | Mantener modulos desacoplados, respaldos y trazabilidad de OCR. | Version de OCR, confianza, correccion, revisor, hash y restauracion verificable. | AC-03, AC-04, RC-01, RC-03, RC-05 | DA-03 |

## Matriz de cobertura

| Historia | Requisitos funcionales | Atributos | Restricciones | Drivers | Casos de uso |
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
| HU-10 | RF-14, RF-15 | AC-01, AC-03, AC-04 | RC-04 | DA-02 | CU-07 |
| HU-11 | RF-15 | AC-01, AC-03, AC-04 | RC-04 | DA-02 | CU-07 |
| HU-12 | RF-16 | AC-01, AC-04 | RC-03, RC-04 | DA-02, DA-03 | CU-08 |
| HU-13 | RF-01 | AC-01, AC-04 | RC-03, RC-04 | DA-02 | CU-01 |
