# 06. Drivers Arquitectónicos

Factores críticos que determinan las decisiones de diseño en la plataforma.

* **DA-01 Requerimiento de Alta Seguridad Jurídica:** La emisión de partidas exige validez legal, lo que impulsa directamente la implementación de firmas digitales PKI y códigos de verificación QR obligatorios.
* **DA-02 Concurrencia Institucional:** Al tratarse de una entidad municipal provincial, el sistema debe soportar picos de solicitudes ciudadanas sin degradar el rendimiento de la base de datos central, justificando la introducción de **Azure Cache for Redis**.
* **DA-03 Modularidad y Mantenimiento:** Para evitar la complejidad de microservicios distribuidos pero mantener un código ordenado, se adopta un **Monolito Modular** en ASP.NET Core MVC.
* **DA-04 Experiencia de Ciudadanía Accesible:** La interfaz debe ser completamente responsiva, adaptada a dispositivos móviles y PCs, garantizando inclusión digital para los pobladores de la región Ayacucho.

# Drivers Arquitectónicos - MuniHuamanga

| Driver | Naturaleza | Objetivo de Negocio / Técnico |
| :--- | :--- | :--- |
| **Digitalización de Trámites** | Negocio | Reducir las colas presenciales en el local municipal de Huamanga en un 60%. |
| **Trazabilidad y Auditoría** | Operativo | Registrar con precisión de usuario, fecha e IP cada modificación o consulta sobre un acta civil. |
| **Cero Papel** | Institucional | Promover el uso de documentos firmados digitalmente con igual legalidad que la copia certificada física. |
| **Interoperabilidad** | Técnico | Facilitar la integración futura con la infraestructura de pagos municipal y servicios del Estado. |