# 08. Casos de uso — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. Conserva CU-01 a CU-08 del original (CU-08 incorpora digitalización manual; OCR diferido) y agrega CU-09 a CU-18. Los estados se expresan como etiquetas conceptuales hasta consolidar `16-estados-y-transiciones.md`. No se presuponen enums, migraciones ni implementación existente.

## 1. Condiciones transversales

- Una municipalidad (Huamanga), datos ficticios, SAT y RENIEC simulados; aprobación simulada del PDF ficticio. Ninguna operación tiene valor monetario o registral oficial.
- Una partida indexada, una copia, un pago independiente, tarifa única inicial S/ 13.40; tres solicitudes activas totales por ciudadano; confirmar datos e importe antes del pago. No existe selección internacional ni escrito formal.
- Toda acción protegida valida rol y recurso en servidor. El solicitante puede ser distinto del titular. Registrar decisiones, versiones, actor, instante UTC, resultado y correlación; no guardar secretos.
- El plazo es de 48 horas consecutivas desde el pago confirmado. Alertar a las 24 y 36 horas, sin reiniciar por subsanación ni cancelar por vencimiento.
- Aplican las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md). Consultar sus detalles residuales y los errores del documento 09.

## 2. Catálogo de casos de uso

| ID | Caso de uso | Actor principal / apoyo | Precondición | Resultado | RF |
| --- | --- | --- | --- | --- | --- |
| CU-01 | Consultar y solicitar copia | ACT-01, ACT-09 | Consulta pública; para solicitar, cuenta ciudadana habilitada y sesión completa. | Solicitud propia pendiente de pago, o consulta sin solicitud. | RF-02, RF-03, RF-12, RF-33 |
| CU-02 | Procesar pago de tasa | ACT-01, ACT-05 | Solicitud propia pendiente de pago, cupo y tarifa asociados. | Pago confirmado una vez y trámite apto para CU-10; o pago no confirmado. | RF-04, RF-32 |
| CU-03 | Evaluar solicitud y duplicidad | ACT-02 | Pago confirmado y solicitud asignada al operador autorizado. | Aprobación para firma, observación o imposibilidad motivada. | RF-05, RF-14, RF-17 |
| CU-04 | Aprobar y entregar copia simulada | ACT-03, ACT-01 | Pago confirmado, preparación vigente, firmante asignado y sin devolución incompatible. | Una emisión de prueba disponible y auditable. | RF-06, RF-07, RF-31 |
| CU-05 | Consultar reportes e indicadores | ACT-02, ACT-04 | Usuario con permisos y ámbito de reporte. | Reporte reproducible, filtrado y auditado. | RF-08, RF-09, RF-10 |
| CU-06 | Administrar acceso y auditoría | ACT-04 | Sesión institucional y permiso administrativo específico. | Cuenta, rol o consulta de auditoría autorizados y registrados. | RF-11, RF-12, RF-13, RF-29 |
| CU-07 | Gestionar subsanaciones y alertas | ACT-02, ACT-01 | Solicitud pagada con observación corregible registrada. | Respuesta versionada y retorno a revisión o alerta de vencimiento. | RF-14, RF-15, RF-23 |
| CU-08 | Digitalizar y verificar acta (OCR diferido) | ACT-02 | Acta indexada de cualquiera de los tres tipos; fuente autorizada y solicitud asignada o permiso de mantenimiento. | Versión digital privada verificada o pendiente de corrección. | RF-16, RF-17, RF-20 |
| CU-09 | Registrar, confirmar correo, acceder y recuperar contraseña | ACT-01, ACT-06, ACT-11; personal institucional | Registro ciudadano público o cuenta existente; proveedor de correo configurado para pruebas. | Cuenta confirmada o sesión autorizada; recuperación segura cuando corresponda. | RF-01, RF-11, RF-12, RF-18, RF-19, RF-34 |
| CU-10 | Derivar y asignar automáticamente | Sistema; ACT-02, ACT-03, ACT-04 | Pago confirmado o retorno de una etapa autorizada. | Una asignación activa por etapa, o cola persistente. | RF-21, RF-22, RF-05 |
| CU-11 | Consultar seguimiento y controlar plazos | ACT-01, ACT-02, ACT-03, ACT-04 | Solicitud existente y acceso al ámbito propio o institucional autorizado. | Estado, historial, plazo y alertas visibles. | RF-23, RF-15, RF-09 |
| CU-12 | Evaluar devolución y emitir orden | ACT-02, ACT-04, ACT-01 | Solicitud pagada, imposibilidad de emisión motivada y sin solución. | Orden única autorizada de devolución ficticia, descargable por beneficiario; o decisión motivada. | RF-24, RF-25, RF-05 |
| CU-13 | Registrar devolución en caja SAT simulada | ACT-10 | Cajero autorizado y orden presentada por beneficiario. | Devolución simulada registrada una sola vez. | RF-26 |
| CU-14 | Verificar emisión pública | ACT-08, ACT-09 | Referencia pública o QR de emisión. | Resultado mínimo de consulta de emisión, sin acceso al documento. | RF-27 |
| CU-15 | Consultar al asistente inteligente | ACT-09, ACT-01, ACT-12 | Portal disponible; conocimiento municipal autorizado. | Orientación sobre reglas y navegación, sin ejecutar trámites. | RF-28 |
| CU-16 | Gestionar disponibilidad y consultar tarifa | ACT-04 | Permiso administrativo específico. | Disponibilidad trazable; tarifa de S/ 13.40 sin cambio autorizado. | RF-29 |
| CU-17 | Utilizar tema y navegación | ACT-01, ACT-02, ACT-03, ACT-04, ACT-08, ACT-09, ACT-10 | Acceso a vista pública o área autorizada. | Tema claro u oscuro aplicado sin cambio de permisos ni datos. | RF-30 |
| CU-18 | Consultar comprobante y estado de pago | ACT-01, ACT-05 | Solicitud propia con orden asociada. | Estado y comprobante simulado accesibles al solicitante. | RF-32, RF-04 |

