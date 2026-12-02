# 16. Estados y transiciones — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo para revisión. Fuentes internas: `03-requisitos-funcionales.md`, `08-casos-de-uso.md` (sección 4), `09-gestion-de-errores.md`, `10-flujos-de-seguridad.md`, `13-reglas-de-negocio.md`, `14-modulos-funcionales.md` y `15-procesos-de-negocio.md`. Los identificadores de estados son nuevos y lógicos, no valores numéricos de enums ni migraciones. Los parámetros PD siguen pendientes.

## 1. Principios e invariantes

- M03 posee solicitud y asignaciones; M04 posee órdenes, pagos y devoluciones; M02 posee actas y originales; M05 posee preparación, firma y emisión. M01 posee cuenta y desafíos; M06 posee notificaciones. Un estado de un módulo no sustituye el de otro.
- Toda transición valida actor, recurso, estado previo, versión y condiciones en servidor. Los estados no se reciben como instrucciones arbitrarias desde formularios. Denegar transiciones no enumeradas; registrar resultado y motivo según documento 12.
- Un trámite tiene una acta, un solicitante, una copia y a lo sumo un pago exitoso; máximo tres trámites activos por ciudadano (RN-03, RN-04, RN-25, RN-27). Validación concurrente atómica.
- Solo pago confirmado y asociado habilita atención. La firma debe ser válida, cubrir el documento preparado y pertenecer al firmante autorizado; el archivo final debe estar persistido y recuperable antes de publicar (RN-11, RN-32, RN-33).
- No emitir y devolver simultáneamente para un mismo trámite. No duplicar asignaciones activas por etapa, emisiones por reintento, pagos o cobros de devolución. El cierre de un cupo debe ser idempotente.
- Vencimiento, primera descarga y notificación son hechos independientes, no estados que sobrescriben el flujo de atención. Tiempos en UTC, visualización peruana candidata PD-03. No extender ni cancelar automáticamente por vencimiento.
- Repeticiones válidas retornan resultado previo; conflictos de versión exigen recargar. Guardar historial con identificador, transición, actor, motivo, fecha UTC, correlación y versión. No registrar secretos.

## 2. Solicitud — M03

| Estado | Significado | Cupo propuesto PD-02 |
| --- | --- | --- |
| SOL-PENDIENTE-PAGO | Confirmación de datos y orden asociada; sin atención. | Reserva vigente |
| SOL-PAGADA | Pago confirmado, pendiente de derivación. | Activo |
| SOL-COLA-TRABAJADOR | Atención manual requerida, sin operador disponible. | Activo |
| SOL-EN-ATENCION | Operador asignado; evaluación o digitalización. | Activo |
| SOL-SUBSANACION | Espera corrección del ciudadano. | Activo |
| SOL-PREPARACION | Preparación automática o manual de versión para firma. | Activo |
| SOL-COLA-FIRMANTE | Documento preparado; espera asignación de firmante. | Activo |
| SOL-PENDIENTE-FIRMA | Firmante asignado, pendiente de revisión y resultado válido. | Activo |
| SOL-CORRECCION | Observación de firma; requiere nueva preparación. | Activo |
| SOL-DISPONIBLE | Emisión válida recuperable y descarga habilitada. | Liberado al publicar (propuesta) |
| SOL-NO-EMITIBLE | Imposibilidad motivada; evaluación de devolución. | Activo hasta resolución (propuesta) |
| SOL-DEVOLUCION | Orden autorizada pendiente de cobro simulado. | Liberación al autorizar (propuesta alternativa: al cobrar) |
| SOL-DEVUELTA | Cobro simulado confirmado. | Liberado |
| SOL-CERRADA-SIN-PAGO | Orden definitivamente no pagada; cierre previo a atención. | Liberado, sujeto a conciliación |

La búsqueda sin resultado no crea solicitud. Un borrador de formulario no es un estado persistente obligatorio. Los estados y la política de cupos anteriores constituyen una propuesta detallada; se mantiene PD-02 para resolver el momento terminal exacto. El plazo de atención comienza al confirmar el pago y termina al publicar o resolver imposibilidad según política PD-03; no confundir con fecha de cobro de devolución.

### 2.1. Transiciones autorizadas propuestas

