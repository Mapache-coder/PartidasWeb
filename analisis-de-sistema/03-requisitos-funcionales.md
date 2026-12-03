# 03. Requisitos funcionales — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo, no evidencia de implementación. Arquitectura: monolito modular con ASP.NET Core MVC (.NET 9) en un único proyecto web.

## 1. Propósito y convenciones

Este catálogo desarrolla `requerimientos.md`, `01-actores.md` y `02-historias-de-usuario.md`. Conserva RF-01 a RF-17 del catálogo original y agrega RF-18 a RF-34. Alta: necesaria para el núcleo; Media: prevista para el MVP después del núcleo; Diferida: fuera de la implementación obligatoria. Las prioridades son una propuesta de planificación, no un orden definitivo de cambios OpenSpec. Los parámetros PD-01 a PD-10 siguen pendientes cuando corresponda.

## 2. Catálogo funcional por módulo

### M01. Identidad y acceso

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-01 | Registro y recuperación | Alta | ACT-01, ACT-06, ACT-11 | Registrar ciudadanos contrastando DNI y fecha de emisión con RENIEC simulado; recuperar contraseña mediante correo confirmado. | Datos no coincidentes no verifican identidad; correo confirmado y enlace válido de 30 minutos permiten recuperar acceso; respuesta genérica ante correo desconocido; token usado no funciona. |
| RF-11 | Acceso y sesiones | Alta | ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | Validar credenciales, estado de cuenta y sesión mediante Identity; exigir segundo paso por correo al ciudadano. | Credenciales inválidas o cuenta deshabilitada no acceden; contraseña correcta sola no habilita sesión ciudadana completa; recuperación invalida sesiones anteriores según política. |
| RF-12 | Autorización | Alta | ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | Controlar roles y acceso a cada recurso en servidor. | Cambiar un identificador de recurso no permite acceder a datos ajenos; registro público no asigna roles internos; administrar no concede firma ni caja. |
| RF-18 | Confirmación de correo | Alta | ACT-01, ACT-11 | Enviar token de confirmación al correo registrado y activar acceso ciudadano tras validación. | Token inválido o expirado no confirma; sin correo confirmado no se permite solicitar. |
| RF-19 | Segundo paso por correo | Alta | ACT-01, ACT-11 | Enviar código temporal al correo confirmado después de validar contraseña. | Código correcto habilita sesión; incorrecto, expirado o reutilizado no; reenvíos e intentos limitados. OTP de 6 dígitos, 5 minutos, 5 intentos y 60 segundos entre reenvíos; consumo único. |

### M02. Registro civil

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-02 | Consulta pública | Alta | ACT-01, ACT-02, ACT-09 | Buscar actas indexadas de nacimiento, matrimonio y defunción gratuitamente mediante criterios autorizados. | Resultados mínimos sin PDF ni datos innecesarios; no coincidencia bloquea solicitud y pago sin afirmar inexistencia física. |
| RF-16 | OCR asistido | Diferida | ACT-02, ACT-04 | Conservar OCR con revisión humana como funcionalidad futura, sin Azure Functions obligatorio. | Si se activa en el futuro, muestra fuente y confianza y exige validación humana; carga manual funciona sin OCR. |
| RF-17 | Duplicidad registral | Alta | ACT-02, ACT-04 | Impedir duplicados exactos con clave registral validada y advertir coincidencias de titulares. | Duplicado exacto se bloquea incluso concurrentemente; coincidencia parcial requiere revisión sin fusión automática; clave de demo tipo, número y año; alcance histórico pendiente. |
| RF-20 | Digitalización y verificación | Alta | ACT-02 | Localizar actas físicas de los tres tipos, escanear o cargar archivo y verificar correspondencia y calidad. | Archivo privado conserva origen, operador, fecha, versión y hash; solo documento verificado y apto puede reutilizarse automáticamente. |