## 3. Flujos principales, alternativos y excepcionales

### CU-01. Consultar y solicitar copia

**Actor:** ACT-01, ACT-09.

**Precondición:** Consulta pública; para solicitar, cuenta ciudadana habilitada y sesión completa.

**Flujo principal:**

1. Seleccionar tipo de acta y proporcionar criterios autorizados.
2. Consultar el índice y mostrar coincidencias mínimas.
3. Elegir una partida permitida e iniciar sesión si corresponde (CU-09).
4. Verificar elegibilidad y cupos en servidor, obtener tarifa vigente.
5. Mostrar confirmación de datos, una copia e importe.
6. Al confirmar, reservar cupo de forma atómica por 15 minutos y crear solicitud propia pendiente de pago.
7. Continuar a CU-02.

**Flujos alternativos y excepciones:**

- Sin coincidencia o restringida: no crear solicitud ni pago (ERR-15).
- Tres activas o carrera por último cupo: bloquear excedente (ERR-16).
- Datos incorrectos: permitir corrección (ERR-01).
- Duplicado de solicitud activa del mismo ciudadano: prevención propuesta PD-02.
- Cancelar antes de confirmar no genera cobro.

**Postcondición:** Solicitud propia pendiente de pago, o consulta sin solicitud.

**Trazabilidad:** RF-02, RF-03, RF-12, RF-33.

### CU-02. Procesar pago de tasa

**Actor:** ACT-01, ACT-05.

**Precondición:** Solicitud propia pendiente de pago, cupo y tarifa asociados.

**Flujo principal:**

1. Mostrar importe histórico y crear o recuperar orden asociada.
2. Enviar al SAT simulado sin dinero ni tarjetas reales.
3. Recibir resultado y contrastar orden, solicitud, importe y moneda.
4. Registrar confirmación y efecto de trámite de forma idempotente.
5. Establecer inicio del plazo y activar derivación CU-10.
6. Habilitar comprobante simulado (CU-18).

**Flujos alternativos y excepciones:**

