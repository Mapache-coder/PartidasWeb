# Tasks

## 1. Inventario y aislamiento

- [x] 1.1 Inventariar la suite y las 14 especificaciones, relacionar requisitos y escenarios con F01–F08 y clasificar todos los pendientes del backlog. Registrar versión del candidato y evidencia previa reutilizable.
- [x] 1.2 Verificar destinos y preparar `MiPartidaDigitalV2_Integral`, sus dos historiales, almacenamiento privado, Mailpit y fixtures ficticias. Confirmar aislamiento respecto de Demo y Ronda2 antes de sembrar datos, ejecutar la suite o iniciar k6 (F07).

## 2. Suite automatizada completa

- [x] 2.1 Ejecutar la suite completa de la solución, con las variables para SQL e integración SMTP activadas según el inventario. Conciliar resultados TRX frente a todas las pruebas descubiertas y registrar condiciones, resultados y limitaciones (F01–F08).

## 3. Recorridos funcionales por perfil

- [x] 3.1 Ejecutar recorridos de visitante y ciudadano. Cubrir consulta pública, precarga por DNI y aviso pendiente, registro y credenciales, solicitud, pago simulado, seguimiento, entrega, descarga, devolución y notificaciones (F01–F06, F08).
- [x] 3.2 Ejecutar recorridos de trabajador municipal, firmante, Cajero SAT y administrador. Incluir alta efectiva y activación, catálogo, atención, subsanación, firma, conciliación, devolución, supervisión y bitácora. Registrar el resultado de dúplex y escáner físico cuando correspondan y estén disponibles (F02, F04–F07).

## 4. Seguridad e invariantes

- [x] 4.1 Verificar privacidad, propiedad, permisos y revocación, separación de funciones, antifalsificación, auditoría e inactividad municipal y ciudadana, incluidas consultas automáticas (F01–F08).
- [x] 4.2 Verificar concurrencia, idempotencia e integridad en cupos, cobros, devoluciones, asignación, preparación y publicación, incluido el SHA-256 del PDF final y la consulta QR. Conservar evidencia del estado final (F03–F06).

## 5. Humo, carga, estrés y concurrencia con k6

- [x] 5.1 Preparar perfiles, datos, precondiciones, destinos, mezcla, métricas y reglas de clasificación. Registrar topes, ventanas y condiciones de parada segura. Ejecutar humo antes de la carga (F02–F05, F07).
- [x] 5.2 Ejecutar carga nominal, estrés acotado y concurrencia. Evaluar la meseta de 50 VU, p95 inferior a 2 s y errores inesperados inferiores al 1 %. Aplicar las condiciones de parada y registrar resultados parciales, efectos en curso y recuperación cuando corresponda (F03–F05).

## 6. Accesibilidad y compatibilidad

- [x] 6.1 Ejecutar axe-core, revisión en Edge y Chrome, teclado y lector de pantalla interactivo en ambos temas y tamaños acordados. Archivar evidencias y limitaciones por recorrido (F02, F05, F06, F08).

## 7. Correcciones, regresión e informe

- [x] 7.1 Clasificar hallazgos y corregir únicamente defectos reproducidos dentro de los requisitos vigentes. Repetir la evidencia afectada y verificar la suite completa del candidato final si se cambió código (F01–F08).
- [x] 7.2 Entregar el informe de verificación y la matriz final. Diferenciar resultados manuales, automatizados y previos, declarar bloqueantes y pruebas no ejecutadas y comprobar criterios de cierre, OpenSpec estricto, validador documental y `git diff --check`.

## Evidencia de fase 1

- Candidato `89831a2`. El 4 de diciembre de 2026 se midieron AMD Ryzen 5 4600H con 6 núcleos y 12 hilos, 15,42 GiB de RAM visibles con 3,89 GiB libres y disco C: de 453,5 GiB con 43,8 GiB libres. Los recursos libres corresponden al momento de la inspección.
- Herramientas detectadas. SDK .NET 9.0.320 y 10.0.404 con objetivo del proyecto `net9.0`, LocalDB 15.0.4382.1, k6 2.4.0, Node 24.18.0, Edge 158.0.4370.45 y Chrome 158.0.8127.108. Narrador de Windows localizado sin sesión interactiva. Axe-core y NVDA sin instalación local detectada. La accesibilidad integral y el equipo físico quedan para los recorridos correspondientes.
- Se descubrieron 137 casos en 12 clases mediante `dotnet test --list-tests`. El listado íntegro está en `%LOCALAPPDATA%\MiPartidaDigitalV2_Integral\evidencia\inventario-pruebas.txt`. La suite no se ejecutó en esta fase. Los condicionantes se detallan en el diseño. El inventario cubre identidad, MVC y permisos (F01–F04, F07–F08), persistencia y catálogo (F02–F04), certificación y PDF (F05) y casos de administración, correo y notificaciones en las clases de solicitudes, cierre funcional y seguridad (F01, F06).
- El cruce con el backlog mantiene para los recorridos el alta efectiva, la precarga anónima por DNI y el aviso pendiente, la impresión dúplex, el escáner y el lector de pantalla. Las confirmaciones anteriores del decremento y del flujo completo se registran como antecedentes. El procedimiento para actas históricas sin DNI, el proveedor Azure, la revisión de usuarios heredados y la depuración de sesiones mantienen su alcance diferido. El comportamiento de las colas de correo queda para las pruebas dirigidas.
- LocalDB confirmó `MiPartidaDigitalV2_Integral` con archivos SQL propios y 5 migraciones en Identity y 14 en Auditoría. La carga independiente conserva 134 actas, 100 PDF verificados por SHA-256, 93 aptos, 7 no aptos y 34 actas físicas. Se incorporaron participantes ficticios y ocho cuentas con correo `@example.test`. Demo y Ronda2 quedaron fuera de las conexiones y rutas usadas. Los archivos de Integral se conservan fuera del repositorio bajo `%LOCALAPPDATA%\MiPartidaDigitalV2_Integral`.
- Las cuentas base son los ciudadanos `09000001` y `09000002`, `integral.admin`, `integral.trabajador`, `integral.firmante`, `integral.cajero`, `integral.revocable` con permiso de atención y `integral.sin-permiso` sin concesión de firma. Las dos identidades de registro de RENIEC simulado quedan disponibles para el recorrido de alta ciudadana.
- Mailpit 1.34.1 se comprobó temporalmente con `/readyz` HTTP 200, SMTP 1025 e interfaz 8025, ambos exclusivamente en `127.0.0.1`, y se detuvo al finalizar. El [iniciador](../../../../scripts/iniciar-entorno-integral.ps1) valida el destino con `-SoloVerificar`. Para iniciar Integral, ejecutar el mismo script sin ese modificador. Escucha en `http://127.0.0.1:5228` y usa un perfil de navegador separado para los recorridos manuales. La clave ficticia generada se conserva en el archivo local `credencial-ficticia.dpapi`, protegido para el usuario de Windows que preparó el entorno.
- Preparación y descubrimiento terminados. Se adoptaron los niveles 1, 10, 25 y 50 VU y el tope condicionado de 100 VU. Las mediciones, la suite y las restantes fases siguen pendientes.

