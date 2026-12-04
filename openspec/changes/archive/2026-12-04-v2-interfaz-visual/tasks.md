# Tasks

## 1. Fundamentos visuales, temas y componentes compartidos

- [x] 1.1 Definir tokens claros y oscuros sobre Bootstrap local, tipografía y recursos autorizados. Verificar contraste de texto, estados, bordes y controles, y comprobar el renderizado con red externa indisponible.
- [x] 1.2 Implementar preferencia del navegador y aplicación previa al primer pintado. Verificar ambos temas al navegar, recargar, salir y volver a ingresar, incluida la alternativa si no se puede persistir la preferencia.
- [x] 1.3 Unificar botones, formularios, tablas, tarjetas, estados, carga, vacíos y mensajes con parciales y estilos compartidos. Verificar validación en español, orden de dependencias y operación con teclado y movimiento reducido.

## 2. Layouts, navegación y accesos por permisos

- [x] 2.1 Componer cabecera persistente pública y ciudadana, lateral institucional plegable y barra superior. Verificar menú móvil con teclado, foco, Escape, estado expandido y ausencia de desbordamiento.
- [x] 2.2 Aplicar la matriz de navegación, accesos rápidos y acciones contextuales a destinos MVC existentes. Probar visitante, ciudadano, trabajador, firmante, cajero y administrador con permisos vigentes, combinados y revocados, incluyendo acceso directo tras revocación.
- [x] 2.3 Conservar inicio, perfil y cierre según ámbito de sesión y aviso de vencimiento. Verificar navegación pública y protegida sin pérdida de una sesión vigente, expiración de 60 y 30 minutos, alerta pasiva y continuidad solo voluntaria.

## 3. Portal público, identidad y experiencia ciudadana

- [x] 3.1 Presentar inicio público compacto, servicios, tarifa y plazo de fuentes vigentes, y formulario compartido de consulta. Probar continuación protegida por DNI, formulario autenticado directo, consulta avanzada con ambos criterios de año y verificación neutral, sin DNI en URL o registros.
- [x] 3.2 Adaptar registro, acceso, OTP, enlaces de correo, recuperación y perfil, junto con búsqueda, selección, confirmación y pago virtual. Verificar antifalsificación, sesión completa, acceso propio, privacidad, estados efectivos e idempotencia con regresiones dirigidas.
- [x] 3.3 Mostrar inicio con cupos y tarjetas de trámites, filtros calculados, cronología acreditada, referencias legibles y acciones de descarga, devolución y constancias. Probar expedientes propios y ajenos, historiales incompletos, finales sin contador, cupos reales y acceso autorizado desde archivo visual.

## 4. Experiencia institucional, bandejas y panel administrativo

- [x] 4.1 Adaptar catálogo, importaciones Excel/CSV y formularios de acta y originales. Verificar filtros individuales y combinados, segundo contrayente según tipo, resultados de importación y visor autorizado.
- [x] 4.2 Adaptar inicios municipales, Mesa de Partes, atención, asignación, subsanación, firma simulada, caja y devoluciones. Verificar acciones por capacidad, asignación y estado, plazos originales, PDF privados y separación de funciones.
- [x] 4.3 Adaptar personal, supervisión, finanzas, incidencias y bitácora. Presentar las nueve medidas del panel con equivalentes textuales, filtros vigentes, periodo peruano y carga actual separada. Verificar valores de referencia, cero y métricas sin denominador, paginación y denegación de consultas sin capacidad.

## 5. Comunicaciones, mensajes y carga progresiva

- [x] 5.1 Adaptar campana, bandeja, filtros, lectura y avisos de resultado, con contador vigente y fechas en horario peruano. Probar cero y cambios tras lectura, revocación y reasignación, acceso directo y preservación de registros históricos.
- [x] 5.2 Aplicar plantillas de correo HTML y texto plano sobre el transporte existente. Verificar en Mailpit con destinatarios ficticios, imágenes deshabilitadas y solo texto, enlaces seguros, destinatarios, OTP, ausencia de adjuntos y políticas de privacidad y reintentos.
- [x] 5.3 Conectar desplazamiento y «Cargar más» a lotes SQL de hasta 25. Probar en navegador ambas alternativas, carga lenta y doble disparo, cambio de filtros durante una solicitud, orden sin duplicados, error, reintento y final del listado. Confirmar consultas acotadas, autorización y ausencia de renovación automática de sesión.

## 6. Verificación responsive, accesibilidad y regresiones dirigidas

