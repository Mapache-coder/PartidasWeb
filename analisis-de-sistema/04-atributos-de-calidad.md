# Atributos de Calidad - MuniHuamanga

| ID | Atributo (ISO/IEC 25010) | Descripción | Métrica / objetivo | Drivers / restricciones |
| :--- | :--- | :--- | :--- | :--- |
| AC-01 | Seguridad | Proteger confidencialidad e integridad mediante HTTPS, cifrado, autenticación robusta y RBAC. | HTTPS obligatorio, cifrado en tránsito y reposo, control por roles. | DA-02, RC-04 |
| AC-02 | Rendimiento | Mantener ágiles las consultas de partidas y las bandejas operativas. | Respuesta menor a 2 segundos bajo carga normal. | DA-01 |
| AC-03 | Disponibilidad y fiabilidad | Mantener el servicio operativo y tolerar fallos transitorios con caché y reintentos. | Disponibilidad objetivo del 99.5% y recuperación ante fallos transitorios. | DA-01, RC-02 |
| AC-04 | Mantenibilidad | Facilitar ampliaciones mediante separación estricta de responsabilidades. | Monolito modular con módulos desacoplados y trazabilidad de cambios. | DA-03, RC-01 |