## Evidencia de fase 2

- Candidato `89831a2`, 4 de diciembre de 2026. Compilación de `PartidasWeb.sln` con 0 advertencias y 0 errores. Suite de la solución sin filtros con las cuatro variables `PARTIDAS_RUN_*` del diseño habilitadas, perfil registral `initial`, catálogos LocalDB desechables y Mailpit en loopback en 1025 y 8025. Mailpit se detuvo al finalizar.
- El TRX coincide con el inventario caso por caso. **137 ejecutadas, 131 aprobadas, 6 fallidas, 0 omitidas**, en 343,65 s. Código de salida 1. Evidencia fuera de Git en `%LOCALAPPDATA%\MiPartidaDigitalV2_Integral\evidencia\fase2-20261204-163312\fase2-suite-completa.trx`, junto con los registros de ejecución.
- El primer intento quedó interrumpido al tratar PowerShell la salida de error de xUnit como terminante. Se repitió la ejecución completa con capturas independientes y sin alterar las pruebas. Quedó un catálogo desechable del primer intento, fuera de los tres catálogos protegidos, que se deja identificado por su hora de creación (16:31:15). La ejecución completa terminó con el mismo inventario de catálogos con el que inició. Integral, Demo y Ronda2 quedaron fuera de las conexiones de prueba.

Los seis casos fallaron durante la inicialización de la fixture HTTP de `SecurityWorkflowTests`. EF Core elevó `ManyServiceProvidersCreatedWarning` al superar veinte proveedores internos en el proceso. Se clasifica como un fallo de infraestructura de pruebas. Estos seis resultados quedan sin evidencia de la funcionalidad que pretendían comprobar, y el TRX no muestra fallos por expectativas desactualizadas.

| Caso | Garantía sin confirmar en esta ejecución |
| --- | --- |
| `CitizenRequestsRequireConfirmationAndProtectOwnership` | M03 y M01 · Confirmación y propiedad en solicitudes (F01, F03). |
| `VirtualSatStatusNeverRenewsCookieOrCitizenActivityAndChecksOwnership` | M04 y M01 · Consulta de pago virtual sin renovar inactividad y con propiedad (F01, F04). |
| `CatalogOriginalsRequireLiveExplicitGrantsAndBindDownloadsToTheAct` | M02 · Concesión vigente y descarga privada del original vinculado al acta (F02). |
| `MailpitCapturesConfirmationOtpAndRecoveryFromTheHttpWorkflow` | M01 y M06 · Captura de confirmación, OTP y recuperación desde MVC (F01). |
| `IdentityAndMailAuditsCaptureDecisionsAndKeepSecretsOutEvenWhenAuditStorageFails` | M01, M06 y M08 · Auditoría de identidad y correo sin secretos ante fallos de persistencia (F01, F06). |
| `SimulatedSatOrdersAndCashierUseLivePermissionsAndServerAmounts` | M04 · Permisos efectivos de caja simulada e importes determinados en servidor (F04). |

- La tarea 2.1 acredita ejecución y registro. La aceptación de la suite queda bloqueada por los seis fallos. Se detuvo el avance antes de la fase 3, sin correcciones de código ni cambios en el nivel de las validaciones.

### Corrección de infraestructura de fase 2

