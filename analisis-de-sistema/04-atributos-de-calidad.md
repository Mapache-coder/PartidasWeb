# 04. Atributos de Calidad (ISO/IEC 25010)

Características no funcionales prioritarias para la arquitectura del sistema municipal.

* **Seguridad (Security):** Garantizar la confidencialidad e integridad de la información ciudadana mediante cifrado en tránsito (HTTPS obligatorio) y en reposo, autenticación robusta y control de accesos basado en roles (RBAC).
* **Fiabilidad y Disponibilidad (Reliability):** El sistema debe asegurar una disponibilidad continua (99.9%) desplegado en Microsoft Azure, soportando fallos transitorios mediante mecanismos de reintento y caché distribuida con Redis.
* **Rendimiento y Eficiencia (Performance Efficiency):** Los tiempos de respuesta para consultas de partidas y carga de bandejas no deben superar los 2 segundos bajo carga normal, apoyados por optimización en Entity Framework Core y Redis Cache.
* **Mantenibilidad (Maintainability):** Aplicación de un Monolito Modular bajo ASP.NET Core MVC con separación estricta de responsabilidades, facilitando futuras ampliaciones y refactorizaciones.