- [x] 6.1 Registrar evidencia en ambos temas a 320, 375, 768, 1024 y 1440 px. Verificar reflujo, contraste, teclado, foco visible y sin obstrucciones, árbol de accesibilidad, mensajes, tablas, formularios, movimiento reducido y visores. Registrar entorno, recorrido y hallazgos frente al objetivo WCAG 2.2 AA. El recorrido con lector de pantalla interactivo se traslada a `v2-pruebas-integrales`.
- [x] 6.2 Verificar las regresiones transversales afectadas con datos ficticios y LocalDB desechable donde aplique. Comprobar sesión y polling, autorización y propiedad, privacidad de búsquedas, antifalsificación, auditoría, concurrencia, idempotencia y conservación de emisiones históricas, hashes y QR.
- [x] 6.3 Registrar resultados visuales, manuales y automatizados de este cambio. Ejecutar compilación, OpenSpec estricto, validador documental y `git diff --check`. Confirmar ausencia de migraciones, dependencias nuevas y cambios en bases o archivos privados existentes.

## Evidencia de la fase 1

- Compilación de la solución con 0 advertencias y 0 errores. Diez pruebas dirigidas superadas, sin fallos ni omisiones, sobre superficie MVC, formularios, catálogo, cabecera y sesión.
- Edge y Chrome con fixture MVC en memoria en loopback. Contraste de los controles revisados en ambos temas, recursos locales con acceso HTTPS externo bloqueado, foco y activación por teclado, movimiento reducido, validación del segundo contrayente y mensaje de catálogo vacío. Verificación del tema en el primer pintado, al navegar y recargar, al cerrar sesión y volver a entrar, y con almacenamiento indisponible. Revisión visual del acceso en escritorio y a 375 px.
- La identidad es tipográfica y el sistema usa su fuente alternativa si Inter no está instalado. La verificación de esta fase cubre los componentes revisados. Axe-core y la evaluación integral de WCAG 2.2 AA quedan fuera de esta evidencia.

## Evidencia de la fase 2

- Compilación con 0 errores y 0 advertencias. Diez verificaciones de superficie MVC y HTTP cubren perfiles, capacidades combinadas y revocadas, acceso directo, búsqueda ciudadana, campana privada y cierre con antifalsificación. Dos regresiones en LocalDB desechable comprueban expiración y continuación voluntaria, y la visibilidad de avisos tras reasignación o revocación.
- Edge y Chrome con fixture MVC en memoria. Se verificaron la cabecera y el lateral en anchos de 320, 375, 768, 992 y 1440 px, sin desbordamiento en los recorridos revisados. Se comprobó la sección activa, el plegado persistente, la ayuda al enfocar los iconos, Escape, el retorno de foco, el enlace directo a la búsqueda ciudadana, el tema y el cierre protegido. El contador reutiliza la consulta autorizada al renderizar o volver de una lectura y prescinde de polling.
- Revisión manual parcial al cierre de la fase 2. Se aprobaron ajustes de paleta, contraste, etiqueta del tema y revisión del ancho al plegar. Los perfiles institucionales restantes se revisarán en la fase 4.

## Evidencia de la fase 3

- Compilación con 0 errores y 0 advertencias. Pasaron 14 pruebas MVC/HTTP y 5 regresiones en LocalDB desechable. Cubren consulta protegida, privacidad, identidad, cupos de propietario, hechos de seguimiento, límites de archivo, pago y constancias autorizadas.
- Edge y Chrome con datos ficticios comprobaron los dos temas, contraste de cabecera y ayudas, redirección sin DNI, precarga, solicitud, acceso al pago, cupos y cronología. En las vistas revisadas hubo reflujo a 320 px y el lateral plegado se mantuvo dentro del ancho a 992, 1024 y 1440 px.
- La revisión visual manual aprobó la fase 3 y su paleta. Para la fase 6 quedan revisar el orden de pago en verificación y pago confirmado, incorporar hitos reales de imposibilidad y autorización de devolución cuando estén disponibles, mejorar identificadores largos sin cambiar claves, mostrar importes como «S/ 13.40», distinguir plazos históricos y vigentes, y mostrar cupos disponibles respecto al máximo real.

## Evidencia de la fase 4

- Compilación con 0 errores y 0 advertencias. Pasaron 12 pruebas MVC/HTTP y 7 regresiones en LocalDB desechable. Cubren permisos vigentes, filtros y paginación, importaciones, originales privados, reasignación, vista previa, devoluciones, bitácora y valores del panel con y sin movimientos.
- Edge y Chrome verificaron trabajador, firmante, cajero y administrador con datos ficticios. Se comprobaron el catálogo, el formulario de matrimonio, bandejas, personal y consultas administrativas, los dos temas del panel y el ancho disponible entre 320 y 1440 px en las pantallas revisadas.

## Evidencia de la fase 5

