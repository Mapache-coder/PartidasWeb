# Arquitectura inicial - MuniHuamanga

Este documento describe el contexto arquitectonico inicial como referencia documental. No define cambios ejecutables ni modifica codigo C#.

## Contexto y limites

| Elemento | Tipo | Responsabilidad / relacion | Limite |
| :--- | :--- | :--- | :--- |
| Plataforma de Tramites de Partidas | Sistema | Gestiona busqueda, solicitudes, pagos, validacion, firma y entrega. | Sistema bajo analisis. |
| Ciudadano / Solicitante | Actor externo | Consulta actas, inicia tramites, paga y descarga documentos. | Fuera del sistema. |
| Operador de Mesa de Partes | Actor externo | Revisa y observa expedientes pagados. | Fuera del sistema. |
| Registrador Civil | Actor externo | Firma digitalmente documentos aprobados. | Fuera del sistema. |
| Administrador del Sistema | Actor externo | Administra cuentas, roles, auditoria y respaldos. | Fuera del sistema. |
| Pasarela SAT | Sistema externo | Confirma y concilia tasas administrativas. | Integracion externa. |

## Modulos y dependencias

| ID | Modulo / servicio | Responsabilidad | Dependencias documentadas |
| :--- | :--- | :--- | :--- |
| ARQ-01 | Acceso ciudadano | Identidad, sesiones y control de acceso. | Base transaccional, auditoria. |
| ARQ-02 | Busqueda y tramites | Consulta de actas y ciclo del expediente. | Base transaccional, cache. |
| ARQ-03 | Pagos | Solicitud, confirmacion y conciliacion de pagos. | Pasarela SAT, auditoria. |
| ARQ-04 | Validacion y firma | Revision, observaciones y firma PKI. | Almacenamiento documental, certificado. |
| ARQ-05 | Entrega y verificacion | PDF/A, QR y consulta publica de autenticidad. | Modulo de firma, auditoria. |
| ARQ-06 | Auditoria y soporte | Trazabilidad, administracion y respaldos. | Base de auditoria, infraestructura. |

## Vista de contexto

```mermaid
flowchart LR
    ciudadano[Ciudadano / Solicitante]
    operador[Operador de Mesa de Partes]
    registrador[Registrador Civil]
    admin[Administrador del Sistema]
    sat[Pasarela SAT]
    sistema[Plataforma de Tramites de Partidas]
    ciudadano --> sistema
    operador --> sistema
    registrador --> sistema
    admin --> sistema
    sistema --> sat
```

## Integraciones y limites de responsabilidad

| Integracion | Origen | Destino | Informacion / objetivo | Control documental |
| :--- | :--- | :--- | :--- | :--- |
| INT-01 | Plataforma | Pasarela SAT | Orden, confirmacion y conciliacion de pago. | RF-04, RC-02 |
| INT-02 | Plataforma | Servicio de firma | Documento aprobado y resultado de firma PKI. | RF-06, RC-04 |
| INT-03 | Publico | Verificacion QR | Codigo QR y estado de autenticidad del documento. | RF-07, RNF-03 |
