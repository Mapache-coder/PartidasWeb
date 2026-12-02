# Plan de reconciliación documental — MiPartida Digital V2

**Entrada normativa:** `04-decisiones-aprobadas.md`. **Evidencia:** informe de auditoría de Codex del commit `812f93e` (estático). **Rama:** `desarrollo-v2`. Objetivo: que los documentos objetivo sean coherentes antes de configurar el contexto y crear cambios de implementación OpenSpec. Este plan no implica que se hayan editado los documentos propietarios.

## 1. Inventario y cambios por propietario

Revisar los 35 documentos preparados (README + 22 de análisis + 12 de arquitectura). Editar solo donde haya impacto; preservar identificadores y referencias. Registrar archivos revisados sin cambios. Rutas relativas a raíz.

| Archivo | Cambios mínimos a verificar |
| --- | --- |
| README.md | Firma simulada, dos contextos/misma BD, parámetros aprobados, demo restringida .NET 9, auditoría estática realizada, trabajo pendiente. |
| analisis-de-sistema/requerimientos.md | REQ-NF-04 modular MVC; REQ-RC-03 RF-20; REQ-RC-14 RF-21/22 CU-10; REQ-RC-16 RF-24/25/26 CU-12/13; REQ-RC-17 RF-28 CU-15; REQ-RC-15 RF-23 CU-11; REQ-RC-19 RF-30 CU-17; REQ-NF-06/07/08 según matriz 20; alcance firma, PD y criterios. |
| 01-actores.md | ACT-03 aprobador simulado; ACT-07 externo futuro/no obligatorio; ACT-04 autoriza devolución, tarifa aún candidata. |
| 02-historias-de-usuario.md | Historias de firma/entrega, asignación, plazos y devolución; referencias HU-04/18/31 y demás según semántica. |
| 03-requisitos-funcionales.md | RF-06/07/27/31 y relacionados; criterios de OTP, cupos, carga, plazo, devolución, catálogo y proveedor; RF-10/16 diferidos. |
| 04-atributos-de-calidad.md | Metas PD-09 aprobadas, distinguir medición pendiente y umbrales no ratificados. Integridad sin confundir hash y firma. |
| 05-restricciones.md | .NET 9 solo demo restringida; sin integración de firma oficial obligatoria; una BD y dos contextos. |
| 06-drivers-arquitectonicos.md | DA relacionados con integridad, emisión, seguridad y despliegue; simulación como respuesta objetivo. |
| 07-requisitos-no-funcionales.md | RNF-01/05/07/12 y otros afectados; métricas aprobadas, seguridad y alcance de integridad. |
| 08-casos-de-uso.md | CU-01/02/04/09/10/11/12/13/14/16/18: flujos y excepciones, firma sin descarga/carga externa obligatoria, plazos y cupos. |
| 09-gestion-de-errores.md | ERR-20 y demás: rechazar emisión simulada inconsistente, pago incierto, OTP, expiración, devolución y QR; no exigir certificado en modo demo. |
| 10-flujos-de-seguridad.md | SEG-13/14/17/18/19 y demás; OTP, recuperación, firma simulada y autorización. |
| 11-respaldo-y-recuperacion.md | RPO/RTO aprobados como objetivos; recuperar archivos, metadatos, pagos y devoluciones sin duplicados; medición pendiente. |
| 12-matriz-de-auditoria.md | Preservar AUD y eventos; registrar modo SIMULADO, aprobación y resultado; no marcar firma real válida. Actualizar estado de hallazgos con evidencia. |
| 13-reglas-de-negocio.md | RN-08/14/27/29/37 y parámetros aprobados; RN-11/32/33/34/35/39 modo demo; RN-20/23 clave; RN-05/13 no elevar propuestas no ratificadas. |
| 14-modulos-funcionales.md | M05 proveedor simulado; contratos y propiedad; dos contextos sobre BD única; responsabilidades de M03/M04/M06. |
| 15-procesos-de-negocio.md | PN-02/03/04/05/08/09/10/11, diagramas coherentes con estados, reglas y excepciones; conservar IDs. |
| 16-estados-y-transiciones.md | SOL-DEVOLUCION ocupa cupo hasta SOL-DEVUELTA; SOL-DISPONIBLE libera al publicar, SOL-CERRADA-SIN-PAGO solo conciliada; guardas de pago incierto. CER y estados de intento distinguen aprobación de prueba de validación criptográfica; no reutilizar semántica engañosa. |
| 17-diseno-de-interfaz.md | UI-21 visor, observar y botón Firmar documento; sin PIN, descarga para firma local ni carga obligatoria; UI-03 QR explícito demo; otros formularios y tiempos. |
| 18-matriz-de-permisos.md | PER-30/31/32/33: revisión/aprobación/publicación con asignación; PER-34 aprobado con permiso explícito; PER-42 sigue candidato; separar roles y propiedad. |
| 19-datos-de-prueba.md | CP-06/07/27/31 y relacionados: reemplazar hardware obligatorio por aprobación simulada y pruebas negativas; 1,000/750, 50 VU y demás metas; no datos reales. |
| 20-matriz-de-trazabilidad.md | Reconciliar relaciones REQ/HU/RF/RNF/CU/RN/PN/UI/PER/CP; mantener catálogos y diferidos; comprobar semántica y reciprocidad acordada. |
| 21-validacion-del-analisis.md | Registrar aprobación PD-01..10 y pendientes residuales; actualizar VAL-01..16 con evidencia, sin declarar pruebas realizadas; G-06 demo simulada. |
| arquitectura/arquitectura-inicial.md | Firma simulada interna; dos contextos, BD única, integraciones y auditoría real. |
| arquitectura/enfoque-arquitectonico.md | DEC-03 sustituye obligación DNIe por simulación, DEC-07/08/10 persistencia y .NET 9 restringido; preservar historia y justificación. |
| arquitectura/estilo-arquitectonico.md | Reglas de dependencia y contextos confirmados; no reorganizar código aún. |
| arquitectura/C4/c1-contexto.md | Quitar herramienta de firma externa del flujo activo; mantener futuro explícitamente separado. |
| arquitectura/C4/c2-contenedores.md | Una aplicación + BD única + almacenamiento; firma interna, no servidor/servicio oficial activo. |
| arquitectura/C4/c3-componentes.md | M05 proveedor interno de aprobación simulada; secuencias y componentes; conservar identificadores o documentar equivalencias. |
| arquitectura/modelado-base-datos.md | Clave única (tipo, número, año) demo; estado/modo de emisión, evidencia y hash; cupos y devoluciones; dos contextos; diseño objetivo no migración. |
| arquitectura/mapeo-ef-core.md | Dos contextos existentes, `ConnectionStrings:DefaultConnection`, historiales separados; revisar fábrica de diseño antes de migrar; no cambios en código. |
| arquitectura/contratos-integracion-datos.md | DTO y proveedor de firma simulada, modo/resultado no criptográfico, idempotencia; estados y contratos coherentes. |
| arquitectura/almacenamiento-documental.md | PDF preparado y emitido de prueba, hash de bytes, privado, versiones; no prometer validación de certificado en demo. |
| arquitectura/integraciones-externas.md | SAT/RENIEC internos, Mailpit, correo autorizado, FAQ; firma oficial futura, no dependencia de arranque en demo; conservar EXT. |
| arquitectura/despliegue-azure.md | .NET 9 restringido y sin soporte, verificar compatibilidad, una BD, proveedores candidatos, presupuesto no aprobado y retirada de recursos. |

