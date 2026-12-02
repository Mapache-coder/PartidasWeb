# 03. Requisitos funcionales — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo, no evidencia de implementación. Arquitectura: monolito modular con ASP.NET Core MVC (.NET 9) en un único proyecto web.

## 1. Propósito y convenciones

Este catálogo desarrolla `requerimientos.md`, `01-actores.md` y `02-historias-de-usuario.md`. Conserva RF-01 a RF-17 del catálogo original y agrega RF-18 a RF-34. Alta: necesaria para el núcleo; Media: prevista para el MVP después del núcleo; Diferida: fuera de la implementación obligatoria. Las prioridades son una propuesta de planificación, no un orden definitivo de cambios OpenSpec. Los parámetros PD-01 a PD-10 siguen pendientes cuando corresponda.

## 2. Catálogo funcional por módulo

### M01. Identidad y acceso

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-01 | Registro y recuperación | Alta | ACT-01, ACT-06, ACT-11 | Registrar ciudadanos contrastando DNI y fecha de emisión con RENIEC simulado; recuperar contraseña mediante correo confirmado. | Datos no coincidentes no verifican identidad; correo confirmado y enlace temporal válido permiten recuperar acceso; respuesta genérica ante correo desconocido; token usado no funciona. |
| RF-11 | Acceso y sesiones | Alta | ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | Validar credenciales, estado de cuenta y sesión mediante Identity; exigir segundo paso por correo al ciudadano. | Credenciales inválidas o cuenta deshabilitada no acceden; contraseña correcta sola no habilita sesión ciudadana completa; recuperación invalida sesiones anteriores según política. |
| RF-12 | Autorización | Alta | ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | Controlar roles y acceso a cada recurso en servidor. | Cambiar un identificador de recurso no permite acceder a datos ajenos; registro público no asigna roles internos; administrar no concede firma ni caja. |
| RF-18 | Confirmación de correo | Alta | ACT-01, ACT-11 | Enviar token de confirmación al correo registrado y activar acceso ciudadano tras validación. | Token inválido o expirado no confirma; sin correo confirmado no se permite solicitar. |
| RF-19 | Segundo paso por correo | Alta | ACT-01, ACT-11 | Enviar código temporal al correo confirmado después de validar contraseña. | Código correcto habilita sesión; incorrecto, expirado o reutilizado no; reenvíos e intentos limitados. Valores concretos pendientes PD-05. |

### M02. Registro civil

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-02 | Consulta pública | Alta | ACT-01, ACT-02, ACT-09 | Buscar actas indexadas de nacimiento, matrimonio y defunción gratuitamente mediante criterios autorizados. | Resultados mínimos sin PDF ni datos innecesarios; no coincidencia bloquea solicitud y pago sin afirmar inexistencia física. |
| RF-16 | OCR asistido | Diferida | ACT-02, ACT-04 | Conservar OCR con revisión humana como funcionalidad futura, sin Azure Functions obligatorio. | Si se activa en el futuro, muestra fuente y confianza y exige validación humana; carga manual funciona sin OCR. |
| RF-17 | Duplicidad registral | Alta | ACT-02, ACT-04 | Impedir duplicados exactos con clave registral validada y advertir coincidencias de titulares. | Duplicado exacto se bloquea incluso concurrentemente; coincidencia parcial requiere revisión sin fusión automática; clave definitiva pendiente PD-06. |
| RF-20 | Digitalización y verificación | Alta | ACT-02 | Localizar actas físicas de los tres tipos, escanear o cargar archivo y verificar correspondencia y calidad. | Archivo privado conserva origen, operador, fecha, versión y hash; solo documento verificado y apto puede reutilizarse automáticamente. |

### M03. Gestión de trámites

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-03 | Solicitud directa y cupos | Alta | ACT-01 | Crear solicitud de una partida indexada sin escrito formal, con una copia y un pago independiente; máximo tres activas totales por ciudadano. | Se guarda confirmación previa al pago y solicitante; con tres activas se bloquea otra; concurrencia por último cupo permite solo una. |
| RF-05 | Evaluación municipal | Alta | ACT-02 | Revisar solicitudes asignadas y registrar aprobación, observación o imposibilidad motivada. | Solo operador autorizado sobre la solicitud; decisión conserva actor, fecha y motivo; imposibilidad sin solución deriva a evaluación de devolución. |
| RF-14 | Subsanación | Alta | ACT-01, ACT-02 | Registrar observaciones subsanables y recibir correcciones del solicitante con evidencia versionada. | Solo interesado autorizado responde; retorna a revisión sin nuevo pago; no se extiende automáticamente el plazo general. |
| RF-21 | Asignación automática | Alta | ACT-02, ACT-03, ACT-04 | Asignar solicitudes y documentos a personal activo, disponible y autorizado según ruta de atención. | Una única asignación activa por etapa; ausencia de personal deja trámite en cola; historial de asignación; algoritmo específico pendiente PD-01. |
| RF-22 | Derivación directa | Alta | ACT-03, ACT-02 | Después del pago confirmado, preparar automáticamente acta digitalizada, verificada y apta y dirigirla al firmante. | Acta física, no verificada o no apta requiere intervención del operador; ruta directa no omite revisión del firmante. |
| RF-23 | Seguimiento y plazo | Alta | ACT-01, ACT-02, ACT-03, ACT-04 | Mostrar historial y estado de trámites, controlar máximo dos días calendario desde pago y alertar vencimiento. | Ciudadano ve solo sus trámites; fecha límite calculada según política aprobada; vencimiento no cancela automáticamente; 48 horas es propuesta PD-03. |
| RF-33 | Solicitud de terceros | Alta | ACT-01 | Permitir solicitar actas propias o de terceros permitidos, diferenciando solicitante de titular. | Se registra quién solicita; acta restringida o no indexada no habilita solicitud; no concede acceso a trámites de terceros. |

