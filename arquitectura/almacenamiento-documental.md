# Almacenamiento Documental - MuniHuamanga

Esta especificacion describe el almacenamiento logico de actas y evidencias del Registro Civil. No fija proveedor ni requiere cambios de codigo.

La persistencia estructurada de expedientes, actas, pagos y auditoria se detalla en [modelado-base-datos.md](modelado-base-datos.md) y su mapeo conceptual en [mapeo-ef-core.md](mapeo-ef-core.md).

| ID | Tipo | Ejemplos | Metadatos minimos | Control |
| :--- | :--- | :--- | :--- | :--- |
| ALM-01 | Acta fuente | Imagen o documento digitalizado. | Expediente, tipo, origen, fecha, hash y formato. | Lectura restringida e integridad. |
| ALM-02 | Evidencia de subsanacion | Documento aportado por ciudadano. | Expediente, usuario, version, fecha, hash y motivo. | Acceso por expediente y rol. |
| ALM-03 | Documento firmado | PDF/A firmado digitalmente. | Expediente, certificado, firma, hash y fecha. | Inmutable despues de entrega. |
| ALM-04 | Resultado OCR | Campos extraidos y confianza. | Fuente, servicio Azure Functions, version, confianza, correccion y revisor. | Nunca es dato oficial sin validacion humana. |
| ALM-05 | Evidencia de integracion | Respuesta de SAT, RENIEC o Firma Digital. | Sistema, correlacion, fecha, estado, codigo y hash. | Minimizar datos y restringir acceso. |

| ID | Regla | Aplicacion | Referencias |
| :--- | :--- | :--- | :--- |
| ALM-06 | Integridad | Conservar hash antes de aceptar, versionar o recuperar. | RNF-02, RNF-04 |
| ALM-07 | Acceso | Autorizar lectura, carga, descarga y disposicion por expediente y rol. | RF-11, RF-12, SEG-03 |
| ALM-08 | Versionado | Conservar versiones de evidencias, OCR y documentos reemplazados. | RF-14, RF-16 |
| ALM-09 | Retencion | Aplicar politica institucional y normativa vigente. | RC-04, RCV-03 |
| ALM-10 | Recuperacion | Asociar archivo a respaldo, hash, metadatos y expediente. | RCV-01, RCV-03 |

```mermaid
flowchart LR
    carga[Carga o escaneo] --> validar[Validar formato, tamano y hash]
    validar --> clasificar[Asociar al expediente]
    clasificar --> ocr[Procesar OCR si aplica]
    ocr --> revisar[Revisar y corregir]
    revisar --> proteger[Versionar y controlar acceso]
    proteger --> auditar[Registrar evidencia]
    auditar --> respaldar[Incluir en respaldo]
```
