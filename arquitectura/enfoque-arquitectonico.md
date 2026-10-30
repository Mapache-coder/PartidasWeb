# Enfoque arquitectonico - MuniHuamanga

Este documento registra decisiones de diseño como guia documental. No constituye una orden de implementar servicios, dependencias o cambios en C#.

## Drivers arquitectonicos

| ID | Driver | Necesidad | Respuesta documentada | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| DA-01 | Digitalizacion de tramites | Reducir atencion presencial y tiempos de gestion. | Flujo web de busqueda, solicitud, pago y entrega. | RF-02, RF-03, CU-01 |
| DA-02 | Trazabilidad y auditoria | Conservar evidencia de consultas y modificaciones. | Registro de eventos con usuario, fecha e IP. | RNF-02, AC-01 |
| DA-03 | Cero papel y modularidad | Emitir documentos verificables y mantener evolucion controlada. | Monolito modular con firma PKI y QR. | RF-06, RF-07, AC-04 |
| DA-04 | Interoperabilidad y accesibilidad | Integrar SAT y facilitar acceso desde dispositivos comunes. | Interfaces web y frontera explicita con SAT. | RF-04, RNF-03 |

## Decisiones y alternativas

| ID | Decision | Motivacion | Consecuencia positiva | Coste / riesgo | Alternativa descartada |
| :--- | :--- | :--- | :--- | :--- | :--- |
| DEC-01 | Monolito modular | Reducir complejidad operativa inicial. | Despliegue y trazabilidad simplificados. | Requiere disciplina de limites internos. | Microservicios independientes. |
| DEC-02 | Contratos de integracion con SAT | Separar pagos externos del ciclo del expediente. | Facilita conciliacion y sustitucion del proveedor. | Requiere manejar fallos y reintentos. | Acceso directo a la base del SAT. |
| DEC-03 | Firma PKI y QR | Asegurar validez y verificacion publica. | Documento verificable sin papel. | Gestion de certificados y vigencia. | Firma visual sin validacion criptografica. |
| DEC-04 | Tablas y Mermaid como documentacion | Hacer revisables los modelos y relaciones. | Versionado y lectura en Markdown. | Requiere mantener referencias sincronizadas. | Diagramas binarios externos. |

## Flujo documental del tramite

```mermaid
flowchart TD
    inicio[Busqueda de acta] --> solicitud[Crear expediente]
    solicitud --> pago[Pago SAT]
    pago --> revision[Revision del operador]
    revision --> decision{Aprobado?}
    decision -- No --> observacion[Registrar observacion]
    decision -- Si --> firma[Firma PKI]
    firma --> entrega[PDF/A y QR]
    entrega --> verificacion[Verificacion publica]
```

## Cualidades priorizadas

| Prioridad | Cualidad | Objetivo documental | Evidencia |
| :--- | :--- | :--- | :--- |
| Alta | Seguridad | Proteger datos y operaciones sensibles. | AC-01, RC-04, RNF-02 |
| Alta | Rendimiento | Responder consultas en menos de 2 segundos bajo carga normal. | AC-02, RNF-01 |
| Alta | Disponibilidad | Mantener acceso y recuperacion ante fallos. | AC-03, RNF-03 |
| Media | Mantenibilidad | Evolucionar modulos sin acoplamiento innecesario. | AC-04, RNF-04 |
