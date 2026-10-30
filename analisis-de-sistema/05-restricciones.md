# 05. Restricciones del Sistema

Limitaciones tecnológicas, normativas y operativas impuestas al proyecto.

* **RC-01 Tecnológica:** El desarrollo backend debe realizarse obligatoriamente en **ASP.NET Core MVC (versión .NET 9)** utilizando Entity Framework Core 9.0.0.
* **RC-02 Despliegue:** La infraestructura de producción debe alojarse de manera nativa en **Microsoft Azure** (Azure App Service / Application Gateway).
* **RC-03 Base de Datos:** El motor relacional a emplear para el almacenamiento transaccional y de auditoría es **SQL Server** (apuntando a la instancia de desarrollo/producción `AuditoriaDB`).
* **RC-04 Normativa Legal:** El almacenamiento de datos personales y civiles debe regirse estrictamente bajo la Ley de Protección de Datos Personales en el Perú (Ley Nº 29733) y normativas de interoperabilidad del Estado peruano.
* **RC-05 Metodológica:** Uso obligatorio de control de versiones Git bajo commits semánticos (*Conventional Commits*) y diseño guiado por especificaciones (*Spec-Driven Development*).

# Restricciones del Sistema - MuniHuamanga

| Tipo | Descripción de la Restricción | Impacto Técnico |
| :--- | :--- | :--- |
| **Tecnológica** | Uso obligatorio del framework Microsoft .NET 9 sobre arquitectura ASP.NET Core MVC. | Define la estructura base de soluciones y proyectos C#. |
| **Persistencia** | Base de datos relacional SQL Server (`AuditoriaDB`) con Entity Framework Core 9.0.0. | La lógica de acceso a datos debe modelarse vía EF Core migrations. |
| **Normativa** | Cumplimiento estricto con la Ley N° 29733 (Ley de Protección de Datos Personales en Perú). | Implementación de anonimización y controles de acceso estrictos. |
| **Firma Legal** | Integración con estándares de firma digital reconocidos por el marco nacional de interoperabilidad. | Generación de certificados en formato PFX/X.509 para estampados en PDF. |