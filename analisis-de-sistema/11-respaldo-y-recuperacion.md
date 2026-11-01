# 11. Respaldo y Recuperacion - MuniHuamanga

Este documento define continuidad para expedientes, auditoria y archivos de actas. Los objetivos RPO/RTO deben aprobarse institucionalmente antes de implementarse.

| ID | Activo | Criticidad | Respaldo requerido | Objetivo |
| :--- | :--- | :--- | :--- | :--- |
| RCV-01 | Expedientes y estados | Alta | Copia consistente y cifrada con historial de restauracion. | RPO y RTO aprobados. |
| RCV-02 | Auditoria basica | Alta | Copias protegidas contra alteracion y acceso restringido. | Retencion conforme a politica. |
| RCV-03 | Actas, evidencias y documentos firmados | Alta | Versiones, hashes y metadatos asociados al expediente. | Recuperacion sin perder integridad. |
| RCV-04 | Configuracion documental | Media | Copia versionada de reglas y catalogos no secretos. | Restaurar la version de referencia. |

| ID | Actividad | Frecuencia / disparador | Control | Evidencia |
| :--- | :--- | :--- | :--- | :--- |
| RCV-05 | Respaldo transaccional | Segun politica aprobada y criticidad. | Cifrado, acceso restringido y verificacion. | Resultado, fecha y alcance. |
| RCV-06 | Copia separada | Periodica y ante hitos de continuidad. | Proteccion contra borrado accidental. | Ubicacion logica y hash. |
| RCV-07 | Prueba de restauracion | Periodica o despues de cambios mayores. | Comparar conteos, hashes, estados y evidencias. | Acta de prueba y desviaciones. |
| RCV-08 | Recuperacion | Ante perdida o indisponibilidad mayor. | Priorizar identidad, expedientes y documentos firmados. | Cronologia y resultado. |

```mermaid
flowchart TD
    alerta[Incidente detectado] --> evaluar[Evaluar alcance e integridad]
    evaluar --> decision{Se requiere restauracion?}
    decision -- No --> contencion[Contener y monitorear]
    decision -- Si --> seleccionar[Seleccionar copia valida]
    seleccionar --> restaurar[Restaurar en entorno controlado]
    restaurar --> verificar[Verificar hashes, estados y auditoria]
    verificar --> decision2{Verificacion exitosa?}
    decision2 -- No --> seleccionar
    decision2 -- Si --> habilitar[Habilitar servicio y registrar cierre]
```
