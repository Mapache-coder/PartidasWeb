# Estilo arquitectonico - MuniHuamanga

El estilo es un monolito modular para Registro Civil: una unidad de despliegue con responsabilidades separadas y contratos explicitos.

## Modulos

| ID | Modulo | Responsabilidad | Datos principales |
| :--- | :--- | :--- | :--- |
| MOD-01 | Identidad y acceso | Cuentas, sesiones, roles y recuperacion. | Identidad, roles, accesos. |
| MOD-02 | Catalogo y busqueda | Localizar actas. | Criterios y resultados. |
| MOD-03 | Expedientes | Gestionar estados y datos del tramite. | Solicitudes, estados y titulares. |
| MOD-04 | Pagos | Coordinar ordenes y conciliacion SAT. | Ordenes, pagos y correlacion. |
| MOD-05 | Validacion y OCR | Revisar, digitalizar y procesar actas. | Observaciones, OCR y duplicidad. |
| MOD-06 | Firma y entrega | Preparar el PDF/A con QR, firmar y habilitar descarga autorizada. | Documento final firmado y verificación pública según CU-04. |
| MOD-07 | Auditoria | Registrar operaciones y respaldos. | Eventos y evidencias. |
| MOD-08 | Integraciones | Encapsular SAT, RENIEC y Firma Digital. | Estados, errores y correlacion. |
| MOD-09 | Documentos | Gestionar archivos, hashes y versiones. | Actas, OCR y firmas. |

## Dependencias permitidas

| Origen | Puede depender de | Regla |
| :--- | :--- | :--- |
| Identidad y acceso | Auditoria | Todo acceso administrativo deja evidencia. |
| Catalogo y busqueda | Expedientes, Auditoria | Las consultas respetan permisos. |
| Expedientes | Identidad, Catalogo, Pagos, Auditoria | Coordina el ciclo del tramite. |
| Validacion y OCR | Expedientes, Identidad, Documentos | Solo roles autorizados procesan actas. |
| Firma y entrega | Validacion, Integraciones, Auditoria | Solo documentos aprobados se entregan. |
| Integraciones | Expedientes, Identidad, Auditoria | SAT, RENIEC y Firma pasan por adaptadores. |
| Documentos | Expedientes, Validacion, Auditoria | Todo archivo tiene hash, acceso y retencion. |

| ID | Regla | Motivo | Cualidad |
| :--- | :--- | :--- | :--- |
| EST-01 | Cada modulo expone solo contratos necesarios. | Evitar acoplamiento. | Mantenibilidad. |
| EST-02 | Ningun modulo accede a persistencia interna de otro. | Preservar invariantes. | Integridad. |
| EST-03 | Integraciones externas pasan por frontera explicita. | Aislar proveedores. | Interoperabilidad. |
| EST-04 | Operaciones criticas registran auditoria. | Mantener evidencia. | Seguridad. |
| EST-05 | Respuestas externas se correlacionan antes de actualizar estados. | Evitar duplicados. | Fiabilidad. |
| EST-06 | Archivos se almacenan con hash y version. | Preservar integridad. | Recuperabilidad. |

```mermaid
flowchart TB
    acceso[MOD-01 Acceso]
    catalogo[MOD-02 Busqueda]
    expedientes[MOD-03 Expedientes]
    pagos[MOD-04 Pagos]
    validacion[MOD-05 Validacion y OCR]
    firma[MOD-06 Firma y entrega]
    auditoria[MOD-07 Auditoria]
    integraciones[MOD-08 Integraciones]
    documentos[MOD-09 Documentos]
    acceso --> expedientes
    catalogo --> expedientes
    expedientes --> pagos
    expedientes --> validacion
    validacion --> firma
    expedientes --> documentos
    firma --> documentos
    integraciones --> pagos
    integraciones --> validacion
    integraciones --> firma
    expedientes --> auditoria
    documentos --> auditoria
```
