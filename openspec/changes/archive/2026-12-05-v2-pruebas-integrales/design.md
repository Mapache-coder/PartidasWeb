# Design

## Context

Las 14 [especificaciones consolidadas](../../../specs/) y el [backlog vigente](../../../../preparacion-openspec/backlog-pruebas-manuales.md) definen el alcance. Los TRX y las revisiones archivadas se reutilizan como antecedentes con versión y alcance identificados. La aceptación exige volver a ejecutar la suite completa sobre el candidato actual.

## Goals / Non-Goals

- Obtener resultados reproducibles de flujos, seguridad, capacidad y accesibilidad en una instalación local aislada.
- Mantener la arquitectura y los 19 incrementos. El alcance funcional adicional se limita a la consulta rápida aprobada y al refinamiento del contador municipal. Las integraciones reales y el despliegue corresponden a otros incrementos.

## Decisions

### Entorno y suite

- Usar LocalDB con la base `MiPartidaDigitalV2_Integral`, ambos DbContext e historiales y un directorio privado propio, fuera de `wwwroot`. Configurar por proceso la conexión, la raíz privada y las URL canónicas en loopback. Comprobar la base efectiva de ambos contextos, las rutas absolutas y los destinos locales antes de habilitar escrituras y pruebas de carga. Una discrepancia detiene la ejecución. Conservar Demo, Ronda2, sus archivos y respaldos. Las fixtures SQL automatizadas siguen creando sus catálogos desechables por prueba.
- Usar una instancia dedicada de Mailpit en loopback, con SMTP 1025 e interfaz 8025 como valores de referencia, sin retransmisión. Verificar disponibilidad de puertos y compatibilidad con las fixtures antes de la suite. Si algún puerto está ocupado, registrar el conflicto y ajustar el proceso de prueba solo con opciones compatibles. Usar únicamente remitentes, destinatarios, cuentas y documentos ficticios.
- Inventariar con `dotnet test --list-tests` y ejecutar la solución completa sin filtros. Habilitar `PARTIDAS_RUN_LOCALDB_REQUEST_TEST=1`, `PARTIDAS_RUN_LOCALDB_IDENTITY_TEST=1`, `PARTIDAS_RUN_LOCALDB_REGISTRY_TEST=1` y `PARTIDAS_RUN_MAILPIT_TEST=1` una vez comprobadas sus precondiciones. Las variables `PARTIDAS_TEST_MAILPIT_SMTP_PORT` y `PARTIDAS_TEST_MAILPIT_HTTP_PORT` configuran las fixtures que las consumen. Si hay ejecuciones separadas por recursos compartidos, demostrar que la unión cubre todas las pruebas descubiertas. Registrar TRX y conciliar aprobadas, fallidas, omitidas y faltantes. Revisar nuevamente los condicionantes del candidato antes de ejecutar.
- Cargar el perfil funcional de 134 actas y 100 PDF ficticios en el entorno Integral mediante la fixture o generador reproducible. Preparar originales aptos, observados, físicos y versiones de integridad, actas históricas sin DNI, matrimonios con ambos contrayentes, homónimos y suspensiones. Preparar dos o más ciudadanos con recursos distintos, personal habilitado y revocado y cuentas sin concesión. Usar registros separados para pagos tardíos, ambiguos, cancelados y devoluciones. El perfil `PARTIDAS_REGISTRY_DEMO_PROFILE=1000` queda reservado para la comprobación de capacidad en una fixture separada si se activa. El informe identifica el volumen que se usó para cada medición.

### Matriz de trazabilidad