| Origen | Evento / responsable | Destino | Guardia y efecto | Referencias |
| --- | --- | --- | --- | --- |
| Sin solicitud | Confirmar / ciudadano | SOL-PENDIENTE-PAGO | Identidad y sesión completa, acta elegible, cupo atómico; crear orden por contrato M04. | RF-03, RF-33; RN-01 a RN-06 |
| SOL-PENDIENTE-PAGO | Confirmar pago / M04 a M03 | SOL-PAGADA | Confirmación auténtica de prueba, importe y referencia válidos; iniciar plazo una vez. | RF-04; RN-25, RN-26 |
| SOL-PENDIENTE-PAGO | Cerrar orden / sistema | SOL-CERRADA-SIN-PAGO | No hay pago confirmado ni incierto sin resolver; política PD-02. | RN-14, RN-26 |
| SOL-PAGADA | Derivar manual / M03 | SOL-COLA-TRABAJADOR | Acta física, no verificada o no apta. | RF-22; RN-07, RN-22 |
| SOL-PAGADA | Derivar directa / M03 | SOL-PREPARACION | Acta digitalizada, verificada y apta; obtener versión vigente. | RF-22; RN-07 |
| SOL-COLA-TRABAJADOR | Asignar / M03 | SOL-EN-ATENCION | Operador activo y disponible; asignación única. | RF-21; RN-28 |
| SOL-EN-ATENCION | Observar / operador asignado | SOL-SUBSANACION | Motivo, acción requerida y notificación persistida. | RF-14; RN-30 |
| SOL-SUBSANACION | Responder / solicitante | SOL-EN-ATENCION o SOL-COLA-TRABAJADOR | Evidencia versionada; comprobar asignación disponible; no nuevo pago. | RF-14; RN-30 |
| SOL-EN-ATENCION | Aprobar / operador asignado | SOL-PREPARACION | Original verificado y apto; conservar versión y cerrar tarea manual. | RF-05, RF-20; RN-22 |
| SOL-PREPARACION | Preparación completa / M05 | SOL-COLA-FIRMANTE | PDF preparado con QR y referencia de versión; sin firma aún. | RF-06, RF-07; RN-32 |
| SOL-PREPARACION | Original no apto / M02 o M05 | SOL-COLA-TRABAJADOR | Revisión necesaria; no usar versión obsoleta. | RF-22; RN-22 |
| SOL-COLA-FIRMANTE | Asignar / M03 | SOL-PENDIENTE-FIRMA | Firmante activo y autorizado, versión vigente. | RF-21; RN-28 |
| SOL-PENDIENTE-FIRMA | Observar / firmante asignado | SOL-CORRECCION | Motivo, bloquear emisión, finalizar asignación de firma. | RF-31; RN-30 |
| SOL-CORRECCION | Derivar / M03 | SOL-COLA-TRABAJADOR | Corrección requiere intervención humana. | RF-21, RF-31 |
| SOL-CORRECCION | Repreparar / M03 | SOL-PREPARACION | Solo corrección técnica autorizada que no exige revisión registral. | RF-31; RN-32 |
| SOL-PENDIENTE-FIRMA | Publicar / M05 a M03 | SOL-DISPONIBLE | Firma válida y archivo recuperable; no devolución incompatible; cerrar tarea. | RF-06, RF-07; RN-11 |
| SOL-EN-ATENCION o SOL-CORRECCION con revisión asignada | Imposibilidad / operador | SOL-NO-EMITIBLE | Motivo y evidencia; pago confirmado; iniciar evaluación. | RF-05, RF-24; RN-36 |
| SOL-NO-EMITIBLE | Resolución permite continuar / M03 | SOL-COLA-TRABAJADOR | Decisión motivada, sin devolución autorizada vigente ni cobro; política PD-04. | RN-30, RN-36 |
| SOL-NO-EMITIBLE | Orden autorizada / M04 a M03 | SOL-DEVOLUCION | Autorización válida, importe histórico; bloquear publicación incompatible. | RF-24, RF-25; RN-36 |
| SOL-DEVOLUCION | Cobro simulado / M04 a M03 | SOL-DEVUELTA | Uso único persistido. | RF-26; RN-38 |
| SOL-DEVOLUCION | Anulación de orden / M04 a M03 | SOL-NO-EMITIBLE | Solo si no cobrada; autorización y política PD-04. | RN-36, RN-38 |

