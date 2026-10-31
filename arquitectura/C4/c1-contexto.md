# C4 - Nivel C1: Contexto del sistema

Esta vista documenta el sistema bajo analisis, sus actores y sistemas externos. Es una descripcion arquitectonica y no sustituye la implementacion C#.

## Elementos del contexto

| ID | Elemento | Tipo | Responsabilidad / relacion | Limite |
| :--- | :--- | :--- | :--- | :--- |
| C4-C1-01 | Plataforma Digital de Tramites de Partidas | Sistema bajo analisis | Gestiona busqueda, solicitudes, pagos, validacion, firma, entrega y verificacion. | Dentro del alcance. |
| C4-C1-02 | Ciudadano / Solicitante | Persona | Busca actas, inicia tramites, paga, subsana observaciones y descarga documentos. | Fuera del sistema. |
| C4-C1-03 | Operador de Mesa de Partes | Persona | Revisa expedientes, registra observaciones, gestiona subsanaciones y consulta reportes. | Fuera del sistema. |
| C4-C1-04 | Registrador Civil | Persona | Firma digitalmente las partidas aprobadas. | Fuera del sistema. |
| C4-C1-05 | Administrador del Sistema | Persona | Administra cuentas, roles, auditoria, seguridad y respaldos. | Fuera del sistema. |
| C4-C1-06 | Pasarela SAT | Sistema externo | Confirma y concilia los pagos de tasas administrativas. | Fuera del sistema. |

## Relaciones de contexto

| ID | Origen | Destino | Interaccion documentada | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| C4-C1-07 | Ciudadano / Solicitante | Plataforma | Busca actas, solicita copias, paga, subsana y descarga documentos. | RF-02, RF-03, RF-14, RF-15, RF-07 |
| C4-C1-08 | Operador de Mesa de Partes | Plataforma | Valida expedientes, gestiona observaciones, reportes y OCR asistido. | RF-05, RF-08, RF-09, RF-16 |
| C4-C1-09 | Registrador Civil | Plataforma | Firma documentos aprobados mediante certificado PKI. | RF-06 |
| C4-C1-10 | Administrador del Sistema | Plataforma | Gestiona cuentas, permisos, auditoria y eventos de seguridad. | RF-01, RF-11, RF-12, RF-13 |
| C4-C1-11 | Plataforma | Pasarela SAT | Intercambia ordenes, confirmaciones y conciliaciones de pago. | RF-04, RC-02 |

## Diagrama C1

```mermaid
flowchart LR
    ciudadano[Ciudadano / Solicitante]
    operador[Operador de Mesa de Partes]
    registrador[Registrador Civil]
    admin[Administrador del Sistema]
    plataforma((Plataforma Digital de Tramites de Partidas))
    sat[Pasarela SAT]
    ciudadano -->|tramita, subsana y descarga| plataforma
    operador -->|valida, reporta y revisa OCR| plataforma
    registrador -->|firma partidas| plataforma
    admin -->|administra y audita| plataforma
    plataforma -->|paga y concilia| sat
```
