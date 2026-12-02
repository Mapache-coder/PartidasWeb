# 21. Validación del análisis — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** cierre de elaboración documental v2; revisión y aprobación pendientes. No es una certificación de sistema, seguridad, legalidad ni pruebas. Se revisaron las copias disponibles de README y los documentos v2 de análisis; no se inspeccionó el repositorio remoto, código C#, migraciones ni la instalación concreta de OpenSpec.

## 1. Baseline y alcance aprobado

| Tema | Decisión vigente |
| --- | --- |
| Producto | MiPartida Digital, solución PartidasWeb, una municipalidad (Huamanga como contexto del proyecto). |
| Arquitectura | Monolito modular con MVC en un único proyecto web, .NET 9 por decisión del responsable; ocho módulos y despliegue único. |
| Datos | Ficticios; SQL Server local, Azure SQL en demo; archivo privado local/Blob; 75 % digitalizado como supuesto, índice real desconocido. |
| Registro civil | Nacimiento, matrimonio y defunción; consulta pública limitada; solo registros indexados y elegibles permiten solicitar. |
| Solicitante | Cualquier ciudadano registrado puede pedir partidas propias o de terceros permitidas; registrar identidad del solicitante. |
| Cobro | S/ 13.40 inicial, una copia y un pago por solicitud; máximo tres activas totales; sin tarifa internacional en alcance actual. |
| Atención | Automática; acta apta va directo a firmante, resto a operador; plazo máximo dos días calendario. |
| Firma | Prueba real con DNIe y lector sobre documento ficticio; sin entregar PIN/clave al servidor; validar antes de publicar. |
| Devolución | Excepcional por trámite pagado sin solución; caja SAT simulada, código de barras de uso único. |
| Identidad | RENIEC simulado, confirmar correo, segunda verificación por correo y recuperación de contraseña por correo. |
| Interfaz e IA | Morado, claro/oscuro, diseño minimalista; chatbot informativo, Azure preferido con respaldo. |
| Despliegue | Azure for Students, demostración de un día, crédito declarado USD 100 sujeto a disponibilidad; no producción. |
| Método | OpenSpec, Visual Studio y VS Code; rama desarrollo-v2; conservar historial y pruebas existentes. |

No incluir en MVP: tarifa internacional, integración intermunicipal, OCR obligatorio, exportación de reportes, Redis o Azure Functions obligatorios, pagos reales ni acceso a datos civiles reales. La integración oficial con RENIEC/SAT y la base municipal quedan fuera del alcance actual. 

## 2. Decisiones pendientes y criterios de cierre

Los identificadores PD provienen de `requerimientos.md` y los documentos 13–18. No se aprueban por aparecer aquí. Recomendaciones para la demo deben validarse con el responsable antes de convertirse en reglas obligatorias.