Sin personal, la cola conserva la solicitud y el plazo. Reasignar no altera por sí solo su etapa. Un pago incierto conserva estado pendiente; una firma rechazada no permite publicar. Un pago tardío tras cierre exige conciliación excepcional, sin reactivar automáticamente ni superar tres cupos. No hay cancelación voluntaria de solicitudes pagadas definida en MVP.

```mermaid
stateDiagram-v2
    [*] --> PendientePago
    PendientePago --> Pagada: confirmacion valida
    PendientePago --> CerradaSinPago: cierre conciliado
    Pagada --> ColaTrabajador: requiere revision
    Pagada --> Preparacion: acta apta
    ColaTrabajador --> EnAtencion: asignar
    EnAtencion --> Subsanacion: observar
    Subsanacion --> EnAtencion: corregir con asignacion
    Subsanacion --> ColaTrabajador: corregir sin asignacion
    EnAtencion --> Preparacion: aprobar
    Preparacion --> ColaTrabajador: original no apto
    Preparacion --> ColaFirmante: PDF listo
    ColaFirmante --> PendienteFirma: asignar
    PendienteFirma --> Correccion: observar
    Correccion --> ColaTrabajador: revision manual
    Correccion --> Preparacion: correccion tecnica
    PendienteFirma --> Disponible: emitir valido
    EnAtencion --> NoEmitible: imposibilidad
    Correccion --> NoEmitible: imposibilidad verificada
    NoEmitible --> ColaTrabajador: resolver incidencia
    NoEmitible --> Devolucion: autorizar
    Devolucion --> Devuelta: cobro unico
    Devolucion --> NoEmitible: anular sin cobro
```

### 2.2. Hechos y plazos independientes

| Hecho | Efecto |
| --- | --- |
| Confirmación inicial de pago | Registrar instante original y fecha límite una sola vez; PD-03 define cómputo exacto (48 h candidato). |
| Alerta 24 h / 36 h / vencimiento | Candidatos PD-03; alerta y escalamiento sin cambiar estado de negocio. |
| Publicación de emisión | Registrar fecha de disponibilidad; notificar; finalizar atención según política. |
| Descarga primera o posterior | Auditar y registrar instante, sin cambiar importe ni generar emisión. |
| Subsanación | No reiniciar automáticamente el plazo ni generar cobro. |
| Fallo de aviso | Reintento M06; no revertir pago o emisión. |

## 3. Orden e intentos de pago — M04

| Estado de orden | Significado |
| --- | --- |
| PAG-PENDIENTE | Orden creada con importe histórico en PEN. |
| PAG-EN-PROCESO | Intento enviado al SAT simulado. |
| PAG-INCIERTO | Resultado no concluyente; exige consulta de la misma orden. |
| PAG-FALLIDO | Intento definitivamente rechazado; no hay pago exitoso. |
| PAG-CONFIRMADO | Pago exitoso único, referencia y evidencia persistidas. |
| PAG-EXPIRADO | Orden cerrada sin pago confirmado ni incierto pendiente; PD-02. |
| PAG-CANCELADO | Cierre no pagado autorizado según política PD-02. |

| Origen | Evento | Destino | Guardia |
| --- | --- | --- | --- |
| Sin orden | Crear / M04 | PAG-PENDIENTE | Solicitud y cupo válidos; importe calculado en servidor. |
| PAG-PENDIENTE o PAG-FALLIDO | Iniciar intento | PAG-EN-PROCESO | Orden vigente y cupo válido; sin otro intento incierto. |
| PAG-EN-PROCESO | Timeout | PAG-INCIERTO | Conservar referencia; no cobrar nuevamente. |
| PAG-EN-PROCESO o PAG-INCIERTO | Confirmar | PAG-CONFIRMADO | Resultado verificado, importe y referencia coincidentes; idempotencia. |
| PAG-EN-PROCESO o PAG-INCIERTO | Rechazo definitivo | PAG-FALLIDO | Confirmar ausencia de pago antes de reintentar. |
| PAG-PENDIENTE o PAG-FALLIDO | Expirar o cancelar | PAG-EXPIRADO o PAG-CANCELADO | Política aprobada, sin efecto financiero pendiente. |
| PAG-CONFIRMADO | Confirmación repetida | PAG-CONFIRMADO | Retornar evidencia original, sin nueva solicitud. |
| PAG-EXPIRADO o PAG-CANCELADO | Evidencia tardía | Conciliación excepcional | Preservar evento y pago si auténtico, bloquear derivación automática hasta resolución PD-02. |

