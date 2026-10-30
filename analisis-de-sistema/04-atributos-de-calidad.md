# 04. Atributos de Calidad - MuniHuamanga

| ID | Atributo ISO/IEC 25010 | Descripcion | Metrica / objetivo | Drivers / restricciones |
| :--- | :--- | :--- | :--- | :--- |
| AC-01 | Seguridad | Proteger confidencialidad e integridad mediante HTTPS, cifrado, autenticacion robusta y RBAC. | HTTPS obligatorio, cifrado en transito y reposo, control por roles. | DA-02, RC-04 |
| AC-02 | Rendimiento | Mantener agiles las consultas de partidas y las bandejas operativas. | Respuesta menor a 2 segundos bajo carga normal. | DA-01 |
| AC-03 | Disponibilidad y fiabilidad | Mantener el servicio operativo y tolerar fallos transitorios con cache y reintentos. | Disponibilidad objetivo del 99.5%. | DA-01, RC-02 |
| AC-04 | Mantenibilidad | Facilitar ampliaciones mediante separacion estricta de responsabilidades. | Monolito modular con modulos desacoplados y trazabilidad. | DA-03, RC-01 |
