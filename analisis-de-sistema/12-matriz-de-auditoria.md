# 12. Matriz de Auditoria Documental - MuniHuamanga

La auditoria confirma un alcance exclusivo para Registro Civil y registra las correcciones necesarias para mantener trazabilidad.

| ID | Severidad | Evidencia | Hallazgo | Correccion / destino |
| :--- | :--- | :--- | :--- | :--- |
| AUD-01 | Alta | `analisis-de-sistema/requerimientos.md` | El catalogo modular mezclaba dominios ajenos al Registro Civil. | Reescribir el catalogo con actas, OCR, pagos, firma y entrega. |
| AUD-02 | Alta | `01-actores.md` | ACT-02 no describia digitalizacion ni OCR de actas fisicas. | Asignar escaneo, OCR y revision al operador. |
| AUD-03 | Alta | `03-requisitos-funcionales.md` | Seguridad y avisos tenian una complejidad superior al alcance. | Simplificar a roles, auditoria basica y alertas en pantalla. |
| AUD-04 | Alta | `03-requisitos-funcionales.md` | No existia regla explicita de duplicidad de actas. | Incorporar RF-17 con indice y coincidencia de titulares/DNI. |
| AUD-05 | Media | `02-historias-de-usuario.md` | Faltaba historia de autoregistro y recuperacion. | Incorporar HU-13 y cubrirla en RNF y CU-01. |
| AUD-06 | Media | Arquitectura y C4 | Las fronteras externas no estaban tipificadas de forma uniforme. | Mantener SAT, RENIEC y Firma Digital como servicios tercerizados. |
| AUD-07 | Media | `arquitectura/C4/c3-componentes.md` | OCR no identificaba un mecanismo de ejecucion. | Documentar Azure Functions como servicio OCR conceptual. |
| AUD-08 | Media | Validador documental | No detectaba referencias fuera del alcance limpio. | Agregar identificadores y términos excluidos a la validacion. |
| AUD-09 | Baja | Todos los documentos | La sincronizacion entre análisis, arquitectura y README era incompleta. | Ejecutar validacion positiva, negativas y revisión de diff. |

| ID | Decision | Estado | Evidencia |
| :--- | :--- | :--- | :--- |
| AUD-10 | Mantener unicamente Registro Civil y sus tres tipos de acta. | Aplicada | RF-02, REQ-RC-02, C4-C1-01 |
| AUD-11 | Conservar contratos logicos externos sin endpoints ni secretos. | Aplicada | EXT-01, EXT-02, EXT-03 |
| AUD-12 | Mantener RPO/RTO sujetos a aprobacion institucional. | Pendiente institucional | RCV-01, RCV-08 |

```mermaid
flowchart TD
    analisis[Analisis funcional] --> hallazgos[Matriz AUD]
    arquitectura[Arquitectura y C4] --> hallazgos
    integraciones[SAT, RENIEC y Firma Digital] --> contratos[Contratos EXT]
    almacenamiento[Actas y evidencias] --> reglas[Reglas ALM]
    hallazgos --> correcciones[Correcciones documentales]
    contratos --> correcciones
    reglas --> correcciones
```