| ID | Tema | Propuesta | Criterio de cierre | Responsable sugerido | Momento |
| --- | --- | --- | --- | --- | --- |
| PD-01 | Asignación | Menor carga activa, empate por última asignación más antigua, atención por fecha límite; cola durable. | Definir carga/etapas, disponibilidad, frecuencia de despacho, reasignación y selección atómica. | Responsable del proyecto + Registro Civil | Antes de RF-21/RF-22 |
| PD-02 | Cupos, pagos y tarifa | Reserva 15 min; liberar al publicar; conservar cupo ante pago incierto; evitar duplicado activo; tarifa configurable solo si autorizada. | Definir estados terminales, liberación en devolución, conciliación tardía y facultad tarifaria. | Responsable + finanzas | Antes de RF-03/RF-04/RF-29 |
| PD-03 | Plazos | 48 h desde pago, UTC y presentación America/Lima; avisos a 24/36 h. | Ratificar equivalencia operativa de 2 días calendario, fin de semana, subsanación, final de atención e imposibilidad. | Responsable + Registro Civil | Antes de RF-23 |
| PD-04 | Devolución | Aprobación separada de caja, Code 128 opaco y verificación del beneficiario. | Autoridad, expiración, anulación/reemisión, conciliación y liberación de cupo; no duplicar derecho. | Responsable + finanzas | Antes de RF-24 a RF-26 |
| PD-05 | Identidad y correo | OTP 6 dígitos, 5 min, 5 intentos, reenvío 60 s; recuperación 30 min; confirmación 24 h; contraseña 12 caracteres; inactividad 60/30 min. | Proveedor, límites y consumo único, cambio de correo, revocación, factor institucional; comprobar configuración real. | Desarrollo + responsable | Antes de RF-01/RF-11/RF-18/RF-19/RF-34 |
| PD-06 | Archivo e índice | Clave compuesta candidata, 1000 actas ficticias, 75 % digitalizadas; mantenimiento excepcional después del 100 %. | Campos, búsqueda/visibilidad/restricciones, tamaño/formato, claves históricas y autorización de mantenimiento. | Registro Civil + desarrollo | Antes de RF-02/RF-17/RF-20/RF-33 |
| PD-07 | Firma | Firma local real y carga controlada de resultado. | Herramienta, compatibilidad, certificado y revocación, correspondencia, PDF y política de validación. No exigir PDF/A sin prueba. | Firmante + desarrollo | Prueba temprana antes de RF-06/RF-07 |
| PD-08 | IA, correo y Azure | Modelo mini disponible en Azure, fallback y almacenamiento privado. | Región/cuota/runtime/costes, proveedor de correo y configuración segura; validar servicios con suscripción real. | Desarrollo | Antes de demo Azure / RF-28 |
| PD-09 | Calidad y recuperación | 50 VU, p95 < 2 s, fallos < 1 %, disponibilidad 99,5 % en ventana; RPO 1 h/RTO 2 h candidatos. | Ratificar carga, dataset, métricas, ventana, accesibilidad y restauración; medir y documentar. | Desarrollo + responsable | Antes de declarar cierre de pruebas |
| PD-10 | Código heredado y arquitectura física | Conservar solución; módulos internos, contratos y única unidad de despliegue. | Inspeccionar código, DbContext, roles, dependencias, migraciones, OpenSpec y validador; determinar refactor o rama desde commit sin perder respaldo. | Desarrollo | Antes de implementar/refactorizar |

## 3. Hallazgos y reconciliación documental

Se distinguen hallazgos comprobados en los archivos disponibles y revisiones pendientes. Conservar identificadores anteriores; corregir la descripción o relación de forma explícita en su documento propietario. Los siguientes identificadores VAL son nuevos y no reemplazan AUD-01 a AUD-30.

