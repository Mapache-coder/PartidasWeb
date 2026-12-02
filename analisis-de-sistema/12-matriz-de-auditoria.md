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

## Hallazgos vigentes y decisiones de cierre

Los responsables indicados son áreas propuestas. Los nombres de cambio identifican propuestas de seguimiento que se abrirán si la decisión aprobada modifica el comportamiento vigente.

| ID | Hallazgo y evidencia | Responsable por confirmar | Estado y evidencia de cierre | Aceptación que depende de la decisión | Cambio OpenSpec previsto |
| --- | --- | --- | --- | --- | --- |
| AUD-13 | RF-02 y SEG-07 requerían autorización por recurso y campos visibles. | Registro Civil y protección de datos | Criterios documentados en SEG-11. Pendiente aprobar las categorías de acceso y los campos. | Búsqueda, descarga y consulta pública con datos autorizados. | `definir-acceso-a-actas-y-expedientes` |
| AUD-14 | RF-03, HU-04, CU-04 y CU-07 omitían el efecto de la aprobación, el rechazo y el vencimiento. El servicio de persistencia permite transiciones adicionales. | Registro Civil | Tabla de transiciones documentada. Pendiente acta de decisión sobre excepciones, estados y disparador de entrega. | Aceptación del ciclo completo y reconciliación con persistencia. | `definir-transiciones-del-expediente-civil` |
| AUD-15 | ERR-04 mezclaba alerta de coincidencia y bloqueo exacto. El modelo usa la clave compuesta de RF-17. | Registro Civil y responsable de datos | Diferencia documentada. Pendiente validar la unicidad de la clave entre libros y si la búsqueda de coincidencias debe abarcar actas del mismo tipo, que el servicio actual excluye. | Alta de actas y deduplicación previa a migrar otras procedencias. | `alinear-deteccion-de-duplicidad-registral` |
| AUD-16 | RF-01, CU-01 e INT-RC-02 dejaban abiertos la baja, los documentos admitidos y RENIEC. | Identidad digital y Registro Civil | Flujos documentados en SEG-12. Pendiente aprobación de documentos admitidos, verificación, canal de recuperación y contingencia de RENIEC. | Alta, recuperación y baja con evidencias de verificación. | `cerrar-ciclo-de-cuentas-y-validacion-de-identidad` |
| AUD-17 | RF-04, CU-02, EXT-11 y el contrato SAT dejaban abiertos tarifa y excepciones financieras. | Tesorería y responsable de interoperabilidad | Matriz de resultados documentada. Pendiente tarifa oficial, vigencia, políticas de diferencias, expiración y cancelación, y confirmación del contrato. | Cobro, conciliación y cierre de excepciones en producción. | `definir-reglas-financieras-sat` |
| AUD-18 | CU-04 no precisaba el artefacto final firmado ni los resultados del QR. | Registrador Civil y responsable de firma | Secuencia documentada. Pendiente confirmación de perfil PDF/A, política de certificados y datos públicos de verificación. | Emisión y comprobación pública del documento firmado. | `completar-emision-y-verificacion-de-actas` |
| AUD-19 | REQ-RC-03, CU-08, RF-16 y EXT-04 dejaban ambiguo el origen de nacimiento y el alcance OCR. | Registro Civil y responsable de digitalización | Reglas de revisión documentadas. Pendiente confirmar fuente de nacimiento, formatos, límites de carga, campos y alcance OCR por tipo. | Aceptación de orígenes y lotes de digitalización. | `definir-ingesta-y-calidad-ocr-de-actas` |
| AUD-20 | RF-08 a RF-10, RF-13 y RF-15 requerían medidas y evidencias comparables. | Jefatura de Registro Civil y responsable de auditoría | Ejemplos documentados. Pendiente aprobar fórmulas, cortes, formatos y campos exportables, permisos y retención de eventos. | Aceptación de reportes, alertas y auditoría. | `definir-reportes-alertas-y-auditoria-civil` |
| AUD-21 | AC-02, AC-03, RNF-01, RNF-03 y DA-04 carecían de condiciones de medición comunes. | TI y responsables de accesibilidad y protección de datos | Métodos documentados. Pendiente aprobar carga, ventana de observación, alcance de accesibilidad y controles aplicables de RC-04. | Pruebas de calidad previas a producción. | `fijar-criterios-operativos-de-registro-civil` |
| AUD-22 | RCV-01 a RCV-08 requerían coherencia entre identidad, expedientes, auditoría y archivos. | TI, continuidad y dueños de los datos | Protocolo documentado. Pendiente política con RPO, RTO, frecuencias y retención por activo, más evidencia de una restauración. | Aceptación de continuidad y retorno a servicio. | `operativizar-continuidad-de-registro-civil` |
| AUD-23 | El validador deduplicaba IDs del mismo archivo y la matriz HU omitía RNF y cobertura directa de RF-17. | Mantenimiento del repositorio | Cierre documental mediante trazabilidad y pruebas negativas del validador. | Revisión reproducible de futuras modificaciones. | `cerrar-brechas-analisis-registro-civil` |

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