- Compilación con 0 errores y 0 advertencias. Pasaron 11 pruebas dirigidas, incluidas las regresiones en LocalDB desechable sobre lectura privada, revocación, reasignación, reintentos y paginación SQL. La prueba del fragmento confirmó que la consulta conserva la inactividad de la sesión incluso con encabezados de navegación.
- Mailpit temporal en loopback capturó, con destinatarios ficticios, confirmación, OTP, recuperación, cambio de correo y aviso operativo. Se comprobaron las alternativas HTML y texto plano, los enlaces de identidad, la ausencia de adjuntos y la presentación sin imágenes.
- Edge y Chrome recorrieron 54 actas ficticias en lotes de 25, 25 y 4. Se comprobaron carga por desplazamiento, reintento manual tras error, una sola petición ante doble disparo, descarte de una respuesta demorada al cambiar filtros y fin sin duplicados. También se verificaron los filtros y el contador de avisos.

## Evidencia de la fase 6

- Revisión manual comunicada por el usuario. Trabajador, firmante, cajero, catálogo y carga automática aprobados. Administrador revisado con las observaciones de alta y panel. OTP recibido e inicio ciudadano satisfactorio. Notificaciones visibles y enlace al expediente correcto. Ambos temas y el responsive ciudadano en simulación móvil aprobados. Queda pendiente la prueba manual del decremento del contador con avisos nuevos.
- En Edge y Chrome se comprobaron los recorridos afectados a 320, 375, 768, 1024 y 1440 px, el contraste de texto, el teclado, el foco y el entorno de movimiento reducido. Se inspeccionó el árbol de accesibilidad y se reutilizó la evidencia de visores y bandejas de fases previas. Axe-core no estaba disponible localmente. Estas comprobaciones son parciales respecto de WCAG 2.2 AA.
- Pasaron 12 pruebas dirigidas con datos ficticios, incluidas regresiones de delegación, acceso, comunicaciones, historial, empate temporal de pago y gráficos con datos reales o periodo vacío. El saldo y los plazos se derivan de los registros vigentes. Los documentos emitidos y sus rutas reutilizan la implementación verificada en fases anteriores.
- Mailpit HTML Check estimó un 90.014 % de compatibilidad del OTP revisado frente al 74 % reportado manualmente. Se retiraron elementos y estilos menos compatibles y se mantuvo una tabla de presentación sencilla. Persisten advertencias de compatibilidad parcial de márgenes y estilos en algunos clientes. Se comprobaron código, vigencia y aviso de privacidad en HTML y texto plano. [Método de cálculo de Mailpit](https://mailpit.axllent.org/docs/usage/html-check/)

## Evidencia de Verify

- La revisión manual del usuario confirmó gráficos administrativos, perfiles predefinidos, configuración avanzada, cupos, importes, plazos históricos, correo OTP e historial cronológico. Detectó el retorno incorrecto desde el detalle de seguimiento.
- La regresión HTTP reprodujo la herencia del identificador MVC en el botón de retorno y en la cabecera. Tras la corrección, ambas URL llevan al listado general propio. Pasaron las dos pruebas dirigidas de seguimiento y navegación por permisos, sin fallos ni omisiones. Los enlaces contextuales al detalle conservan su identificador explícito.
- El refinamiento final actualizó la paleta compartida, conectó la cabecera municipal y el lateral a sus superficies, y ajustó la etiqueta de peligro en modo oscuro. Edge y Chrome comprobaron ambos temas en una muestra local con las hojas del portal. Las combinaciones medidas alcanzaron al menos 4.53:1 para texto y 4.54:1 para los bordes de controles, el foco y las series del gráfico respecto de su fondo.
- La revisión de los seis deltas reutilizó la evidencia de navegación por permisos y ambos temas, paginación SQL con carga automática y manual, seguimiento propio basado en hechos, indicadores reales y selección asistida sin delegación automática, propiedad y contador de notificaciones sin polling, y OTP y demás correos en HTML y texto plano. Los requisitos modificados conservan los escenarios base.
- Compilación con cero errores y advertencias. Validaciones estrictas de OpenSpec del cambio y las 13 especificaciones base, validador documental y `git diff --check` satisfactorios.

## Workflow follow-up

- En `v2-pruebas-integrales`, comprobar el recorrido con lector de pantalla interactivo, evaluar la accesibilidad integral frente al objetivo WCAG 2.2 AA, verificar el decremento manual del contador al leer avisos nuevos y comprobar el alta efectiva de personal municipal.
- En `v2-pruebas-integrales` conservar el recorrido manual del último flujo por DNI y el aviso de validación de causa sin confirmar, además de la suite integral. Mantener pendiente el procedimiento ciudadano para actas históricas sin DNI.

## Cierre del cambio

- El usuario confirmó manualmente ambas paletas, la portada pública, el panel administrativo y el retorno al listado mediante «Volver a Mis trámites». El cierre conserva la evidencia automatizada de Verify y sus pendientes de pruebas integrales.
