# Tasks

## 1. Contenido e intenciones

- [x] 1.1 Preparar el catálogo versionado de M07. Verificar las FAQ de todos los temas, la tarifa y el plazo respecto de sus fuentes vigentes, la diferencia entre reserva y atención, y el carácter simulado de pagos, devoluciones y emisión (RF-28, RN-42).
- [x] 1.2 Implementar el clasificador local y la alternativa de FAQ. Probar coincidencias por palabras completas, frases, tildes, mayúsculas y sinónimos, equivalencia con FAQ, empates, entradas vacías, largas o desconocidas y fallo del clasificador (CU-15, CT-22).

## 2. Integración, privacidad y accesibilidad

- [x] 2.1 Integrar el widget con el layout, temas y perfil efectivo. Comprobar visitante, ciudadano e institucional y verificar que los enlaces sean internos, respeten la disponibilidad de búsqueda y lleguen a destinos vigentes sin identificadores heredados (UI-29, SEG-20).
- [x] 2.2 Verificar con datos ficticios que texto, HTML e intentos de consultar expedientes o ejecutar operaciones no se envían ni aparecen en URLs, logs, almacenamiento del navegador o HTML generado. Probar cierre, recarga y que la interacción no modifica la inactividad de sesión ni la autorización de rutas (RN-42, SEG-20).
- [x] 2.3 En ambos temas, probar escritorio y móvil a partir de 320 px. Verificar contraste, teclado, Escape, retorno y visibilidad del foco, etiquetas y anuncio de respuestas, además de la FAQ con el clasificador indisponible (UI-29, CP-28).
- [x] 2.4 Registrar evidencias de pruebas dirigidas, compilación, validación OpenSpec estricta, validador documental y `git diff --check`. Confirmar que M07 no incorpora dependencias, servicios externos ni cambios de persistencia.

## Evidencia de Apply

- Cuatro pruebas HTTP aprobadas con una fixture en memoria y datos ficticios. Cubren perfiles, destinos existentes, búsqueda habilitada y deshabilitada, seguimiento sin identificadores heredados, propiedad e inactividad.
- Edge y Chrome verificaron el catálogo de 15 FAQ, clasificación por sinónimos, erratas y tildes, empates, entradas desconocidas, vacías, largas y con HTML, orientación sobre actas históricas sin DNI y respaldo con el script bloqueado. La interacción generó cero solicitudes de red y mantuvo la URL, cookies y almacenamiento sin cambios. El texto introducido no apareció en el HTML y se limpió tras la consulta. Cerrar y recargar descartó la respuesta.
- Ambos navegadores comprobaron ambos temas a 320 y 1440 px, contraste de texto y foco, apertura y cierre por teclado, retorno del foco, etiqueta del campo y región de anuncio en el DOM. Se inspeccionó el árbol de accesibilidad. La comprobación con lector de pantalla interactivo corresponde a pruebas integrales.
- Compilación con 0 advertencias y 0 errores. Sintaxis JavaScript, OpenSpec estricto, validador documental y `git diff --check` satisfactorios. Sin dependencias adicionales, migraciones ni acceso a las bases de demostración.

## Evidencia del refinamiento visual

- Edge y Chrome comprobaron «Asistente MiPartida» e icono en ambos puntos, los cinco colores del borde cónico de 2 px y la rotación lineal de 12 s. La casilla etiquetada detuvo y reanudó ambos bordes por teclado. Se verificaron el gradiente estático con movimiento reducido y el borde sólido con colores forzados.
- A 320 y 1440 px, en ambos temas, se comprobó el foco visible y el desplazamiento interno sin desbordamiento horizontal. Se repitieron las regresiones de las 15 FAQ, clasificación local, privacidad sin peticiones de red y respaldo sin script.

## Evidencia de los degradados institucionales

