# Verificación final de v2-identidad-correo

La [verificación de las correcciones](#verificación-de-las-correcciones) actualiza el dictamen. Se conserva la revisión inicial como antecedente.

Revisión del 2 de diciembre de 2026 en `desarrollo-v2`, con `fd36101` como base del árbol de trabajo. Alcance contrastado con la [propuesta](../../openspec/changes/v2-identidad-correo/proposal.md), el [diseño](../../openspec/changes/v2-identidad-correo/design.md), las [tareas](../../openspec/changes/v2-identidad-correo/tasks.md), los [cuatro deltas](../../openspec/changes/v2-identidad-correo/specs), las [decisiones V2](../04-decisiones-aprobadas.md) y las bases consolidadas de [MVC](../../openspec/specs/registro-civil-mvc-flows/spec.md), [persistencia](../../openspec/specs/registro-civil-persistence/spec.md) e [integraciones](../../openspec/specs/integration-options/spec.md).

**Recomendación.** Mantener el cambio abierto. La integración documental conserva los escenarios vigentes. La conformidad funcional queda pendiente de implementar y probar el límite ciudadano de inactividad de 60 minutos y de cerrar la evidencia de equivalencia pública y auditoría indicada abajo.

## Hallazgos

| Severidad | Hallazgo y evidencia |
| --- | --- |
| Bloqueante | Los **60 minutos de inactividad ciudadana** solicitados en esta verificación carecen de implementación, requisito delta y prueba. PD-05 los consignó como parámetro pendiente, y la aprobación posterior fijó 24 horas de confirmación, reenvío de 60 segundos y reapertura a los 15 minutos. En código, `IdentityRegistration` activa `SlidingExpiration` y valida el security stamp con intervalo cero, sin incorporar un límite ciudadano explícito de 60 minutos. Revocar una sesión por cambio de contraseña es una comprobación distinta. Incorporar el criterio al diseño y probar el límite con reloj controlado, renovación con actividad y rechazo después del plazo. [Composición de Identity](../../PartidasWeb/Services/IdentityRegistration.cs) |
| Advertencia | Recuperación y reenvío ofrecen contenido o redirección equivalentes. La rama elegible espera al SMTP, cuyo timeout es de 10 segundos. Las pruebas no acreditan equivalencia temporal. El objetivo de evitar enumeración exige verificar o mitigar esa diferencia antes del cierre. [Servicio de identidad](../../PartidasWeb/Services/CitizenIdentity.cs) · [Transporte](../../PartidasWeb/Services/IdentityMail.cs) |
| Advertencia | El código de auditoría y transporte registra acción o propósito, resultado y correlación, y el actor se minimiza. La suite comprueba un OTP ausente de las filas examinadas, tres correlaciones M06 y el fallo de auditoría en una denegación registral. Falta evidencia automatizada específica de que todos los secretos se excluyen tanto de registros de aplicación como de eventos de identidad y de que un fallo de escritura de M01/M06 conserva el resultado del flujo. El comportamiento de proxies y recolectores externos queda fuera de esta revisión. [Auditoría](../../PartidasWeb/Filters/AuditActionFilter.cs) · [Pruebas HTTP](../../PartidasWeb.Tests/SecurityWorkflowTests.cs) |
| Advertencia operativa | El acceso ciudadano busca primero por nombre de usuario y exige que el DNI coincida. Un ciudadano heredado con un nombre de usuario diferente, sin correo normalizado o sin credenciales utilizables requiere revisión autorizada. Los registros sin cotejo quedan sujetos al circuito de recotejo y confirmación. El simulador funciona en `Development` y solo con los DNI de la fixture. La aprobación de la migración requiere revisar los agregados del catálogo real. [Controlador](../../PartidasWeb/Controllers/CuentaController.cs) · [Consultas preparadas](preflight-identidad.sql) |

## Evidencia de las once tareas

Las once casillas registran evidencia. La cobertura de cada tarea y los límites de esa evidencia se detallan a continuación.

| Tarea | Evidencia efectiva |
| --- | --- |
| 1.1 | Prueba LocalDB previa sobre datos heredados ficticios, colisión antes del DDL, correo nulo permitido, índices de unicidad y dos historiales. El inventario real queda para una ejecución autorizada del diagnóstico. |
| 1.2 | MVC verifica alta válida, DNI desconocido, fecha incorrecta, contraseña débil y parámetro de rol institucional ignorado. La prueba relacional acredita la carrera de alta por DNI con un único usuario y rol, y la colisión de correo normalizado mediante inserciones en el modelo SQL. El código guarda usuario, cotejo y rol en una transacción en el proveedor relacional. |
| 2.1 | HTTP 200 de arranque con correo habilitado y OCR, SAT y firma oficial inactivos, más validación de opciones. La prueba previa con Mailpit real capturó los tres mensajes de identidad y verificó sus correlaciones. Azure mantiene pendiente la selección del proveedor. |
| 2.2 | HTTP verifica confirmación válida en navegador distinto, enlace manipulado, caducado, sustituido, de propósito distinto o reutilizado, y respuestas genéricas. LocalDB acredita consumo concurrente único y persistencia del intervalo de reenvío. La equivalencia temporal queda pendiente. |
| 3.1 | Identity en memoria y HTTP verifican que la contraseña sola no emite la cookie, que el correo pendiente impide OTP y que una ruta protegida rechaza el contexto temporal y la cookie heredada. Código y prueba HTTP acreditan retorno local y separación de perfiles. El límite de inactividad de esta revisión es independiente. |
| 3.2 | HTTP con reloj controlado verifica OTP de seis dígitos, cinco minutos, hasta cinco intentos, sustitución, reenvío tras 60 segundos y reapertura tras 15 minutos con credenciales válidas. LocalDB prueba contador y bloqueo observables desde otra instancia. |
| 3.3 | LocalDB prueba inicio paralelo, consumo paralelo y carrera entre consumo y reenvío mediante `Revision`. HTTP verifica que el consumo válido abre sesión y que las guardas de propiedad y facultades siguen activas. |
| 4.1 | HTTP prueba respuesta genérica, contraseña débil, expiración a 30 minutos, reutilización y revocación en la solicitud protegida siguiente. LocalDB prueba cambio concurrente único y persistencia del intervalo de reenvío. |
| 4.2 | Evidencia parcial. La inspección establece minimización y correlación. Las pruebas cubren resultados, correlación M06 y fallo de auditoría en la regresión registral. Ampliar evidencia específica de secretos y fallos de escritura en M01/M06. |
| 4.3 | El transporte simulado devolvió fallo o entrega incierta en los tres flujos. Las pruebas muestran que la cuenta sigue sin confirmar, el OTP no concede sesión y la contraseña y sesión anteriores siguen válidas tras el fallo de envío de recuperación. El reintento respeta sus controles. |
| 5.1 | La matriz CP-01/11/12/13/18/19/34 cuenta con las 28 pruebas seleccionadas del pase anterior. Se repitieron 18 en esta revisión. La conclusión de conformidad queda condicionada por los hallazgos de inactividad, equivalencia pública y auditoría. |

La regresión HTTP cubrió acceso directo, propiedad, asignación comprobable, concesión explícita de mantenimiento, separación institucional, antifalsificación, versión obsoleta, escrituras restringidas, consulta pública minimizada y auditoría. `RegistroCivilController` y `MesaPartesController` coinciden con la base revisada. `PortalAccess` exige ahora el perfil de sesión adecuado y mantiene la consulta de facultades y propiedad. El cotejo simulado no concede el vínculo de expedientes históricos.

## Pruebas y validaciones

**Esta revisión.** Compilación de la solución con 0 errores y 0 advertencias. Pasaron 18 pruebas sin SQL ni Mailpit real, la validación estricta del cambio y de las 3 capacidades base, el validador documental de 35 documentos y `git diff --check`. La validación de todos los cambios activos dio 10 aprobados y 1 fallo histórico. No se ejecutaron las consultas preparadas ni las pruebas de migración o entrega efectiva en este pase.

**Inventario de las 19 aprobadas en el pase de implementación.** Las primeras cuatro categorías de la lista suman las 18 repetidas. La quinta usa entrega SMTP efectiva en Mailpit.

1. **Lógica unitaria, 3** · `DevelopmentOptions_AreAcceptedWithExternalSecrets`, `ProductionOptions_RejectMissingSecret` y `DisabledProvidersAcceptMissingValuesButEnabledMailRequiresAnAuthorizedProfile`.
2. **Superficie estática de vistas, 5** · `LayoutAndCitizenViewsExposeRequiredNavigation`, `OperatorAndCitizenViewDirectoriesAreComplete`, `CompleteViewsExposeRequiredResponsiveComponents`, `RegistrationCrudViewsExistAndProtectForms` y `AccountViewsAndIdentityMigrationExposeSecureEntryPoints`. Inspeccionan archivos, sin peticiones HTTP.
3. **Integración Identity en memoria, 1** · `PasswordCheckAcceptsOnlyValidCredentialsAndDoesNotIssueTheApplicationCookie`.
4. **HTTP con persistencia en memoria y correo simulado, 9** · `CatalogRequiresLivePermissionAndRejectsStaleOrUnprotectedWrites`, `CitizenOwnershipAndWorkerAssignmentAreEnforcedWithoutLegacyWrites`, `PublicResponseIsNeutralAndAuditRecordsActualOutcomes`, `FailedAuditPreservesDenialAndEmitsCorrelatedDiagnostic`, `CitizenRegistrationRequiresMatchingFixtureAndConfirmationBeforeOtp`, `OtpRequiresAValidPostPreservesLocalReturnAndAllowsOnlyOneConsumption`, `OtpExpiryRotationAndUncertainDeliveryPreserveAttemptBudget`, `PasswordRecoveryUsesGenericResponseAndRevokesCookieOnNextProtectedRequest` y `ConfirmationFailureAndResendKeepGenericResponseAndRotateTheLink`.
5. **HTTP y SMTP con Mailpit real, 1** · `MailpitCapturesConfirmationOtpAndRecoveryFromTheHttpWorkflow`. Usa Mailpit 1.34.1 en loopback y comprueba confirmación, acceso, recuperación y correlación. La persistencia de esa prueba es en memoria.

**Inventario de las 9 relacionales previamente aprobadas.** Usaron catálogos LocalDB desechables.

1. `IdentityMigrationPreservesHistoryAndSerializesRegistrationOtpAndRecovery`.
2. `RegistryIndexArbitratesConcurrentInsertsWithoutPartialWrites`.
3. `AddActa_NormalizesFieldsAndStoresAudit`.
4. `AddActa_RejectsExactDuplicate`.
5. `AddActa_ReturnsPotentialMatchWarning`.
6. `TransitionExpediente_RejectsInvalidTransition`.
7. `TransitionExpediente_RejectsStaleRowVersion`.
8. `Payment_IsIdempotent`.
9. `Payment_RejectsMissingExpedienteAndAuditsFailure`.

## Migración y compatibilidad

Hay una migración nueva, **`20261202060821_CitizenIdentityV2`**, sobre `20261102030253_IdentityInitial`. La migración, su diseñador y el snapshot pertenecen a `IdentityDbContext`. En ejecución, ambos contextos resuelven la misma `ConnectionStrings:DefaultConnection`. La fábrica de diseño de Auditoría puede resolver su propio destino mediante `AUDITORIADB_MIGRATION_CONNECTION`, por lo que hay que confirmar el catálogo y el contexto al configurar herramientas. `AuditoriaDbContext`, su snapshot y sus migraciones coinciden con `HEAD`. La prueba anterior comprobó la separación de `dbo.__IdentityMigrationsHistory` y `__EFMigrationsHistory` en un mismo catálogo. [Migración y snapshot](../../PartidasWeb/Data/IdentityMigrations) · [Composición](../../PartidasWeb/Program.cs) · [Fábrica de Auditoría](../../PartidasWeb/Data/AuditoriaDbContext.cs)

| Elemento | Cambio y restricciones |
| --- | --- |
| `AspNetUsers`, entidad `ApplicationUser` | Añade `ReniecCheckedAt datetimeoffset NULL`. Conserva la estructura de DNI, correo, contraseñas, roles y claims. Recrea `EmailIndex` como único sobre `NormalizedEmail` con filtro `IS NOT NULL`. Conserva `IX_AspNetUsers_Dni`, único y filtrado. |
| `IdentityChallenges`, entidad `IdentityChallenge` | `UserId nvarchar(450)`, `Purpose int`, `FlowId uniqueidentifier`, `Revision uniqueidentifier`, `SecurityStamp nvarchar(256)`, `NormalizedEmail nvarchar(256)`, `ProtectedCode nvarchar(max) NULL`, `ExpiresAt datetimeoffset`, `SentAt datetimeoffset`, `AttemptsRemaining int`, `BlockedUntil datetimeoffset NULL` y `Consumed bit`. El resto de columnas son obligatorias. |
| Restricciones del desafío | PK compuesta `(UserId, Purpose)`, FK a `AspNetUsers.Id` con borrado en cascada, e índice único `IX_IdentityChallenges_FlowId`. EF usa `Revision` como token de concurrencia de aplicación, sin columna SQL `rowversion`. |
| Historial | Inserta el identificador nuevo en `dbo.__IdentityMigrationsHistory`. La reversión elimina la tabla y la marca de cotejo, y restaura el índice anterior de correo no único. Revierte esquema, pero pierde los estados de desafío y el cotejo registrado después de migrar. |

El SQL generado sin conexión por EF Core 9 expresa la transición exacta entre las dos migraciones de Identity. Es un script no idempotente para revisión. El primer chequeo aborta con error 51000 si hay más de un correo normalizado no nulo con el mismo valor según la intercalación de la tabla. Los DNI duplicados indican que debe verificarse el índice existente o la integridad del esquema. Los correos nulos pueden permanecer en la base; una cuenta ciudadana que carece de datos utilizables necesita un procedimiento autorizado antes de poder completar la autenticación. No se infiere titularidad por DNI ni se fusionan cuentas. [SQL generado](CitizenIdentityV2.sql) · [Preflight de solo lectura](preflight-identidad.sql)

**Respaldo y recuperación propuestos.**

1. Confirmar el destino en SSMS y en la configuración efectiva, los dos historiales esperados y el índice de DNI. Con autorización, ejecutar el diagnóstico con una cuenta de solo lectura. Resolver colisiones y discrepancias por un procedimiento autorizado antes de aprobar el DDL.
2. Antes de aplicar cualquier cambio, detener escrituras durante la ventana acordada y hacer un respaldo completo verificable del catálogo compartido. Conservar aparte y de forma segura la configuración y el anillo de Data Protection relevante. Comprobar la restauración del respaldo en una base distinta y controlar sus accesos.
3. Ensayar en la copia autorizada. Registrar resultado, tiempo, versión y ambos historiales. La ejecución aprobada del SQL debe detenerse si aparece un error. Si queda una transacción abierta tras un fallo, revertirla y comprobar historial, estado de columnas e índices antes de reintentar.
4. Si ya se confirmó el cambio y se requiere revertir, detener escrituras y usar el respaldo verificado según el punto de recuperación acordado. Revisar el impacto sobre las operaciones posteriores al respaldo en la base compartida. Arrancar la versión compatible de la aplicación y validar ambos historiales antes de volver a abrir el acceso. [Restaurar en un catálogo distinto](https://learn.microsoft.com/en-us/sql/relational-databases/backup-restore/restore-a-database-to-a-new-location-sql-server)

## Simulación de archivado

Se simularon en memoria los reemplazos por nombre exacto de requisito y las altas de capacidades. El recuento comprueba pérdidas y duplicaciones de escenarios en la estructura prevista. La simulación conserva el «Purpose» de cada base, incorpora el de las capacidades nuevas y no escribe archivos OpenSpec.

| Capacidad | Actualmente | Simulación | Efecto semántico |
| --- | --- | --- | --- |
| `citizen-identity` | Nueva | 6 requisitos, 24 escenarios | Alta, confirmación, OTP, recuperación y auditoría. Falta el criterio de inactividad de esta revisión. |
| `transactional-email` | Nueva | 1 requisito, 4 escenarios | Separa transporte de las decisiones de identidad. Captura local comprobada, proveedor Azure condicionado. |
| `registro-civil-mvc-flows` | 6 requisitos, 29 escenarios | 6 requisitos, 30 escenarios | Conserva los 29 escenarios, acota la entrada ciudadana a DNI y suma denegación por sesión incompleta o revocada. Preserva propiedad, permisos de catálogo, antifalsificación, separación institucional y consulta pública minimizada. |
| `integration-options` | 3 requisitos, 7 escenarios | 3 requisitos, 9 escenarios | Conserva los siete escenarios. Acota validación y manejo de secretos a proveedores habilitados, mantiene correlación e idempotencia y conserva OCR, SAT y firma oficial como opciones condicionadas al alcance V2. Agrega independencia de integraciones deshabilitadas y selección de correo. |
| `registro-civil-persistence` | 5 requisitos, 14 escenarios | 5 requisitos, 14 escenarios | Queda fuera de este delta. |

Entre los diez cambios históricos activos, `generar-vistas-razor-registro-civil` es el único que falla en validación estricta. Sus cuatro bloques `MODIFIED` omiten nueve escenarios base en conjunto. Su redacción retoma Flatly obligatorio y CRUD ciudadano. Su revisión OCR y sus referencias a firma deben mantenerse separadas de la evidencia de emisión y de la firma simulada aprobada por PD-07. `implementar-persistencia-ef-core-registro-civil` pasa validación de estructura, pero sus altas con nombres distintos se solapan con requisitos consolidados de persistencia, duplicidad, pagos y auditoría. La consolidación eventual de ese cambio requiere reconciliación semántica por separado. Los ocho cambios restantes pasan la validación; se mantienen como antecedentes con su propio alcance. [Conflicto de vistas](../../openspec/changes/generar-vistas-razor-registro-civil/specs/registro-civil-mvc-flows/spec.md) · [Persistencia histórica](../../openspec/changes/implementar-persistencia-ef-core-registro-civil/specs/registro-civil-persistence/spec.md)

Los únicos archivos nuevos de este pase son el informe, la [guía de Windows](guia-local-windows.md) y los dos scripts SQL de revisión enlazados arriba. El cambio sigue activo en OpenSpec.

## Verificación de las correcciones

Se retomó `v2-identidad-correo` en `desarrollo-v2`. El árbol de trabajo ya contenía la implementación de inactividad, la cola de correo público, la instrumentación M01/M06, las pruebas, la migración adicional y sus instrucciones locales. OpenSpec tenía 11 tareas completas y 4 pendientes de verificar. Tras la interrupción se revisó el código y el diff, se simuló la consolidación de los cuatro deltas, se repitieron las verificaciones y se reforzaron las aserciones de correlación M01/M06 y de ausencia de cabeceras `Set-Cookie` en las respuestas públicas.

### Inactividad y persistencia

El ticket ciudadano de Identity referencia una sesión SQL por un identificador opaco. `CitizenSessions` guarda la última actividad UTC y el identificador interno del usuario. Cookie y `SecurityStamp` conservan su función. A los 60 minutos el servidor rechaza la sesión y se requiere DNI, contraseña y OTP. Una navegación MVC ciudadana autorizada, con resultado exitoso y señal de activación del navegador, actualiza la sesión a la que pertenece. Consultas públicas, archivos estáticos, comprobaciones sin activación y peticiones rechazadas quedan fuera de la renovación. Las señales `Sec-Fetch-Mode` y `Sec-Fetch-User` distinguen navegaciones interactivas en navegadores compatibles y no acreditan presencia humana por sí solas.

La actualización y la eliminación por expiración compiten usando la marca de actividad como token de concurrencia de EF. Una solicitud autorizada antes del límite puede terminar, pero su renovación posterior vuelve a comprobar la vigencia. El control conserva el estado tras reiniciar el host si sigue accesible SQL y el navegador conserva un ticket que el host puede descifrar. Las sesiones institucionales siguen su política previa.

La única migración adicional recuperada es `20261202065446_CitizenSessionInactivity`, después de `20261202060821_CitizenIdentityV2`. Crea `CitizenSessions` con PK `Id`, FK `UserId` e índice `IX_CitizenSessions_UserId`. Agrega una entrada al historial de Identity en la misma base física que auditoría. Se verificó en LocalDB desechable, con los historiales separados, sin cambios en las migraciones anteriores, el esquema de auditoría ni la base de desarrollo. El diagnóstico identifica la tabla y la columna de actividad sin leer datos de sesiones. Las filas cuya cookie nunca se vuelve a presentar pueden permanecer en SQL. Una política general de depuración queda fuera de este cambio. [DDL adicional](CitizenSessionInactivity.sql) · [DDL anterior](CitizenIdentityV2.sql) · [Diagnóstico de solo lectura](preflight-identidad.sql)

### Respuesta pública y auditoría

La solicitud válida de recuperación o reenvío termina en HTTP sin buscar la cuenta ni esperar al proveedor. El trabajador local consulta elegibilidad y límites después de recibir el trabajo en un canal acotado de 64 entradas en memoria. Conserva el destinatario y los metadatos hasta procesarlos y genera el enlace después de comprobar elegibilidad. Los trabajos vencidos a los dos minutos o perdidos por saturación o reinicio pueden requerir una nueva solicitud. Los intervalos de reenvío y el consumo de enlaces siguen en SQL.

Se compararon dos rutas, tres resultados del proveedor por ruta y cuatro solicitudes por resultado. En cada pase las 24 solicitudes terminaron antes de liberar SMTP, incluyendo cuentas elegibles, inexistentes, con estado de confirmación incompatible y repetidas durante el intervalo de reenvío. Se comprobaron código HTTP, contenido, redirección, cabeceras pertinentes y la correlación de solicitudes procesadas. El pase completo observó 3–11 ms en recuperación y 2–6 ms en reenvío. La repetición enfocada con aserciones reforzadas observó 4–41 ms y 2–6 ms, respectivamente. Son mediciones en loopback. La cola separa la espera de SMTP de la respuesta, pero los recursos compartidos y la carga pueden seguir afectando los tiempos.

La auditoría distingue las decisiones de alta, confirmación, OTP, bloqueo, expiración, recuperación y revocación. M06 conserva la correlación con M01 para aceptación, rechazo y entrega incierta. Los marcadores ficticios de contraseña, OTP, tokens, enlaces, credenciales SMTP y datos personales se buscaron en la auditoría y los diagnósticos capturados. Los fallos inyectados de escritura M01 y M06 conservaron el resultado de seguridad. La prueba de correo efectivo volvió a capturar confirmación, OTP y recuperación con Mailpit temporal en `127.0.0.1`. Los proxies y recolectores externos quedan fuera de la evidencia.

### Resultados de las pruebas

| Grupo | Resultado y evidencia |
| --- | --- |
| Compilación | `PartidasWeb.sln`, 0 errores y 0 advertencias. |
| Aplicación y correo | 25 pruebas aprobadas. Incluye las 19 del pase anterior y seis casos nuevos de regresión. |
| Inactividad | `CitizenIdleBoundaryIgnoresAutomaticDeniedPublicAndStaticRequestsAndRequiresNewOtp`, `InteractiveCitizenActivityRenewsOnlyTheCurrentSession` y `CitizenCookieKeepsItsIdleDeadlineAcrossHostRestarts`. |
| Equivalencia | Dos casos de `PublicMailResponsesFinishWhileSmtpIsHeldAndAreEquivalent`, con aceptación, rechazo y entrega incierta en cada caso. |
| Auditoría | `IdentityAndMailAuditsCaptureDecisionsAndKeepSecretsOutEvenWhenAuditStorageFails`, más la correlación comprobada en las pruebas de equivalencia y de Mailpit. |
| Relacional | 9 pruebas aprobadas en LocalDB desechable. `IdentityMigrationPreservesHistoryAndSerializesRegistrationOtpAndRecovery` aplica las migraciones de identidad al catálogo nuevo y comprueba que una renovación concurrente no revive la sesión eliminada por expiración desde el segundo host de servicios. También pasan las ocho regresiones relacionales del inventario anterior. |
| Validaciones | OpenSpec estricto aprobó el cambio y las tres capacidades base. El validador documental aprobó los 35 documentos. `git diff --check` aprobó. La validación global mantuvo un fallo histórico en `generar-vistas-razor-registro-civil`. |

### OpenSpec y archivos

La propuesta, el diseño y las tareas registran el límite aprobado, el procesamiento del correo fuera del HTTP y la cobertura de auditoría. Se actualizaron los deltas `citizen-identity`, `transactional-email` y `registro-civil-mvc-flows`. El delta `integration-options` mantiene el alcance de la ronda anterior. La simulación en memoria verificó ausencia de requisitos duplicados y de escenarios base perdidos. La evidencia cierra las cuatro tareas de corrección y eleva el seguimiento a 15 de 15.

| Capacidad | Requisitos | Escenarios |
| --- | ---: | ---: |
| `citizen-identity` | 7 | 29 |
| `transactional-email` | 1 | 6 |
| `registro-civil-mvc-flows` | 6 | 30 |
| `integration-options` | 3 | 9 |
| `registro-civil-persistence`, base sin delta | 5 | 14 |

Los archivos de la corrección recuperada se agrupan en `CuentaController.cs`, `Program.cs`, `IdentityData.cs`, `IdentityRegistration.cs`, `CitizenSessionStore.cs`, `CitizenSessionActivityFilter.cs`, `CitizenIdentity.cs`, `IdentityMail.cs`, `PublicIdentityMailQueue.cs` y `AuditActionFilter.cs`, más el nuevo par de migración y el snapshot de Identity. Las pruebas se concentran en `SecurityWorkflowTests.cs` e `IdentityLocalDbTests.cs`. La preparación incluye la [guía local](guia-local-windows.md), el SQL generado, el diagnóstico y este informe.

**Dictamen de verificación.** Las correcciones cuentan con evidencia para un archivado exclusivo cuando se autorice. La prueba temporal acredita que SMTP queda fuera del tiempo de respuesta, con los límites de medición indicados. El conflicto histórico de vistas Razor permanece separado.

## Archivado y pendientes operativos

El 2 de diciembre de 2026 se archivó exclusivamente `v2-identidad-correo` en `desarrollo-v2` con sus 15 tareas completas. Los cuatro deltas se incorporaron a las especificaciones base. [Cambio archivado](../../openspec/changes/archive/2026-12-02-v2-identidad-correo)

La validación estricta aprobó las cinco especificaciones base. El único fallo global sigue en el cambio histórico `generar-vistas-razor-registro-civil`. Su delta omite ahora también «Sesión ciudadana incompleta o revocada», incorporado a la base en este archivado.

- **Correo en Azure.** Seleccionar y autorizar el proveedor antes de habilitarlo, y verificar el remitente, la entrega y el manejo de credenciales en ese entorno.
- **Usuarios heredados.** Revisar DNI y nombre de usuario, correos normalizados duplicados o incompletos y evidencia de cotejo antes de autorizar una migración sobre un catálogo existente. [Diagnóstico de solo lectura](preflight-identidad.sql)
- **Depuración de sesiones.** Definir una política de retención y eliminación para filas de `CitizenSessions` cuyas cookies ya no se presentan.
- **Cola de correo en memoria.** Tiene 64 plazas y un vencimiento de dos minutos por trabajo. Un reinicio descarta los trabajos pendientes y la saturación puede impedir su ingreso. La respuesta pública conserva su formato y puede ser necesario solicitar el correo de nuevo. Las mediciones locales acreditan que HTTP no espera a SMTP y dejan abierta la evaluación de latencia bajo carga compartida.