- La fixture HTTP `Portal` inicia un `WebApplication` por fixture. Cada una creaba su propia `InMemoryDatabaseRoot`. EF Core 9.0.0 incluye la identidad de esa raíz en la clave que usa para reutilizar proveedores internos. Al acumular raíces, la suite alcanzaba el límite y fallaba durante la inicialización. [Implementación de EF Core 9.0.0](https://github.com/dotnet/efcore/blob/v9.0.0/src/EFCore.InMemory/Infrastructure/Internal/InMemoryOptionsExtension.cs#L165-L175)
- La corrección comparte una sola raíz en `Portal` y mantiene el identificador aleatorio por fixture y los nombres separados de identidad y auditoría. Se conserva el estado durante los reinicios de la misma fixture. El interceptor de auditoría, el reloj, las claves de protección y las demás dependencias con estado siguen acotados a cada fixture. La ruta LocalDB, la advertencia y las aserciones conservan su configuración.
- Se eliminó únicamente `PartidasWeb_SolicitudesTest_d467de03856d4966b2f248242302637d`, identificado en LocalDB por fecha de creación 4 de diciembre de 2026 a las 16:31:15 e ID 15. Se comprobó que no tuviera sesiones activas y que desapareciera tras la operación. Integral, Demo y Ronda2 conservaron sus identificadores.
- Se volvieron a ejecutar exactamente los seis casos fallidos del TRX previo. Los seis pasaron con LocalDB y Mailpit habilitados, sin fallos ni omisiones, en 15,17 s. El TRX dirigido se guarda en `%LOCALAPPDATA%\MiPartidaDigitalV2_Integral\evidencia\fase2-correccion-20261204-164335\seis-dirigidas.trx`.
- Tras aprobar las dirigidas, la suite completa sin filtros ejecutó los mismos 137 casos del inventario y del TRX anterior. Resultado comparativo de **131 aprobadas, 6 fallidas y 0 omitidas** a **137 aprobadas, 0 fallidas y 0 omitidas**. La nueva corrida duró 268,70 s y su salida de error quedó vacía. Se conservan tanto el [resultado anterior](#evidencia-de-fase-2) como el nuevo TRX local `%LOCALAPPDATA%\MiPartidaDigitalV2_Integral\evidencia\fase2-correccion-20261204-164335\suite-completa-137.trx`.
- Compilación de la solución con 0 errores y 0 advertencias. Mailpit se detuvo tras ambas ejecuciones y los catálogos registrados antes y después de las pruebas coincidieron. Pasaron OpenSpec estricto, el validador documental y `git diff --check`. La fase 2 satisface la aceptación de la suite y la fase 3 sigue pendiente.

## Evidencia manual de fase 3 comunicada por el usuario el 04/12/2026

Entorno MiPartidaDigitalV2_Integral. El usuario comprobó alta, activación por correo, inicio de sesión, concesión, revocación y restablecimiento de permisos municipales, invalidación de sesión y denegación de módulos no autorizados. Comprobó la consulta pública, autenticación con conservación de tipo y DNI, y registro ciudadano con RENIEC simulado, confirmación y OTP.

- DEMO-0-F-0021. Solicitud, pago, asignación automática, subsanación, carga PDF, revisión de aptitud, firma simulada y entrega.
- DEMO-0-F-0018. Imposibilidad de emisión, autorización administrativa, devolución virtual SAT, correo, constancia y liberación de cupos.
- Panel. 2 solicitudes, 1 entrega, 100 % dentro del plazo, promedio 0.23 h, recaudación bruta S/ 26.80, devolución S/ 13.40, neta S/ 13.40, 0 activos y 0 vencidos.

Pendientes de comprobación integral. Lector de pantalla, equipos físicos, cuenta integral.sin-permiso, bloqueo efectivo de firma durante subsanación y verificación pública. La evidencia automatizada se registra por separado.

## Correcciones y evidencia automatizada de fase 3

| Hallazgos | Corrección y comprobación |
| --- | --- |
| HAL-001 a HAL-006 | Mensajes según el resultado al guardar personal, conceder permisos, enviar acceso y establecer o cambiar contraseñas. La pantalla usa la política de Identity y orienta a iniciar sesión tras un cambio de permisos. Regresiones de administración en SQL y de recuperación y revocación por HTTP. |
| HAL-007 a HAL-009 | Validación del DNI y del año, conservación de campos válidos y ausencia de coincidencias dentro del mismo formulario. El navegador descarta resultados al editar los criterios. Regresiones HTTP de privacidad del POST, año inválido y búsqueda sin coincidencias. |
| HAL-010 y HAL-011 | Datos de prueba cotejados con las dos fixtures de DevelopmentReniecSimulator. La pantalla OTP usa la vigencia, intervalo y límites del servicio. Regresiones de registro, expiración y rotación. |
| HAL-012 y HAL-013 | Intención histórica prioritaria e historial de hasta diez intercambios mientras el panel permanece abierto. Se ocultan entradas ajenas al vocabulario informativo. Edge y Chrome verificaron prioridad, conservación temporal, ocultamiento y ausencia de almacenamiento o solicitudes por consultas. |
| HAL-014 | La constancia dibujaba el rótulo sin anotación de enlace. El PDF nuevo incluye una anotación URI con el destino exacto decodificado del QR. Se conserva la evidencia histórica. La verificación pública manual sigue pendiente. |
| HAL-015 | Filtros institucionales por número normalizado y año de inscripción, combinables y vinculados al cursor. Prueba SQL de normalización, filtros, lotes y orden estable. |
| HAL-016 | Consulta de bandejas autorizadas con marcas opacas por sesión. La revisión se registra al abrir la bandeja. El sondeo visible se realiza cada 60 segundos, sin renovar la actividad. HTTP verificó permisos vigentes, revocación y plazo de sesión. Edge y Chrome, con DOM y respuestas controlados, confirmaron el contador y el aviso ante una tarea distinta con el mismo total. |

- 14 pruebas dirigidas aprobadas, cero fallos y cero omisiones. Doce casos HTTP y PDF en `fase3-hallazgos-final.trx` y dos relacionales en LocalDB desechable en `fase3-localdb.trx`, bajo `%TEMP%\MiPartida-Fase3-Verificacion`. Esta evidencia complementa los 137 casos de fase 2 y no sustituye la suite del candidato final.
- Compilación sin advertencias ni errores. OpenSpec estricto, validador documental y `git diff --check` aprobados.
- 3.1 y 3.2 conservan los recorridos y pendientes de comprobación manual. La fase 4 y k6 continúan pendientes.

### Revisión manual posterior comunicada por el usuario

- HAL-001 y HAL-002. El alta y el envío funcionaron, pero el usuario no vio confirmaciones.
- HAL-003 aprobado. Se mostró la confirmación de contraseña establecida y la cuenta quedó habilitada para iniciar sesión.
- HAL-004. Requisitos visibles al activar una cuenta municipal. Registro y recuperación ciudadanos requieren comprobación dirigida.
- HAL-005 y HAL-006. La confirmación de permisos se presentó como texto plano y se mostró la indicación de iniciar sesión nuevamente.
- Se comprobó la revocación y restitución de permisos con `integral.trabajador.validacion`, con denegación y recuperación efectiva del acceso, respectivamente.

### Evidencia automatizada de la revisión posterior

- HAL-001 a HAL-006. La prueba HTTP con LocalDB desechable y Mailpit temporal comprobó el aviso verde tras crear, editar, enviar y activar una cuenta. Verificó que el aviso no se repite ni aparece en una URL de otra operación, y que el usuario ficticio `integral.sin-permiso` de la fixture puede iniciar sesión y recibe denegación en accesos directos restringidos. La revocación y restitución comunicadas por el usuario conservan su clasificación manual. El recuadro dorado de contraseña se comprobó en Edge y Chrome en registro, recuperación y activación, con contraste de texto sobre el degradado en ambos temas, foco, etiqueta y movimiento reducido.
- HAL-007 a HAL-013. HTTP cubrió criterios por formulario, privacidad, registro RENIEC y límites OTP. Edge y Chrome comprobaron el descarte de resultados obsoletos, el formulario tras una búsqueda sin coincidencias, la prioridad de actas históricas, el historial efímero, el ocultamiento de datos y el aislamiento al cambiar de sesión.
- HAL-014. LocalDB y HTTP comprobaron el bloqueo de firma durante subsanación y la verificación anónima de una emisión publicada de prueba. El enlace clicable y el QR del PDF apuntan a la misma URL. La respuesta pública es HTML y omite datos del titular, hash y descarga.
- HAL-015 y HAL-016. SQL comprobó número normalizado, año de inscripción y paginación combinados. HTTP verificó permisos, asignación, opacidad de las marcas y ausencia de renovación de sesión. Edge y Chrome probaron el aviso y movimiento reducido con un DOM controlado y una tarea nueva que conserva el mismo total.
- 22 pruebas dirigidas aprobadas, 0 fallos, 0 omisiones. Se guardaron `revision-http-pdf.trx` y `revision-relacional.trx` bajo `%TEMP%\MiPartida-Fase3-Revision`. La compilación, OpenSpec estricto, validador documental y `git diff --check` aprobaron.
- Pendiente manual en Integral. Revisión visual de los avisos ajustados, recorridos equivalentes con la cuenta existente `integral.sin-permiso`, firma durante subsanación y verificación pública desde una constancia. Las pruebas automatizadas usaron únicamente fixtures desechables. Siguen pendientes Narrador, escáner, impresión y axe-core, que no se encontró instalado localmente. Se mantienen abiertas 3.1 y 3.2. El roadmap conserva 19 incrementos.

### Confirmación manual posterior comunicada por el usuario

- Alertas verdes de creación, edición, envío y activación municipal, recuadro dorado de contraseña, acceso restringido de `integral.sin-permiso` y avisos de expedientes municipales confirmados.
- Bloqueo de firma durante la subsanación interna, habilitación tras validar el original, firma simulada y publicación confirmados.
- Funcionamiento de «Consultar emisión», lectura del QR con dispositivo físico, verificación pública y funcionamiento de Narrador de Windows confirmados.
- La lectura física del QR permanece diferenciada de las pruebas pendientes de escáner documental e impresión.

### Consulta rápida pública y avisos municipales

- La portada consulta por POST el tipo y DNI en el catálogo ficticio, con antifalsificación y el mismo límite por IP que la búsqueda avanzada. Devuelve solo «Partida encontrada» o «Partida no encontrada». La opción «Solicitar partida» aparece únicamente ante una coincidencia elegible y usa una continuación protegida de corta duración. El acceso ciudadano y el año del hecho siguen siendo necesarios para buscar y elegir un acta.
- Los avisos municipales mantienen el énfasis dorado, el contador circular, los permisos y la asignación vigentes. El aviso textual permanece disponible a tecnologías de asistencia y la consulta automática no extiende la sesión.
- axe-core 4.11.1 en Edge y Chrome completó 24 análisis de la portada inicial y ambos resultados, en temas claro y oscuro a 375 y 1440 px. Detectó 0 infracciones y dejó contraste de elementos con degradados para revisión en cada análisis. Las comprobaciones de navegador cubrieron 320, 375, 768, 1024 y 1440 px sin desbordamiento. Se comprobó por separado el contraste del botón de consulta en los extremos de los degradados, así como la forma circular del aviso y la desactivación de la pulsación con movimiento reducido.
- La comprobación del Narrador es evidencia manual comunicada por el usuario. Se mantienen pendientes la comprobación manual del flujo nuevo en Integral, el aviso de validación histórico cuya causa no se confirmó, el contraste no determinado por axe-core, el escáner documental y la impresión física. No se iniciaron las fases posteriores.
- Las pruebas dirigidas de la consulta y los flujos afectados aprobaron 11 de 11. El grupo de confirmación de redirección y visibilidad comprobado sobre el binario final aprobó 4 de 4. Estos grupos tienen casos en común.
- La suite integral definitiva ejecutó 138 de 138 pruebas, con 0 fallos y 0 omisiones, en 8 min 5 s. Se habilitaron todas las condiciones del inventario con LocalDB desechable y Mailpit temporal en loopback. Las dos expectativas desactualizadas de la primera corrida se corrigieron comprobando el botón efectivo de solicitud y el consumo único del aviso de contraseña tras seguir una URI relativa. Las corridas intermedias con una aserción de URI incompleta o una ruta de salida de profundidad incorrecta se conservan como evidencia diagnóstica.
- Las evidencias quedan en `%TEMP%\MiPartida-Fase3-Consulta`, incluidos `consulta-dirigidas-final.trx`, `consulta-regresiones-verificadas.trx`, `consulta-suite-candidato-final.trx` y los dos informes de axe-core. Compilación definitiva con 0 advertencias y 0 errores. OpenSpec estricto, validador documental y `git diff --check` aprobados. La fase 3 permanecía abierta al término de esta revisión.

### Cierre de los recorridos funcionales 3.1 y 3.2

- **3.1, evidencia manual consolidada.** El usuario confirma el funcionamiento de la consulta rápida por tipo y DNI desde la portada. Se suma a la precarga tras autenticarse, el registro con RENIEC simulado, confirmación y OTP, y los recorridos de solicitud, pago, seguimiento, entrega, devolución, constancia y avisos ya comunicados.
- **3.1, evidencia automatizada.** La suite de 138 casos cubre la consulta rápida y avanzada, el retorno protegido y el año del hecho, el cambio y la recuperación de contraseña, el cambio de correo, la descarga por el propietario y la bandeja privada. `PublicRegistrySearchByEventYearUsesSqlAndKeepsResultsPrivate` comprobó que el formulario avanzado inicial se abre sin errores de validación y distingue ambos criterios de año. El aviso histórico no se reprodujo en esa comprobación y su causa queda sin confirmar.
- **3.2, evidencia manual consolidada.** El usuario comprobó el alta y activación municipal, permisos y revocación, atención y subsanación, bloqueo y habilitación de firma, entrega, devolución por imposibilidad y datos del panel. Confirmó el enlace «Consultar emisión» y la verificación pública mediante lectura física del QR.
- **3.2, evidencia automatizada.** `RegistryImportValidatesBothFormatsAndRechecksConcurrentKeysInSql`, `RegistrySuspensionClosesOnlyProvenUnpaidAndPausesEmissionWithoutTouchingOriginal`, `AdministrationCalculatesPeriodMetricsAndReadsFinancialAndCommunicationFacts`, `AdministrationFiltersAndProtectsAuditFromUpdatesAndDeletions` y `VirtualSatLateChargeOnClosedRequestCanBeRefundedWithoutReopening` complementan los recorridos con importación, suspensión, supervisión, bitácora y conciliación excepcional. Se reutiliza `consulta-suite-candidato-final.trx`.
- **Limitaciones registradas.** Permanecen pendientes la impresión dúplex y el escáner físico del flujo histórico cuando se disponga de equipos. La lectura del QR confirmada no sustituye esas pruebas. La revisión de contraste sobre degradados y la accesibilidad integral siguen en la fase 6.

## Evidencia de fase 4

Se ejecutaron 13 casos dirigidos HTTP y SQL con fixtures aisladas y LocalDB desechable. Los 13 aprobaron, con 0 fallos y 0 omisiones en 48 s. El TRX se conserva en `%TEMP%\MiPartida-Fase4-20261204-233952\fase4-seguridad-integridad.trx`. Como complemento se reutilizó la suite del candidato anterior a esta actualización documental, de 138 casos aprobados.

| Criterio | Evidencia y estado comprobado |
| --- | --- |
| 4.1 · Privacidad, propiedad y permisos | La consulta pública conserva el resultado mínimo y excluye el DNI de la URL y la auditoría. Se rechazaron accesos ajenos y permisos revocados en catálogo, expedientes y notificaciones. Se verificaron la separación entre autorización y ejecución financiera y el rechazo de importes o estados manipulados incluso con antifalsificación válida. La suite previa complementa la evidencia con OTP, protección antifalsificación, auditoría correlacionada y de solo inserción, secretos, permisos vigentes y privacidad del asistente. |
| 4.1 · Inactividad | La prueba con reloj controlado verificó los límites de 30 minutos para personal municipal y 60 minutos para ciudadanos, la continuación voluntaria y la expiración efectiva. El sondeo y las consultas de seguimiento mantuvieron el plazo de la sesión. |
| 4.2 · Cupos e integridad financiera | SQL rechazó solicitudes activas duplicadas y posiciones de cupo fuera del máximo de tres. La reserva conserva 15 minutos y S/ 13.40 PEN por una copia. Los reintentos y las carreras conservaron un único cobro y el plazo original de 48 horas desde el pago confirmado. La devolución se completó una sola vez, respetó los permisos y liberó el cupo según el estado final. Se comprobó que devolución y certificación son incompatibles para el mismo trámite. La suite previa cubre también conciliación tardía y retención de cupos ante incertidumbre. |
| 4.2 · Atención, publicación y PDF | Las carreras de asignación y preparación conservaron prioridad y versión vigente. La firma concurrente dejó una sola publicación, un solo evento durable y el cupo liberado. La descarga privada coincidió con el SHA-256 persistido. El enlace y el QR resolvieron la misma URL, y la consulta anónima mostró el resultado mínimo. La alteración deliberada de la copia ficticia invalidó la descarga y la verificación pública. |

Compilación con 0 advertencias y 0 errores. Validación estricta de OpenSpec, validador documental y `git diff --check` aprobados. Demo, Ronda2 e Integral se preservaron. La fase 5 continúa pendiente.

## Evidencia de 5.1 · Preparación y humo de rendimiento

- La búsqueda de scripts JavaScript y módulos que importan k6 no encontró un guion previo en el repositorio. Se reutilizaron los DbContext, migraciones, Identity, creación registral y Mailpit existentes. [Lanzador](../../../../scripts/rendimiento/ejecutar.ps1) · [Perfiles](../../../../scripts/rendimiento/portal.k6.js)
- k6 2.4.0 para Windows amd64 validó la configuración de los cinco perfiles mediante `inspect`. Solo se ejecutó `humo`. La ejecución de lectura, escritura, concurrencia o estrés requiere autorización explícita, y el estrés exige acreditar primero la meseta nominal. [Ejecutores k6](https://grafana.com/docs/k6/latest/using-k6/scenarios/executors/)
- Entorno local con AMD Ryzen 5 4600H, 6 núcleos y 12 hilos, 15.42 GiB de RAM visibles, 4.10 GiB disponibles, 44.28 GiB libres en disco y 10 % de CPU en la lectura inicial. La aplicación, LocalDB, Mailpit y k6 comparten equipo. Las consultas salen de una sola IP y conservan sus límites. El catálogo de rendimiento contiene nacimientos ficticios y actas físicas, suficiente para los perfiles definidos. Los resultados no son una proyección de Azure ni de un catálogo de producción.
- Catálogo nuevo `MiPartidaDigitalV2_Rendimiento_0e6c7360926142d491e492e82a30b4a1`, con 14 migraciones de negocio y 5 de identidad, 102 cuentas y 102 actas ficticias. Almacenamiento privado nuevo, fuera de `wwwroot`. Credencial generada por corrida y mantenida en el entorno de los procesos. Portal, SMTP y bandeja HTTP de Mailpit en loopback, puertos 15328, 11028 y 18028. Únicamente destinatarios ficticios, sin retransmisión. Los procesos se detuvieron al finalizar.
- Humo aprobado con **1 VU, 1 iteración, 12 de 12 comprobaciones, 0 errores inesperados**, 15 solicitudes al portal y 2 a Mailpit. Consulta positiva y negativa, OTP real capturado localmente, búsqueda autenticada, solicitud, pago virtual y seguimiento. Duración 6.09 s. p50 de 295.96 ms, p95 de 855.06 ms y p99 de 1.13 s para las 17 solicitudes HTTP, incluidas las de Mailpit. La ausencia de coincidencia se registró como resultado esperado. El humo no acredita el objetivo nominal.
- Integridad verificada mediante instantáneas SQL. Los conteos de cuentas, actas e historiales se mantuvieron. Se pasó de cero a una solicitud, un cupo, una orden, un cobro y un aviso de pago. Se confirmó una copia por S/ 13.40 PEN y 48 h desde el pago. La raíz privada permaneció vacía, conforme al flujo sin emisión de PDF. Demo, Ronda2 e Integral no se utilizaron como destinos.
- Evidencia local bajo `%TEMP%\MiPartida-Rendimiento\0e6c7360926142d491e492e82a30b4a1` en `equipo.json`, `metricas.json`, `muestras.ndjson`, `antes.json` y `despues.json`. Los intentos previos de preparación detectaron una consulta de importes contra la tabla equivocada y el seguimiento automático de redirecciones en k6. Se ajustó el guion y se conservó la evidencia local de diagnóstico. La tarea 5.2 continúa pendiente.

## Evidencia de 5.2 · Carga, estrés y concurrencia del 05/12/2026

Se reutilizaron k6 2.4.0, el catálogo sintético de 102 actas y cuentas, Mailpit local y la contraseña generada por proceso. Cada perfil usa un catálogo LocalDB y una raíz privada independientes. Los perfiles se ejecutan en serie para aislar las mediciones de CPU y RAM. Se reforzó la comprobación SQL y se añadieron muestras de recursos del equipo cada ~5 s.

La carga nominal acreditó 50 VU durante 300 s, p95 de 562.69 ms y 434 de 434 comprobaciones aprobadas. La mezcla observada fue 299 seguimientos, 91 consultas públicas y 44 búsquedas autenticadas. Las instantáneas confirmaron 102 cuentas y actas, 14 migraciones de negocio y 5 de identidad, y cero solicitudes, cupos, órdenes y cobros. Se autorizó el estrés tras verificar estos resultados.

La latencia y la tasa de solicitudes se calculan para el portal sobre las muestras HTTP originales, excluyendo las solicitudes a la API de Mailpit. La tasa de fallos inesperados describe comprobaciones de contrato y los rechazos funcionales se cuentan por separado cuando coinciden con el código, mensaje y estado de dominio. Los percentiles del informe se calculan por interpolación lineal. La lectura de 50 VU utiliza las muestras etiquetadas de la meseta de cinco minutos. Los tramos de estrés se delimitan por las muestras consecutivas de cada nivel. CPU y RAM libre corresponden al equipo completo.

| Perfil o tramo | VU | Duración s | HTTP portal | HTTP/s | Media ms | Mediana ms | p90 ms | p95 ms | p99 ms | Comprobaciones aprobadas/fallidas | Rechazos esperados |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Lectura completa | 1–50 | 628.20 | 922 | 1.468 | 262.29 | 221.81 | 433.41 | 522.55 | 680.40 | 792/0 | 0 |
| Nominal | 50 | 300 | 569 | 1.897 | 288.15 | 240.20 | 480.84 | 562.69 | 688.80 | 434/0 | 0 |
| Estrés completo | hasta 100 | 354.30 | 779 | 2.199 | 253.52 | 227.98 | 426.09 | 517.53 | 714.15 | 767/0 | 0 |
| Estrés a 50 VU | 50 | 62 | 214 | 3.452 | 240.22 | 205.99 | 422.07 | 602.52 | 863.14 | 250/0 | 0 |
| Estrés a 75 VU | 75 | 62 | 143 | 2.306 | 269.84 | 239.05 | 437.89 | 485.49 | 629.48 | 137/0 | 0 |
| Estrés a 100 VU | 100 | 65 | 161 | 2.477 | 271.59 | 244.63 | 431.47 | 500.41 | 670.52 | 141/0 | 0 |
| Concurrencia por lotes | 1 | 9.41 | 30 | 3.189 | 359.14 | 286.40 | 548.51 | 867.86 | 1066.10 | 26/0 | 2 |

| Perfil o tramo | CPU promedio | CPU máxima | RAM libre mínima | Muestras |
| --- | ---: | ---: | ---: | ---: |
| Lectura completa | 21.50 % | 71 % | 3.33 GiB | 115 |
| Nominal a 50 VU | 25.95 % | 71 % | 3.33 GiB | 56 |
| Estrés completo | 24.54 % | 87 % | 3.52 GiB | 65 |
| Estrés a 50 VU | 29.91 % | 78 % | 3.84 GiB | 11 |
| Estrés a 75 VU | 33.82 % | 87 % | 3.70 GiB | 11 |
| Estrés a 100 VU | 22.83 % | 65 % | 3.85 GiB | 12 |
| Concurrencia por lotes | 13 % | 13 % | 4.29 GiB | 1 |

- La tasa de fallos inesperados fue 0 % en todos los tramos. Ningún límite de parada se activó. El p95 nominal de seguimiento fue 637.66 ms, el de consulta pública 485.42 ms y el de búsqueda autenticada 461.97 ms. k6 contabilizó 4 iteraciones interrumpidas al finalizar lectura y 52 al finalizar estrés. Las comprobaciones emitidas y las solicitudes HTTP tuvieron cero fallos. Las instantáneas de ambos perfiles conservaron cero escrituras de negocio.
- Un solo VU emitió las peticiones concurrentes reales mediante lotes de dos o tres solicitudes HTTP. Dos claves distintas para una misma acta dejaron una solicitud y un 409 por duplicado. Tres actas disputaron dos cupos y dejaron dos reservas y un 409 por límite. Dos pagos simultáneos con la misma clave acreditaron un único pago. Ambos 409 se comprobaron por su respuesta funcional y se concilian con los conteos SQL. [Lotes HTTP en k6](https://grafana.com/docs/k6/latest/javascript-api/k6-http/batch/)

| SQL posterior | Lectura | Estrés | Concurrencia |
| --- | ---: | ---: | ---: |
| Solicitudes y cupos | 0 / 0 | 0 / 0 | 3 / 3 |
| Órdenes, cobros, avisos de pago | 0 / 0 / 0 | 0 / 0 / 0 | 1 / 1 / 1 |
| Reservas pendientes de 15 min sin efecto financiero | 0 | 0 | 2 |
| Pagadas con una copia, S/ 13.40 PEN y plazo de 48 h | 0 | 0 | 1 |
| Titulares por encima del límite o duplicados activos | 0 | 0 | 0 |

- HTTP 200 tras el estrés y la concurrencia, con ambos historiales, las 102 cuentas, las 102 actas y las raíces privadas conservadas. La baja tasa HTTP es la observada con las pausas de usuario, la mezcla de lectura y los límites de consulta desde una sola IP. Es una medición local de la carga definida.
- k6 finalizó el tramo de cero VU antes del minuto configurado. Se completó la observación con el mismo catálogo de estrés tras reiniciar el portal local. `recuperacion-observada.csv` registra 12 respuestas HTTP 200 en 62.5 s y la comprobación SQL conservó cero escrituras de negocio. El lanzador ahora cronometra ese minuto por separado, con los umbrales de carga vigentes.
- Evidencia original y derivada bajo `%TEMP%\MiPartida-Rendimiento`. Subcarpetas `2fbdc2fa571d48068d3bcda9dfede6ce` para lectura, `f8027d46347f417ab8dc52240703712d` para estrés y `1140cadd73b04f3eaf68bedd8137b172` para concurrencia. Cada una conserva `metricas.json`, `muestras.ndjson`, la salida de k6, `recursos.csv`, `antes.json`, `despues.json` y el resumen derivado.

**Cierre de 5.2.** La carga nominal cumplió ambos umbrales. Se completaron el estrés hasta 100 VU, las carreras de negocio y la comprobación posterior. OpenSpec estricto, validador documental y `git diff --check` aprobados. Demo, Ronda2 e Integral se preservaron. La fase 6 continúa pendiente.

## Evidencia de 6.1 · Accesibilidad y compatibilidad del 05/12/2026

| Trazabilidad | Evidencia | Resultado y alcance |
| --- | --- | --- |
| F02 y F08 · Portada, contraste y reflujo | Automatizada. 24 análisis previos con axe-core 4.11.1 en la portada y sus resultados, 12 por navegador, con 0 infracciones. Se recuperaron los JSON originales y se revisaron por separado los degradados que axe dejó indeterminados. | Se midieron colores CSS calculados y se compusieron las capas transparentes sobre su fondo real. El menor contraste del texto evaluado fue 4.59:1. La acción de consulta obtuvo 7.58:1 en claro y 5.74:1 en oscuro. El foco del DNI obtuvo 5.22:1 y 7.92:1 respectivamente. [Criterio de contraste de texto](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html) · [Contraste no textual](https://www.w3.org/WAI/WCAG22/Understanding/non-text-contrast.html) |
| F01, F02 y F06 · Compatibilidad responsive | Automatizada. Edge 158.0.4370.45 y Chrome 158.0.8127.108 en una fixture MVC en memoria y loopback. | Portada, registro, búsqueda autenticada e inicio municipal a 320, 375, 768, 1024 y 1440 px, en claro y oscuro. Se verificaron 80 combinaciones de reflujo sin desbordamiento horizontal. |
| F02 · Teclado, formularios y errores | Automatizada. Eventos de teclado, DOM, árbol de accesibilidad y regresión HTTP. | El enlace de salto llevó al contenido. El orden de la portada pasó por tipo, DNI y acción de búsqueda con foco visible. En ambos navegadores se reprodujo el error de año visible sin asociación al campo. Se agregó el estado inválido y la descripción específica al tipo, DNI y año en la búsqueda protegida. Después del ajuste, el campo año expuso su nombre, estado y error en el árbol accesible. El DNI válido se conservó y la lógica de validación, autorización y privacidad permaneció vigente. |
| F06 · Menús, alertas y pendientes | Automatizada. Menús reales de visitante y operador, con cuenta y asignación ficticias. | Se comprobó la apertura por teclado, el primer enlace del menú público, el cierre del menú municipal con Escape y el aviso accesible de la bandeja. El contador mostró el número dentro del círculo con 11.26:1 en claro y 12.43:1 en oscuro. La novedad mantuvo el énfasis dorado y el número visible con movimiento reducido, sin añadir una etiqueta visual de novedad. |
| F01 y F08 · Movimiento, asistente y estados | Automatizada. Estilos calculados, teclado, árbol accesible y nuevos análisis de axe-core. | El recuadro dorado de contraseña mantuvo su animación breve y se volvió estático con movimiento reducido. Su contraste mínimo fue 9.47:1 en claro y 7.85:1 en oscuro. El asistente expuso su etiqueta, llevó el foco al campo, permitió consultar por teclado, publicó la respuesta en una región de estado y devolvió el foco al activador con Escape. Se comprobaron la pausa de la animación del borde y su desactivación con la preferencia del sistema. |
| F02 y F05 · Carga progresiva y visor | Evidencia automatizada reutilizada de las fases visuales y de las regresiones del candidato. | Los recorridos previos cubren «Cargar más», el desplazamiento, filtros y visor privado autorizado. [Evidencia archivada de interfaz](../2026-12-04-v2-interfaz-visual/tasks.md) |
| F05 y F08 · Narrador y QR | Manual, reportada por el usuario durante los recorridos de Integral. | El usuario confirmó el funcionamiento interactivo de Narrador de Windows y la lectura del QR con un dispositivo físico. El reporte manual no especifica una matriz por navegador, tema o ancho. El árbol de accesibilidad y axe-core se registran por separado como evidencia automatizada. |

- La ejecución dirigida posterior al ajuste añadió 16 análisis axe-core en asistente abierto, registro, validación de año y menú municipal, con 0 infracciones. Se realizaron 64 mediciones de texto y controles calculadas sobre los fondos efectivos. La evidencia cubre los escenarios definidos de esta revisión y no acredita conformidad WCAG 2.2 AA completa.
- Resultados nuevos de navegador en `%TEMP%\MiPartida-Fase6-b53e141def12467c95d0f69f1c77b9e3\fase6-Edge.json` y `fase6-Chrome.json`. Se conservaron el diagnóstico previo en `%TEMP%\MiPartida-Fase6-d8aabb2e1a604e4b8ffb59800329a87f` y los 24 análisis originales en `%TEMP%\MiPartida-Fase3-Consulta`.
- Las tres regresiones HTTP del ajuste aprobaron con 0 fallos y 0 omisiones. TRX en `%TEMP%\MiPartida-Fase6-Regresiones\fase6-regresiones.trx`. Compilación con 0 errores y advertencias. OpenSpec estricto, validador documental y `git diff --check` aprobados.
- Quedan pendientes la impresión física dúplex, el escáner documental y la ejecución de la suite completa sobre el candidato con el ajuste de accesibilidad, prevista en 7.1. Se preservaron Demo, Ronda2, Integral y los resultados de rendimiento.

## Evidencia de fase 7

- El candidato final compiló con 0 errores y 0 advertencias. Con las condiciones de LocalDB, perfil registral inicial y Mailpit habilitadas, los 138 casos únicos descubiertos coincidieron por nombre con los 138 registros únicos del TRX. Resultado de 138 aprobadas, 0 fallidas, 0 omitidas y 312,74 s. Las tres integraciones SMTP pasaron en Mailpit aislado. El TRX, el inventario, la conciliación y las huellas de los ensamblados se conservan en `%TEMP%\MiPartida-Fase7-20261205-003450`.
- La fase 7 no necesitó cambios de código. Se consolidaron la trazabilidad de HAL-001 a HAL-016 y las evidencias funcionales, de seguridad, de k6 y de accesibilidad. La suite final cubre el candidato con el ajuste de accesibilidad de la fase 6. [Informe técnico y matriz final](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/informe.md)
- El dictamen de Apply dio por satisfechos los criterios locales de la fase 7. La revisión independiente de la cobertura de 6.1 se registra abajo. La impresión dúplex y el escáner documental quedan sin ejecutar y sujetos a la disponibilidad de equipo prevista en 3.2. Las mediciones corresponden al entorno local y queda pendiente validar el entorno Azure.

## Verify final

- Se cotejaron las huellas SHA-256 de los ensamblados y los nombres de los 138 casos del inventario y del TRX. Se conservaron los originales y copias portátiles fuera del directorio temporal. [Índice de evidencia](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/README.md)
- Las 12 tareas constan marcadas en Apply. Verify confirma la evidencia automatizada de 6.1 y el funcionamiento de Narrador comunicado por el usuario. Queda pendiente acreditar el alcance interactivo por navegador, tema y ancho previsto en el diseño antes de dar por verificado el cierre. Las pruebas físicas de 3.2 permanecen fuera del resultado por disponibilidad de equipo. [Dictamen](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/informe.md#10-dictamen-y-preparación-para-azure)

## Seguimiento manual de accesibilidad ACC-01 a ACC-03

**Evidencia manual comunicada por el usuario.** Chrome oscuro a 375 px en consulta pública, búsqueda autenticada y registro ciudadano. Chrome claro a 1024 px en navegación municipal con Narrador. Chrome oscuro a 768 px en catálogo registral y detalle del acta. Pregunta y respuesta visibles en el asistente y borde estático con movimiento reducido de Windows. En Edge el usuario confirmó el funcionamiento general de Narrador y observó también la superposición del asistente. El reporte no acredita las 20 combinaciones ni permite asignar navegador, tema o ancho a las observaciones que llegaron sin esos datos.

| Hallazgo | Corrección | Repetición manual con Narrador |
| --- | --- | --- |
| ACC-01 · Consulta pública | La respuesta del POST coloca el foco nativo en el encabezado positivo o negativo. | Desde el inicio, ejecutar una consulta ficticia con coincidencia y otra sin ella. El foco y el anuncio deben llegar a «Partida encontrada» o «Partida no encontrada». Al pulsar Tab, «Solicitar partida» debe ser alcanzable solo cuando se ofrece para una coincidencia elegible. |
| ACC-02 · Asistente superpuesto | Debajo de 1200 px el activador y el panel están en el flujo antes del pie. En escritorio amplio se conserva el activador flotante. | A 320 y 375 px, recorrer por teclado y mediante desplazamiento la portada, el registro y la búsqueda autenticada. Comprobar que campos, enlaces y botones sean visibles y operables. Abrir el asistente, enviar una pregunta y cerrar con Escape. Verificar anuncio, retorno de foco y borde estático con movimiento reducido. |
| ACC-03 · Búsqueda ciudadana | El resultado del POST coloca el foco en «Actas disponibles» o en el aviso sin coincidencias. La rama de error conserva el resumen y la asociación al campo. | Ejecutar una búsqueda con coincidencia, otra sin ella y otra con año vacío o inválido. Comprobar el encabezado anunciado en los dos primeros casos y el anuncio del error asociado al año en el último, con tipo y DNI válidos conservados. |

Repetir los tres hallazgos en Edge y Chrome, en claro y oscuro, a 320 y 375 px. Para el cierre de 6.1, documentar también las combinaciones restantes de 768, 1024 y 1440 px que sigan sin evidencia manual conforme al diseño. Registrar navegador y versión, lector, página, tema, ancho, acción, foco o anuncio observado y resultado. Las comprobaciones automatizadas no sustituyen ese registro. Verify y la suite completa del candidato corregido quedan pendientes hasta el cierre de la repetición manual.

**Evidencia automatizada posterior a la corrección.** Antes del cambio, ambas respuestas públicas y ambas autenticadas dejaban el foco en el cuerpo. El activador cubría controles en ocho combinaciones de 320 y 375 px por navegador en la portada y el registro, y en la portada a 1024 px. Después del cambio, Edge y Chrome enfocaron los cinco resultados comprobados en su encabezado y mantuvieron el error de año asociado al campo. Los 60 casos responsive de portada, registro y búsqueda autenticada, en ambos temas y los cinco anchos, terminaron sin desbordamiento ni solapes detectados. Los 124 análisis axe-core registraron cero infracciones. Se comprobó apertura y cierre por teclado, retorno de foco y movimiento reducido del asistente. [Resultados de navegador antes y después](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/accesibilidad/acc-01-a-03/)

Las cinco regresiones dirigidas de consulta, privacidad, antifalsificación, registro y perfiles del asistente aprobaron sin fallos ni omisiones. El TRX queda en `TestResults/v2-pruebas-integrales/regresiones/acc-01-a-03/regresiones-dirigidas.trx`, SHA-256 `E8BC687C7BD437A6AD5BEA585F90215E8C2A5415DD05BF651AE2E2BC4F566DA5`. La solución compiló con cero errores y advertencias. La restauración de la fixture de navegador registró NU1900 por falta de acceso al origen de auditoría de NuGet. Las pruebas usaron fixtures en memoria y perfiles de navegador desechables.

## Confirmación de accesibilidad y seguimiento de USAB-01

- El usuario confirmó con Narrador ACC-01, ACC-02 y ACC-03, el contador municipal y el anuncio de una tarea pendiente después de una solicitud pagada, el movimiento reducido y la navegación con teclado del visor privado. Esta confirmación no identifica las combinaciones manuales exactas. La matriz conserva tres combinaciones parciales identificables de la ronda anterior y 17 sin datos suficientes para ubicar una comprobación manual. [Matriz manual](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/matriz-narrador.md)
- USAB-01 se reprodujo en una regresión HTTP con LocalDB desechable. Las opciones mostraban el identificador interno. El selector ahora expone nombre completo y usuario institucional, con el usuario como alternativa cuando falte el nombre. El valor interno y la ruta de escritura, autorización, antifalsificación, validación y auditoría permanecen vigentes. Las siete regresiones dirigidas aprobaron. Edge y Chrome verificaron por separado el nombre accesible, las opciones y la selección por teclado, con ocho análisis axe-core adicionales sin infracciones. El anuncio de las nuevas opciones por Narrador queda pendiente de comprobación interactiva. [Evidencia del selector](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/candidato-usab-01/)
- La restauración con auditoría de dependencias directas y transitivas obtuvo por HTTPS el índice, la base y la actualización oficiales de NuGet. Terminó sin advertencias, incluida NU1900. [Resultado de la auditoría](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/candidato-usab-01/nuget-auditoria.txt)
- La suite del candidato posterior a USAB-01 terminó con 139 casos descubiertos y aprobados, incluidos los tres SMTP, con 0 fallos, 0 omisiones y 0 diferencias entre inventario y TRX. Duración de 284,75 s con LocalDB desechable y Mailpit temporal. Se conserva la corrida anterior de 138 casos. Verify técnico favorable, con cierre pendiente por la cobertura interactiva de 6.1 y el anuncio del selector con Narrador. [Informe final](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/informe.md) · [TRX y conciliación](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/candidato-usab-01/)

## Confirmación manual de Narrador y hallazgos USAB-02 y USAB-03

- El usuario confirmó las 20 combinaciones manuales realizadas el 05/12/2026 con Narrador en Edge y Chrome, ambos temas y los cinco anchos acordados. También confirmó USAB-01. Las versiones de los navegadores y Windows no se registraron. [Matriz de Narrador](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/matriz-narrador.md)
- USAB-02. La bitácora mostraba el seudónimo del actor como único dato visible. Ahora presenta la etiqueta municipal y conserva el seudónimo en la referencia técnica. «Sistema» y «Anónimo» distinguen sus eventos. Una etiqueta neutral cubre las identidades reservadas o cuentas no disponibles. El filtro exacto acepta nombre, usuario o identificador de cuentas municipales, además de la referencia de auditoría. Se aplica antes de la paginación y no consulta perfiles ciudadanos ni modifica eventos históricos.
- USAB-03. Supervisión mostraba el seudónimo del responsable tanto en las tarjetas como en la tabla. Las dos vistas usan ahora la misma etiqueta municipal, resuelta en una sola consulta por lote. El agrupamiento de responsables sigue usando identificadores y se conservan los expedientes, permisos, asignaciones y plazos.
- Los dos defectos se reprodujeron en Edge y Chrome con los binarios del candidato de USAB-01 y la misma fixture en memoria. Aprobaron cinco regresiones dirigidas en LocalDB desechable, incluida la protección de la bitácora de solo inserción. Edge y Chrome comprobaron el nombre y la ayuda del filtro Actor, los encabezados semánticos y las etiquetas institucionales. Aprobaron 40 combinaciones responsive en ambas páginas, ambos temas y los cinco anchos, con 40 análisis axe-core y cero infracciones. [Evidencia del candidato](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/candidato-usab-02-03/)
- Se consultó de nuevo la fuente de vulnerabilidades de NuGet con una caché aislada y auditoría directa y transitiva. El índice y los dos archivos de avisos respondieron correctamente. La restauración y la compilación terminaron sin advertencias, incluida NU1900. [Evidencia de NuGet](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/candidato-usab-02-03/nuget-auditoria.txt)
- La suite completa del candidato final aprobó los 140 casos descubiertos en 275,24 s, con LocalDB desechable y los tres casos SMTP en Mailpit temporal. No hubo fallos, omisiones ni diferencias con el TRX. OpenSpec estricto, el validador documental y `git diff --check` aprobaron. Verify local aprobado con las 12 tareas verificadas. La impresión dúplex y el escáner documental quedan como pruebas físicas no ejecutadas. [Informe](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/informe.md) · [TRX y conciliación](../../../../preparacion-openspec/v2-pruebas-integrales-verificacion/evidencias/candidato-usab-02-03/)
