# Contratos de integración de datos — MiPartida Digital

**Proyecto:** PartidasWeb · MiPartida Digital | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación lógica candidata. Reemplaza los contratos originales OCR/SAT para el nuevo alcance; conserva compatibilidad conceptual de los campos comunes y nombres SAT donde sea útil. No constituye API HTTP nueva ni código C#. Una base física SQL compartida, ocho módulos, un proceso web; los contratos internos son llamadas en memoria, no microservicios. Fuentes: documentos 13–16, 18, 20, 21; DEC-02/03/08/10/12; EST-01/02/05/08/09/10.

## 1. Principios

- Cada propietario valida y modifica sus datos; M03 coordina el flujo. DTO inmutables y referencias explícitas, no entidades rastreadas, IQueryable, contexto EF ni navegación de persistencia cruzando fronteras. Los controladores no hacen coordinación transaccional compleja.
- Los contratos no dependen de URL, SDK ni proveedor. SAT y RENIEC funcionan mediante adaptadores simulados internos, no conexión real. Correo transaccional es obligatorio para identidad, con Mailpit local y proveedor autorizado en Azure. La IA externa es opcional y dispone de FAQ. La aprobación simulada se ejecuta en M05.
- La autorización del actor se obtiene del contexto autenticado y se revalida en propietario; no confiar en usuario, rol, importe, estado o identificador enviados por navegador. El servidor calcula y valida resultados.
- No devolver documentos ni datos personales completos salvo operación específicamente autorizada. Correlación para diagnóstico, clave idempotente para comandos repetibles, token de concurrencia para mutaciones y resultado explícito. No son equivalentes.

## 2. Sobre común de contrato

| Campo | Tipo lógico | Regla |
| --- | --- | --- |
| ContractVersion | string(20) | Versión del contrato cuando se serializa o cruza adaptador; para interfaz interna tipada puede ser implícita. |
| CorrelationId | Guid | Propagar de extremo a extremo; no usar como autenticación. |
| IdempotencyKey | string(100) | Requerido en comandos repetibles; vinculado al propietario y operación; no reutilizar con payload distinto. |
| RequestedAtUtc | DateTimeOffset | Servidor, UTC. |
| ActorContext | objeto interno | Identidad/rol autenticados o servicio; nunca tomado directamente del cliente. |
| ExpectedVersion | byte[] u opaco | Cuando modifica versión; no valor ordinal de estado. |
| Result | DTO tipado | Resultado, datos mínimos, código de error seguro; sin excepción interna o secreto. |
| Status | código lógico | OK, VALIDATION, DENIED, NOT_FOUND, CONFLICT, PENDING, TECHNICAL; no confundir con SOL/PAG/CER. |
| Error | código y categoría | ERR del documento 09 cuando corresponda, mensaje seguro, indicador de reintento; sin payload sensible. |

Los nombres de propiedades son candidatos. Los DTO internos pueden usar PascalCase y adaptadores serializar camelCase; no se obliga a usar JSON entre módulos. Consulta sin cambios no requiere clave idempotente. Operaciones financieras siempre conservan importe decimal y moneda PEN.

## 3. Catálogo de contratos internos

