# 19. Datos de prueba — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** diseño de fixtures y plan de pruebas, no seed ni base de datos creada. Usar exclusivamente datos sintéticos. Referencias: documentos 01–18 y `requerimientos.md`. Las cantidades y los escenarios son propuestas para el ambiente de demostración; no representan inventario municipal real. Los CP son identificadores nuevos, no resultados ejecutados.

## 1. Objetivo y ambientes

- Validar los recorridos de ciudadano, operador, firmante, administrador y caja SAT simulada, sin dinero real y sin acceso a RENIEC/SAT reales.
- Local: base SQL Server exclusiva para pruebas, almacenamiento privado temporal, capturador de correo o doble controlado. Azure: Azure SQL y contenedor privado separados del entorno local, proveedor autorizado de correo y IA sujeto a PD-08. No enviar mensajes a direcciones inventadas de terceros.
- Separar datos de demostración de fixtures automatizados. Reiniciar solo bases de prueba explícitamente identificadas; no ejecutar borrado sobre base municipal, producción ni recursos desconocidos.
- Los identificadores de este documento son alias lógicos estables. No son DNI reales, claves de acceso, tokens, referencias SAT reales ni rutas definitivas. Generar contraseñas de prueba mediante mecanismo seguro fuera de Git; cuentas institucionales provisionadas por vía autorizada.

## 2. Perfiles de datos de prueba

La demostración funcional y la exposición usan entre 100 y 200 actas ficticias. Se reutiliza este catálogo inicial:

| Conjunto | Nacimiento | Matrimonio | Defunción | Total |
| --- | ---: | ---: | ---: | ---: |
| Digitalizadas aptas | 65 | 14 | 14 | 93 |
| Digitalizadas no aptas | 5 | 1 | 1 | 7 |
| Físicas indexadas | 24 | 5 | 5 | 34 |
| Actas indexadas | 94 | 20 | 20 | 134 |

Los 100 PDF existentes representan aproximadamente el 75 % del conjunto. Las pruebas deben cubrir los tres tipos, originales aptos, originales no aptos, actas físicas y el estado observado mediante una revisión controlada en un entorno de prueba separado.

El siguiente perfil se reserva para pruebas de almacenamiento, capacidad y rendimiento. La generación de sus 750 PDF y la ampliación de la base de demostración quedan fuera de este trabajo.

| Conjunto | Nacimiento | Matrimonio | Defunción | Total |
| --- | ---: | ---: | ---: | ---: |
| Actas indexadas | 700 | 150 | 150 | 1000 |
| Con archivo digital | 525 | 113 | 112 | 750 |
| Físicas indexadas sin archivo | 175 | 37 | 38 | 250 |
| Subconjunto digital verificado y apto | 490 | 105 | 105 | 700 |
| Subconjunto digital no apto o pendiente de verificación | 35 | 8 | 7 | 50 |

La cobertura de indexación real es desconocida. Incluir búsquedas sin coincidencia y distinguir aptitud de digitalización. Para el perfil de capacidad quedan como referencia aproximadamente 1500 personas ficticias relacionadas, 20 cuentas ciudadanas, 4 operadores, 2 firmantes, 1 administrador y 1 cajero. Las personas registrales y las cuentas se modelan por separado.

## 3. Catálogo mínimo reproducible

### 3.1. Personas y cuentas

| Alias | Perfil | Identidad/estado de prueba | Uso |
| --- | --- | --- | --- |
| P-01 / C-A | Ciudadano | Identidad simulada válida; correo confirmado; cuenta habilitada | Solicitante principal; parte de las actas son de terceros. |
| P-02 / C-B | Ciudadano | Identidad válida; correo confirmado | Segundo solicitante; pruebas de recursos ajenos. |
| P-03 | Persona registral | Sin cuenta web | Titular que no requiere registrarse para existir en catálogo. |
| P-04 | Persona registral | Sin cuenta web | Segundo contrayente de prueba. |
| P-05 | Persona registral | Fallecida en registro ficticio | No provisionar cuenta a esta persona. |
| C-NUEVO | Ciudadano por registrar | Datos de identidad simulada de fixture; correo controlado | Alta válida, fecha incorrecta y recuperación. |
| C-PEND | Ciudadano | Identidad verificada, correo no confirmado | Bloqueo de solicitudes y verificación. |
| C-BAJA | Ciudadano | Cuenta deshabilitada | Acceso denegado. |
| C-CUPO | Ciudadano | Habilitada, dos trámites activos de fixture | Carrera por último cupo. |
| T-01 a T-04 | OperadorMesaPartes | Cuentas institucionales habilitadas, disponibilidad variable | Asignación y evaluación. |
| F-01, F-02 | Registrador | Cuentas ficticias con asignación explícita | Revisión, observación y aprobación simulada. |
| A-01 | Administrador | Permisos administrativos específicos | Configuración y auditoría, no firma/caja por defecto. |
| K-01 | CajeroSat | Cuenta de caja simulada | Cobro único. Segunda sesión de caja en prueba concurrente. |