- Rechazado: mantener pendiente según política de orden (ERR-17).
- Incierto: consultar misma orden antes de repetir (ERR-03, ERR-09).
- Confirmación repetida: devolver resultado anterior (ERR-08).
- Importe o referencia distintos: bloquear avance y conciliar.
- Orden expirada o confirmación tardía: conciliar antes de cerrar, sin superar tres cupos ni derivar un pago incierto.

**Postcondición:** Pago confirmado una vez y trámite apto para CU-10; o pago no confirmado.

**Trazabilidad:** RF-04, RF-32.

### CU-03. Evaluar solicitud y duplicidad

**Actor:** ACT-02.

**Precondición:** Pago confirmado y solicitud asignada al operador autorizado.

**Flujo principal:**

1. Abrir bandeja y solicitud asignada.
2. Cotejar registro y versión documental.
3. Si requiere digitalización, ejecutar CU-08.
4. Distinguir clave registral duplicada de coincidencia parcial.
5. Registrar decisión y versión revisada.
6. Si es apta, remitir a firma mediante CU-10.

**Flujos alternativos y excepciones:**

- Duplicado exacto: bloquear confirmación registral (ERR-04).
- Coincidencia parcial: revisar sin fusionar automáticamente (ERR-10).
- Observación subsanable: CU-07.
- Imposibilidad sin solución: registrar motivo y derivar CU-12.
- No asignada: denegar (ERR-02).

**Postcondición:** Aprobación para firma, observación o imposibilidad motivada.

**Trazabilidad:** RF-05, RF-14, RF-17.

### CU-04. Firmar y entregar copia

**Actores:** ACT-03 y ACT-01.

**Precondición:** Preparación vigente, pago confirmado, firmante asignado y ausencia de devolución incompatible.

1. Preparar PDF ficticio con QR y leyenda «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL».
2. Revisar el PDF. Si se observa, registrar motivo y devolver a preparación. Revisar otra vez la nueva versión.
3. Pulsar «Firmar documento». M05 verifica en POST la antifalsificación, rol, recurso, asignación y versión, y revalida pago y devolución.
4. Registrar aprobación SIMULADO, actor interno, fecha, versión y correlación. Calcular SHA-256 de bytes finales, guardar en privado y comprobar recuperación. Publicar una sola emisión de forma idempotente.
5. Habilitar descarga al solicitante e informar a M03 y M06. Liberar cupo al publicar; una falla de aviso conserva la emisión.

**Excepciones:** ERR-02, ERR-19 y ERR-20. Una falla de almacenamiento o persistencia mantiene bloqueada la descarga. DNIe, ReFirma y certificado de prueba quedan fuera del flujo obligatorio.

**Trazabilidad:** RF-06, RF-07, RF-31.

### CU-05. Consultar reportes e indicadores

**Actor:** ACT-02, ACT-04.

**Precondición:** Usuario con permisos y ámbito de reporte.

**Flujo principal:**

1. Seleccionar periodo, tipo y estado.
2. Consultar solicitudes y resultados dentro del ámbito autorizado.
3. Calcular indicadores con periodo, corte y definiciones visibles.
4. Mostrar resultados y auditar consulta.

**Flujos alternativos y excepciones:**

- Sin permiso: ERR-02.
- Sin datos: mostrar cero o sin muestra según indicador.
- Exportación RF-10 diferida: no exigir en MVP.
- Si se habilita, preservar filtros y permisos.

**Postcondición:** Reporte reproducible, filtrado y auditado.

**Trazabilidad:** RF-08, RF-09, RF-10.

### CU-06. Administrar acceso y auditoría

**Actor:** ACT-04.

**Precondición:** Sesión institucional y permiso administrativo específico.

**Flujo principal:**

1. Consultar cuentas institucionales y roles.
2. Crear, actualizar o deshabilitar mediante operación autorizada.
3. Validar permisos sin aceptar roles desde autorregistro público.
4. Consultar auditoría por filtros y ámbito.
5. Registrar decisión y resultado.

**Flujos alternativos y excepciones:**