| ID | Propietario / contrato candidato | Consumidor | Entrada mínima | Salida / efecto autorizado | RF |
| --- | --- | --- | --- | --- | --- |
| CT-01 | M01 IIdentityVerification | Alta M01 | DNI ficticio, fecha emisión | Coincidencia o no verificable, sin devolver ficha completa. | RF-01 |
| CT-02 | M01 IAccountService | MVC / M03 | Usuario autenticado, operación | Estado de cuenta, correo confirmado, sesión completa; no credenciales. | RF-01, RF-11, RF-18, RF-19 |
| CT-03 | M01 IAccessPolicy | M02–M08 / MVC | Actor y permiso; contexto recurso | Decisión de rol; propietario valida además recurso. | RF-12 |
| CT-04 | M01 IStaffDirectory | M03 / M08 | Etapa, disponibilidad | Identificadores de personal autorizado activo y disponible; sin credenciales. | RF-21, RF-29 |
| CT-05 | M02 IRegistryQuery | MVC / M03 | Criterio normalizado, actor | Resultados públicos mínimos o resumen elegible autorizado; sin PDF. | RF-02, RF-33 |
| CT-06 | M02 IActRecordService | M03 / M05 | ActaId, versión si aplica | Estado indexado, elegibilidad, original vigente, aptitud, hash/ref solo para consumidor autorizado. | RF-05, RF-17, RF-20, RF-22 |
| CT-07 | M02 IActRecordService | Trabajador MVC | ActaId, evidencia archivo, versión esperada | Nueva versión verificada/observada o conflicto; historial. | RF-17, RF-20 |
| CT-08 | M03 IRequestService | Ciudadano MVC | ActaId y confirmación, clave idempotente | ExpedienteId, número y orden; cupo atómico. | RF-03, RF-33 |
| CT-09 | M03 IRequestWorkflow | Orquestador interno | ExpedienteId, hecho de negocio, versión | Transición validada; plazo/historial; no acepta estado arbitrario. | RF-05, RF-14, RF-22, RF-23 |
| CT-10 | M03 IAssignmentService | Coordinador M03 / personal | ExpedienteId, etapa, candidatos | Asignación activa o cola durable; reevaluación controlada. | RF-21, RF-29 |
| CT-11 | M03 IRequestQuery | MVC / M08 | Actor, filtros permitidos | Estado y plazo de solicitudes propias/asignadas o agregados autorizados. | RF-08, RF-09, RF-23 |
| CT-12 | M04 IPaymentService | M03 / MVC | ExpedienteId, concepto, clave | Orden persistida, importe histórico, moneda y estado. | RF-04, RF-32 |
| CT-13 | M04 IPaymentService | M03 / MVC | OrdenId y evidencia simulada, clave | Confirmación verificada, rechazo o incertidumbre; único éxito. | RF-04, RF-32 |
| CT-14 | M04 IPaymentQuery | M03 / M05 / MVC | ExpedienteId u OrdenId | Resultado confirmado verificable, ref y comprobante mínimo autorizado. | RF-04, RF-32 |
| CT-15 | M04 IRefundService | M03 / autorizador | PagoId, motivo, evidencia, beneficiario | Evaluación/orden autorizada solo tras guardas; código opaco al beneficiario. | RF-24, RF-25 |
| CT-16 | M04 IRefundService | Cajero MVC | Código opaco, verificación beneficiario, clave | Cobro único simulado o denegación, comprobante. | RF-26 |
| CT-17 | M05 ICertificationService | M03 | ExpedienteId, original vigente, evidencia pago | Preparado versionado con QR, ref y hash; no publicación. | RF-06, RF-22 |
| CT-18 | M05 ICertificationService | Firmante MVC / M03 | CertificacionId, versión, operación aprobar u observar, clave de idempotencia | Resultado SIMULADO, observado o fallo. Guarda de asignación, pago y devolución; publicación única tras verificar archivo. | RF-06, RF-07, RF-31 |
| CT-19 | M05 IEmissionQuery | MVC | EmisionId o código QR, actor si privado | Descarga autorizada o respuesta pública mínima; QR no valida cualquier copia. | RF-07, RF-27 |
| CT-20 | M06 INotificationService | M01–M05 / M08 | Destinatario, evento, plantilla, recurso | Aviso persistido y deduplicado; entrega asíncrona independiente. | RF-15, RF-34 |
| CT-21 | M06 IEmailService | M01 / M06 | Destinatario confirmado, propósito, referencia a desafío | Resultado del envío, no de autenticación; no log de contenido sensible. | RF-18, RF-19, RF-34 |
| CT-22 | M07 IAssistantService | MVC | Pregunta general minimizada, contexto permitido | Orientación y fuente aprobada o fallback; ninguna acción privilegiada. | RF-28 |
| CT-23 | M08 IAuditWriter | M01–M08 / infraestructura | Evento, actor, recurso, resultado, correlación | Registro durable y append-only lógico; sin secretos. | RF-13 |
| CT-24 | M08 IReportingService | MVC administrador/trabajador | Actor, filtros y periodo | Agregados y proyecciones autorizadas vía contratos de propietarios. | RF-08, RF-09; RF-10 diferido |
| CT-25 | M04 ITariffService / M01 IStaffAdministration | M08 / MVC | Operación administrativa, versión, motivo | Actualización por propietario; tarifa futura y disponibilidad sin alterar histórico. | RF-29 |
| CT-26 | Infraestructura IPrivateDocumentStore | M02 / M05 | Referencia opaca, bytes, operación y metadatos | Archivo privado, tamaño, hash, resultado recuperable; autorización de negocio en llamador propietario. | RF-20, RF-06, RF-07 |

