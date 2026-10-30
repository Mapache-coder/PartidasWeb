# 08. Casos de Uso - MuniHuamanga

| ID | Nombre | Actor principal | Precondicion | Flujo principal | Resultado | Historias / requisitos |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| CU-01 | Solicitar copia certificada | ACT-01 | El ciudadano esta autenticado y el acta puede ser localizada. | Buscar acta; seleccionar tipo; confirmar datos; generar orden de pago. | Expediente creado en Pendiente de Pago. | HU-01, HU-02; RF-02, RF-03 |
| CU-02 | Procesar pago de tasa | ACT-01 / ACT-05 | Existe expediente en Pendiente de Pago. | Enviar pago; procesar transaccion; confirmar webhook; actualizar estado. | Expediente en En Revision y pago conciliado. | HU-03; RF-04 |
| CU-03 | Validar expediente | ACT-02 | La solicitud esta pagada. | Comparar datos; revisar imagen; aprobar o registrar observacion. | Expediente aprobado para firma o rechazado con motivo. | HU-04; RF-05 |
| CU-04 | Estampar firma y entregar | ACT-03 | El expediente fue aprobado. | Seleccionar expediente; aplicar firma PKI; generar PDF/A y QR; habilitar descarga. | Documento firmado en estado Entregado. | HU-05, HU-06; RF-06, RF-07 |