Usar dominios reservados como `example.invalid` solamente con capturador/doble local. Para la demo con envío real, usar direcciones de prueba controladas y autorizadas, no direcciones inventadas. No guardar OTP, PIN ni tokens en archivos seed o evidencia; capturar códigos solo durante ejecución controlada.

### 3.2. Actas de referencia

| Alias | Tipo | Titular(es) ficticios | Estado inicial | Resultado esperado |
| --- | --- | --- | --- | --- |
| ACT-N-01 | Nacimiento | P-02 | Indexada, ORI-VERIFICADA, apta | Ruta directa a firma tras pago. |
| ACT-N-02 | Nacimiento | P-01 | Indexada, ORI-VERIFICADA, apta | Segunda acta elegible; clave distinta. |
| ACT-M-01 | Matrimonio | P-03 y P-04 | Indexada, física sin archivo | Atención manual y escaneo. |
| ACT-D-01 | Defunción | P-05 | Indexada, ORI-VERIFICADA, apta | Ruta directa. |
| ACT-D-02 | Defunción | Otra persona ficticia | Indexada, ORI-CARGADA, no verificada | Revisión humana, no ruta directa. |
| ACT-X-01 | Cualquier tipo | Persona ficticia distinta | Indexada, restringida | No habilitar solicitud ni pago. |
| ACT-X-02 | Consulta sin coincidencia | Sin titular retornado | No existe registro indexado para el criterio | No crear acta ni orden; orientar a oficina. |
| ACT-REF-01 | Nacimiento | Persona ficticia distinta | Indexada, física; fuente deteriorada no recuperable en escenario | Evaluar devolución solo después de pago e imposibilidad motivada. |
| ACT-N-03 / ACT-M-02 | Nacimiento / matrimonio | Titulares ficticios adicionales | Indexadas y aptas | Fixtures independientes para dos solicitudes activas de C-CUPO. |

Generar oficina registral ficticia única, año, libro, folio y número de acta coherentes y clave única de demo tipo, número y año según PD-06. Fechas plausibles: inscripción compatible con evento; matrimonio con dos personas distintas; defunción no anterior a nacimiento cuando ambos eventos estén representados. No reconstruir una partida oficial ni copiar datos reales. Las coincidencias nominales deben tener claves distintas; para duplicidad exacta reutilizar la clave de prueba de ACT-N-01, no crear un duplicado confirmado.

### 3.3. Solicitudes, pagos y documentos por escenario

| Alias | Solicitante | Acta | Estado inicial o punto de arranque | Resultado previsto |
| --- | --- | --- | --- | --- |
| SOL-DIR | C-A | ACT-N-01 | SOL-PENDIENTE-PAGO; PAG-PENDIENTE | Confirmar pago → SOL-PREPARACION → firma. |
| SOL-MAN | C-A | ACT-M-01 | SOL-EN-ATENCION; PAG-CONFIRMADO; T-01 asignado | Digitalizar y verificar o subsanar. |
| SOL-FIRMA | C-A | ACT-D-01 | SOL-PENDIENTE-FIRMA; CER-PREPARADO; F-01 asignado | Aprobación simulada íntegra → SOL-DISPONIBLE; el fallo no publica. |
| SOL-REF | C-A | ACT-REF-01 | SOL-NO-EMITIBLE; PAG-CONFIRMADO; motivo documentado | DEV-EVALUACION → DEV-AUTORIZADA → DEV-COBRADA según política. |
| SOL-VENCE | C-B | ACT-D-02 | SOL-EN-ATENCION; pago confirmado, reloj fijo | Alertas y vencimiento sin cancelación automática. |
| SOL-CUPO-1/2 | C-CUPO | ACT-N-03 y ACT-M-02 | Dos solicitudes pagadas activas | Carrera por cupo con ACT-N-01 y ACT-D-01. |