| ID | Estado | Fuente | Hallazgo | Acción | Prioridad |
| --- | --- | --- | --- | --- | --- |
| VAL-01 | Confirmado | requerimientos.md, REQ-NF-04 | Todavía dice «MVC tradicional con servicios». | Sustituir por monolito modular con MVC en un único proyecto web; conservar ID. | Alta |
| VAL-02 | Confirmado | requerimientos.md, REQ-RC-03 | Referencia RF-16 a OCR diferido en requisito de digitalización manual. | Añadir RF-20 y mantener RF-16 solo para REQ-RC-04; revisar ALM-01/CU-08 en arquitectura. | Alta |
| VAL-03 | Confirmado | requerimientos.md, REQ-RC-14/16/17 | Referencias aún dicen «Nuevo; vincular RF y CU al actualizar». | Consolidar RF-21/22 CU-10; RF-24/25/26 CU-12/13; RF-28 CU-15, respectivamente. | Media |
| VAL-04 | Confirmado | requerimientos.md, REQ-RC-15/19; REQ-NF-06/07/08 | Referencias preliminares o «Nuevo». | Actualizar desde 20: RF-23/CU-11, RF-30/CU-17, y RNF asociados; conservar requisitos generales. | Media |
| VAL-05 | Revisar | 01-actores.md; 18-matriz-de-permisos.md | ACT-04 describe autorización de devolución y tarifa, mientras PER-34/42 son propuestas PD-04/02. | Aclarar carácter candidato en catálogo de actores y requisitos; no otorgar permisos hasta decisión. | Alta |
| VAL-06 | Revisar | 16-estados-y-transiciones.md, PD-02/PD-04 | Liberación al autorizar devolución y alternativa al cobrar son propuestas; retornar tras anular podría competir por cupo. | Aprobar política y definir guarda de retorno/reconciliación atómica, sin cuarta activa. | Alta |
| VAL-07 | Revisar | 13, 16, 18 y PD-06 | Clave registral, restricciones de acceso, mantenimiento de índice y estado apto no definitivos. | Acordar criterios y permisos antes de diseñar restricciones/migraciones. | Alta |
| VAL-08 | Pendiente de código | README anterior y arquitectura heredada | Se documentaron Redis, OCR, AuditoriaDbContext, IdentityDbContext y ActaRegistral vinculada al expediente; no se inspeccionó implementación actual. | Inspeccionar proyecto y migraciones; adaptar modelo a acta independiente; no eliminar contextos ni datos sin plan. | Alta |
| VAL-09 | Pendiente de código | openspec/ y scripts/ | No disponibles en esta revisión; reglas del validador pueden depender de numeración/arquitectura anterior. | Inspeccionar specs y cambios, conservar historial; ejecutar validador en rama, ajustar reglas obsoletas explícitamente. | Alta |
| VAL-10 | Pendiente técnico | PD-07, RNF-07 | Firma real y validación de PDF no demostradas. | Prueba de concepto con DNIe, lector, PDF ficticio, correspondencia y rechazo de alteración. | Alta |
| VAL-11 | Pendiente técnico | PD-05, PD-08, RNF-12 | Proveedor de correo y semántica de tokens de un solo uso no verificados. | Prueba de confirmación/OTP/recuperación, límites y revocación; elegir proveedor local/nube. | Alta |
| VAL-12 | Pendiente técnico | RC-01, RC-02, RC-08 | Se mantiene .NET 9 sin soporte vigente; disponibilidad runtime y cuotas Azure no comprobadas. | Usar solo demo controlada; verificar runtime/configuración y decidir migración soportada antes de producción. | Alta |
| VAL-13 | Pendiente de pruebas | AC, RNF, RCV, CP | Métricas, restauración, accesibilidad y rendimiento son objetivos, no resultados. | Ratificar PD-09 y ejecutar pruebas, conservar evidencia. | Media |
| VAL-14 | Pendiente documental | README y arquitectura/ | Documentación de arquitectura original aún no reconciliada con v2; no se han modificado los archivos. | Actualizar enfoque, decisiones, C4, persistencia, almacenamiento, integraciones y despliegue en siguiente etapa. | Alta |
| VAL-15 | Pendiente documental | 02-historias-de-usuario.md y catálogos | Historias conservan referencias CU preliminares en algunas filas y no todas las relaciones se enumeran en cada tabla. | Usar matriz 20 y revisar semántica, no solo presencia de identificadores; reconciliar al corregir catálogo. | Media |
| VAL-16 | Pendiente de seguridad | RN-34, RF-27 y UI-03 | Verificación pública de registro por QR no equivale a validar criptográficamente una copia arbitraria. | Mantener mensaje de alcance explícito; validar firma real en emisión y no exponer PDF. | Alta |

## 4. Comprobaciones documentales de este bloque

| Catálogo | Total | Con referencia de cobertura indicada |
| --- | --- | --- |
| Requisitos generales funcionales | 19 | 19 |
| Historias de usuario | 32 | 32 |
| Requisitos funcionales | 34 | 34 |
| Requisitos funcionales con CP principal | 34 | 34 |
| Requisitos generales no funcionales | 8 | 8 |
| Requisitos no funcionales | 12 | 12 |
| Reglas de negocio con RF explícito | 44 | 44 |
| Casos de uso con RF explícito | 18 | 18 |
| Vistas con RF explícito | 30 | 30 |
| Operaciones de permiso con RF explícito | 44 | 44 |