Conservar cada intento y su resultado; estado de orden no sustituye el historial de intentos. Una devolución no borra ni transforma el hecho histórico de pago confirmado: su resultado se consulta en M04 por separado. No crear nueva orden para un pago incierto. Referencias RF-04, RF-32; CU-02, CU-18; RN-24 a RN-27; ERR-08, ERR-17.

## 4. Acta y original digital — M02

Indexación no implica digitalización ni permiso de emisión. El acta es independiente de trámites y puede tener varias versiones de original. Ausencia del índice no prueba inexistencia física.

| Dimensión | Valores lógicos propuestos |
| --- | --- |
| Índice | Indexada; ausencia de coincidencia (resultado de consulta, no estado de un registro inexistente). |
| Digitalización | Física sin archivo; digitalizada con versión cargada. |
| Estado de versión | ORI-CARGADA, ORI-VERIFICADA, ORI-OBSERVADA, ORI-SUSTITUIDA. |
| Elegibilidad | Apta, no apta, restringida; evaluada por política y vigencia, no por presencia de PDF. |

| Origen | Evento / responsable | Destino | Guardia |
| --- | --- | --- | --- |
| Sin archivo o versión anterior | Cargar / operador autorizado | ORI-CARGADA (nueva versión) | Archivo seguro, referencia registral, hash y origen; preservar anterior. |
| ORI-CARGADA | Verificar / operador autorizado | ORI-VERIFICADA | Correspondencia, legibilidad, completitud y metadatos verificados. |
| ORI-CARGADA o ORI-VERIFICADA | Observar / operador autorizado | ORI-OBSERVADA | Motivo y bloqueo de nuevas derivaciones automáticas. |
| ORI-VERIFICADA u ORI-OBSERVADA | Sustituir por versión verificada | ORI-SUSTITUIDA | Nueva versión vigente y trazabilidad; no borrar originales. |
| Cualquier versión vigente | Restricción o cambio de aptitud / política autorizada | Elegibilidad actualizada | Auditar y revisar preparaciones pendientes; no modificar emisiones previas. |

Una nueva carga no equivale a verificación ni hace apta la partida. Si la fuente cambia antes de firmar, M05 debe rechazar la preparación obsoleta o derivarla a revisión. La política exacta de campos, límites y mantenimiento del catálogo es PD-06. RF-02, RF-17, RF-20, RF-22; RN-19 a RN-23.

## 5. Asignación — M03

| Estado | Transición permitida | Guardia |
| --- | --- | --- |
| ASG-COLA (tarea sin asignado) | ASG-ASIGNADA | Seleccionar personal activo, disponible y autorizado. |
| ASG-ASIGNADA | ASG-EN-CURSO | Responsable asignado inicia etapa. |
| ASG-ASIGNADA o ASG-EN-CURSO | ASG-FINALIZADA | Entrega de resultado de etapa persistido. |
| ASG-ASIGNADA o ASG-EN-CURSO | ASG-REASIGNADA | Supervisor autorizado, motivo y nueva tarea única o cola; PD-01. |
| ASG-COLA | ASG-FINALIZADA | Etapa ya resuelta por proceso autorizado, sin tareas huérfanas. |

Una tarea en cola no se cuenta como asignación de un trabajador. Una asignación activa es ASG-ASIGNADA o ASG-EN-CURSO; una por solicitud y etapa. Al reasignar, cerrar la antigua y crear la nueva atómicamente o mantener cola. No perder observaciones, plazo ni historial. Disponibilidad temporal no otorga permisos ni cancela automáticamente tareas existentes. RF-21, RF-23, RF-29; RN-28, RN-29; PD-01.

## 6. Certificación y emisión — M05