### M03. Gestión de trámites

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-03 | Solicitud directa y cupos | Alta | ACT-01 | Crear solicitud de una partida indexada sin escrito formal, con una copia y un pago independiente; máximo tres activas totales por ciudadano. | Se guarda confirmación previa al pago y solicitante; reserva de 15 minutos; con tres activas o reservas vigentes se bloquea otra; concurrencia por último cupo permite solo una. |
| RF-05 | Evaluación municipal | Alta | ACT-02 | Revisar solicitudes asignadas y registrar aprobación, observación o imposibilidad motivada. | Solo operador autorizado sobre la solicitud; decisión conserva actor, fecha y motivo; imposibilidad sin solución deriva a evaluación de devolución. |
| RF-14 | Subsanación | Alta | ACT-01, ACT-02 | Registrar observaciones subsanables y recibir correcciones del solicitante con evidencia versionada. | Solo interesado autorizado responde; retorna a revisión sin nuevo pago; no se extiende automáticamente el plazo general. |
| RF-21 | Asignación automática | Alta | ACT-02, ACT-03, ACT-04 | Asignar solicitudes y documentos a personal activo, disponible y autorizado según ruta de atención. | Una única asignación activa por etapa; ausencia de personal deja trámite en cola; historial de asignación; menor carga activa, empate por mayor tiempo sin asignación y atención por vencimiento. |
| RF-22 | Derivación directa | Alta | ACT-03, ACT-02 | Después del pago confirmado, preparar automáticamente acta digitalizada, verificada y apta y dirigirla al firmante. | Acta física, no verificada o no apta requiere intervención del operador; ruta directa no omite revisión del firmante. |
| RF-23 | Seguimiento y plazo | Alta | ACT-01, ACT-02, ACT-03, ACT-04 | Mostrar historial y estado de trámites, controlar 48 horas consecutivas desde pago confirmado y alertar vencimiento. | Ciudadano ve solo sus trámites; fecha límite registrada una vez, alertas a las 24 y 36 horas, sin reinicio por subsanación ni cancelación por vencimiento. |
| RF-33 | Solicitud de terceros | Alta | ACT-01 | Permitir solicitar actas propias o de terceros permitidos, diferenciando solicitante de titular. | Se registra quién solicita; acta restringida o no indexada no habilita solicitud; no concede acceso a trámites de terceros. |

### M04. Gestión financiera

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-04 | Pago SAT simulado | Alta | ACT-01, ACT-05 | Generar orden con tarifa única inicial S/ 13.40 calculada en servidor, validar y conciliar confirmación simulada. | Importe manipulado no se acepta; confirmación repetida no duplica cobro ni trámite; sin pago confirmado no se deriva. |
| RF-24 | Evaluación y autorización de devolución | Alta | ACT-02, ACT-04 | Evaluar devolución excepcional de solicitud pagada sin solución; registrar motivo, beneficiario e importe original. | No se devuelve trámite sin pago confirmado; administrador con permiso explícito autoriza y caja consume una sola vez; autorización queda auditada. |
| RF-25 | Orden de devolución | Alta | ACT-01, ACT-04 | Generar y permitir descargar orden autorizada con código Code 128 opaco de uso único y datos mínimos de beneficiario e importe. | Orden marcada como prueba sin valor monetario; solo beneficiario autorizado descarga; no crea dinero real. |
| RF-26 | Caja SAT simulada | Alta | ACT-10 | Consultar orden por código, verificar identidad, importe y estado y registrar devolución ficticia. | Código desconocido, no autorizado o usado se rechaza; dos intentos concurrentes permiten un solo registro exitoso. |
| RF-32 | Comprobante de pago | Alta | ACT-01, ACT-05 | Consultar estado de pago y comprobante simulado de cada solicitud. | Solo solicitante autorizado; conserva importe histórico; estado incierto no aparece confirmado. |

### M05. Certificación y entrega

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-06 | Firma simulada | Alta | ACT-03 | Revisar PDF ficticio y aprobar con «Firmar documento» mediante POST autenticado y antifalsificación. | Firmante asignado, versión vigente, pago confirmado y ausencia de devolución incompatible. Registrar modo SIMULADO, actor interno, fecha, versión y correlación. El reintento produce una sola emisión. |
| RF-07 | Emisión y descarga | Alta | ACT-01, ACT-03 | Preparar PDF con QR y leyenda «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL». | Calcular SHA-256 de bytes finales, guardar en privado y publicar solo tras comprobar recuperación e integridad. Descarga y redescarga autorizadas, sin nuevo cobro. |
| RF-27 | Verificación pública | Alta | ACT-08, ACT-09 | Consultar por QR o código de emisión de prueba. | Mostrar solo estado y modo SIMULADO, sin titular ni PDF. Desconocido o anulado no figura disponible. Una consulta QR no valida los bytes de un archivo arbitrario. |
| RF-31 | Observación de firma | Alta | ACT-03, ACT-02 | El firmante asignado devuelve el preparado con motivo para corrección. | Conservar versión e historial; bloquear entrega del observado y exigir revisión y aprobación de la nueva versión. |