Cada fila de escenario es una **fixture aislada**, no cargar todas las solicitudes C-A simultáneamente (superaría el límite). Para probar el recorrido completo, empezar con SOL-DIR y crear estados mediante casos de uso. Los fixtures de estado avanzado deben respetar guardas, historial, asignación, pago y evidencia; registrar la aprobación en modo SIMULADO con evidencia ficticia separada de cualquier reconocimiento criptográfico. Tarifa inicial histórica de cada pago S/ 13.40 PEN, referencia opaca y única; generar código de barras solo tras autorización y QR al preparar. Casos de pago incierto, rechazo, devolución, carga inválida y almacenamiento fallido se ejecutan en variantes aisladas.

### 3.4. Lote aislado para reportes

Propuesta de control aritmético: 10 solicitudes en un mismo periodo, de las cuales 8 tienen pago confirmado, 1 fallo definitivo y 1 pendiente; de las 8 pagadas, 5 disponibles, 2 en atención y 1 devuelta. Importe bruto confirmado S/ 107.20; devolución cobrada simulada S/ 13.40; neto simulado S/ 93.80. Distribuir entre al menos 4 ciudadanos sin superar tres activas por persona. Los indicadores de tiempo necesitan instantes de pago y emisión; las definiciones finales y periodos deben documentarse. No confundir monto pendiente con confirmado.

## 4. Artefactos y perfiles de integración

| Artefacto o servicio | Preparación de prueba | Comprobación |
| --- | --- | --- |
| Original apto | PDF ficticio multipágina, marca «DEMOSTRACIÓN — SIN VALOR OFICIAL» | Hash, versión, legibilidad y relación con acta. |
| Original no apto | Documento incompleto, archivo de formato no admitido o tamaño fuera de límite | Denegar/observar; no sustituir original válido. No usar malware real. |
| PDF preparado | Identificador opaco y QR antes de firma, misma versión fuente | Preservar los bytes publicados. |
| Emisión simulada | PDF ficticio marcado, QR y aprobación por firmante asignado | Evidencia SIMULADO, versión, actor interno, fecha, correlación y SHA-256 final. |
| Resultado incoherente | Copia alterada, firmante distinto, versión antigua o PDF distinto | No emitir; conservar evidencia privada. |
| SAT simulado | Resultados deterministas: confirmado, rechazado, incierto, repetido, tardío | Sin dinero, una confirmación; conciliación antes de reintentar. |
| RENIEC simulado | En Development, `99999991` con fecha de emisión del DNI `2020-01-15` y `99999992` con fecha de emisión `2021-02-16`. | Usar un DNI o fecha distintos para probar el rechazo. La indisponibilidad se simula por separado. |
| Correo | Mailpit local, fallo controlado; envío real únicamente a buzón autorizado | Confirmación, segundo paso y recuperación; sin secretos en logs. |
| IA | Base de conocimiento controlada: S/ 13.40, 48 horas consecutivas, máximo tres, guía de uso; doble fallido | Responder o fallback, sin acceso privado ni acciones privilegiadas. |
| Almacenamiento | Directorio/Blob privado; fallo de escritura y lectura controlado | No publicar sin archivo recuperable; restauración verificable. |

## 5. Casos de prueba funcionales

Los siguientes casos son especificaciones de prueba, no ejecuciones. Se reinician las fixtures entre escenarios, se usan conexiones independientes en concurrencia y se verifica el estado persistido, además de la respuesta HTTP/interfaz. Aplican las decisiones aprobadas y sus pendientes residuales.

### CP-01. Alta y recuperación

- **Requisito principal:** RF-01. **Nivel:** Integración + E2E. **Dependencia:** PD-05.
- **Preparación:** C-NUEVO, C-A; coincidencia RENIEC simulada, correo confirmado y enlace emitido en la prueba.
- **Acciones:** Registrar con datos correctos; repetir con fecha errónea; recuperar con enlace válido, luego reutilizarlo y probar correo desconocido.
- **Resultado esperado:** Solo alta coincidente; respuesta uniforme; enlace válido cambia contraseña una vez; sesiones previas revocadas según política.