| Hallazgos de fase 3 | Capacidad | Evidencia de corrección prevista |
| --- | --- | --- |
| HAL-001, 002, 005, 006 | municipal-administration | Resultados de acciones y revocación efectiva |
| HAL-003, 004, 010, 011 | citizen-identity | Política de Identity, ciclo de credenciales, OTP y fixture RENIEC |
| HAL-007 a 009 | registro-civil-mvc-flows | Validación POST y conservación de criterios sin resultados obsoletos |
| HAL-012, 013 | informational-assistant | Intención histórica prioritaria y conversación local temporal con protección de entradas |
| HAL-014 | simulated-certification-delivery | Anotación de enlace y destino idéntico al QR del PDF definitivo |
| HAL-015 | registry-catalog-management | Filtros SQL combinados y cursor ligado a los criterios |
| HAL-016 | workflow-notifications | Contadores por permiso vigente, revisión de novedades y consultas sin actividad de sesión |
| Consulta rápida aprobada en fase 3 | registro-civil-mvc-flows, informational-assistant | Resultado binario por POST para datos ficticios, frecuencia pública compartida, continuación protegida y prueba de aislamiento respecto de las búsquedas autenticada y avanzada |

| ID y fase | Especificaciones vigentes | Escenario y evidencia esperada |
| --- | --- | --- |
| F01 · 3, 4 | `citizen-identity`, `transactional-email` | Visitante crea cuenta ficticia, confirma y completa OTP. El ciudadano consulta su perfil, cambia y recupera contraseña, cambia correo y verifica revocación. Sesiones ciudadana de 60 min y municipal de 30 min, aviso y continuidad voluntaria. TRX, recorrido manual y metadatos de Mailpit sin secretos. |
| F02 · 3, 4 | `registro-civil-mvc-flows`, `registry-catalog-management` | Consulta pública neutral y recorrido anónimo hasta la precarga segura de tipo y DNI tras el acceso ciudadano, completando la búsqueda con el año del hecho. Intentar reproducir el aviso pendiente y registrar el resultado. Trabajador autorizado filtra y pagina, importa Excel/CSV, suspende y rehabilita. Registrar resultados, límites y guardas de privacidad. |
| F03 · 3, 4, 5 | `citizen-requests`, `registro-civil-persistence` | Solicitar partida propia y de terceros, una copia a S/ 13.40, reserva de 15 minutos, cupos, cancelación, archivo visual y seguimiento. Concurrencia preserva unicidad, propiedad, cupos y auditoría. TRX relacional, recorrido y comprobación de estado final. |
| F04 · 3, 4, 5 | `simulated-sat-payments`, `simulated-sat-refunds` | Ciudadano paga en línea de forma simulada. Administrador y Cajero SAT autorizan y ejecutan devoluciones virtuales en funciones separadas. Incluir conciliación, reintentos, caducidad, casos tardíos y cupos. Conservar evidencia financiera simulada. |
| F05 · 3, 4 | `paid-request-processing`, `simulated-certification-delivery` | Trabajador recibe, prepara y subsana. Firmante distinto revalida, firma, publica y ciudadano descarga en privado. Probar imposibilidad definitiva, 48 horas desde pago, SHA-256, QR, orden de páginas y emisiones existentes. Conservar evidencias PDF ficticias y hashes. |
| F06 · 3, 4 | `municipal-administration`, `workflow-notifications` | Administrador da de alta y activa personal, delega y revoca, protege al último administrador y consulta panel y bitácora. Probar destinatarios, reasignación, avisos privados, decremento de contador, hitos 24/36/48 h y reintentos SMTP. |
| F07 · 1, 2, 4 | `integration-options` | Verificar conexiones, secretos fuera del repositorio, rutas locales y fallos de configuración sin exponer valores. Registrar precondiciones y alcance de los adaptadores simulados. |
| F08 · 3, 6 | `informational-assistant`, `registro-civil-mvc-flows` | Visitante y ciudadano consultan las FAQ y texto local. Revisar privacidad, permisos, ambos temas, contraste, foco, navegación y control de movimiento. Evidencia automatizada y recorrido con lector de pantalla. |

El inventario de Apply cruza cada requisito y escenario vigente con las pruebas concretas de estas filas y registra brechas. El backlog se clasifica como verificado en el candidato, cubierto por regresión, pendiente de recorrido o diferido por decisión vigente. Incluir la impresión física dúplex y el escáner físico cuando esté disponible y corresponda a un flujo histórico permitido, sin reintroducir el pago presencial. Para actas sin DNI verificar la orientación de M07 y mantener pendiente el procedimiento digital. Conservar como antecedentes la confirmación del decremento y del flujo completo. Mantener OCR, exportación CSV, proveedor real, publicación en Azure y otras mejoras diferidas en sus propios alcances.