- No conceder automáticamente firma ni caja.
- Permiso insuficiente: ERR-02.
- Cambio inválido: ERR-26.
- Acceso a auditoría no revela tokens, PIN ni contraseñas.

**Postcondición:** Cuenta, rol o consulta de auditoría autorizados y registrados.

**Trazabilidad:** RF-11, RF-12, RF-13, RF-29.

### CU-07. Gestionar subsanaciones y alertas

**Actor:** ACT-02, ACT-01.

**Precondición:** Solicitud pagada con observación corregible registrada.

**Flujo principal:**

1. Operador registra motivo, acción requerida y plazo conforme a política.
2. Sistema muestra aviso interno al solicitante.
3. Ciudadano autorizado presenta corrección.
4. Registrar evidencia y nueva versión.
5. Retornar a revisión sin pago adicional.

**Flujos alternativos y excepciones:**

- Usuario ajeno: ERR-02.
- Aviso fallido: ERR-22, conservar estado.
- Vencimiento: ERR-25, derivar a responsable sin cancelar automáticamente.
- PD-03 define tratamiento exacto, no ampliar plazo general automáticamente.

**Postcondición:** Respuesta versionada y retorno a revisión o alerta de vencimiento.

**Trazabilidad:** RF-14, RF-15, RF-23.

### CU-08. Digitalizar y verificar acta (OCR diferido)

**Actor:** ACT-02.

**Precondición:** Acta indexada de cualquiera de los tres tipos; fuente autorizada y solicitud asignada o permiso de mantenimiento.

**Flujo principal:**

1. Localizar original por referencia registral.
2. Escanear o cargar archivo legible.
3. Validar formato, límites e integridad, comparar con original.
4. Revisar campos y duplicidades registrales.
5. Guardar versión, hash, origen, operador y fecha.
6. Marcar apta solo tras verificación y conservar original.

**Flujos alternativos y excepciones:**

- Archivo inválido o ilegible: ERR-05.
- Coincidencias: ERR-04 o ERR-10.
- Original no localizable: registrar incidencia en CU-03.
- OCR RF-16/HU-12 diferido: si se incorpora, revisar fuente y confianza manualmente (ERR-07), no exigir Azure Functions.
- Campos y límites PD-06.

**Postcondición:** Versión digital privada verificada o pendiente de corrección.

**Trazabilidad:** RF-16, RF-17, RF-20.

### CU-09. Registrar, confirmar correo, acceder y recuperar contraseña

**Actor:** ACT-01, ACT-06, ACT-11; personal institucional.

**Precondición:** Registro ciudadano público o cuenta existente; proveedor de correo configurado para pruebas.

**Flujo principal:**

1. Registro: ingresar DNI y fecha de emisión, verificar mediante RENIEC simulado.
2. Crear cuenta ciudadana sin roles institucionales, enviar confirmación y validar token.
3. Acceso: validar credenciales y estado mediante Identity.
4. Para ciudadano, enviar código al correo confirmado y verificar antes de sesión completa.
5. Redirigir según perfil y permisos.
6. Recuperación: solicitar por correo, responder genéricamente, enviar enlace temporal si procede y validar antes de cambiar contraseña.
7. Invalidar sesiones anteriores según política.

**Flujos alternativos y excepciones:**

- DNI no coincide: ERR-11.
- Correo no confirmado o enlace inválido: ERR-12.
- Código incorrecto, expirado o reutilizado: ERR-13.
- Correo desconocido o recuperación inválida: ERR-14.
- Correo no disponible: ERR-22, no omitir verificación.
- OTP de 6 dígitos, 5 minutos, 5 intentos y 60 segundos de reenvío. Recuperación de un solo uso en 30 minutos, con contraseña mínima de 12 caracteres y revocación. Factor institucional adicional pendiente.

**Postcondición:** Cuenta confirmada o sesión autorizada; recuperación segura cuando corresponda.

**Trazabilidad:** RF-01, RF-11, RF-12, RF-18, RF-19, RF-34.

### CU-10. Derivar y asignar automáticamente

**Actor:** Sistema; ACT-02, ACT-03, ACT-04.

