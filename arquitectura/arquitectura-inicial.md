# Arquitectura inicial - MuniHuamanga

Este documento describe el contexto arquitectonico del modulo de Registro Civil. No define cambios ejecutables ni modifica codigo.

## Contexto y limites

| Elemento | Tipo | Responsabilidad / relacion | Limite |
| :--- | :--- | :--- | :--- |
| Plataforma Digital de Tramites de Partidas | Sistema | Gestiona busqueda, solicitudes, pagos, validacion, firma, OCR y entrega. | Sistema bajo analisis. |
| Ciudadano / Solicitante | Actor externo | Se registra, busca actas, solicita, paga, subsana y descarga. | Fuera del sistema. |
| Operador de Mesa de Partes | Actor externo | Digitaliza, escanea, procesa OCR y revisa expedientes. | Fuera del sistema. |
| Registrador Civil | Actor externo | Firma documentos aprobados. | Fuera del sistema. |
| Administrador del Sistema | Actor externo | Administra cuentas, roles, auditoria y respaldos. | Fuera del sistema. |
| Pasarela SAT | Frontera externa tercerizada | Confirma y concilia tasas municipales. | Integracion interoperable. |
| RENIEC | Frontera externa tercerizada | Valida identidad y datos minimos. | Integracion interoperable. |
| Servicio de Firma Digital | Frontera externa tercerizada | Firma o valida documentos mediante PKI. | Integracion interoperable. |
| Azure Functions | Servicio externo de procesamiento | Ejecuta el procesamiento OCR solicitado por la plataforma. | Servicio de apoyo. |

## Modulos y dependencias

| ID | Modulo | Responsabilidad | Dependencias |
| :--- | :--- | :--- | :--- |
| ARQ-01 | Acceso ciudadano | Cuentas, sesiones, roles y recuperacion. | Base transaccional, auditoria. |
| ARQ-02 | Busqueda y expedientes | Consulta de actas y ciclo del expediente. | Base, cache y documentos. |
| ARQ-03 | Pagos | Solicitud, confirmacion y conciliacion. | SAT, auditoria. |
| ARQ-04 | Validacion y OCR | Revision, digitalizacion, OCR y duplicidad. | Azure Functions, documentos. |
| ARQ-05 | Firma y entrega | Firma PKI, PDF/A, QR y descarga. | Firma Digital, documentos. |
| ARQ-06 | Auditoria y soporte | Eventos basicos, administracion y respaldos. | Base de auditoria. |
| ARQ-07 | Integraciones externas | Encapsular SAT, RENIEC y Firma Digital. | Adaptadores y errores. |
| ARQ-08 | Almacenamiento documental | Conservar actas, evidencias, firmas y OCR. | Almacenamiento y respaldos. |

```mermaid
flowchart LR
    ciudadano[Ciudadano]
    operador[Operador de Mesa de Partes]
    registrador[Registrador Civil]
    admin[Administrador]
    sistema[Plataforma de Registro Civil]
    sat[SAT]
    reniec[RENIEC]
    firma[Firma Digital]
    azure[Azure Functions OCR]
    ciudadano --> sistema
    operador --> sistema
    registrador --> sistema
    admin --> sistema
    sistema --> sat
    sistema --> reniec
    sistema --> firma
    sistema --> azure
```

## Integraciones y limites

| Integracion | Origen | Destino | Objetivo | Control |
| :--- | :--- | :--- | :--- | :--- |
| INT-01 | Plataforma | SAT | Orden, confirmacion y conciliacion. | RF-04, EXT-02 |
| INT-02 | Plataforma | RENIEC | Consulta minimizada de identidad. | RF-01, EXT-01 |
| INT-03 | Plataforma | Firma Digital | Solicitud y validacion de firma. | RF-06, EXT-03 |
| INT-04 | Plataforma | Azure Functions | Procesamiento OCR de actas digitalizadas. | RF-16, ALM-04 |