RF-30 es transversal de presentación, no requiere contrato de datos nuevo. RF-16 OCR diferido: CT-F01 conserva conceptualmente `OcrActaRequest`/`OcrActaResponse` con acta y versión de original en vez de exigir expediente; no implementar ni desplegar Azure Functions ahora. RF-10 exportación diferida: CT-24 podrá extenderse tras aprobación, sin ruta habilitada en MVP.

## 4. DTO críticos candidatos

| DTO | Campos mínimos | Validaciones |
| --- | --- | --- |
| RegistryEligibility | ActaId, TipoActa, Indexada, Elegible, OriginalId?, Version?, Apta | Verificar política de acceso, no confundir escaneado con apto; no exponer ref privada al ciudadano. |
| CreateRequestCommand | ActaId, ConfirmacionDatos, IdempotencyKey | Solicitante se deriva de sesión; una copia; cupo y elegibilidad. |
| RequestSnapshot | ExpedienteId, Estado SOL, FechaPagoUtc?, FechaLimiteUtc?, Version | Proyección autorizada, no entidad mutable. |
| PaymentOrderResult | OrdenId, ExpedienteId, OrdenRef, Importe, Moneda, Estado PAG | Importe de servidor, ref única, no exponer respuesta cruda. |
| PaymentEvidence | OrdenId, ExpedienteId, PagoId, TransaccionRef, Importe, Moneda, ConfirmadoUtc, Resultado | Solo proveedor/adaptador verificado; coincidencia íntegra, no trust de retorno navegador. |
| AssignmentResult | AsignacionId, ExpedienteId, Etapa, ResponsableId?, Estado ASG, Version | Cola si no hay elegible; activo único por etapa. |
| OriginalVersionRef | ActaId, OriginalId, Version, Estado ORI, Hash, RefArchivo | Referencia interna no secreta, vigencia y aptitud verificadas. |
| PreparedPdfRef | CertificacionId, ExpedienteId, OriginalId, Version, RefPreparado, HashPreparado, CodigoQr | QR antes de firmar, documento de prueba, no PIN ni clave. |
| SignatureValidationResult | IntentoFirmaId, CertificacionId, Modo, Resultado, FirmanteId, Version, HashFinal, FechaUtc, CorrelacionId, MotivoSeguro | Nombre candidato conservado. En SIMULADO representa aprobación e integridad de bytes, sin resultado criptográfico. |
| RefundOrderResult | DevolucionId, PagoId, Estado DEV, Importe, CodigoOpaco solo autorizado, ExpiraUtc? | Código no lleva DNI ni monto como autoridad; derecho único, no revelar código en auditoría. |
| RefundReceipt | CobroId, DevolucionId, Importe, FechaUtc, Resultado | Una transacción simulada; no dinero real; documento marcado prueba. |
| PublicVerificationResult | EstadoPublico, FechaEmision?, DatosMinimosAprobados, MensajeAlcance | Sin PDF, datos personales completos ni confirmación de copia arbitraria; PD-06. |
| AuditEvent | EventoId, TipoEvento, ActorId?, Modulo, RecursoId?, Resultado, CorrelationId, FechaUtc, MotivoSeguro?, EstadoAnterior?, EstadoNuevo? | Sin tokens, secretos, documentos ni texto IA sensible. |

## 5. Adaptadores externos y simulados

### 5.1. SAT simulado — CT-12 a CT-16

