# 07. Requisitos No Funcionales - MuniHuamanga

Criterios de rendimiento, escalabilidad y operación técnica.

* **RNF-01 Escalabilidad:** Capacidad de escalar horizontal y verticalmente en Azure App Service según la demanda de trámites en fechas festivas o campañas municipales.
* **RNF-02 Auditoría y Logging:** Registro obligatorio de todas las transacciones críticas, cambios de estado en trámites y accesos de operadores en la base de datos de auditoría (`AuditoriaDB`).
* **RNF-03 Portabilidad:** Compatibilidad total de los navegadores web modernos (Edge, Chrome, Firefox, Safari) sin requerir instalación de plugins adicionales por parte del ciudadano.
* **RNF-04 Recuperabilidad:** Políticas de respaldo automatizado de bases de datos en Azure SQL para garantizar RPO (Objective Recovery Point) mínimo ante incidentes.

# Requisitos No Funcionales (RNF) - MuniHuamanga

| Código | Categoría | Descripción | Métrica / Estándar |
| :--- | :--- | :--- | :--- |
| **RNF-01** | Rendimiento | Respuestas rápidas en la consulta de partidas e historial de trámites. | Tiempo de respuesta < 2.0s en el 95% de las peticiones. |
| **RNF-02** | Seguridad | Cifrado de datos sensibles en tránsito y en reposo. | HTTPS (TLS 1.3) y AES-256 en la base de datos SQL Server. |
| **RNF-03** | Disponibilidad | La plataforma debe estar operativa y accesible vía web en todo momento. | SLA de disponibilidad del 99.5% alojado en Azure. |
| **RNF-04** | Mantenibilidad | Arquitectura de código limpia basada en patrones modernos. | ASP.NET Core MVC con .NET 9 y capas desacopladas. |
| **RNF-05** | Escalabilidad | Capacidad para procesar picos de demanda en fechas festivas o campañas. | Soporte de almacenamiento en caché con Redis. |