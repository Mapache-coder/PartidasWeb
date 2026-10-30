# Restricciones del Sistema - MuniHuamanga

| ID | Tipo | Descripción de la restricción | Impacto técnico | Requisitos / drivers relacionados |
| :--- | :--- | :--- | :--- | :--- |
| RC-01 | Tecnológica | El backend debe usar ASP.NET Core MVC sobre .NET 9 y Entity Framework Core 9.0.0. | Define la plataforma, estructura de solución y acceso ORM. | RF-01, AC-04, DA-03 |
| RC-02 | Despliegue | La producción debe alojarse nativamente en Microsoft Azure, incluyendo App Service o Application Gateway. | Condiciona infraestructura, escalado y operación. | RF-04, AC-03, DA-01 |
| RC-03 | Persistencia | El almacenamiento transaccional y de auditoría debe usar SQL Server, con la base `AuditoriaDB`. | La persistencia y migraciones se modelan para SQL Server. | RNF-02, RNF-04 |
| RC-04 | Normativa y firma | Los datos personales y civiles deben cumplir la Ley N.° 29733 y la firma debe usar estándares PKI reconocidos. | Exige protección de datos, controles de acceso y certificados X.509/PFX. | RF-01, RF-06, RF-07, DA-02 |
| RC-05 | Metodológica | El desarrollo debe usar Git con Conventional Commits y Spec-Driven Development. | Todo cambio debe quedar versionado y respaldado por especificaciones. | RNF-04, DA-03 |