| Estado | Significado |
| --- | --- |
| CER-PREPARADO | PDF con identificador y QR incorporados antes de firma. |
| CER-OBSERVADO | Versión rechazada para corrección. |
| CER-RECIBIDO | Resultado firmado recibido en almacenamiento de revisión privado. |
| CER-INVALIDO | Resultado rechazado por validación, sin entrega. |
| CER-VALIDADO | Firma y correspondencia comprobadas; falta publicación durable si corresponde. |
| CER-EMITIDO | Archivo final recuperable y emisión publicada. |
| CER-SUSTITUIDO | Preparación no vigente, conservada para historial. |
| CER-ANULADO | Emisión anulada administrativamente, capacidad futura sujeta a política; no altera bytes firmados. |

| Origen | Evento / responsable | Destino | Guardia |
| --- | --- | --- | --- |
| Sin preparación | Preparar / M05 | CER-PREPARADO | Pago confirmado, acta apta y versión vigente; QR y marca de prueba. |
| CER-PREPARADO | Observar / firmante asignado | CER-OBSERVADO | Motivo; notificar a M03. |
| CER-PREPARADO | Recibir firmado / firmante asignado | CER-RECIBIDO | Carga privada vinculada a preparación y autorización vigente. |
| CER-RECIBIDO | Validación negativa / M05 | CER-INVALIDO | Bloquear emisión; conservar evidencia y permitir corrección/reintento autorizado. |
| CER-RECIBIDO | Validación positiva / M05 | CER-VALIDADO | Firma, certificado, integridad, firmante y correspondencia válidos. |
| CER-VALIDADO | Publicar / M05 | CER-EMITIDO | Archivo final recuperable, hash final, pago y elegibilidad; sin devolución incompatible. |
| CER-PREPARADO o CER-OBSERVADO o CER-INVALIDO | Reemplazar preparación | CER-SUSTITUIDO | Nueva versión y revisión; nunca firmar una versión obsoleta. |
| CER-INVALIDO | Recibir nuevo resultado | CER-RECIBIDO | Misma preparación vigente y no observada; conservar intentos separados. |
| CER-EMITIDO | Descargar / solicitante | CER-EMITIDO | Autorización por recurso; auditar acceso sin alterar PDF. |
| CER-EMITIDO | Anular / autoridad según política futura | CER-ANULADO | No habilitar esta acción en MVP sin política y trazabilidad aprobadas. |

Validar el PDF final, no exigir que su hash sea igual al preparado (la firma modifica el PDF). PIN y clave privada permanecen en herramienta local; si falla almacenamiento, mantener estado recuperable previo y no marcar entrega. Revalidar evidencia necesaria antes de publicar; QR consulta registro, no prueba por sí solo integridad de cualquier copia presentada. RF-06, RF-07, RF-27, RF-31; RN-32 a RN-35; PD-07.

## 7. Devolución — M04

| Estado | Significado |
| --- | --- |
| DEV-EVALUACION | Imposibilidad motivada, revisión de elegibilidad. |
| DEV-DENEGADA | Evaluación negativa motivada; trámite requiere resolución. |
| DEV-AUTORIZADA | Derecho de devolución aprobado; código de uso único habilitado. |
| DEV-COBRADA | Uso confirmado y registrado en caja simulada. |
| DEV-ANULADA | Orden invalidada sin cobro; conservar trazabilidad. |
| DEV-EXPIRADA | Vigencia concluida sin cobro, solo si se aprueba política PD-04. |

| Origen | Evento / responsable | Destino | Guardia |
| --- | --- | --- | --- |
| Sin devolución | Solicitar / operador a M04 | DEV-EVALUACION | Pago confirmado, imposibilidad y evidencia; no emisión incompatible. |
| DEV-EVALUACION | Autorizar / administrador autorizado (PD-04) | DEV-AUTORIZADA | Importe original y beneficiario verificados; código opaco único. |
| DEV-EVALUACION | Denegar / administrador autorizado | DEV-DENEGADA | Motivo; comunicar a M03, sin cerrar automáticamente. |
| DEV-AUTORIZADA | Registrar cobro / cajero | DEV-COBRADA | Beneficiario verificado, orden vigente, uso atómico; sin dinero real. |
| DEV-AUTORIZADA | Anular / autorización específica | DEV-ANULADA | Sin cobro; motivo; solo si política PD-04 aprobada. |
| DEV-AUTORIZADA | Expirar / sistema | DEV-EXPIRADA | Solo según vigencia aprobada; no perder derecho automáticamente. |
| DEV-COBRADA | Repetir cobro | Sin transición | Denegar segundo cobro y auditar (ERR-21). |
| DEV-ANULADA o DEV-EXPIRADA o DEV-DENEGADA | Reevaluar / responsable autorizado | Nueva evaluación vinculada | PD-04; no duplicar derecho ni reactivar código antiguo. |