- Edge y Chrome comprobaron ambos temas a 320 y 1440 px en una fixture MVC en memoria. Se verificaron cabeceras pública y municipal, menús móviles, lateral de escritorio, fondo y botones primarios. Se mantuvieron sólidas las superficies de tarjetas, tablas y formularios. El lateral actualiza texto y fondo al mismo tiempo al cambiar de tema.
- El muestreo de paradas e intervalos de los degradados dio mínimos de 5.74:1 para texto, 7.19:1 para foco y bordes de controles de cabecera, y 3.04:1 para la línea dorada. Pasó la regresión del borde animado del asistente. Compilación, OpenSpec estricto, validador documental y `git diff --check` satisfactorios.

## Evidencia de identidad municipal

- Se verificaron los adjuntos suministrados y se optimizaron a 17 398 bytes en conjunto. Edge y Chrome cargaron ambos JPEG desde el portal, conservaron sus proporciones y comprobaron la portada, acceso y panel administrativo a 320, 768 y 1440 px en ambos temas. Pasaron las comprobaciones de los cuatro pasos, los nueve indicadores con iconos decorativos, el nombre accesible del logotipo en acceso, el aviso académico y el contraste del pie.
- Se repitieron las comprobaciones dirigidas de degradados, foco, adaptación de menús y borde animado del asistente con una fixture en memoria. Compilación con 0 advertencias y 0 errores, OpenSpec estricto, validador documental y `git diff --check` satisfactorios.

## Evidencia del inicio ciudadano

- Pasaron cinco pruebas dirigidas con datos ficticios, cuatro HTTP y una en LocalDB desechable. Cubren indicadores propios, cupos, privacidad de recursos ajenos, partidas entregadas, casos activos con conciliación y expedientes legados con vínculo verificado. El inicio conserva una consulta agregada y una consulta acotada de actividad.
- Edge y Chrome verificaron ambos temas a 320, 768 y 1440 px, contraste de texto, foco por teclado, acceso principal y seguimiento con referencia íntegra en el detalle. Compilación con 0 errores y 0 advertencias. OpenSpec estricto, validador documental y `git diff --check` satisfactorios.

## Verify

### Evidencia manual comunicada por el usuario

- El 4 de diciembre de 2026, el usuario confirmó el funcionamiento del asistente, los refinamientos visuales, ambos temas y el nuevo inicio ciudadano.
- También confirmó el recorrido completo de solicitud, pago simulado, firma simulada y entrega, y el decremento manual del contador al leer notificaciones.

### Evidencia técnica

- Se revisaron las seis tareas y los siete escenarios originales del asistente, más el escenario de control de movimiento añadido durante el refinamiento. Se reutilizaron las pruebas dirigidas de Apply y de los refinamientos en Edge, Chrome, la fixture HTTP en memoria y LocalDB desechable.
- Se constató que el campo del asistente carece de formulario de envío. El script clasifica en memoria, limpia la consulta y muestra contenido controlado. Las FAQ funcionan con el script bloqueado. La visibilidad usa el perfil efectivo y los enlaces llevan a rutas existentes sin trasladar la consulta ni identificadores heredados. Se revisó la evidencia de teclado, foco, anuncio, pausa y movimiento reducido.
- Se compararon los tres deltas con las especificaciones vigentes. `informational-assistant` agrega la capacidad, `registro-civil-mvc-flows` añade dos escenarios de presentación y `citizen-requests` amplía el escenario de Inicio. Se conservan todos los escenarios base de los requisitos modificados.
- Sintaxis JavaScript, validación estricta del cambio y de las 13 especificaciones base, validador documental y `git diff --check` satisfactorios. Verify concluye sin bloqueantes.

### Pendientes de pruebas integrales

- Mantener la evaluación integral de accesibilidad con lector de pantalla, el alta efectiva de personal y los demás recorridos pendientes del backlog.

## Cierre del cambio

- Archivado autorizado el 4 de diciembre de 2026 con 6/6 tareas completadas y Verify aprobado. Se conservan por separado la evidencia manual comunicada por el usuario y la evidencia automatizada. Los tres deltas se consolidan preservando los escenarios vigentes.
