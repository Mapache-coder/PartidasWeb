# 07. Requisitos No Funcionales - MuniHuamanga

Criterios de rendimiento, escalabilidad y operación técnica.

* **RNF-01 Escalabilidad:** Capacidad de escalar horizontal y verticalmente en Azure App Service según la demanda de trámites en fechas festivas o campañas municipales.
* **RNF-02 Auditoría y Logging:** Registro obligatorio de todas las transacciones críticas, cambios de estado en trámites y accesos de operadores en la base de datos de auditoría (`AuditoriaDB`).
* **RNF-03 Portabilidad:** Compatibilidad total de los navegadores web modernos (Edge, Chrome, Firefox, Safari) sin requerir instalación de plugins adicionales por parte del ciudadano.
* **RNF-04 Recuperabilidad:** Políticas de respaldo automatizado de bases de datos en Azure SQL para garantizar RPO (Objective Recovery Point) mínimo ante incidentes.