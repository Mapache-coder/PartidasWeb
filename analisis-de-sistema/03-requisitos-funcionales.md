# 03. Requisitos Funcionales - MuniHuamanga

Especificación detallada de las capacidades operativas del sistema.

* **RF-01: Gestión de Cuentas y Soft Delete:** El sistema permitirá el registro, actualización y baja lógica (soft delete) tanto para cuentas de trabajadores como de ciudadanos, asegurando la trazabilidad de los datos históricos.
* **RF-02: Emisión de Actas y Partidas:** El sistema automatizará la generación de partidas de Nacimiento, Matrimonio y Defunción a partir de las bases de datos registrales de la municipalidad.
* **RF-03: Integración con Pasarela de Pagos:** El flujo de solicitud exigirá la validación de un comprobante de pago emitido por el SAT o la caja municipal antes de iniciar la revisión administrativa.
* **RF-04: Control de Vigencia Temporal:** Los documentos emitidos contendrán marcas de tiempo y un periodo de validez preestablecido, pasado el cual requerirán una revalidación.
* **RF-05: Firma Digital (PKI):** Implementación de infraestructura de clave pública para firmar digitalmente los documentos PDF finales de los actos civiles.
* **RF-06: Asistente Virtual Ciudadano:** Incorporación de un chatbot RAG acotado estrictamente a orientar al ciudadano sobre los requisitos, costos y estados de sus trámites de partidas.

# Requisitos Funcionales (RF) - MuniHuamanga

| Código | Módulo | Descripción del Requisito Funcional | Prioridad |
| :--- | :--- | :--- | :--- |
| **RF-01** | Autenticación | El sistema debe permitir el registro e inicio de sesión de ciudadanos mediante DNI/CE y contraseña con opción de recuperación. | Alta |
| **RF-02** | Buscador | El sistema debe implementar un motor de búsqueda indexado para localizar actas por múltiples criterios de filtrado. | Alta |
| **RF-03** | Trámites | El sistema debe gestionar el ciclo de vida completo de la solicitud: Borrador, Pendiente Pago, En Revisión, Firmado y Entregado. | Alta |
| **RF-04** | Pagos | El sistema debe integrarse con la Pasarela de Pagos (SAT) mediante webhooks/servicios seguros para conciliar transacciones. | Alta |
| **RF-05** | Validación | El sistema debe permitir al operador adjuntar observaciones detalladas en caso de denegar un trámite. | Media |
| **RF-06** | Firma Digital | El sistema debe ofrecer interfaz para la firma en lote o individual mediante certificado PKI para el Registrador Civil. | Alta |
| **RF-07** | Descarga / QR | El sistema debe generar un PDF dinámico codificado con sello de agua y código QR único de verificación pública. | Alta |

