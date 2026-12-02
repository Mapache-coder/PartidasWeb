# Integraciones Externas - MuniHuamanga

Este documento define fronteras logicas para servicios interoperables y tercerizados. No contiene endpoints, credenciales ni decisiones de proveedor.

Los contratos de datos de OCR y SAT se detallan en [contratos-integracion-datos.md](contratos-integracion-datos.md); este documento conserva las reglas comunes de frontera, autenticación, correlación y errores.

| ID | Sistema externo | Proposito | Datos intercambiados | Responsable interno |
| :--- | :--- | :--- | :--- | :--- |
| EXT-01 | RENIEC | Validar identidad y datos minimos. | Identificador, datos minimos, resultado y correlacion. | Acceso. |
| EXT-02 | SAT | Crear, confirmar y conciliar pagos. | Orden, importe, estado y correlacion. | Pagos. |
| EXT-03 | Firma Digital | Firmar o validar documentos aprobados. | Documento, hash, certificado y resultado. | Firma y entrega. |
| EXT-04 | Azure Functions | Procesar OCR de actas digitalizadas. | Archivo, campos, confianza, version y resultado. | Validacion y OCR. |

| ID | Control | Requisito documental |
| :--- | :--- | :--- |
| EXT-05 | Autenticacion de servicio | Usar credenciales o certificados gestionados fuera del codigo. |
| EXT-06 | Correlacion | Cada solicitud y respuesta conserva correlacion e idempotencia cuando aplique. |
| EXT-07 | Tiempo y reintento | Definir timeout y reintentos; no reintentar errores funcionales. |
| EXT-08 | Errores | Diferenciar error funcional, tecnico, timeout, respuesta invalida y duplicado. |
| EXT-09 | Auditoria | Registrar sistema, operacion, fecha, estado, codigo y datos minimizados. |

| ID | Integracion | Exito | Fallo y recuperacion |
| :--- | :--- | :--- | :--- |
| EXT-10 | RENIEC | Identidad validada y resultado asociado. | Mantener pendiente, mostrar alerta y permitir reintento controlado. |
| EXT-11 | SAT | Pago confirmado habilita revisión. La conciliación cierra el control financiero según CU-02. | Conservar estado ante timeout y consultar la misma orden antes de repetir. |
| EXT-12 | Firma Digital | Documento firmado y certificado validado. | No entregar; conservar aprobado y permitir reintento autorizado. |

```mermaid
flowchart LR
    plataforma[Plataforma de Registro Civil]
    identidad[Adaptador RENIEC]
    pagos[Adaptador SAT]
    firma[Adaptador Firma Digital]
    ocr[Adaptador Azure Functions]
    reniec[(RENIEC)]
    sat[(SAT)]
    firmadigital[(Firma Digital)]
    azure[(Azure Functions)]
    auditoria[(Auditoria)]
    plataforma --> identidad --> reniec
    plataforma --> pagos --> sat
    plataforma --> firma --> firmadigital
    plataforma --> ocr --> azure
    identidad --> auditoria
    pagos --> auditoria
    firma --> auditoria
    ocr --> auditoria
```
