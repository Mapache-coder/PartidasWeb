# Historias de Usuario - MuniHuamanga

| ID | Actor | Quiero | Para | Criterio de aceptación principal | Referencias |
| :--- | :--- | :--- | :--- | :--- | :--- |
| HU-01 | ACT-01 Ciudadano | Buscar actas por DNI, nombres, fecha o código. | Confirmar la existencia del documento antes de pagar. | Se muestran coincidencias de nacimiento, matrimonio o defunción. | RF-02, RNF-01 |
| HU-02 | ACT-01 Ciudadano | Solicitar una copia certificada e ingresar datos de entrega. | Iniciar el trámite remoto. | Se genera un expediente único en estado Pendiente de Pago. | RF-03, RC-04 |
| HU-03 | ACT-01 Ciudadano | Pagar la tasa administrativa mediante la pasarela integrada. | Completar el requisito financiero sin acudir presencialmente. | El pago confirmado cambia el expediente a En Revisión. | RF-04, RNF-02 |
| HU-04 | ACT-02 Operador | Revisar solicitudes pagadas y cotejar el acta digitalizada. | Verificar la conformidad legal. | Se aprueba para firma o se rechaza con observación fundamentada. | RF-05, RNF-02 |
| HU-05 | ACT-03 Registrador | Firmar digitalmente la partida aprobada. | Dar validez legal a la copia electrónica. | La firma PKI resulta válida conforme a la normativa aplicable. | RF-06, RC-04 |
| HU-06 | ACT-01 Ciudadano | Descargar el PDF firmado con código QR. | Presentarlo y verificar su autenticidad. | El QR valida la autenticidad pública del documento. | RF-07, RNF-03 |
