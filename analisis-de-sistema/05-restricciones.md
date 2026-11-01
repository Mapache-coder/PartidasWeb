# 05. Restricciones del Sistema - MuniHuamanga

| ID | Tipo | Descripcion | Impacto tecnico | Requisitos / drivers relacionados |
| :--- | :--- | :--- | :--- | :--- |
| RC-01 | Tecnologica | El backend de referencia usa ASP.NET Core MVC sobre .NET 9 y Entity Framework Core 9.0.0. | Define plataforma, estructura de solucion y ORM. | RF-01, AC-04, DA-03 |
| RC-02 | Despliegue | La produccion se aloja en Microsoft Azure con servicios administrados. | Condiciona infraestructura, escalado y continuidad. | RF-04, AC-03, DA-01 |
| RC-03 | Persistencia | El almacenamiento transaccional y de auditoria usa SQL Server y `AuditoriaDB`. | La persistencia conserva actas, expedientes y eventos. | RF-13, RF-17, RNF-02 |
| RC-04 | Normativa y firma | Los datos personales y civiles cumplen la Ley N. 29733 y la firma usa estandares PKI reconocidos. | Exige proteccion de datos, roles y certificados. | RF-01, RF-06, RF-07, RC-03 |
| RC-05 | Metodologica | El desarrollo usa Git con Conventional Commits y Spec-Driven Development. | Todo cambio documental queda versionado y trazable. | RNF-04, DA-03 |