El inventario conserva los pendientes operativos de identidad y correo. Verificar la cola de identidad ante reinicio o saturación únicamente en el entorno aislado y documentar el resultado. La depuración de sesiones, la revisión de usuarios heredados de bases existentes y la selección del proveedor Azure permanecen pendientes en sus ámbitos, sin ejecutar cambios sobre Demo o Ronda2. [Pendientes operativos de identidad](../../../../preparacion-openspec/v2-identidad-correo-verificacion/informe.md#archivado-y-pendientes-operativos)

### Perfiles de k6

Para rendimiento, crear un catálogo `MiPartidaDigitalV2_Rendimiento_<id>` por corrida, con los dos historiales de migración y una raíz privada bajo una carpeta temporal nueva. El portal y Mailpit usan puertos exclusivos de loopback. El lanzador genera en memoria la contraseña ficticia, prepara una cuenta por VU y verifica el destino y los invariantes con instantáneas SQL. Las fixtures operativas de Integral quedan reservadas a verificación funcional.

| Perfil | Ejecución propuesta | Resultado que se registra |
| --- | --- | --- |
| Humo | 1 VU, una iteración y tope de 60 s. Consulta pública positiva y negativa, contraseña y OTP mediante Mailpit, búsqueda autenticada, solicitud, pago y seguimiento. | Validaciones del entorno y de la persistencia. |
| Lectura | 1, 10 y 25 VU antes de 50 VU durante 5 min. Mezcla objetivo por iteración de 70 % seguimiento propio, 20 % consulta pública y 10 % búsqueda autenticada. | VU efectivos, solicitudes por segundo, p50, p95, p99, errores inesperados y desglose por operación. |
| Escritura | 10 VU con una iteración por cuenta y acta separadas, tope de 90 s. Buscar, registrar una solicitud, pagar y comprobar seguimiento. | Conteos de solicitudes, importes, cupos, avisos y cobros. |
| Concurrencia | 1 VU prepara formularios auténticos y envía lotes HTTP en paralelo. Dos solicitudes con claves distintas para una misma acta, tres solicitudes para dos cupos disponibles y dos pagos con la misma clave. Tope de 60 s. | Un rechazo por duplicidad, un rechazo por cupo, tres solicitudes y cupos válidos, un cobro y un aviso de pago. |
| Estrés | Tras acreditar la carga nominal, confirmar el escalamiento a 75 y 100 VU, con rampas y mesetas de 1 min y observación de recuperación de 1 min. | Saturación, recursos y recuperación del entorno local. |

- Medir en la meseta nominal con 50 VU, p95 de duración HTTP inferior a 2 s y tasa de fallos inesperados inferior al 1 %. Publicar también resultados por operación y conteo íntegro de tiempos de espera, respuestas fuera de contrato y comprobaciones fallidas. Separar rampas, preparación de sesiones, pausas entre acciones y pruebas de estrés. Registrar versión, máquina, configuración y volumen de datos junto con la mezcla real y el tamaño de muestra.
- Clasificar respuestas de negocio por operación, estado, contenido esperado y efecto de dominio. Un rechazo previsto por cupo, duplicidad, permisos o límite de consultas se cuenta aparte solo cuando coincide con el escenario. Los 4xx no previstos, 5xx, tiempos de espera y respuestas con estado o efecto incorrecto cuentan como fallos inesperados. No cambiar políticas para favorecer la medición. Los resultados serán del entorno local probado.
- Antes del estrés, registrar el tope de VU, la duración de cada escalón, el máximo de tiempo total y los límites de seguridad del equipo para CPU, memoria, espacio libre y fallos inesperados. Fijar también la ventana que define saturación sostenida. Verificar que el operador pueda detener la corrida y que se respeten esos límites antes de superar la carga nominal.
- Para este equipo se adoptan provisionalmente como condiciones de parada CPU de al menos 90 % durante 60 s, RAM disponible inferior a 1,5 GiB durante 30 s, disco libre inferior a 10 GiB o fallos inesperados de al menos 5 % en 30 s con un mínimo de 20 operaciones. Medir de nuevo los recursos libres antes de la corrida y fijar los tiempos máximos de estrés. Los umbrales de aceptación nominal se mantienen independientes.
- Detener el aumento de carga y abortar si un destino deja de ser el autorizado, se pierde supervisión, falla la aplicación o LocalDB, se detecta pérdida de integridad o se alcanza un límite operativo de parada. Registrar causa, hora, último escalón y métricas parciales. Detener nuevas iteraciones, comprobar los efectos de las operaciones que estaban en curso y verificar recuperación con un humo en una nueva fixture de rendimiento antes de reanudar. Una corrida interrumpida queda registrada como tal y no acredita el objetivo nominal.

### Accesibilidad, evidencia y cierre

- Ejecutar axe-core localmente y revisar con teclado y lector de pantalla interactivo en Edge y Chrome, ambos temas y anchos de 320, 375, 768, 1024 y 1440 px. Cubrir contraste, reflujo, foco, anuncios de errores y estados, formularios, menús, visor, carga progresiva y control de movimiento. Registrar navegador, versión, lector, página, tema, ancho y hallazgo. Axe-core y el árbol de accesibilidad son evidencia complementaria del recorrido interactivo.
- ACC-01 y ACC-03 conservan el POST MVC y enfocan el encabezado del resultado al cargar la respuesta, para coincidencias y ausencia de coincidencias. La validación conserva su alerta y sus asociaciones de campo. ACC-02 mantiene el asistente dentro del flujo de la página en anchos reducidos y flotante en pantallas amplias. Se conserva el manejo de teclado y movimiento reducido.
- USAB-01 vincula el nombre accesible del selector con su etiqueta y muestra el nombre y el usuario institucional de los trabajadores elegibles (F05 y F06). La reasignación conserva el identificador interno y reutiliza las validaciones y auditoría vigentes.
- USAB-02 y USAB-03 reutilizan la etiqueta institucional (F05 y F06). La bitácora cruza los seudónimos con cuentas municipales en memoria y aplica el filtro exacto por referencia antes de paginar en SQL. Los eventos originales y sus correlaciones permanecen en la bitácora de solo inserción. Supervisión consulta en lote las identidades de los responsables que aparecen en la carga actual o en la página de expedientes activos.
- Separar revisión manual, evidencia automatizada y antecedentes. Cada caso incluye identificador, versión, fecha, entorno, datos ficticios, estado y referencia a un artefacto. El informe adjunta TRX, resultados k6, revisión de axe-core, checklist manual y registro de incidencias, redactados sin credenciales, tokens, contenido privado ni información personal. Un caso bloqueado, omitido o no ejecutado conserva su estado.
- Trazar cada corrección a un hallazgo reproducible y a un requisito vigente. La aceptación requiere la suite completa aprobada sin omisiones obligatorias, recorridos requeridos evidenciados, objetivos nominales de carga, evaluación de accesibilidad y ausencia de bloqueantes abiertos. Repetir pruebas afectadas y la suite completa en el candidato final si cambió código. Registrar las limitaciones y solicitar decisión explícita para cualquier excepción a la aceptación. Concluir el informe con aprobación, rechazo o bloqueo, según la evidencia.

## Risks / Trade-offs

- Interferencias entre servicios, falta de lector de pantalla o de equipo físico y capacidad variable de LocalDB se documentan como limitaciones. Registrar la disponibilidad antes de ejecutar y mantener sin aprobar pruebas sin evidencia. La verificación de desempeño local no acredita capacidad de producción en Azure.

## Open Questions

- Verificar el Narrador de Windows en una sesión interactiva y confirmar la disponibilidad de impresora dúplex, escáner y una copia local de axe-core. Ratificar la duración y los límites de cada escalón de estrés al medir los recursos libres antes de la corrida. Estas decisiones no alteran los objetivos nominales aprobados.