### CP-02. Consulta pública

- **Requisito principal:** RF-02. **Nivel:** Integración + E2E. **Dependencia:** PD-06.
- **Preparación:** ACT-N-01, ACT-M-01, ACT-D-01, ACT-X-01, ACT-X-02.
- **Acciones:** Buscar los tres tipos, sin coincidencia y restringida; intentar enumeración.
- **Resultado esperado:** Coincidencias elegibles muestran datos mínimos, sin PDF; no se genera orden para ausencia o restricción.

### CP-03. Cupos y solicitud directa

- **Requisito principal:** RF-03. **Nivel:** Integración SQL + E2E. **Dependencia:** PD-02.
- **Preparación:** C-CUPO con dos activas; dos actas elegibles distintas.
- **Acciones:** Confirmar simultáneamente dos solicitudes en conexiones separadas; intentar una cuarta; manipular cantidad.
- **Resultado esperado:** Solo una adquiere último cupo; máximo tres; una copia, orden independiente y confirmación registrada.

### CP-04. Pago y conciliación

- **Requisito principal:** RF-04. **Nivel:** Integración SQL. **Dependencia:** PD-02.
- **Preparación:** Solicitud propia pendiente; SAT simulado éxito, rechazo e incierto.
- **Acciones:** Alterar importe; simular rechazo, timeout, confirmación válida y repetida de la misma orden.
- **Resultado esperado:** Importe histórico S/ 13.40; no atención sin confirmar; un pago exitoso y un avance, no doble cobro.

### CP-05. Evaluación municipal

- **Requisito principal:** RF-05. **Nivel:** Integración + E2E. **Dependencia:** —.
- **Preparación:** SOL-MAN asignada a T-01; T-02 no asignado.
- **Acciones:** Evaluar con aprobación, observación e imposibilidad en ejecuciones separadas; intentar acceso cruzado.
- **Resultado esperado:** Solo asignado decide; motivo y evidencia; imposibilidad motivada inicia evaluación, sin cobro automático.

### CP-06. Aprobación simulada y rechazo

- **Requisito principal:** RF-06. **Nivel:** integración y E2E. **Dependencia:** PD-07.
- **Preparación:** PDF ficticio con QR, versión vigente, pago confirmado y F-01 asignado.
- **Acciones:** aprobar con «Firmar documento» y repetir el POST de forma concurrente; probar recurso ajeno, falta de antifalsificación, versión anterior, pago incierto, devolución incompatible y fallo de persistencia.
- **Resultado esperado:** una única emisión privada marcada, hash de bytes finales y evidencia SIMULADO. Los casos negativos mantienen bloqueada la descarga.

### CP-07. Emisión y descargas

- **Requisito principal:** RF-07. **Nivel:** Integración + E2E. **Dependencia:** PD-07.
- **Preparación:** SOL-FIRMA con preparación vigente; resultado válido de CP-06.
- **Acciones:** Publicar tras validar; descargar dos veces como C-A y acceder como C-B; simular fallo de almacenamiento.
- **Resultado esperado:** QR previo a publicación, mismo hash final en redescargas, ningún cobro adicional; fallo o usuario ajeno no entrega.

### CP-08. Reportes filtrados

- **Requisito principal:** RF-08. **Nivel:** Integración + E2E. **Dependencia:** —.
- **Preparación:** Lote de reportes aislado, T-01 y A-01.
- **Acciones:** Filtrar por fecha y tipo; comparar con operaciones fuente; acceder sin permiso.
- **Resultado esperado:** Conteos y montos coinciden con fuente y alcance; acceso registrado.

### CP-09. Indicadores

- **Requisito principal:** RF-09. **Nivel:** Integración. **Dependencia:** PD-09.
- **Preparación:** Lote de reportes aislado, reloj fijo.
- **Acciones:** Calcular solicitudes, emisiones, pagos, devoluciones y tiempos por periodo; identificar denominadores.
- **Resultado esperado:** Cálculo reproducible y etiquetado simulado; no confundir volumen bruto con recaudación neta.