**Precondición:** Pago confirmado o retorno de una etapa autorizada.

**Flujo principal:**

1. Comprobar elegibilidad, pago y versión registral vigente.
2. Si acta digitalizada, verificada y apta, preparar y dirigir a firma sin revisión previa de operador.
3. En caso contrario, enviar a atención del trabajador.
4. Seleccionar personal activo, disponible y autorizado.
5. Persistir asignación única y notificar.
6. Conservar historial, reanudar cola cuando haya personal.

**Flujos alternativos y excepciones:**

- Sin personal: ERR-18, mantener cola y plazo.
- Acta deja de ser apta: ERR-19, volver a revisión.
- Carrera de asignación: una sola activa por etapa.
- Seleccionar disponible con menor carga activa; desempatar por mayor tiempo sin asignación y priorizar vencimiento. Cadencia y reasignación quedan pendientes.

**Postcondición:** Una asignación activa por etapa, o cola persistente.

**Trazabilidad:** RF-21, RF-22, RF-05.

### CU-11. Consultar seguimiento y controlar plazos

**Actor:** ACT-01, ACT-02, ACT-03, ACT-04.

**Precondición:** Solicitud existente y acceso al ámbito propio o institucional autorizado.

**Flujo principal:**

1. Consultar solicitudes permitidas.
2. Mostrar estado confirmado de trámite, pago, documento y devolución por separado.
3. Calcular plazo desde confirmación de pago.
4. Mostrar avisos y acciones pendientes.
5. Personal prioriza solicitudes según fecha límite y registra atención.

**Flujos alternativos y excepciones:**

- Vencimiento: alerta y escalamiento, no cancelar automáticamente (ERR-25).
- Aviso fallido: ERR-22.
- Registrar una vez el inicio y el límite de 48 horas. Alertar a las 24 y 36 horas; escalamiento pendiente.

**Postcondición:** Estado, historial, plazo y alertas visibles.

**Trazabilidad:** RF-23, RF-15, RF-09.

### CU-12. Evaluar devolución y emitir orden

**Actor:** ACT-02, ACT-04, ACT-01.

**Precondición:** Solicitud pagada, imposibilidad de emisión motivada y sin solución.

**Flujo principal:**

1. Registrar motivo, evidencia, solicitud y pago confirmado.
2. Comprobar que no existe devolución previa y recuperar importe original.
3. Solicitar autorización motivada de un administrador con permiso explícito, separada de caja.
4. Generar identificador opaco y código de barras de uso único.
5. Guardar orden y notificar al beneficiario.
6. Permitir descarga autorizada de constancia marcada sin valor monetario.

**Flujos alternativos y excepciones:**

- Sin pago o devolución existente: ERR-21.
- No autorizada: no generar orden cobrable.
- Error de persistencia: ERR-06.
- Code 128 opaco; caducidad y reemisión pendientes. El cupo sigue ocupado hasta completar el cobro simulado.

**Postcondición:** Orden única autorizada de devolución ficticia, descargable por beneficiario; o decisión motivada.

**Trazabilidad:** RF-24, RF-25, RF-05.

### CU-13. Registrar devolución en caja SAT simulada

**Actor:** ACT-10.

**Precondición:** Cajero autorizado y orden presentada por beneficiario.

**Flujo principal:**

1. Leer código de barras o introducir referencia.
2. Consultar orden en servidor y verificar beneficiario, estado e importe histórico.
3. Confirmar devolución ficticia.
4. Consumir orden de forma atómica y registrar cajero, fecha e importe.
5. Mostrar comprobante de resultado y actualizar seguimiento.

**Flujos alternativos y excepciones:**

- Código desconocido, usado o beneficiario no coincide: ERR-21.
- Dos cajeros concurrentes: solo uno confirma.
- Fallo incierto: consultar orden antes de repetir (ERR-06, ERR-08).
- No efectuar dinero real.

**Postcondición:** Devolución simulada registrada una sola vez.

**Trazabilidad:** RF-26.

### CU-14. Verificar emisión pública

