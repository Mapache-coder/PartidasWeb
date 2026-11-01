# Enfoque arquitectonico - MuniHuamanga

Este documento registra decisiones para el modulo de Registro Civil. No constituye una orden de implementar servicios ni cambios de codigo.

## Drivers arquitectonicos

| ID | Driver | Necesidad | Respuesta | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| DA-01 | Digitalizacion de actas | Reducir atencion presencial y tiempos. | Busqueda, solicitud, pago, OCR y entrega web. | RF-02, RF-03, RF-16 |
| DA-02 | Trazabilidad basica | Conservar evidencia de consultas y modificaciones. | Eventos con usuario, fecha, recurso y resultado. | RNF-02, AC-01 |
| DA-03 | Cero papel y modularidad | Emitir documentos verificables y evolucionar con control. | Monolito modular, firma PKI y QR. | RF-06, RF-07, AC-04 |
| DA-04 | Interoperabilidad | Integrar SAT, RENIEC y Firma Digital. | Fronteras explicitas y adaptadores. | RF-04, RF-06, EXT-01, EXT-02, EXT-03 |

## Decisiones y alternativas

| ID | Decision | Motivacion | Consecuencia | Alternativa descartada |
| :--- | :--- | :--- | :--- | :--- |
| DEC-01 | Monolito modular | Reducir complejidad operativa inicial. | Despliegue y trazabilidad simplificados. | Microservicios independientes. |
| DEC-02 | Contratos SAT | Separar pagos del ciclo del expediente. | Facilita conciliacion y sustitucion. | Acceso directo a persistencia externa. |
| DEC-03 | Firma PKI y QR | Asegurar validez y verificacion publica. | Documento verificable. | Firma visual sin validacion. |
| DEC-04 | Azure Functions para OCR | Aislar procesamiento OCR y su version. | Escalado conceptual y evidencia de resultados. | OCR embebido en el flujo web. |
| DEC-05 | Indice y coincidencia de titulares | Prevenir duplicidad de actas. | Integridad y revision temprana. | Confiar solo en revision manual. |
| DEC-06 | Tablas y Mermaid | Hacer revisables modelos y relaciones. | Versionado en Markdown. | Diagramas binarios. |

```mermaid
flowchart TD
    inicio[Busqueda de acta] --> solicitud[Crear expediente]
    solicitud --> pago[Pago SAT]
    pago --> revision[Revision del operador]
    revision --> duplicidad{Duplicado?}
    duplicidad -- Si --> alerta[Alerta y revision]
    duplicidad -- No --> ocr[OCR Azure Functions si aplica]
    ocr --> decision{Aprobado?}
    decision -- No --> subsanacion[Subsanacion y alerta en pantalla]
    subsanacion --> revision
    decision -- Si --> firma[Firma PKI]
    firma --> entrega[PDF/A y QR]
```

## Cualidades priorizadas

| Prioridad | Cualidad | Objetivo | Evidencia |
| :--- | :--- | :--- | :--- |
| Alta | Seguridad | Proteger datos y operaciones por roles. | AC-01, RF-11, RF-12, RNF-02 |
| Alta | Rendimiento | Responder consultas en menos de 2 segundos. | AC-02, RNF-01 |
| Alta | Disponibilidad | Recuperar estados y documentos ante fallos. | AC-03, RNF-03, RCV-01 |
| Media | Mantenibilidad | Evolucionar modulos con contratos claros. | AC-04, RNF-04 |