Reemisión, vigencia y anulación no son capacidades aprobadas para implementar sin resolver PD-04. El código de barras no contiene DNI ni importe como autoridad; el servidor consulta el registro y comprueba derecho único por pago. RF-24 a RF-26; RN-10, RN-36 a RN-39.

## 8. Identidad y notificaciones — estados auxiliares

| Entidad | Estados y transiciones lógicas |
| --- | --- |
| Cuenta ciudadana M01 | Identidad simulada no verificada no habilita alta activa; cuenta pendiente de correo pasa a habilitada al confirmar; deshabilitada deniega sesión y acciones. Confirmación de correo no equivale a sesión completa. |
| Desafío de acceso M01 | Pendiente tras contraseña válida; consumido una vez al validar código; expirado/invalidado ante límite o reemplazo conforme PD-05. Sin sesión completa hasta consumir desafío válido. |
| Recuperación M01 | Token emitido, consumido o expirado/invalidado; respuesta uniforme; revocar sesiones previas según SEG-09. |
| Notificación M06 | Pendiente, disponible en buzón, leída; envío por correo pendiente, enviado al proveedor o fallido/reintento. Entregado al proveedor no garantiza lectura. |

No registrar tokens ni códigos en historial; usar controles de Identity y revisar implementación de consumo único. RF-01, RF-11, RF-15, RF-18, RF-19, RF-34; RN-12, RN-17, RN-18, RN-41; PD-05.

## 9. Casos de aceptación para OpenSpec

| ID | Escenario | Resultado |
| --- | --- | --- |
| ET-01 | Acta no indexada o cuarto cupo | No crear trámite pagable ni orden adicional. |
| ET-02 | Confirmación repetida de pago | Una activación y un plazo original. |
| ET-03 | Pago incierto o tardío | Sin derivación insegura, conciliación conservada. |
| ET-04 | Acta apta | Ruta a preparación y cola de firma sin tarea manual ordinaria. |
| ET-05 | Acta física, personal ausente | Cola persistente; asignación posterior única. |
| ET-06 | Dos asignaciones concurrentes | Una activa por etapa. |
| ET-07 | Observación y subsanación | Misma solicitud y pago; historial y versión nueva. |
| ET-08 | Fuente modificada antes de firmar | Impedir emitir versión obsoleta. |
| ET-09 | Firma inválida o almacenamiento fallido | Sin publicación ni descarga. |
| ET-10 | Emisión y devolución concurrentes | Solo resultado compatible permitido. |
| ET-11 | Dos cobros concurrentes | Un único uso confirmado. |
| ET-12 | Vencimiento | Alerta; no cancelar ni reiniciar plazo. |
| ET-13 | Redescarga autorizada | Mismo PDF firmado, sin cobro. |
| ET-14 | Código de acceso usado o vencido | Sin nueva sesión completa. |
| ET-15 | Fallo de aviso de entrega | Emisión válida permanece; reintento independiente. |

## 10. Decisiones pendientes

PD-01 (asignación y reasignación), PD-02 (reserva, liberación de cupos, cierre y conciliación tardía), PD-03 (cómputo y término de plazo), PD-04 (autoridad de devolución, vigencia y reemisión), PD-05 (desafíos y sesiones), PD-06 (aptitud del catálogo), PD-07 (validación de firma) y PD-10 (mapeo físico) deben cerrarse antes de aplicar cambios dependientes. Como recomendación de demo: liberar cupo al publicar o al autorizar una resolución de devolución, no al descargar o acudir a caja; mantener conciliación financiera independiente. Es una propuesta, no decisión ratificada.
