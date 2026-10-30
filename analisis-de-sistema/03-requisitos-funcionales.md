# 03. Requisitos Funcionales - MuniHuamanga

Especificación detallada de las capacidades operativas del sistema.

* **RF-01: Gestión de Cuentas y Soft Delete:** El sistema permitirá el registro, actualización y baja lógica (soft delete) tanto para cuentas de trabajadores como de ciudadanos, asegurando la trazabilidad de los datos históricos.
* **RF-02: Emisión de Actas y Partidas:** El sistema automatizará la generación de partidas de Nacimiento, Matrimonio y Defunción a partir de las bases de datos registrales de la municipalidad.
* **RF-03: Integración con Pasarela de Pagos:** El flujo de solicitud exigirá la validación de un comprobante de pago emitido por el SAT o la caja municipal antes de iniciar la revisión administrativa.
* **RF-04: Control de Vigencia Temporal:** Los documentos emitidos contendrán marcas de tiempo y un periodo de validez preestablecido, pasado el cual requerirán una revalidación.
* **RF-05: Firma Digital (PKI):** Implementación de infraestructura de clave pública para firmar digitalmente los documentos PDF finales de los actos civiles.
* **RF-06: Asistente Virtual Ciudadano:** Incorporación de un chatbot RAG acotado estrictamente a orientar al ciudadano sobre los requisitos, costos y estados de sus trámites de partidas.