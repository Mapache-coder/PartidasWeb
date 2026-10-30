# 02. Historias de Usuario - MuniHuamanga

| ID | Actor | Quiero | Para | Criterio de aceptacion principal | Referencias |
| :--- | :--- | :--- | :--- | :--- | :--- |
| HU-01 | ACT-01 | Buscar actas por DNI, nombres, fecha o codigo. | Confirmar la existencia del documento antes de pagar. | Se muestran coincidencias de nacimiento, matrimonio o defuncion. | RF-02, RNF-01, CU-01 |
| HU-02 | ACT-01 | Solicitar una copia certificada e ingresar datos de entrega. | Iniciar el tramite remoto. | Se genera un expediente unico en estado Pendiente de Pago. | RF-03, RC-04, CU-01 |
| HU-03 | ACT-01 | Pagar la tasa administrativa mediante la pasarela integrada. | Completar el requisito financiero sin acudir presencialmente. | El pago confirmado cambia el expediente a En Revision. | RF-04, RNF-02, CU-02 |
| HU-04 | ACT-02 | Revisar solicitudes pagadas y cotejar el acta digitalizada. | Verificar la conformidad legal. | Se aprueba para firma o se rechaza con observacion fundamentada. | RF-05, RNF-02, CU-03 |
| HU-05 | ACT-03 | Firmar digitalmente la partida aprobada. | Dar validez legal a la copia electronica. | La firma PKI resulta valida conforme a la normativa aplicable. | RF-06, RC-04, CU-04 |
| HU-06 | ACT-01 | Descargar el PDF firmado con codigo QR. | Presentarlo y verificar su autenticidad. | El QR valida la autenticidad publica del documento. | RF-07, RNF-03, CU-04 |