### CP-10. Exportación diferida

- **Requisito principal:** RF-10. **Nivel:** Futura. **Dependencia:** Diferida.
- **Preparación:** Reporte autorizado filtrado.
- **Acciones:** Solo si se aprueba fase futura: exportar y comprobar permisos, filtro y auditoría.
- **Resultado esperado:** No forma parte del criterio de cierre MVP; en futuro conserva alcance y trazabilidad.

### CP-11. Acceso y sesión

- **Requisito principal:** RF-11. **Nivel:** Integración + E2E. **Dependencia:** PD-05.
- **Preparación:** C-A, C-PEND, C-BAJA, T-01.
- **Acciones:** Intentar acceso inválido, cuenta deshabilitada, contraseña correcta sin segundo paso, sesión cerrada.
- **Resultado esperado:** Acceso completo solo autorizado; sesión revocada no accede; factor institucional sujeto a política.

### CP-12. Autorización cruzada

- **Requisito principal:** RF-12. **Nivel:** Integración HTTP. **Dependencia:** —.
- **Preparación:** C-A, C-B, T-01, T-02, F-01, A-01, K-01.
- **Acciones:** Alterar identificador, enviar rol en registro y abrir acciones ajenas directamente; probar CSRF.
- **Resultado esperado:** Denegar por servidor sin cambios ni fuga; administrador no firma ni registra cobro por defecto.

### CP-13. Auditoría

- **Requisito principal:** RF-13. **Nivel:** Integración. **Dependencia:** —.
- **Preparación:** Eventos de acceso, pago, asignación, firma y caja.
- **Acciones:** Ejecutar éxito y denegación; consultar como A-01 e intentar editar/borrar y buscar secretos.
- **Resultado esperado:** Evento correlacionable con actor, UTC, recurso y resultado; no PIN, OTP, token o contraseña; sin edición ordinaria.

### CP-14. Subsanación

- **Requisito principal:** RF-14. **Nivel:** Integración + E2E. **Dependencia:** PD-03.
- **Preparación:** SOL-MAN pagada con observación.
- **Acciones:** Registrar observación; C-A corrige y C-B intenta hacerlo; volver a revisión.
- **Resultado esperado:** Evidencia versionada, solo solicitante, mismo pago y plazo no reiniciado.

### CP-15. Notificaciones internas

- **Requisito principal:** RF-15. **Nivel:** Integración + E2E. **Dependencia:** —.
- **Preparación:** Solicitud observada, emitida y devolución autorizada.
- **Acciones:** Generar avisos; consultar propios y ajenos; simular fallo de comunicación.
- **Resultado esperado:** Buzón propio y acción autorizada; fallo no revierte negocio; reintento no duplica operación.

### CP-16. OCR diferido

- **Requisito principal:** RF-16. **Nivel:** Futura. **Dependencia:** Diferida.
- **Preparación:** Original de prueba manuscrito o ilegible.
- **Acciones:** Solo si se aprueba: extraer datos con confianza, corregir y verificar manualmente. En MVP cargar manualmente sin OCR.
- **Resultado esperado:** No bloquea MVP; si se activa, no validar automáticamente datos extraídos.

### CP-17. Duplicidad registral

- **Requisito principal:** RF-17. **Nivel:** Integración SQL. **Dependencia:** PD-06.
- **Preparación:** ACT-N-01 y variante de misma clave; coincidencia parcial ACT-N-02.
- **Acciones:** Intentar dos altas de misma clave concurrentemente; comparar nombre parecido con clave distinta.
- **Resultado esperado:** Clave exacta única; revisión de coincidencia parcial sin fusión; política de clave pendiente.

### CP-18. Confirmación de correo

- **Requisito principal:** RF-18. **Nivel:** Integración + E2E. **Dependencia:** PD-05.
- **Preparación:** C-PEND y correo de pruebas aislado.
- **Acciones:** Solicitar confirmación; usar token válido, inválido, expirado y repetido.
- **Resultado esperado:** Solo token válido confirma; no solicitar antes; envío no confirma por sí solo.

### CP-19. Segundo paso