### M06. Comunicaciones

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-15 | Notificaciones internas | Alta | ACT-01, ACT-02, ACT-03, ACT-04 | Mostrar avisos de estado, acciones requeridas, entrega, devolución y riesgo de vencimiento según rol. | Avisos disponibles aunque no se consulten; fallo de aviso no revierte estado confirmado del trámite. |
| RF-34 | Correo transaccional | Alta | ACT-11, ACT-01 | Entregar mensajes de confirmación, segundo paso y recuperación mediante proveedor intercambiable. | Fallo de envío no confirma correo ni concede sesión; reintentos limitados, sin registrar secretos; Mailpit local y proveedor autorizado en Azure por verificar. |

### M07. Asistencia inteligente

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-28 | Asistente inteligente | Media | ACT-01, ACT-09, ACT-12 | Orientar sobre requisitos, tarifa, plazos y navegación mediante conocimiento controlado y proveedor Azure si está disponible. | No aprueba, cobra ni firma; no accede libremente a datos registrales; si falla proveedor se muestra orientación de respaldo. |

### M08. Administración y control

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-08 | Reportes | Media | ACT-02, ACT-04 | Consultar reportes de volumen, estados, tiempos, pagos, devoluciones y digitalización según permisos. | Filtros de periodo y tipo aplicados; datos coherentes con registros; acceso auditado. |
| RF-09 | Indicadores | Media | ACT-02, ACT-04 | Presentar indicadores de operación con reglas de cálculo y periodo identificables. | Cada indicador tiene definición, periodo y fuente; no confunde pagos simulados con recaudación real. |
| RF-10 | Exportación de reportes | Diferida | ACT-02, ACT-04 | Conservar la posibilidad de exportar reportes filtrados como alcance posterior sujeto a aprobación. | Si se incorpora, respeta filtros y permisos y registra usuario, fecha y exportación; no bloquea MVP. |
| RF-13 | Auditoría | Alta | ACT-04 | Registrar acciones relevantes de todos los perfiles, búsquedas, asignaciones, pagos, firma y devoluciones. | Evento incluye actor o contexto anónimo, fecha, recurso, acción, resultado y correlación; no incluye contraseñas, PIN, códigos ni datos excesivos. |
| RF-29 | Configuración y personal | Alta | ACT-04 | Gestionar cuentas institucionales, permisos y disponibilidad. Mostrar la tarifa inicial; la facultad de cambiarla sigue pendiente. | Roles institucionales solo por vía autorizada; cambios auditados; tarifa histórica no cambia; disponibilidad afecta nuevas asignaciones. |

### Transversal. Presentación transversal

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-30 | Tema y navegación | Media | ACT-01, ACT-02, ACT-03, ACT-04, ACT-08, ACT-09, ACT-10 | Ofrecer vistas responsivas con tema claro verde petróleo y blanco, tema oscuro morado y navegación según permisos. | Recorridos legibles en ambos temas; cambio de tema no altera datos ni permisos. |

## 3. Trazabilidad con requisitos generales e historias

| ID | Requisitos generales | Historias de usuario |
| --- | --- | --- |
| RF-01 | REQ-RC-01 | HU-13 |
| RF-02 | REQ-RC-02 | HU-01 |
| RF-03 | REQ-RC-12 | HU-02, HU-17 |
| RF-04 | REQ-RC-13 | HU-03, HU-32 |
| RF-05 | REQ-RC-06, REQ-RC-16 | HU-04, HU-23 |
| RF-06 | REQ-RC-07 | HU-05, HU-31 |
| RF-07 | REQ-RC-08 | HU-06 |
| RF-08 | REQ-RC-18 | HU-07 |
| RF-09 | REQ-RC-18 | HU-07, HU-22 |
| RF-10 | REQ-RC-18, REQ-RC-10 | HU-07 |
| RF-11 | REQ-RC-01, REQ-RC-11 | HU-08, HU-13, HU-16 |
| RF-12 | REQ-RC-11 | HU-08, HU-17 |
| RF-13 | REQ-RC-10 | HU-08 |
| RF-14 | REQ-RC-06, REQ-RC-09, REQ-RC-15 | HU-09, HU-10 |
| RF-15 | REQ-RC-09, REQ-RC-15 | HU-11, HU-22 |
| RF-16 | REQ-RC-04 | HU-12 |
| RF-17 | REQ-RC-05 | HU-14 |
| RF-18 | REQ-RC-01 | HU-15 |
| RF-19 | REQ-RC-01 | HU-16 |
| RF-20 | REQ-RC-03 | HU-20 |
| RF-21 | REQ-RC-14 | HU-18, HU-19 |
| RF-22 | REQ-RC-14, REQ-RC-07 | HU-19, HU-04 |
| RF-23 | REQ-RC-15, REQ-RC-08 | HU-21, HU-22 |
| RF-24 | REQ-RC-16 | HU-23, HU-24 |
| RF-25 | REQ-RC-16 | HU-25 |
| RF-26 | REQ-RC-16 | HU-26 |
| RF-27 | REQ-RC-08 | HU-27 |
| RF-28 | REQ-RC-17 | HU-28 |
| RF-29 | REQ-RC-11, REQ-RC-18 | HU-08, HU-29 |
| RF-30 | REQ-RC-19 | HU-30 |
| RF-31 | REQ-RC-06, REQ-RC-07 | HU-31 |
| RF-32 | REQ-RC-13 | HU-32 |
| RF-33 | REQ-RC-12 | HU-17 |
| RF-34 | REQ-RC-01 | HU-13, HU-15, HU-16 |