En las filas abreviadas de análisis la ruta prefijo es `analisis-de-sistema/`. Si una referencia de ID no coincide con la copia real, inspeccionar y resolver por significado, no renumerar a ciegas. Conservar la carpeta `preparacion-openspec/`; 01–03 son antecedentes, 04–06 son instrucciones actuales. No reescribir informe histórico.

## 2. Hallazgos VAL y criterio de tratamiento

| ID | Acción / estado esperado tras reconciliar |
| --- | --- |
| VAL-01 | Corregir REQ-NF-04. |
| VAL-02 | Corregir RF-20 en carga manual; RF-16 solo OCR diferido. |
| VAL-03 | Completar enlaces REQ-RC-14/16/17. |
| VAL-04 | Completar enlaces REQ-RC-15/19 y REQ-NF-06/07/08 desde matriz 20. |
| VAL-05 | ACT-04/PER-34 aprobado; PER-42 no ratificado; preservar segregación. |
| VAL-06 | Cupo retenido durante devolución autorizada y anulada sin cobro; liberar al completar devolución, emisión o cierre sin pago conciliado. |
| VAL-07 | Clave demo aprobada, restricciones finas y aptitud pendientes de diseño. |
| VAL-08 | Registrar auditoría estática de contextos/modelo/OCR; migraciones y correcciones de código pendientes. |
| VAL-09 | Inventario OpenSpec y ajuste de validador; registrar ejecución real y discrepancias pendientes. |
| VAL-10 | Firma simulada ratificada; prueba de concepto pendiente, DNIe fuera de MVP. |
| VAL-11 | Parámetros aprobados; proveedor real y pruebas pendientes. |
| VAL-12 | .NET 9 conservado solo demo restringida; compatibilidad Azure pendiente. |
| VAL-13 | Metas aprobadas, mediciones pendientes. |
| VAL-14 | Reconciliar README, arquitectura y evidencia de auditoría, no afirmar despliegue. |
| VAL-15 | Revisar semántica y reciprocidad de enlaces HU y catálogos. |
| VAL-16 | Documentar QR sobre emisión de prueba; defecto actual del OCR sigue abierto hasta corregir código y probar. |