- **Requisito principal:** RF-19. **Nivel:** Integración + E2E. **Dependencia:** PD-05.
- **Preparación:** C-A con correo confirmado; reloj controlado.
- **Acciones:** Validar contraseña; probar código incorrecto, expirado, reutilizado y correcto; comprobar reenvío y límites.
- **Resultado esperado:** Sin sesión completa antes de consumo válido; uso único y límites según PD-05.

### CP-20. Digitalización

- **Requisito principal:** RF-20. **Nivel:** Integración + E2E. **Dependencia:** PD-06.
- **Preparación:** ACT-M-01 física; ACT-D-02 cargada sin verificar.
- **Acciones:** Cargar PDF ficticio de varias páginas, rechazar formato inválido, verificar calidad y sustituir versión.
- **Resultado esperado:** Original privado con metadatos y hash; carga no equivale a verificación; historial preservado.

### CP-21. Asignación automática

- **Requisito principal:** RF-21. **Nivel:** Integración SQL. **Dependencia:** PD-01.
- **Preparación:** T-01/T-02 y F-01/F-02; disponibilidad y cargas controladas.
- **Acciones:** Derivar solicitudes con personal disponible y sin personal; lanzar dos despachos de misma etapa.
- **Resultado esperado:** Una asignación activa autorizada o cola persistente; historial; criterio de carga solo tras PD-01.

### CP-22. Derivación directa

- **Requisito principal:** RF-22. **Nivel:** Integración + E2E. **Dependencia:** —.
- **Preparación:** ACT-N-01 verificada apta, ACT-M-01 física, ACT-D-02 no verificada.
- **Acciones:** Confirmar pago en tres trámites independientes y ejecutar flujo.
- **Resultado esperado:** Solo apta va a preparación y cola/firma; otras van a trabajador; no omite revisión del firmante.

### CP-23. Plazos y seguimiento

- **Requisito principal:** RF-23. **Nivel:** Integración + E2E. **Dependencia:** PD-03.
- **Preparación:** SOL-VENCE pagada; reloj de prueba, C-A y C-B.
- **Acciones:** Avanzar reloj a alertas y vencimiento según política; consultar historial.
- **Resultado esperado:** Plazo desde pago; solo recurso propio; no cancelar ni reiniciar automáticamente.

### CP-24. Evaluación devolución

- **Requisito principal:** RF-24. **Nivel:** Integración + E2E. **Dependencia:** PD-04.
- **Preparación:** SOL-REF pagada y no emitible; SOL-FIRMA emitida en variante.
- **Acciones:** Evaluar motivo y pago; intentar devolución sin pago o con emisión incompatible; aprobar con permiso.
- **Resultado esperado:** Solo caso elegible, importe original; autorización separada según PD-04.

### CP-25. Orden de devolución

- **Requisito principal:** RF-25. **Nivel:** Integración + E2E. **Dependencia:** PD-04.
- **Preparación:** DEV-AUTORIZADA del beneficiario C-A.
- **Acciones:** Generar orden, descargar como C-A y C-B; repetir generación.
- **Resultado esperado:** Código opaco único asociado al derecho; constancia marcada prueba; usuario ajeno denegado.

### CP-26. Caja SAT

- **Requisito principal:** RF-26. **Nivel:** Integración SQL + E2E. **Dependencia:** PD-04.
- **Preparación:** DEV-AUTORIZADA; dos sesiones de cajero autorizadas en prueba.
- **Acciones:** Verificar identidad; intentar código desconocido, beneficiario distinto y dos cobros concurrentes.
- **Resultado esperado:** Solo un cobro simulado; segundo intento rechazado, importe histórico y auditoría.

### CP-27. Verificación QR

- **Requisito principal:** RF-27. **Nivel:** Integración + E2E. **Dependencia:** PD-07.
- **Preparación:** Emisión de CP-07, referencia desconocida, muestra anulada de prueba si se modela.
- **Acciones:** Consultar QR y modificar código; intentar acceder a PDF por URL pública.
- **Resultado esperado:** Solo estado y modo SIMULADO, sin titular ni PDF. Código desconocido o anulado no figura disponible.

### CP-28. Chatbot y respaldo