### M04. Gestión financiera

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-04 | Pago SAT simulado | Alta | ACT-01, ACT-05 | Generar orden con tarifa única inicial S/ 13.40 calculada en servidor, validar y conciliar confirmación simulada. | Importe manipulado no se acepta; confirmación repetida no duplica cobro ni trámite; sin pago confirmado no se deriva. |
| RF-24 | Evaluación y autorización de devolución | Alta | ACT-02, ACT-04 | Evaluar devolución excepcional de solicitud pagada sin solución; registrar motivo, beneficiario e importe original. | No se devuelve trámite sin pago confirmado; aprobación separada de caja propuesta PD-04; autorización queda auditada. |
| RF-25 | Orden de devolución | Alta | ACT-01, ACT-04 | Generar y permitir descargar orden autorizada con código de barras único y datos mínimos de beneficiario e importe. | Orden marcada como prueba sin valor monetario; solo beneficiario autorizado descarga; no crea dinero real. |
| RF-26 | Caja SAT simulada | Alta | ACT-10 | Consultar orden por código, verificar identidad, importe y estado y registrar devolución ficticia. | Código desconocido, no autorizado o usado se rechaza; dos intentos concurrentes permiten un solo registro exitoso. |
| RF-32 | Comprobante de pago | Alta | ACT-01, ACT-05 | Consultar estado de pago y comprobante simulado de cada solicitud. | Solo solicitante autorizado; conserva importe histórico; estado incierto no aparece confirmado. |

### M05. Certificación y entrega

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-06 | Firma digital | Alta | ACT-03, ACT-07 | Revisar y firmar PDF de prueba mediante DNIe y lector; validar certificado, firma, integridad y correspondencia con el preparado. | Archivo inválido, alterado o no correspondiente no se emite; PIN y clave privada no se almacenan; solo firmante autorizado. |
| RF-07 | Emisión y descarga | Alta | ACT-01, ACT-03 | Preparar PDF con QR antes de firmar y habilitar descarga del archivo firmado e íntegro. | Solo solicitante autorizado descarga su emisión; redescarga no cobra de nuevo; archivo no se modifica tras firma; formato PDF/A no se exige sin prueba de compatibilidad. |
| RF-27 | Verificación pública | Alta | ACT-08, ACT-09 | Consultar emisión mediante QR o código y mostrar información mínima sobre autenticidad y estado. | Código desconocido o emisión anulada no figura válida; consulta no expone PDF; distingue registro de emisión de validación criptográfica del archivo presentado. |
| RF-31 | Observación de firma | Alta | ACT-03, ACT-02 | Devolver documento preparado con motivo de observación y permitir corrección antes de nueva revisión. | No se libera PDF observado; queda historial de versiones y decisiones; nueva firma válida requerida. |

### M06. Comunicaciones

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-15 | Notificaciones internas | Alta | ACT-01, ACT-02, ACT-03, ACT-04 | Mostrar avisos de estado, acciones requeridas, entrega, devolución y riesgo de vencimiento según rol. | Avisos disponibles aunque no se consulten; fallo de aviso no revierte estado confirmado del trámite. |
| RF-34 | Correo transaccional | Alta | ACT-11, ACT-01 | Entregar mensajes de confirmación, segundo paso y recuperación mediante proveedor intercambiable. | Fallo de envío no confirma correo ni concede sesión; reintentos limitados, sin registrar secretos; proveedor concreto pendiente PD-05. |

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
| RF-29 | Configuración y personal | Alta | ACT-04 | Gestionar cuentas institucionales, permisos, disponibilidad y tarifa única inicial. | Roles institucionales solo por vía autorizada; cambios auditados; tarifa histórica no cambia; disponibilidad afecta nuevas asignaciones. |

### Transversal. Presentación transversal

| ID | Función | Prioridad | Actores | Requisito | Criterio de aceptación |
| --- | --- | --- | --- | --- | --- |
| RF-30 | Tema y navegación | Media | ACT-01, ACT-02, ACT-03, ACT-04, ACT-08, ACT-09, ACT-10 | Ofrecer vistas moradas minimalistas, responsivas, con tema claro y oscuro y navegación según permisos. | Recorridos legibles en ambos temas; cambio de tema no altera datos ni permisos. |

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
- Conservar digitalización para pendientes y correcciones. El 75 % digitalizado es un supuesto de demostración, no inventario real.
- Controlar cupos, confirmaciones, asignaciones y devoluciones en servidor con operaciones atómicas o mecanismos equivalentes.
- No exigir Redis, OCR, integración municipal real ni PDF/A sin validación técnica.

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

- PD-01: algoritmo exacto, desempate, reasignación y cola de personal.
- PD-02: reserva de cupos, expiración de órdenes y pagos tardíos.
- PD-03: interpretación operativa del plazo de dos días calendario, alertas y tratamiento de subsanaciones.
- PD-04: aprobación de devolución, formato Code 128 candidato y verificación en caja.
- PD-05: vigencia y límites de tokens, códigos y proveedor de correo.
- PD-06: clave registral definitiva, campos de búsqueda y restricciones de consulta.
- PD-07: herramienta de firma, formato PDF y validación de certificado e integridad.
- PD-08 a PD-10: proveedor IA, infraestructura, calidad y revisión del código heredado.

La implementación no debe anticipar estas decisiones como políticas institucionales confirmadas. Los casos de uso, matriz de permisos, reglas de negocio y estados deberán concretarlas antes de aplicar cambios dependientes. No se ha ejecutado el validador documental del repositorio ni revisado código fuente. Los documentos anteriores pueden conservar referencias incompatibles durante la transición.
