# 02. Historias de Usuario - MuniHuamanga

Listado priorizado de las historias de usuario bajo el formato estándar.

## Módulo de Autenticación y Ciudadanos
* **HU-01: Registro de Ciudadano**
  * *Como* ciudadano, *quiero* registrarme en la plataforma con mi DNI y datos personales *para* poder solicitar partidas electrónicas sin acudir presencialmente al local municipal.
* **HU-02: Validación de Cuenta y Seguridad**
  * *Como* sistema, *quiero* validar la identidad del usuario y aplicar control de acceso seguro *para* evitar suplantaciones de identidad.

## Módulo de Trámites de Hechos Vitales
* **HU-03: Solicitud de Partida de Nacimiento**
  * *Como* ciudadano, *quiero* rellenar un formulario indicando los datos del inscrito *para* solicitar su partida de nacimiento.
* **HU-04: Solicitud de Partida de Matrimonio y Defunción**
  * *Como* ciudadano, *quiero* ingresar los datos registrales de un matrimonio o defunción *para* obtener el documento certificado correspondiente.
* **HU-05: Pasarela de Pagos**
  * *Como* usuario, *quiero* realizar el pago de la tasa administrativa mediante la pasarela integrada *para* que mi trámite pase a revisión por parte del operador.

## Módulo de Validación y Firma
* **HU-06: Revisión y Aprobación del Operador**
  * *Como* operador municipal, *quiero* verificar los datos del expediente en el sistema *para* aprobar su emisión o solicitar subsanación.
* **HU-07: Firma Digital (PKI)**
  * *Como* registrador civil, *quiero* aplicar mi firma digital al documento PDF generado *para* otorgarle validez legal automática.
* **HU-08: Descarga y Verificación de Vigencia**
  * *Como* ciudadano, *quiero* descargar mi partida firmada digitalmente y dotada de un código QR de verificación *para* presentarla en cualquier entidad pública o privada.

# Historias de Usuario - MuniHuamanga

| ID | Rol | Quiero (Funcionalidad) | Para (Beneficio) | Criterio de Aceptación Principal |
| :--- | :--- | :--- | :--- | :--- |
| **HU-01** | Ciudadano | Buscar actas de nacimiento, matrimonio o defunción en el archivo digitalizado | Confirmar la existencia de mi documento antes de pagar la tasa | Búsqueda por DNI, nombres completos, fecha de evento o código de acta. |
| **HU-02** | Ciudadano | Solicitar la expedición de una copia certificada e ingresar datos de entrega | Iniciar el trámite administrativo oficial de forma remota | Generación de número de expediente único y estado "Pendiente de Pago". |
| **HU-03** | Ciudadano | Pagar la tasa administrativa correspondiente a través de la pasarela integrada | Completar el requisito financiero sin acudir presencialmente | Confirmación en tiempo real del pago y cambio de estado a "En Revisión". |
| **HU-04** | Operador | Revisar las solicitudes pagadas y cotejar los datos del acta física digitalizada | Verificar la conformidad legal del documento | Aprobación con pase a firma digital o rechazo fundamentado con notificación. |
| **HU-05** | Registrador | Firmar digitalmente con certificado PKI avanzado las partidas aprobadas | Dar validez legal a la copia certificada electrónica | Estampa de firma digital válida conforme a la normativa vigente. |
| **HU-06** | Ciudadano | Descargar el documento PDF firmado digitalmente con código QR de verificación | Presentarlo ante las autoridades o trámites requeridos | PDF con representación visual de firma y QR que valida autenticidad en el portal. |