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
| RCV-09 | Identidad y permisos | Alta | Copia cifrada de cuentas, roles y vínculos de titularidad con expedientes. | Validar la consistencia de referencias y del ámbito de acceso al recuperar. |

## Política por activo

El RPO es la pérdida máxima tolerada medida en tiempo. El RTO es el tiempo máximo tolerado hasta recuperar la operación aceptada. Los valores, frecuencias, retención y designaciones de la tabla requieren aprobación en AUD-22. La evidencia de respaldo registra el punto recuperable UTC, versión, repositorios incluidos, integridad y resultado.

| Activo | Responsable propuesto | Frecuencia y retención | Objetivo pendiente |
| --- | --- | --- | --- |
| Identidad y roles, RCV-09 | Operación de identidad | Acordar respaldo periódico y retención de copias coherentes con expedientes. | RPO y RTO de acceso recuperado y verificado. |
| Expedientes y pagos, RCV-01 | Operación de base de datos y Tesorería | Acordar copias y puntos recuperables. Retener según política transaccional aprobada. | RPO y RTO del trámite y conciliación posterior al punto recuperado. |
| Auditoría, RCV-02 | Responsable de auditoría | Acordar copia separada, frecuencia, acceso y retención por evento. | RPO y RTO de evidencia consultable sin perder la correspondencia con transacciones. |
| Actas y evidencias, RCV-03 | Custodia documental | Acordar copias versionadas y retención por clase de documento, incluida la copia firmada. | RPO y RTO de archivos recuperables con hash, versión y vínculo válidos. |
| Configuración, RCV-04 | Operación de plataforma | Versionar al cambiar y acordar retención de versiones recuperables. | RPO y RTO de la configuración que corresponde a las copias. |

## Protocolo y evidencia de restauración

1. Operación de TI registra el inicio UTC, alcance y activos afectados. Identifica el último evento confirmado por activo y elige un conjunto coherente de copias o un punto común verificable.
2. Restaurar en un entorno controlado identidad, base transaccional, auditoría, archivos y configuración. Registrar punto elegido, versiones, hora de inicio y resultado por activo. Identificar operaciones externas posteriores al punto recuperado y conciliarlas antes de aceptar el retorno.
3. Verificar referencias entre cuentas y expedientes, eventos y cambios de estado, archivos y metadatos. Comprobar conteos, relaciones, hashes, versión de documentos firmados y acceso propio y ajeno. Si hay diferencias, registrar su alcance y repetir o escalar la recuperación.
4. Comparar pérdida observada con RPO por activo usando el último punto confirmado y el recuperado. Comparar tiempo observado con RTO desde el inicio registrado hasta la recuperación verificada. Registrar las operaciones pendientes de conciliación y sus resultados.
5. El responsable de continuidad y los dueños de los datos aprueban la restitución tras verificar integridad y criterios aprobados. El acta conserva tiempos, pérdida estimada, evidencia de pruebas, desviaciones, responsables y decisión de retorno.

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
