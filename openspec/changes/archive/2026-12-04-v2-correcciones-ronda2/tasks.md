## 1. Regresiones dirigidas

- [x] 1.1 Corregir la condición del layout que oculta el menú autenticado en páginas públicas. Probar GET y POST de «Buscar acta» como visitante, ciudadano y personal municipal. Volver a una ruta protegida en el mismo navegador para verificar continuidad de sesión y menú por permiso vigente. Comprobar respuesta neutral, vencimientos de 60 y 30 minutos, revocación y ausencia de renovación por polling u otras consultas automáticas.
- [x] 1.2 Filtrar en servidor por tipo, con o sin original digital vigente y habilitada o suspendida. Probar cada filtro y su combinación sobre actas con y sin expediente, versiones vigentes y no vigentes, referencias heredadas y estados de expediente distintos. Verificar filtros tras recarga, entrada inválida y denegación por ruta directa sin capacidad.
- [x] 1.3 Paginar desde SQL Server en lotes de 25 con orden estable y filtros conservados. Verificar SQL acotado, último lote, fechas empatadas, cambio de filtros durante la carga, una sola petición en curso, fin de resultados y «Cargar más» con teclado. El desplazamiento automático queda en `v2-interfaz-visual`.
- [x] 1.4 Retirar la búsqueda autenticada ciudadana por clave y exigir una selección procedente de tipo, DNI y año del hecho. Probar los formularios y las rutas antiguas de búsqueda y alta, acceso directo sin selección válida, cruce entre sesiones, permisos revocados, actas suspendidas, catálogo ficticio deshabilitado y reintentos. Conservar la consulta pública neutral y sus límites y comprobar que las búsquedas institucionales autorizadas siguen operativas. Verificar que un acta histórica sin DNI no habilita un alta alternativa y que los intentos rechazados no crean expediente, reserva ni cobro.
- [x] 1.5 Adaptar creación, edición y detalle por tipo con validación de servidor. Probar nacimiento, defunción, ambos contrayentes, envíos inválidos y preservación de participantes históricos.
- [x] 1.6 Mostrar antes de registrar los nombres autorizados, tipo, número, año del hecho, año de inscripción y tarifa. Probar múltiples coincidencias, ambos contrayentes, acceso de tercero permitido y cambio de autorización entre selección y confirmación. Comprobar etiquetas por tipo, año público y valores iniciales vacíos.
- [x] 1.7 Ajustar contadores y acciones de devolución. Probar estados en atención, entregada, no viable, en devolución y devuelta, con plazos e indicadores históricos intactos. Probar casos propios ordinarios y excepcionales, más de un cobro, constancia por devolución completada y denegación directa a terceros.
- [x] 1.8 Reproducir y documentar la bandeja ciudadana vacía y los OTP repetidos antes de decidir reparaciones adicionales. Verificar desde el hecho confirmado hasta el aviso propio, el contador, el filtro y el SMTP operativo. Probar acceso ajeno, idempotencia, notificaciones municipales y alertas de 24/36/48 horas, confirmación inicial, nuevo acceso, reenvío, sesión vigente y sesión vencida. Conservar los controles vigentes y solicitar autorización si una reparación requiere retirar una funcionalidad o cambiar un control.
- [x] 1.9 Homogeneizar mensajes y fechas visibles. Probar guardar, editar, importar, evaluar, autorizar, suspender, firmar y ejecutar devoluciones con éxito, advertencia o rechazo efectivo. Verificar acciones por rol, formato de Perú incluyendo cambio de día respecto de UTC y conservación de auditoría técnica.

## 2. Verificación

- [x] 2.1 Compilar y ejecutar pruebas HTTP y LocalDB desechable para los casos anteriores. Comparar con la evidencia manual, revisar diferencias y mantener el alcance funcional de la ronda. Ejecutar OpenSpec estricto, validador documental y `git diff --check`.

Compilación con 0 errores y 0 advertencias. Aprobaron 64 pruebas distintas, con 0 fallos y 0 omisiones. Pasaron OpenSpec estricto, el validador documental y `git diff --check`. Los TRX se guardaron en `%TEMP%\MiPartidaDigital-Pruebas`.

- `Ronda2-Dirigidas-29ae2a6e7c034c80941fe5c8f9dcb2cc.trx` — 50 pruebas, incluidas las de Mailpit.
- `Ronda2-Regresiones-93f92232eaaa4b088f290960c5d03d16.trx` — 10 pruebas de catálogo, sesión y cierre funcional.
- `Ronda2-Historial-f8c0169e99144dce9c61496742dbc8a4.trx` — 4 pruebas de historial, subsanación y conservación de PDF y QR.