Las referencias CU, AC, RC, SEG, ERR y AUD del catálogo anterior serán reconciliadas cuando se actualicen sus documentos. No se asignan identificadores de casos de uso nuevos todavía. RF-16 conserva su relación histórica con CU-08; la digitalización manual se especifica ahora en RF-20. RF-10 conserva su identificador sin convertir la exportación en requisito obligatorio.

## 4. Reglas transversales

- Aplicar autorización por rol y recurso a toda operación protegida, incluidos accesos directos por URL.
- Auditar decisiones y cambios relevantes sin almacenar credenciales ni datos innecesarios.
- Una partida, una copia, un pago; máximo tres solicitudes activas totales por ciudadano. Tarifa única inicial S/ 13.40, sin clasificación internacional.
- No permitir solicitudes ni pagos de registros no indexados; una ausencia de coincidencia no prueba inexistencia física.
- Mantener estados independientes de solicitud, pago, documento y devolución. Sus transiciones se detallarán en el documento correspondiente.
- Usar exclusivamente datos ficticios, SAT y RENIEC simulados, documentos de prueba y devoluciones sin valor monetario.
- Reutilizar la fixture inicial de 134 actas ficticias y 100 PDF. La aptitud se comprueba aparte y el perfil de 1.000 actas queda reservado para capacidad, según [los datos de prueba](19-datos-de-prueba.md#2-perfiles-de-datos-de-prueba).
- Controlar cupos, confirmaciones, asignaciones y devoluciones en servidor con operaciones atómicas o mecanismos equivalentes.
- No exigir Redis, OCR, integración municipal real ni PDF/A sin validación técnica.

La planificación aprobada amplía RF-02, RF-03, RF-13, RF-17, RF-20, RF-30 y RF-33 con búsqueda autenticada por DNI y año, administración de metadatos, importación y privacidad. Los detalles de catálogo, atención, pagos, certificación, seguridad, interfaz y despliegue se consultan en el [backlog aprobado](../preparacion-openspec/backlog-pruebas-manuales.md) y su [roadmap](../preparacion-openspec/roadmap-v2.md).

## 5. Escenarios mínimos de prueba

| Escenario | RF | Resultado esperado |
| --- | --- | --- |
| Registro con datos de DNI no coincidentes | RF-01 | Identidad no verificada. |
| Correo sin confirmar | RF-18 | No se permite solicitar. |
| Contraseña correcta y código incorrecto | RF-11, RF-19 | Sin sesión completa. |
| Recuperación con correo inexistente o token usado | RF-01 | Respuesta genérica; token usado rechazado. |
| Acta no indexada | RF-02, RF-03 | No se crea orden de pago. |
| Tres solicitudes activas o dos peticiones por último cupo | RF-03 | Nunca se supera el límite. |
| Confirmación duplicada o importe manipulado | RF-04 | Sin segundo procesamiento ni confirmación incorrecta. |
| Acta apta y pago confirmado | RF-22 | Derivación directa a revisión de firma. |
| Acta física sin operador disponible | RF-20, RF-21 | Trámite permanece en cola. |
| Firma inválida o documento alterado | RF-06, RF-07 | Descarga no habilitada. |
| Descarga por otro ciudadano | RF-12, RF-07 | Acceso denegado. |
| Dos cobros simultáneos de una devolución | RF-26 | Un único registro exitoso. |
| IA no disponible | RF-28 | Orientación de respaldo. |
| Cambio de tema | RF-30 | Se conserva navegación y permisos. |

## 6. Decisiones pendientes y transición

Las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md) fijan el alcance objetivo y los pendientes residuales. Mantener S/ 13.40 en la demo. Conciliar un pago incierto antes del cierre; liberar cupo al publicar, cerrar sin pago conciliado o completar la devolución. La autorización o anulación de una devolución sin cobro mantiene el cupo. La recuperación usa contraseña mínima de 12 caracteres y revoca las sesiones previas. RF-10 y RF-16 quedan diferidos.