- **Requisito principal:** RF-28. **Nivel:** Integración + E2E. **Dependencia:** PD-08.
- **Preparación:** Preguntas públicas, conocimiento autorizado, doble de IA con fallo.
- **Acciones:** Preguntar tarifa/plazo; pedir acción privilegiada o datos ajenos; forzar timeout.
- **Resultado esperado:** Orientación consistente, sin acción ni datos privados; fallback disponible sin bloquear trámites.

### CP-29. Configuración y personal

- **Requisito principal:** RF-29. **Nivel:** Integración + E2E. **Dependencia:** PD-01, PD-02.
- **Preparación:** A-01, T-01, C-A; orden histórica S/ 13.40.
- **Acciones:** Cambiar disponibilidad; intentar rol desde cuenta pública; si PD-02 autoriza, cambiar tarifa en entorno aislado y restaurar.
- **Resultado esperado:** Solo autoridad; afecta nuevas asignaciones/órdenes; conserva histórico y audita.

### CP-30. Tema y navegación

- **Requisito principal:** RF-30. **Nivel:** Manual + E2E. **Dependencia:** PD-09.
- **Preparación:** Todos los perfiles; viewport móvil/escritorio.
- **Acciones:** Alternar tema; recorrer navegación por teclado, comprobar foco, contraste y enlaces.
- **Resultado esperado:** Preferencia persiste; datos, permisos y sesión no cambian; vistas adaptables.

### CP-31. Observación de firma

- **Requisito principal:** RF-31. **Nivel:** Integración + E2E. **Dependencia:** PD-07.
- **Preparación:** SOL-FIRMA, preparación vigente, F-01 asignado.
- **Acciones:** Observar con motivo, corregir y preparar nueva versión; intentar firmar versión sustituida.
- **Resultado esperado:** Sin entrega observada/obsoleta; historial y nueva validación antes de emitir.

### CP-32. Comprobante

- **Requisito principal:** RF-32. **Nivel:** Integración + E2E. **Dependencia:** —.
- **Preparación:** Órdenes confirmada, fallida e incierta; C-A y C-B.
- **Acciones:** Consultar estado y comprobante con ambas cuentas.
- **Resultado esperado:** Solo propio; monto histórico; no indicar éxito en fallo o incertidumbre.

### CP-33. Partidas de terceros

- **Requisito principal:** RF-33. **Nivel:** Integración + E2E. **Dependencia:** PD-06.
- **Preparación:** C-A y C-B; ACT-N-01 pertenece a P-02, C-A es P-01.
- **Acciones:** Solicitar partida de tercero elegible; intentar restringida y no indexada.
- **Resultado esperado:** Titular y solicitante separados; solicitud trazable; no acceso ajeno ni pago para registro no elegible.

### CP-34. Correo transaccional

- **Requisito principal:** RF-34. **Nivel:** Integración + manual correo. **Dependencia:** PD-05, PD-08.
- **Preparación:** Proveedor capturador local y doble que falla.
- **Acciones:** Generar confirmación, OTP y recuperación; provocar error y reenvío; inspeccionar logs.
- **Resultado esperado:** Destino autorizado, sin secretos en logs; envío fallido no acredita correo ni sesión; reintentos acotados.

## 6. Casos de calidad y seguridad transversal