## 3. Corrección de Verify

- [x] 3.1 Cargar jQuery, validación, unobtrusive y el script de participantes en el orden correcto. Exigir ambos nombres en matrimonio y excluir los campos secundarios al cambiar de tipo. Conservar validación de servidor e historial.
- [x] 3.2 Aceptar los criterios de búsqueda autenticada solo en el formulario POST. Rechazar datos en la URL y mantener redirecciones y diagnósticos libres de los criterios recibidos.
- [x] 3.3 Verificar alta y edición en Edge headless con el HTML renderizado y sin transmitir el formulario temporal. Las pruebas HTTP independientes comprobaron las validaciones del servidor y la privacidad de la búsqueda.

Se reutilizó la evidencia de las 64 pruebas de Apply y las 5 comprobaciones de Verify. Las 10 comprobaciones dirigidas a esta corrección pasaron sin fallos ni omisiones. El TRX y los DOM de Edge se guardaron en `%TEMP%\MiPartidaDigital-VerifyFixBrowser`.

## 4. Ajustes tras las pruebas manuales

- [x] 4.1 Abrir el formulario protegido desde la cabecera y el GET histórico de solicitud. Mantener separada la consulta pública.
- [x] 4.2 Registrar el resultado manual de la paginación y trasladar la activación al desplazarse a `v2-interfaz-visual`.
- [x] 4.3 Documentar la alternativa pública por año del hecho para revisión antes de implementarla.

La compilación terminó sin errores ni advertencias. Pasaron 5 regresiones HTTP y la comprobación JavaScript de paginación manual, carga única y continuidad del cursor. El TRX `CierreManual-Navegacion-633774f2f1264d0dae62e3560c4ea892.trx` quedó en `%TEMP%\MiPartidaDigital-Pruebas`.

## 5. Consulta pública por año del hecho

- [x] 5.1 Implementar los dos modos con un año obligatorio, etiquetas dinámicas y respuesta neutral, conservando normalización, antifalsificación, límites y privacidad.
- [x] 5.2 Verificar coincidencia única, múltiple, ausente, actas históricas y criterios prohibidos. Compilar y ejecutar las validaciones documentales y de Git.

Pasaron 5 pruebas dirigidas de HTTP y LocalDB desechable y una comprobación JavaScript de las etiquetas. El TRX `ConsultaPublica-Anio-20b44770d269481497410369dc9a5a86.trx` quedó en `%TEMP%\MiPartidaDigital-Pruebas`.

## 6. Acceso principal por DNI

- [x] 6.1 Preparar el acceso autenticado sin ejecutar búsquedas anónimas. Precargar tipo y DNI mediante una continuación temporal protegida.
- [x] 6.2 Conservar «Búsqueda avanzada» y verificar la apertura sin errores, los dos criterios de año y la privacidad del recorrido de acceso.

Pasaron 6 pruebas dirigidas y la compilación terminó sin errores ni advertencias. El TRX `ConsultaPrincipal-DNI-893101ca7f754a11ab29326f8a7f9327.trx` quedó en `%TEMP%\MiPartidaDigital-Pruebas`.

## Evidencia de cierre

- **Manual.** La segunda ronda confirmó sesión y navegación, filtros, «Cargar más», formularios por tipo, búsqueda autenticada por DNI, confirmación de acta y tarifa, devoluciones y constancias, contadores, notificaciones históricas y hora peruana. Los recorridos confirmados están detallados en [el diseño](design.md#cierre-manual-informado).
- **Automatizada.** Se verificaron los TRX de Apply (64 pruebas), Verify (5 comprobaciones) y las rondas dirigidas de corrección (10), navegación (5), consulta por año (5) y acceso por DNI (6). Son ejecuciones por etapa que pueden incluir regresiones compartidas. La corrección del formulario también se comprobó en Edge headless.

## Pendientes de pruebas integrales

- Recorrer manualmente «Consultar partida» desde una sesión anónima, completar el acceso ciudadano y verificar la precarga temporal de tipo y DNI y la búsqueda después de ingresar el año del hecho.
- Intentar reproducir el aviso de validación comunicado en la ronda manual. Las pruebas HTTP abrieron ambos formularios sin ese aviso y aprobaron los dos criterios de año, pero no permitieron identificar su causa.

El procedimiento para actas históricas sin DNI queda pendiente de definición. La carga automática del catálogo y los menús y mejoras de presentación permanecen en `v2-interfaz-visual`.