Se comprobó la presencia de los catálogos y la cobertura explícita indicada en la matriz 20. No equivale a validar toda la semántica ni renderizar diagramas. Se conserva el estado diferido de RF-10 y RF-16. Los CP son propuestas nuevas. La validación del repositorio requiere ejecutar su script y revisar la salida; no se ha ejecutado aquí.

## 5. Puertas de cierre por etapa

| Puerta | Criterios verificables | Estado actual |
| --- | --- | --- |
| G-01 Elaboración de análisis | README, requerimientos y 01–21 preparados; matriz y pendientes registrados. | Preparado en copias de trabajo; subida no verificada. |
| G-02 Aprobación de análisis | Resolver o asignar explícitamente PD y hallazgos que bloquean cambios; revisar reglas, permisos y flujos con responsable. | Pendiente. |
| G-03 Arquitectura | Decisiones, C4 y diseño de datos coherentes; contratos, seguridad, almacenamiento y despliegue definidos; revisar código existente. | Pendiente. |
| G-04 Baseline OpenSpec | Inspeccionar specs y cambios existentes; configurar contexto y reglas; revisar validador; no borrar historial ni reescribir cambios archivados sin justificación. | Pendiente. |
| G-05 Implementación | Propuestas aprobadas, compilación y pruebas por funcionalidad; cambios incrementales y trazabilidad. | No verificada. |
| G-06 Demo | Recorridos críticos, firma real de prueba, correo, seguridad, SAT simulado, IA/fallback, Azure y retirada de recursos; evidencias y costes. | Pendiente de ejecución. |

No declarar listo para producción a partir de una demo. No declarar completado un requisito por cobertura documental ni cambiar estados de trámite solo para mostrar un resultado exitoso.

## 6. Próxima etapa: arquitectura

La carpeta `arquitectura/` original contiene `arquitectura-inicial.md`, `enfoque-arquitectonico.md`, `estilo-arquitectonico.md`, `almacenamiento-documental.md`, `integraciones-externas.md`, `modelado-base-datos.md`, `mapeo-ef-core.md`, `contratos-integracion-datos.md` y `C4/c1-contexto.md`, `C4/c2-contenedores.md`, `C4/c3-componentes.md`. Conservar nombres y revisar su contenido antes de modificar. Plan de trabajo propuesto por bloques:

| Bloque | Documentos | Objetivo |
| --- | --- | --- |
| A-01 | arquitectura-inicial, enfoque-arquitectonico, estilo-arquitectonico | Confirmar estilo, MVC, límites de módulos, drivers y decisiones. |
| A-02 | C4/c1-contexto, C4/c2-contenedores, C4/c3-componentes | Modelar actores, aplicación única, datos, almacenamiento y servicios; no representar módulos como microservicios. |
| A-03 | modelado-base-datos, mapeo-ef-core, contratos-integracion-datos | Catálogo independiente de trámites, claves, estados y persistencia; revisar código/DbContext antes de mapear. |
| A-04 | almacenamiento-documental, integraciones-externas, nuevo despliegue Azure (si procede) | Adaptadores locales/nube, firma local, simulaciones, correo, IA y costes. |

El orden puede ajustarse a dependencias y a la revisión PD-10. No introducir nuevas capas, bibliotecas o infraestructura sin justificación.

## 7. Control de cambios y validación local

Desde la raíz, verificar la rama y revisar los cambios de documentación. El README original indica el script `scripts/validate-analisis-sistema.ps1`; si existe, inspeccionarlo y ejecutar `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1` únicamente tras comprobar su contenido y alcance. Registrar salida y código de retorno; no ocultar fallos ni desactivar controles solo para obtener éxito. Revisar diagramas Mermaid en el editor y vínculos de archivos. La ejecución puede detectar referencias obsoletas que deberán corregirse explícitamente.

Conservar ramas `master` y `respaldo-version-anterior`. Los archivos del bloque son solo Markdown. No modificar C#, migraciones, paquetes ni bases de datos durante esta etapa. Reconciliar el README y requerimientos en un commit documental específico antes de generar propuestas de implementación. El cierre requiere revisión del responsable, no solo la generación de los documentos.