| ID | RNF | Ejecución propuesta | Criterio esperado | Dependencia |
| --- | --- | --- | --- | --- |
| CP-NF-01 | RNF-01 | k6: búsqueda, bandeja, seguimiento y reportes; 50 VU, medir p95 y tasa de fallos por operación; excluir/medir por separado firma, correo, IA y cargas. | p95 < 2 s como objetivo aprobado; fallos inesperados < 1 % como umbral candidato; registrar entorno, dataset, duración y resultados. | PD-09 |
| CP-NF-02 | RNF-02 | Pruebas de autorización, CSRF, entradas, abuso, HTTPS y revisión de logs. | Cero accesos indebidos en escenarios ejecutados; sin secretos en logs. | — |
| CP-NF-03 | RNF-03 | Sondear disponibilidad durante ventana acordada, provocar fallos de adaptadores y reiniciar aplicación. | Estado durable, reintentos idempotentes; objetivo 99,5 % propuesto, no SLA. | PD-09 |
| CP-NF-04 | RNF-04 | Revisar grafo de dependencias, controladores, migraciones y restauración aislada. | Sin ciclos ni escritura ajena directa; restauración verificada; sin OCR/Redis obligatorio. | PD-10 |
| CP-NF-05 | RNF-05 | Recorridos principales en ambos temas, teclado, etiquetas, contraste y foco; herramientas y revisión manual. | Registrar criterios WCAG 2.2 AA comprobados y hallazgos; no declarar conformidad total sin evaluación. | PD-09 |
| CP-NF-06 | RNF-06 | Ejecutar CP-03/04/17/21/26 con SQL Server real de pruebas, conexiones separadas y barrera concurrente. | Cero violaciones de invariantes, verificar estado persistido después de cada carrera. | PD-01, PD-02, PD-06 |
| CP-NF-07 | RNF-07 | Validar hash, versiones, repositorio privado, PDF alterado y URL ajena. | Cero publicaciones/descargas inválidas en casos ejecutados; evidencia de aprobación simulada y acceso. | PD-07 |
| CP-NF-08 | RNF-08 | Recorrido ciudadano y panel institucional móvil/escritorio, confirmación previa, seguimiento y tema. | Tareas completables, mensajes claros; documentar problemas y correcciones. | PD-09 |
| CP-NF-09 | RNF-09 | Pruebas de contrato con dobles y configuración local/nube. | Cambiar adaptador sin cambiar caso de uso; sin credenciales institucionales reales. | PD-05, PD-07, PD-08 |
| CP-NF-10 | RNF-10 | Ejecutar dotnet test con datos aislados y revisar correlación de fallos. | Resultados reproducibles; errores trazables sin secretos. | — |
| CP-NF-11 | RNF-11 | Desplegar demo en Azure, probar recorridos, revisar consumo y retirar recursos después de respaldar. | Misma app operativa con configuración de ambiente; evidencia de recursos y retirada. | PD-08, PD-09, PD-10 |
| CP-NF-12 | RNF-12 | Ejecutar CP-01/11/18/19/34, probar tokens consumidos y revocación. | No sesión completa antes de verificación; recuperación segura con límites configurados. | PD-05 |

## 7. Ejecución, evidencias y aceptación de demostración

1. Confirmar rama y commit, entorno de pruebas y configuración de proveedores. No ejecutar comandos de borrado o migración contra una base compartida sin autorización.
2. Preparar datos deterministas mediante seed idempotente o fixtures aisladas, reloj controlable y claves lógicas; generar PDF de prueba de manera reproducible. Las migraciones se revisarán en PD-10.
3. Ejecutar pruebas unitarias, integración SQL, recorridos UI, aprobación simulada y carga k6 por separado. Usar la infraestructura de `PartidasWeb.Tests` tras revisión del código; no se presupone framework adicional ni script existente para este catálogo.
4. Registrar `CasoId`, commit, fecha UTC, ambiente, dataset/versión, configuración no secreta, resultado esperado/observado, estado (No ejecutado, Aprobado, Fallido, Bloqueado, Diferido), evidencia redactada y hallazgo. No adjuntar PIN, contraseña, OTP, token, DNI real ni PDF real.
5. Repetir pruebas críticas después de corregir defectos y antes de archivar cambios OpenSpec. Aprobación simulada, correo autorizado y Azure requieren evidencia de los recorridos de demo.

### Guion mínimo de exposición

- Registro y verificación por correo de un ciudadano de prueba; recuperación de contraseña demostrable.
- Ruta directa de nacimiento, pago simulado y aprobación simulada de PDF ficticio; descarga y QR.
- Ruta manual de matrimonio, digitalización y revisión; mostrar que una nueva solicitud reutiliza el original apto.
- Defunción u otro caso excepcional preparado con imposibilidad documentada; devolución en caja simulada y rechazo de segundo cobro.
- Mostrar cupo máximo de tres, bloqueo de acceso a recurso ajeno, tema claro/oscuro, chatbot y auditoría.

No es necesario esperar 48 horas reales: probar el plazo con un reloj de prueba, sin alterar timestamps históricos en producción. No se considera cumplido un caso sin evidencia observada. OCR y exportación permanecen diferidos. Los objetivos aprobados de carga y recuperación requieren medición (PD-09). Consultar `20-matriz-de-trazabilidad.md` y `21-validacion-del-analisis.md` para cobertura y decisiones pendientes.