Se mantienen los conceptos originales `SatPaymentOrderRequest`, consulta, confirmación y conciliación. Para demo no se invoca una URL institucional. El adaptador ISatProvider recibe expediente, importe, moneda, correlación e idempotencia; devuelve referencia, resultado y fecha desde simulador controlado. El servicio M04 es quien verifica y registra el resultado.

| Resultado proveedor | Estado orden local | Acción |
| --- | --- | --- |
| Created / Pending | PAG-PENDIENTE o PAG-EN-PROCESO según evento | Esperar confirmación; no habilitar atención. |
| Confirmed | PAG-CONFIRMADO tras verificación | Persistir evidencia, informar M03 con mismo identificador y plazo. |
| Rejected | PAG-FALLIDO si rechazo definitivo | Reintentar misma orden según política. |
| Reconciled | Conserva estado compatible, registra fecha/evidencia | Conciliación no implica nuevo cobro. |
| Timeout / ambiguo / desconocido | PAG-INCIERTO si intento en proceso | Consultar misma orden; no inferir éxito ni rechazo. |
| Confirmación tardía tras cierre | Conciliación excepcional | Registrar evidencia auténtica; no derivar ni reactivar cupo automáticamente. PD-02. |

```mermaid
sequenceDiagram
    participant C as Ciudadano MVC
    participant T as M03 Tramites
    participant P as M04 Finanzas
    participant S as SAT simulado interno
    participant D as SQL unico
    C->>T: Confirmar acta y cupo
    T->>P: Crear orden idempotente
    P->>S: Simular orden
    S-->>P: Referencia
    T->>D: Confirmar solicitud, cupo y orden
    C->>P: Iniciar pago de prueba
    P->>S: Consultar resultado de orden
    S-->>P: Evidencia o incertidumbre
    P->>T: Resultado verificado mediante contrato
    T->>D: Commit coordinado de efectos locales y trabajo pendiente
    T-->>C: Mostrar estado autorizado
```

El diagrama muestra coordinación lógica: en implementación M03 orquesta la unidad de trabajo local, no escribe tablas de M04; el adaptador no ejecuta cobros reales. Si una llamada externa se incorpora en el futuro, no mantener SQL abierto durante red; usar conciliación e idempotencia. La simulación no debe aceptar confirmación fabricada por navegador.

### 5.2. RENIEC, correo, IA, firma y almacenamiento

| Adaptador | Entrada y resultado | Límite de seguridad |
| --- | --- | --- |
| IReniecProvider | DNI/fecha de emisión ficticios → coincide/no coincide/no disponible | Datos sintéticos; no acredita identidad real; no guardar respuesta innecesaria. |
| IEmailProvider | Propósito, destinatario, contenido mínimo generado seguro → aceptado/fallido/pendiente | Configuración secreta fuera de SQL de negocio; mensajes de autenticación no se guardan ni registran en claro; reenvío controlado. |
| IAiProvider | Pregunta minimizada, fragmentos autorizados y versión → orientación o error | Sin acceso a BD registral, documentos o acciones privilegiadas; fallback local. |
| ISignatureValidator | Contrato candidato interno para comprobar versión, autorización e integridad de la aprobación | Modo SIMULADO seleccionado por servidor. Un proveedor oficial requerirá otro contrato o versión, sin fallback silencioso. |
| IPrivateDocumentStore | Operación y referencia versionada → bytes/metadatos o error | Local/Blob privado; sin URL pública permanente, controles de archivo y hash; no transacción distribuida obligatoria. |

## 6. Coordinación de efectos entre módulos

Reservar cupo 15 minutos y contar máximo tres activas incluidas las reservas vigentes. Pago incierto requiere conciliación antes del cierre. Publicación durable, cierre sin pago conciliado o cobro simulado completado liberan el cupo. Una anulación sin cobro lo conserva. Registrar 48 h desde pago confirmado y alertas a 24/36 h.

