# 08. Casos de Uso - MuniHuamanga

| ID | Nombre | Actor principal | Precondicion | Flujo principal | Resultado | Historias / requisitos |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| CU-01 | Acceder y solicitar copia | ACT-01 | El ciudadano tiene cuenta o inicia autoregistro. | Registrar o recuperar acceso; buscar acta; confirmar datos; crear expediente. | Expediente en Pendiente de Pago. | HU-01, HU-02, HU-13; RF-01, RF-02, RF-03 |
| CU-02 | Procesar pago de tasa | ACT-01 / ACT-05 | Existe expediente en Pendiente de Pago. | Enviar pago; recibir confirmacion; conciliar; actualizar estado. | Expediente en En Revision. | HU-03; RF-04 |
| CU-03 | Validar expediente y duplicidad | ACT-02 | La solicitud esta pagada. | Comparar acta; verificar indice unico y titulares/DNI; aprobar u observar. | Expediente aprobado u observado con motivo. | HU-04; RF-05, RF-14, RF-17 |
| CU-04 | Firmar y entregar | ACT-03 | El expediente fue aprobado. | Aplicar firma PKI; generar PDF/A y QR; habilitar descarga. | Documento firmado y verificable. | HU-05, HU-06; RF-06, RF-07 |
| CU-05 | Consultar reportes | ACT-02 / ACT-04 | El usuario tiene rol autorizado. | Seleccionar periodo y tipo de acta; aplicar filtros; consultar y exportar. | Reporte presentado con consulta auditada. | HU-07; RF-08, RF-09, RF-10 |
| CU-06 | Administrar acceso y auditoria | ACT-04 | Existe una operacion o evento de autenticacion. | Validar cuenta y rol; permitir o denegar; registrar resultado basico. | Acceso controlado con evidencia. | HU-08; RF-11, RF-12, RF-13 |
| CU-07 | Gestionar subsanacion y alertas | ACT-01 / ACT-02 | Existe expediente observado. | Registrar observacion y plazo; mostrar alerta; recibir evidencia; retornar a revision. | Expediente subsanado o pendiente con historial. | HU-09, HU-10, HU-11; RF-14, RF-15 |
| CU-08 | Digitalizar y validar OCR | ACT-02 | Existe acta fisica escaneada. | Escanear; enviar a Azure Functions; revisar confianza; corregir o aceptar. | Datos extraidos validados y auditados. | HU-12; RF-16 |
