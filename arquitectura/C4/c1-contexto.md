# C4 - Nivel C1: Contexto del sistema

Esta vista documenta el modulo de Registro Civil, sus actores y servicios externos.

| ID | Elemento | Tipo | Responsabilidad / relacion | Limite |
| :--- | :--- | :--- | :--- | :--- |
| C4-C1-01 | Plataforma Digital de Tramites de Partidas | Sistema | Gestiona actas, expedientes, pagos, OCR, firma y entrega. | Dentro del alcance. |
| C4-C1-02 | Ciudadano / Solicitante | Persona | Se registra, busca, solicita, paga, subsana y descarga. | Fuera del sistema. |
| C4-C1-03 | Operador de Mesa de Partes | Persona | Digitaliza, escanea, revisa OCR y valida expedientes. | Fuera del sistema. |
| C4-C1-04 | Registrador Civil | Persona | Firma documentos aprobados. | Fuera del sistema. |
| C4-C1-05 | Administrador del Sistema | Persona | Administra cuentas, roles, auditoria y respaldos. | Fuera del sistema. |
| C4-C1-06 | Pasarela SAT | Sistema externo tercerizado | Confirma y concilia pagos. | Fuera del sistema. |
| C4-C1-07 | RENIEC | Sistema externo tercerizado | Valida identidad. | Fuera del sistema. |
| C4-C1-08 | Firma Digital | Sistema externo tercerizado | Firma y valida documentos PKI. | Fuera del sistema. |
| C4-C1-09 | Azure Functions | Servicio externo | Ejecuta procesamiento OCR. | Fuera del sistema. |

| ID | Origen | Destino | Interaccion | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| C4-C1-10 | Ciudadano | Plataforma | Registro, tramites, pago, subsanacion y descarga. | RF-01, RF-02, RF-03, RF-14, RF-15 |
| C4-C1-11 | Operador | Plataforma | Validacion, reportes, digitalizacion y OCR. | RF-05, RF-08, RF-16, HU-07 |
| C4-C1-12 | Registrador | Plataforma | Firma de documentos aprobados. | RF-06 |
| C4-C1-13 | Administrador | Plataforma | Gestion de cuentas, roles, auditoria y respaldos. | RF-11, RF-12, RF-13 |
| C4-C1-14 | Plataforma | SAT | Ordenes y confirmaciones de pago. | RF-04, EXT-02 |
| C4-C1-15 | Plataforma | RENIEC | Consulta minimizada de identidad. | RF-01, EXT-01 |
| C4-C1-16 | Plataforma | Firma Digital | Solicitud y validacion de firma. | RF-06, EXT-03 |
| C4-C1-17 | Plataforma | Azure Functions | Procesamiento OCR. | RF-16, EXT-04 |

```mermaid
flowchart LR
    ciudadano[Ciudadano]
    operador[Operador de Mesa de Partes]
    registrador[Registrador Civil]
    admin[Administrador]
    plataforma((Plataforma de Registro Civil))
    sat[SAT]
    reniec[RENIEC]
    firma[Firma Digital]
    azure[Azure Functions OCR]
    ciudadano --> plataforma
    operador --> plataforma
    registrador --> plataforma
    admin --> plataforma
    plataforma --> sat
    plataforma --> reniec
    plataforma --> firma
    plataforma --> azure
```