| Evento lógico | Productor | Consumidor | Garantía |
| --- | --- | --- | --- |
| PagoConfirmado | M04 | M03 | Una activación y plazo; evidencia persistida, idempotencia. |
| ActaVerificada | M02 | M03 | Nueva versión apta; no cambia trámite por sí sola. |
| PreparacionLista | M05 | M03 | Asignación de firmante sobre versión vigente. |
| FirmaObservada | M05 | M03 | Corrección y nueva preparación si procede. |
| EmisionPublicada | M05 | M03, M06 | Archivo disponible, actualización de trámite y trabajo de notificación durable. |
| DevolucionAutorizada | M04 | M03, M06 | Exclusión con emisión, estado y código autorizado. |
| DevolucionCobrada | M04 | M03, M06 | Cierre idempotente, sin nuevo cobro. |
| PlazoAlertado | M03 | M06, M08 | Aviso y escalamiento, no cancelación automática. |

No se exige bus de eventos. Para evitar ciclos de dependencia, estos hechos son DTO/resultados devueltos al coordinador M03 o registros de trabajo persistentes despachados por composición de aplicación; el productor no invoca internamente al consumidor que lo invocó. La publicación y autorización de devolución requieren guardas sin carrera sobre mismo expediente, como define el mapeo. Los avisos y correo fallidos no revierten negocio. Dedupe por identificador estable del evento y propietario. No prometer entrega externa exactamente una vez.

## 7. Tratamiento de errores y compatibilidad

| Categoría | Resultado | Recuperación |
| --- | --- | --- |
| Validación funcional | VALIDATION | No reintento automático; corregir input. |
| Permiso o recurso no accesible | DENIED o NOT_FOUND seguro | No revelar existencia ni datos; auditar. |
| Conflicto de versión / cupo / asignación | CONFLICT | Recargar, revisar guardas, no sobrescribir. |
| Duplicado de comando idéntico | OK con resultado previo | No duplicar efecto; si misma clave con contenido distinto, CONFLICT. |
| Pago incierto | PENDING | Conciliar referencia existente; ERR-17. |
| Firma inválida | VALIDATION | Bloquear emisión, conservar evidencia; ERR-20. |
| Doble devolución | CONFLICT | Denegar segundo cobro, auditar ERR-21. |
| Correo / IA / archivo indisponible | TECHNICAL o PENDING | Reintentos acotados según operación, fallback IA, sin saltar autenticación ni publicar archivo ausente. |

No cambiar significado de estado al actualizar versión del contrato; mapear códigos desconocidos a resultado seguro, no asumir éxito. Registrar correlación y código, no payload completo. Los límites de timeout y reintento quedan en configuración validada (PD-08/10). El contrato OCR legado se conserva como referencia diferida, no dependencia actual.

## 8. Criterios de aceptación y trazabilidad

| ID | Escenario | Evidencia |
| --- | --- | --- |
| CT-P01 | M03 consulta acta y crea orden solo por contratos | Sin acceso a persistencia M02/M04 desde coordinador. |
| CT-P02 | Pago confirmado repetido y pago incierto | Un efecto; consulta misma orden; CP-04, ET-02/03. |
| CT-P03 | Acceso ajeno y asignación inválida | Denegado por propietario; RF-12, RF-21. |
| CT-P04 | Aprobación ajena, PDF incoherente o versión obsoleta | Sin emisión; ET-08/09. |
| CT-P05 | Emisión/devolución concurrente y doble cobro | Un resultado compatible; ET-10/11. |
| CT-P06 | Falla correo de autenticación y notificación de negocio | Sin bypass; negocio ya confirmado permanece. ET-14/15. |
| CT-P07 | Proveedor IA no disponible | Fallback sin interrumpir trámite. RF-28. |
| CT-P08 | Inspección de dependencias y logs | Sin entidades EF cruzadas ni secretos; RNF-02/04, EST-01/02/12. |

Pendientes: nombres de interfaces y DTO, clave registral, reglas de cupo/plazo/devolución, política de firma, proveedor correo/IA, topología final de contexto. La implementación requiere inspección del código y propuesta OpenSpec por funcionalidad. No se han modificado interfaces, proyectos, paquetes ni base de datos.
