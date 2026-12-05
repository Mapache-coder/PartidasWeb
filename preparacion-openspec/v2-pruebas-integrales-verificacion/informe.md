# Informe técnico de pruebas integrales de MiPartida Digital V2

Revisión del 5 de diciembre de 2026, hora de Lima. Cambio `v2-pruebas-integrales`, incremento 18 de 19, rama `desarrollo-v2`. El candidato es el árbol de trabajo sobre `89831a2` con las correcciones de las pruebas integrales y el ajuste de accesibilidad de la fase 6. [Propuesta](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/proposal.md) · [Diseño](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/design.md) · [Tareas y evidencias](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/tasks.md)

## 1. Objetivo y alcance

Verificar los recorridos de los seis perfiles, los controles de privacidad y seguridad, la integridad bajo concurrencia, la carga local y la accesibilidad del portal académico. El alcance mantiene el monolito modular MVC, los ocho módulos, una base física por entorno y los dos DbContext. RENIEC, SAT y firma permanecen simulados. La preparación para Azure se evalúa como una decisión posterior al resultado local.

## 2. Entorno, herramientas y metodología

| Componente | Entorno y alcance |
| --- | --- |
| Aplicación | `net9.0`, runtime ASP.NET Core 9.0.22 y EF Core 9.0.0. Compilación con SDK 10.0.404, con SDK 9.0.320 también instalado. Candidato servido por MVC en loopback para HTTP y navegador. |
| Datos | LocalDB 15.0.4382.1 en Windows. Catálogos y almacenamiento privado desechables para automatización. Los recorridos manuales comunicados corresponden a `MiPartidaDigitalV2_Integral`. Demo, Ronda2 e Integral se preservaron durante la regresión final. |
| Suite | xUnit y VSTest, con descubrimiento y ejecución sin filtros, bajo las mismas variables. Se habilitaron `PARTIDAS_RUN_LOCALDB_REQUEST_TEST`, `PARTIDAS_RUN_LOCALDB_IDENTITY_TEST`, `PARTIDAS_RUN_LOCALDB_REGISTRY_TEST` y `PARTIDAS_RUN_MAILPIT_TEST`. El perfil registral fue `initial`. |
| Correo | Mailpit 1.34.1 con SMTP y bandeja en 127.0.0.1, puertos desechables 19132 y 19832 en la regresión final. Destinos ficticios `@example.test` y retransmisión deshabilitada. |
| Rendimiento | k6 2.4.0. AMD Ryzen 5 4600H, 6 núcleos y 12 hilos, 15.42 GiB de RAM visibles. La fixture de rendimiento se recreó por perfil con 102 cuentas y 102 actas ficticias, una raíz privada y ambos historiales. Aplicación, LocalDB, Mailpit y k6 compartieron equipo. |
| Navegador | Edge 158.0.4370.45, Chrome 158.0.8127.108 y axe-core 4.11.1. Se usó el DOM, el árbol accesible y eventos de teclado en perfiles desechables. Narrador de Windows y lectura física de QR constan como reportes manuales del usuario. |

La matriz usa **M** para evidencia manual comunicada por el usuario, **A** para evidencia automatizada y **R** para evidencia reutilizada de una fase o incremento previo. Una comprobación puede tener varios tipos de evidencia. La documentación conserva las copias portátiles y el manifiesto de los originales. [Índice y reproducción](evidencias/README.md)

## 3. Matriz de requisitos y casos