**Actor:** ACT-08, ACT-09.

**Precondición:** Referencia pública o QR de emisión.

**Flujo principal:**

1. Escanear QR o ingresar código.
2. Consultar referencia opaca y estado de emisión.
3. Mostrar resultado mínimo permitido, diferenciando registro de emisión de comprobación criptográfica del PDF.
4. Registrar consulta minimizada conforme a política.

**Flujos alternativos y excepciones:**

- Código desconocido, anulado o no habilitado: ERR-24.
- No devolver DNI, nombres, expediente ni PDF.
- El QR consulta únicamente estado y modo de la emisión; omite titular y descarga. La integridad de un archivo presentado es una comprobación separada.

**Postcondición:** Resultado mínimo de consulta de emisión, sin acceso al documento.

**Trazabilidad:** RF-27.

### CU-15. Consultar al asistente inteligente

**Actor:** ACT-09, ACT-01, ACT-12.

**Precondición:** Portal disponible; conocimiento municipal autorizado.

**Flujo principal:**

1. Ingresar pregunta.
2. Recuperar información autorizada sobre tarifa, requisitos, plazos y navegación.
3. Solicitar respuesta al proveedor IA configurado.
4. Mostrar orientación contextual y canal de atención si procede.

**Flujos alternativos y excepciones:**

- Proveedor no disponible o respuesta incierta: ERR-23, orientación de respaldo.
- No enviar datos civiles innecesarios.
- No autorizar, cobrar, firmar ni acceder libremente a registros.
- Proveedor/modelo PD-08.

**Postcondición:** Orientación sobre reglas y navegación, sin ejecutar trámites.

**Trazabilidad:** RF-28.

### CU-16. Gestionar disponibilidad y consultar tarifa

**Actor:** ACT-04.

**Precondición:** Permiso administrativo específico.

**Flujo principal:**

1. Consultar tarifa única y disponibilidad de personal.
2. Validar modificación autorizada.
3. Guardar vigencia y cambio, preservar importes históricos.
4. Aplicar disponibilidad a nuevas asignaciones.
5. Auditar actor, fecha y resultado.

**Flujos alternativos y excepciones:**

- Cambio inválido: ERR-26.
- No habilitar tarifa internacional.
- Reasignación de trabajo existente según PD-01.
- Sin permiso: ERR-02.

**Postcondición:** Configuración válida y cambios trazables.

**Trazabilidad:** RF-29.

### CU-17. Utilizar tema y navegación

**Actor:** ACT-01, ACT-02, ACT-03, ACT-04, ACT-08, ACT-09, ACT-10.

**Precondición:** Acceso a vista pública o área autorizada.

**Flujo principal:**

1. Mostrar interfaz morada responsive con navegación según rol.
2. Permitir elegir tema.
3. Conservar preferencia según mecanismo definido.
4. Mantener foco, contraste, etiquetas y navegación.

**Flujos alternativos y excepciones:**

- Preferencia no disponible: tema por defecto.
- Cambio de tema no concede permisos.
- Comprobar teclado y móvil según RNF-05 y RNF-08.

**Postcondición:** Tema claro u oscuro aplicado sin cambio de permisos ni datos.

**Trazabilidad:** RF-30.

### CU-18. Consultar comprobante y estado de pago

**Actor:** ACT-01, ACT-05.

**Precondición:** Solicitud propia con orden asociada.

**Flujo principal:**

1. Consultar orden asociada a solicitud propia.
2. Mostrar importe histórico, referencia y estado confirmado.
3. Permitir descargar comprobante si corresponde.
4. Ante estado incierto, consultar o reconciliar misma orden.

**Flujos alternativos y excepciones:**

- Pago no confirmado: no mostrar comprobante de éxito (ERR-17).
- Acceso ajeno: ERR-02.
- Consulta no genera nuevo cobro ni avance (ERR-08).

**Postcondición:** Estado y comprobante simulado accesibles al solicitante.

**Trazabilidad:** RF-32, RF-04.

## 4. Transiciones conceptuales del trámite