## 3. Validador documental (único script autorizado)

Revisar `scripts/validate-analisis-sistema.ps1` antes de ejecutar. La auditoría reporta inventario incompleto, falsas definiciones duplicadas por tablas de trazabilidad RF y comparación estricta de enlaces 02/07. Actualizar inventario a 35 documentos, secciones normativas de definición de IDs, referencias por catálogo y consistencia semántica. Enlaces repetidos en tablas de cobertura son referencias, no nuevas definiciones. Conservar detección de duplicados reales, IDs desconocidos, archivos faltantes y cobertura. Establecer fuente normativa de cada relación (catálogo propietario y matriz 20) y validar reciprocidad únicamente para relaciones del mismo tipo declaradas normativas. No convertir todos los errores en avisos, eliminar controles o inventar enlaces para obtener éxito.

Ejecutar el script solo tras comprobar que no toca BD, código o recursos externos. Registrar comando, salida resumida y código de retorno; si falla, corregir inconsistencias autorizadas o informar bloqueante. No ejecutar `dotnet test`: el fixture SQL descrito en auditoría puede eliminar la BD configurada por `AUDITORIADB_TEST_CONNECTION`.

## 4. OpenSpec: inventario y plan, sin alterar baseline todavía

La auditoría identificó tres specs base (`integration-options`, `registro-civil-mvc-flows`, `registro-civil-persistence`), diez cambios sin archivar con tareas marcadas y tres archivados. Verificar en repo real; tareas marcadas no demuestran implementación. Leer `openspec/config.yaml`, specs, changes y archive; no modificar ninguno en esta pasada, no archivar, borrar ni invocar `/opsx-propose` o `/opsx-apply`. Elaborar tabla de requisitos heredados que deberán mantenerse, modificarse o diferirse, con ruta y RF/RN/DEC. Incluir contradicciones Flatly, OCR, PDF/A firmado, acta dependiente de expediente, validación de proveedores heredados y exportación. Proponer contexto futuro y cambios incrementales por separado; no promover una especificación objetivo a baseline implementada sin evidencia.

## 5. Puertas de revisión

- Documentos objetivo coherentes con 04, IDs preservados y referencias verificadas; hallazgos residuales explícitos.
- Validador actualizado sin debilitar controles, salida real o bloqueo informado.
- Inventario OpenSpec y propuesta de reconciliación sin cambios históricos ni aplicación.
- `git status` y `git diff --check`; lista de archivos editados, justificación y resumen de cambios. Ningún C#, Razor, JS, CSS, configuración ejecutable, paquete, migración, BD, prueba o especificación OpenSpec modificado. Sin commits automáticos.
- Entregar informe y detenerse para revisión. La siguiente fase será configurar OpenSpec y planificar propuestas, empezando por autorización y verificación pública engañosa antes de habilitar demo; no declarar aplicación segura todavía.