Las referencias F01–F08 corresponden a la [matriz de trazabilidad del diseño](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/design.md#matriz-de-trazabilidad). Los casos nombrados son representativos. El archivo de descubrimiento y el TRX conservan el inventario de casos individuales.

| Fila | Capacidad vigente | Casos o evidencia representativa | Tipo |
| --- | --- | --- | --- |
| F01 | [Identidad ciudadana](../../openspec/specs/citizen-identity/spec.md) | Registro RENIEC ficticio, confirmación y OTP. `IdentityMigrationPreservesHistoryAndSerializesRegistrationOtpAndRecovery`, `FunctionalClosureSessionsExpireByProfileAndOnlyRenewOnVoluntaryAction` y `FunctionalClosureEmailConfirmationNeverLetsTwoAccountsClaimOneDestination`. | M, A |
| F01 y F06 | [Correo transaccional](../../openspec/specs/transactional-email/spec.md) | `MailpitCapturesConfirmationOtpAndRecoveryFromTheHttpWorkflow`, `FunctionalClosureMailpitReceivesNewLinkAndNoticeAtOldDestination` y `CommunicationsMailpitReceivesMinimalOperationalEmailAfterCommittedPayment`. | M, A |
| F02 | [Flujos MVC](../../openspec/specs/registro-civil-mvc-flows/spec.md) | `PublicDniShowsOnlyExistenceAndContinuesThroughAuthentication` y `AuthenticatedRegistrySearchUsesOnlyFormDataAndKeepsDniOutOfGeneratedUrls`. Validación de campo con etiqueta, estado y error asociado. | M, A |
| F02 | [Gestión del catálogo](../../openspec/specs/registry-catalog-management/spec.md) | `RegistryCatalogPagesInSqlWithIndependentFilters`, `RegistryImportValidatesBothFormatsAndRechecksConcurrentKeysInSql` y `RegistrySuspensionClosesOnlyProvenUnpaidAndPausesEmissionWithoutTouchingOriginal`. | M, A |
| F03 | [Solicitudes ciudadanas](../../openspec/specs/citizen-requests/spec.md) | `IncrementalMigrationAndConcurrentRequestsPreserveCatalogAndEnforceSqlLimits` y `ImprovedRequestsCancellationSerializesCashierAndExpiry`. Cupos y duplicidad en k6. | M, A, R |
| F03 | [Persistencia registral](../../openspec/specs/registro-civil-persistence/spec.md) | `CatalogNormalizesLegacyNumbersWithoutChangingTheirStoredText`, `RegistryIndexArbitratesConcurrentInsertsWithoutPartialWrites` y `TransitionExpediente_RejectsStaleRowVersion`. | A |
| F04 | [Pagos SAT simulados](../../openspec/specs/simulated-sat-payments/spec.md) | `SatConcurrentIssueChargeAndReplaysKeepOnePaymentAndDeadline`, `VirtualSatHttpRejectsFinancialFieldsBeforeAnyEffectsWithValidAntiforgery` y pago simultáneo por lotes. | M, A, R |
| F04 | [Devoluciones SAT simuladas](../../openspec/specs/simulated-sat-refunds/spec.md) | `RefundRequiresOwnershipDistinctStaffAndCompletesOnceUnderConcurrency`, `VirtualSatLateChargeOnClosedRequestCanBeRefundedWithoutReopening` y `RefundAndCertificationCannotBothWinTheSamePaidRequest`. | M, A |
| F05 | [Atención pagada](../../openspec/specs/paid-request-processing/spec.md) | `PaidRequestDispatchAndReassignmentSerializeAndPreservePriority` y `ImprovedRequestsCorrectionResolvesUnpublishedApprovalAndRequiresNewReviewedPdf`. Atención de acta física y subsanación verificadas por el usuario. | M, A |
| F05 | [Certificación y entrega](../../openspec/specs/simulated-certification-delivery/spec.md) | `CertificationPublishesOnceAndRestrictsAccessAndIntegrity`, `CertifiedMultipagePdfKeepsOrderSizesRotationAndContent` y `CertificateImprovementPreservesHistoricalPdfAndQrAcrossSchemaUpgrade`. | M, A |
| F06 | [Administración municipal](../../openspec/specs/municipal-administration/spec.md) | `AdministrationDisplaysScopedConfirmationsAcrossRedirects`, `AdministrationEnforcesScopedDelegationActivationAndImmediateRevocation`, `AdministrationFiltersAndProtectsAuditFromUpdatesAndDeletions`, `AdministrationReassignmentShowsInstitutionalNamesAndPreservesEligibleIds` y `AdministrationAuditResolvesOnlyMunicipalIdentitiesAndFiltersBeforePaging`. Confirmación manual de Narrador y USAB-01. Regresión automatizada de bitácora y supervisión. | M, A |
| F06 | [Notificaciones](../../openspec/specs/workflow-notifications/spec.md) | `CommunicationsRevalidatesDirectAccessReadAndCountAfterReassignmentAndRevocation`, `CommunicationsRecoversSupervisorObligationsWithoutRepeatingResponsibleOrAlertingClosedRequests` y `CommunicationsSmtpRetriesAtOneAndFiveMinutesAndSurvivesUncertainRestart`. | M, A |
| F07 | [Opciones de integración](../../openspec/specs/integration-options/spec.md) | `ProductionOptions_RejectMissingSecret`, `DisabledProvidersAcceptMissingValuesButEnabledMailRequiresAnAuthorizedProfile`, guardas de aislamiento y comprobación de recuperación. | A, R |
| F08 | [Asistente informativo](../../openspec/specs/informational-assistant/spec.md) | `InformationalAssistantRespectsProfilesAndExistingRoutes`, consultas históricas, sesión local temporal sin transmisión y navegación por teclado en Edge y Chrome. | A, R |

Los deltas de corrección del propio cambio y la capacidad de verificación integral están en [las especificaciones del incremento](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/specs/). La sección 8 relaciona cada hallazgo con una fila de esta matriz.

## 4. Funcionalidad por perfil

| Perfil | Resultado y límite de la evidencia |
| --- | --- |
| Visitante | El usuario confirmó la consulta pública por tipo y DNI, la continuación protegida y la verificación anónima del QR. HTTP verificó el resultado mínimo, la búsqueda avanzada y el límite por IP. El aviso histórico de validación no se reprodujo al abrir la búsqueda y su causa sigue sin confirmarse. |
| Ciudadano | El usuario confirmó alta con RENIEC simulado, correo, OTP, pago virtual, seguimiento, descarga, notificaciones y constancia de devolución. La suite complementa los cambios de contraseña y correo, propiedad de recursos, archivo visual y cupos. |
| Trabajador municipal | El usuario confirmó alta y acceso efectivo, catálogo, atención física, asignación, carga, aptitud y subsanación. SQL cubrió filtros, importación, suspensión, rehabilitación y reasignación. |
| Firmante | El usuario observó el bloqueo durante la subsanación, la habilitación tras validar el original, la firma simulada y la publicación. HTTP y SQL verificaron autorización actual, separación de funciones e integridad del PDF. |
| Cajero SAT | El usuario confirmó ejecución de la devolución virtual y liberación de cupo. Las pruebas relacionales cubrieron permisos vigentes, conciliación, recuperación por otro cajero y devolución única por cobro. |
| Administrador | El usuario comprobó alta, activación, revocación y restitución de permisos, autorización de devolución por imposibilidad y panel. Reportó 2 solicitudes, 1 entrega y 100 % dentro del plazo, con S/ 26.80 brutos, S/ 13.40 devueltos y S/ 13.40 netos. La suite complementó auditoría de solo inserción y protección del último administrador. |

## 5. Seguridad, concurrencia e integridad

- Las regresiones HTTP acreditan autorización y propiedad, rechazo de accesos directos ajenos, revocación, antifalsificación y ausencia del DNI en URL o auditoría de las consultas. La consulta pública disponible al visitante queda restringida al catálogo ficticio autorizado.
- La evidencia SQL verifica expiración municipal de 30 minutos y ciudadana de 60 minutos. El sondeo automático conserva el plazo de sesión. Los reintentos de OTP y el consumo de enlaces conservan límites, revocación y registro minimizado.
- Cupos, pagos, devoluciones, atención y publicación se comprobaron con repositorios relacionales aislados y carreras dirigidas. La manipulación de importe, moneda y estado se rechazó antes de efectos financieros. Se mantuvieron una copia a S/ 13.40 PEN, reserva de 15 minutos y 48 horas desde el pago confirmado.
- El PDF definitivo conserva integridad SHA-256, acceso privado y coincidencia entre enlace y QR. La alteración de una copia ficticia invalidó su descarga y verificación. Dos intentos concurrentes conservan una sola publicación durable y una liberación de cupo. La consulta pública omite datos personales y descarga.

La [fase 4](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/tasks.md#evidencia-de-fase-4) aprobó 13 regresiones dirigidas con 0 fallos y 0 omisiones. La ejecución completa del candidato se concilia en la sección 8.

## 6. Rendimiento local con k6

| Perfil | VU | Duración | Solicitudes/s | Media ms | Mediana ms | p90 ms | p95 ms | p99 ms | Aprobadas/fallidas | Resultados esperados |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Humo | 1 | 6.09 s | 2.79 | 356.93 | 295.96 | 672.60 | 855.06 | 1130 | 12/0 | 1 sin coincidencia |
| Meseta nominal | 50 | 300 s | 1.897 | 288.15 | 240.20 | 480.84 | 562.69 | 688.80 | 434/0 | 0 |
| Meseta de estrés | 100 | 65 s observados | 2.477 | 271.59 | 244.63 | 431.47 | 500.41 | 670.52 | 141/0 | 0 |
| Concurrencia por lotes | 1 con peticiones paralelas | 9.41 s | 3.189 | 359.14 | 286.40 | 548.51 | 867.86 | 1066.10 | 26/0 | 2 rechazos 409 |

El humo incluye 15 solicitudes al portal y dos a Mailpit. Las demás filas excluyen Mailpit del cálculo HTTP. La meseta nominal tuvo 0 % de fallos inesperados y p95 inferior a 2 s. El estrés alcanzó 100 VU sin activar los límites de parada. La CPU máxima observada fue 71 % en nominal y 87 % durante el estrés completo. La RAM libre mínima fue 3.33 y 3.52 GiB respectivamente.

Se conserva la medición existente. Las correcciones posteriores afectan etiquetas, foco, posición del asistente y presentación administrativa de identidades. La mezcla de k6, los estados esperados del guion y las escrituras medidas siguen vigentes. La bitácora, la supervisión y el selector administrativo quedan fuera de ese perfil de carga.

Los dos rechazos concurrentes correspondieron a duplicidad y cupo agotado. SQL confirmó tres solicitudes, tres cupos, dos reservas y una orden, un cobro y un aviso de pago. Lectura y estrés conservaron cero escrituras de negocio. La recuperación dio HTTP 200 y, tras reiniciar el mismo catálogo, 12 sondeos HTTP 200 en 62.5 s con el estado SQL intacto. Las pausas de usuario y los límites de una sola IP condicionan la tasa medida. [Datos originales, comparación de escalones y control de parada](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/tasks.md#evidencia-de-52--carga-estrés-y-concurrencia-del-05122026)

## 7. Accesibilidad y compatibilidad

Se recuperaron 24 análisis de axe-core de la portada y sus resultados. La fase 6 añadió 16 análisis dirigidos de registro, búsqueda con error, menú y asistente. Los **40 análisis** registraron 0 infracciones. Contrastaron además los fondos efectivos de los degradados con 64 mediciones en Edge y Chrome. El menor contraste de texto medido fue 4.59:1.

Las 80 combinaciones de reflujo cubrieron los temas claro y oscuro y los anchos 320, 375, 768, 1024 y 1440 px. Se comprobó salto al contenido, orden y visibilidad del foco, relación etiqueta–campo–error, avisos, menú, apertura y cierre del asistente y movimiento reducido. El contador conserva el número sin etiqueta visual adicional y mantiene legibilidad con el efecto estático.

El usuario confirmó las 20 combinaciones de Narrador de Windows el 05/12/2026, con Edge y Chrome, claro y oscuro y los cinco anchos acordados. También confirmó USAB-01 y reportó la lectura física del QR. Las versiones de navegador y Windows de la revisión manual no se registraron. La matriz de Narrador no atribuye recorridos concretos a cada combinación. Los resultados no constituyen certificación WCAG 2.2 AA. [Matriz manual de Narrador](matriz-narrador.md) · [Evidencia automatizada de 6.1](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/tasks.md#evidencia-de-61--accesibilidad-y-compatibilidad-del-05122026)

## 8. Hallazgos, correcciones y regresión

| Hallazgo | Corrección y requisito | Evidencia de regresión |
| --- | --- | --- |
| HAL-001 · Alta municipal sin confirmación visible | Aviso verde de creación tras la redirección, asociado a cuenta y operación. F06. | Confirmación manual y `AdministrationDisplaysScopedConfirmationsAcrossRedirects`. |
| HAL-002 · Resultado de envío poco visible | Aceptación SMTP informada como tal y fallo o resultado incierto con mensaje separado. F01 y F06. | Confirmación manual y ciclo HTTP con Mailpit. |
| HAL-003 · Confirmación de contraseña | Aviso de un solo uso tras activar o cambiar. Recuperación informa el resultado efectivo del enlace. F01. | Activación manual, `PasswordRecoveryUsesGenericResponseAndRevokesCookieOnNextProtectedRequest` y `FunctionalClosureProfileAndEmailPreserveOwnerAndRevokePreviousSessions`. |
| HAL-004 · Política de contraseña antes de ingresarla | Recuadro asociado a la entrada, con reglas vigentes de Identity y movimiento reducido. F01 y F08. | Confirmación manual y Edge/Chrome en activación, registro y recuperación. |
| HAL-005 · Éxito de edición poco visible | Aviso verde de edición y permisos ligado a la redirección. F06. | Confirmación manual y regresión HTTP de avisos de un solo uso. |
| HAL-006 · Reingreso tras revocar permisos | Mensaje explícito, con revocación efectiva de sesión y permisos. F01 y F06. | Revocación y restitución comunicadas por el usuario y regresiones de permisos vigentes. |
| HAL-007 · DNI inválido o resultados anteriores | Mensaje de ocho dígitos y retiro de coincidencias al cambiar criterios. F02. | HTTP y navegador. |
| HAL-008 · Año vacío o inválido | Se conservan tipo y DNI válidos. El ajuste de fase 6 vinculó el error con su campo. F02 y F08. | Árbol accesible y `AuthenticatedRegistrySearchUsesOnlyFormDataAndKeepsDniOutOfGeneratedUrls`. |
| HAL-009 · Búsqueda sin coincidencias | Resultado explícito dentro del formulario y conservación de criterios. F02. | Regresiones HTTP y visualización en Edge y Chrome. |
| HAL-010 · Fixture RENIEC | Documentación alineada con las fechas ficticias de emisión del DNI de DevelopmentReniecSimulator. F01. | Cotejo documental y `CitizenRegistrationRequiresMatchingFixtureAndConfirmationBeforeOtp`. |
| HAL-011 · Vigencia y reenvío OTP | La pantalla expone los límites ya vigentes del servicio. F01. | `OtpExpiryRotationAndUncertainDeliveryPreserveAttemptBudget` y pruebas con Mailpit. |
| HAL-012 · Consultas sobre actas históricas | Se priorizaron intenciones históricas y sinónimos. F08. | Verificación dirigida en Edge y Chrome. |
| HAL-013 · Consultas del asistente | Conversación efímera durante la apertura, entradas sensibles ocultas y procesamiento en el navegador. F08. | Regresión de aislamiento, privacidad y borrado al cerrar. |
| HAL-014 · «Consultar emisión» sin enlace | Anotación clicable con el mismo destino del QR en el PDF nuevo. F05. | PDF y HTTP anónimo con datos mínimos, más confirmación manual y QR físico. |
| HAL-015 · Filtro municipal por clave | Número normalizado y año de inscripción combinados con autorización y cursor SQL. F02. | `RegistryCatalogPagesInSqlWithIndependentFilters` y regresión HTTP. |
| HAL-016 · Tareas municipales nuevas | Contador por permiso y asignación, circular y sin etiqueta visual adicional, con énfasis dorado y sondeo sin renovación. F06 y F08. | Confirmación manual, HTTP y navegador con movimiento reducido. |
| Consulta rápida aprobada en fase 3 | Resultado binario mediante POST para el catálogo ficticio, frecuencia compartida, continuación protegida, autenticación y año del hecho para solicitar. F02 y F08. | Confirmación de portada por el usuario y `PublicDniShowsOnlyExistenceAndContinuesThroughAuthentication`. |
| ACC-01 a ACC-03 · Resultados y asistente | Foco inicial en los encabezados del POST y asistente dentro del flujo en anchos reducidos. F02 y F08. | Confirmación manual posterior comunicada por el usuario. Las 60 comprobaciones responsive y los 124 análisis axe-core son evidencia automatizada por separado. |
| USAB-01 · Selector de reasignación | Etiqueta accesible, nombre completo y usuario institucional, o solo usuario cuando falta el nombre. El valor sigue siendo el identificador interno. F05 y F06. | `AdministrationReassignmentShowsInstitutionalNamesAndPreservesEligibleIds` falló antes del cambio y pasó después. Edge y Chrome confirmaron las opciones y el teclado. El usuario confirmó USAB-01 con Narrador. [Evidencia de USAB-01](evidencias/candidato-usab-01/) |
| USAB-02 · Actor de la bitácora | Etiqueta municipal autorizada, estados de sistema y anónimo, referencia técnica, identidad reservada y filtro exacto antes de paginar. F06. | `AdministrationAuditResolvesOnlyMunicipalIdentitiesAndFiltersBeforePaging` y `AdministrationFiltersAndProtectsAuditFromUpdatesAndDeletions`. |
| USAB-03 · Responsable en supervisión | Etiqueta municipal por lote para la carga actual y los expedientes activos. Se conservan los identificadores del agrupamiento y los plazos. F05 y F06. | `AdministrationCalculatesPeriodMetricsAndReadsFinancialAndCommunicationFacts` comprueba etiqueta, identificador interno y acceso HTTP. |
| Infraestructura y pruebas | Se corrigió la acumulación de proveedores internos de EF Core en la fixture HTTP. Después se actualizaron las aserciones de navegación y redirección relativa sin debilitar sus garantías. Se ajustaron también la consulta SQL de importes, la opción de redirecciones de k6 y el cronometraje de recuperación. F02–F07. | Evidencia de fase 2, TRX de reintentos y evidencias SQL y HTTP de fases 3 a 5. |

### Conciliación del candidato final

La comparación en Edge y Chrome con los binarios anteriores reprodujo los seudónimos como únicas etiquetas visibles. Sobre el candidato corregido se aprobaron cinco regresiones dirigidas de administración, además de 40 comprobaciones responsive de Bitácora y Supervisión y 40 análisis axe-core con cero infracciones. En ambos navegadores, el nombre y la ayuda del filtro Actor y los encabezados de tabla quedaron expuestos en el árbol accesible. Estas comprobaciones posteriores son automatizadas. [Registros de navegador](evidencias/candidato-usab-02-03/)

La compilación de `PartidasWeb.sln` terminó con 0 errores y 0 advertencias. En el candidato final, VSTest descubrió 140 casos únicos con LocalDB desechable, el perfil registral inicial y Mailpit habilitados. La conciliación por nombre confirmó 140 registros únicos en el TRX y 0 diferencias con el inventario.

| Candidato | Ejecutadas | Aprobadas | Fallidas | Omitidas | No ejecutadas del inventario | Duración TRX |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Anterior a ACC-01 a ACC-03 y USAB-01 | 138 | 138 | 0 | 0 | 0 | 312,74 s |
| Posterior a USAB-01 | 139 | 139 | 0 | 0 | 0 | 284,75 s |
| Posterior a USAB-02 y USAB-03 | 140 | 140 | 0 | 0 | 0 | 275,24 s |

Pasaron las tres integraciones SMTP que comprueban la captura de confirmación, OTP y recuperación, el cambio de correo con aviso a la dirección anterior y el correo operativo tras el pago confirmado. La evidencia original de la nueva suite está en `TestResults/v2-pruebas-integrales/candidato-usab-02-03`, con manifiesto SHA-256. [TRX portátil final](evidencias/candidato-usab-02-03/candidato-final.trx) · [Conciliación final](evidencias/candidato-usab-02-03/conciliacion.json) · [Evidencias anteriores](evidencias/README.md)

La auditoría de NuGet se volvió a ejecutar en modo directo y transitivo, con una caché aislada. Descargó el índice y las listas de avisos oficiales sin reproducir NU1900 ni emitir advertencias de vulnerabilidades en la restauración. [Registro de NuGet](evidencias/candidato-usab-02-03/nuget-auditoria.txt)

## 9. Limitaciones y riesgos residuales

| Limitación | Efecto sobre el cierre |
| --- | --- |
| Impresión física dúplex | **No ejecutada.** Las pruebas del PDF cubren páginas, dimensiones y orientación, pero falta comprobar la salida física. La tarea 3.2 condiciona esa prueba a la disponibilidad del equipo. |
| Escáner documental | **No ejecutado.** La lectura física de QR fue un recorrido distinto. La tarea 3.2 también condiciona el escáner a su disponibilidad. |
| Alcance del lector de pantalla | El usuario confirmó las 20 combinaciones de Narrador y USAB-01. Las versiones de la revisión manual no se registraron. La revisión posterior de USAB-02 y USAB-03 se identifica como automatizada. |
| Aviso histórico de consulta | El síntoma no se reprodujo al abrir la búsqueda y la causa histórica sigue indeterminada. Las validaciones iniciales y los errores asociados se cubrieron en el candidato. |
| Carga y configuración | El perfil de lectura con ritmo controlado, IP única, LocalDB y datos ficticios representa solo el equipo local. La prueba de concurrencia mide invariantes de peticiones simultáneas. El perfil independiente de diez escritores quedó preparado y fuera de la corrida que acreditó esos invariantes. |
| Actas históricas sin DNI y servicios reales | La orientación remite al área de Registro Civil. El procedimiento digital, las integraciones reales y la revisión de usuarios heredados permanecen en el backlog. |

## 10. Dictamen y preparación para Azure

**Verify aprobado para el alcance local.** Las 12 tareas y los escenarios obligatorios están respaldados por la matriz de requisitos, la suite final, las regresiones, las mediciones locales y la evidencia manual. Se documentaron USAB-02 y USAB-03 con reproducciones y verificaciones automatizadas específicas. No se requiere otra confirmación manual para el cierre según los criterios vigentes.

**Cobertura manual.** El usuario confirmó las 20 combinaciones de Narrador y USAB-01, con las versiones manuales de navegador y Windows sin registrar. La cobertura posterior de USAB-02 y USAB-03 es automatizada. La impresión dúplex y el escáner quedan sin ejecutar por disponibilidad de equipo, según 3.2. [Matriz manual](matriz-narrador.md) · [Diseño de accesibilidad](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/design.md#accesibilidad-evidencia-y-cierre) · [Criterio de aceptación](../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/specs/integral-verification/spec.md)

La evidencia local puede servir de base al incremento 19. La publicación y la capacidad en Azure quedan por validar. Antes de una exposición pública deben resolverse el runtime soportado y la configuración del entorno de destino. El candidato permanece en .NET 9, cuyo soporte oficial terminó el 10 de noviembre de 2026. Esta revisión no altera la plataforma. [Ciclo de vida de .NET](https://dotnet.microsoft.com/es-es/platform/support/policy/dotnet-core)

El incremento de despliegue deberá comprobar Azure SQL con los dos historiales, respaldos y restauración, almacenamiento privado y compatibilidad de la recuperación SQL–Blob, configuración de HTTPS y URL canónica del QR, secretos y permisos del servicio, proveedor de correo autorizado, aislamiento de datos ficticios y recorridos de humo y carga en el destino. El adaptador local de documentos y Mailpit sustentan la evidencia local. Blob Storage y el correo de Azure siguen sin evidencia operativa. [Almacenamiento documental](../../arquitectura/almacenamiento-documental.md) · [Backlog](../backlog-pruebas-manuales.md) · [Roadmap de 19 incrementos](../roadmap-v2.md)