Los nombres no son todavía un catálogo definitivo de persistencia. Separar estados de solicitud, pago, documento y devolución; conservar historia, versión y correlación. La disponibilidad del PDF y la primera descarga se registran por separado; la publicación durable libera el cupo.

| Origen | Evento | Destino o efecto | Condición |
| --- | --- | --- | --- |
| Sin solicitud | Confirmar datos | Pendiente de pago | Acta indexada permitida; cupo reservado atómicamente. |
| Pendiente de pago | Confirmación válida | Pagada / pendiente de derivación | Un efecto; inicia plazo. |
| Pagada | Documento apto | Pendiente de firma (o cola) | Verificación vigente y asignación autorizada. |
| Pagada | Documento no apto | En atención (o cola) | Asignación de trabajador. |
| En atención | Aprobar versión | Pendiente de firma | Documento apto. |
| En atención | Observar | En subsanación | Motivo y aviso. |
| En subsanación | Respuesta válida | En atención | Nueva versión; sin nuevo pago. |
| Pendiente de firma | Observar documento | En preparación/corrección | Nueva revisión necesaria. |
| Pendiente de firma | Firma validada y archivo publicado | Disponible para descarga | PDF final íntegro y asociado. |
| Disponible para descarga | Descarga autorizada | Registrar evento de entrega | No volver a cobrar ni regenerar. |
| Atención sin solución | Decisión motivada | No emitible / evaluación de devolución | Pago confirmado; ruta CU-12. |
| Evaluación de devolución | Autorizar y consumir orden | Devolución registrada | Uso único; estado financiero independiente. |
| Cualquier estado activo | Vencimiento | Alerta y escalamiento | No cancela automáticamente. |

No se admite derivación a atención sin pago confirmado ni emisión sin aprobación simulada e integridad comprobada. Aplicar los documentos 13 y 16 para cierre conciliado y cupos; mantener pago tardío como pendiente residual; no reutilizar transiciones heredadas incompatibles sin revisión.

## 5. Flujo general

```mermaid
flowchart TD
    A[Buscar acta] --> B{Indexada y permitida?}
    B -- No --> X[Informar sin crear pago]
    B -- Si --> C[Autenticar y confirmar datos]
    C --> D{Cupo disponible?}
    D -- No --> Y[Informar limite]
    D -- Si --> E[Orden SAT simulada]
    E --> F{Pago confirmado?}
    F -- No --> Z[Consultar o reintentar segun politica]
    F -- Si --> G{Acta digital y apta?}
    G -- Si --> H[Preparar y asignar firmante]
    G -- No --> I[Asignar trabajador]
    I --> J{Es posible emitir?}
    J -- Corregible --> K[Subsanar o digitalizar]
    K --> I
    J -- No --> L[Evaluar devolucion]
    L --> M[Orden unica y caja simulada]
    J -- Si --> H
    H --> N{Firma valida y archivo publicado?}
    N -- No --> O[Corregir o recuperar]
    O --> H
    N -- Si --> P[Notificar y habilitar descarga]
```

## 6. Indicadores y decisiones pendientes

| Indicador | Definición propuesta para revisión |
| --- | --- |
| Volumen | Solicitudes únicas confirmadas en intervalo, por tipo; excluir borradores. |
| Estado | Último estado confirmado al corte; no contar eventos repetidos. |
| Pagos | Órdenes confirmadas únicas e importe histórico; devoluciones separadas, todo simulado. |
| Tiempo de atención | Desde pago confirmado hasta disponibilidad de PDF; informar muestra, media y trámites vencidos. |
| Digitalización | Actas con versión digital / actas indexadas del conjunto observado; distinguir digitalizadas de verificadas. No extrapolar a archivo real. |

Mostrar periodo y zona America/Lima; guardar instantes UTC, intervalo inicio inclusivo y fin exclusivo. Los cálculos son propuestas, no resultados de operación. En una demostración, etiquetar todo como datos ficticios. Conservar PD-01 a PD-10 y revisar correspondencia con AUD-14 a AUD-21 cuando se actualice el documento 12.
