# Design

## Context

El layout del portal usa navegación derivada del perfil efectivo, temas con `data-bs-theme` y recursos Bootstrap locales. M07 define orientación de solo lectura y contempla un respaldo estático. Las tarifas, plazos y destinos ya tienen fuentes y rutas en el portal.

## Goals / Non-Goals

- Ofrecer orientación general en español que siga disponible ante una consulta desconocida o un fallo del reconocimiento.
- Limitar M07 a presentación y clasificación. Quedan fuera el estado particular de trámites, las mutaciones, la persistencia, los proveedores externos y la administración de contenidos desde el portal.

## Decisions

- Renderizar un parcial de M07 desde el layout compartido cuando el perfil efectivo corresponda a un visitante o ciudadano. Reutilizar los tokens y la iconografía local. En escritorio, ubicar el activador abajo a la derecha. En móvil, ajustar el panel al espacio disponible sin ocultar el foco ni los controles del portal. El panel es no modal. El activador comunica su estado, al abrir se enfoca el primer control útil y al cerrar con el botón o Escape se devuelve el foco.
- Mantener en un catálogo versionado las preguntas frecuentes, intenciones, sinónimos, plantillas y destinos semánticos. Resolver tarifa y plazo con las fuentes que usa la portada y contrastar el resto con las especificaciones vigentes. Distinguir reserva de pago y plazo desde la confirmación. Describir el pago y la devolución como simulados y el QR como consulta de emisión e integridad, sin atribuirle firma criptográfica.
- Ejecutar la clasificación íntegramente en el navegador con JavaScript local. Acotar la longitud antes de normalizar. Unificar mayúsculas, diacríticos, puntuación y espacios. Comparar palabras completas y frases para priorizar coincidencias específicas. Ante empate, ofrecer temas pertinentes sin elegir uno arbitrariamente. Una FAQ seleccionada usa el identificador del catálogo y la misma respuesta que una consulta reconocida. Mantener las FAQ accesibles si el clasificador no inicia.
- Mostrar solo texto controlado y enlaces generados por Razor desde un conjunto de destinos MVC. Usar `/Cuenta/Login` con perfil ciudadano, `/Cuenta/Register` y `/Cuenta/ForgotPassword` para acceso. Usar `/RegistroCivil/Buscar` como entrada pública, `/RegistroCivil/BuscarAutenticada` donde esté habilitada y `/RegistroCivil/Seguimiento` para seguimiento y acceso a acciones propias de pago y devolución. Para visitantes que precisen acceso protegido, ofrecer primero acceso ciudadano. Usar `/MesaPartes/Validar` para el QR. Generar rutas generales sin identificadores de expediente ni valores derivados de la consulta.
- Procesar solo la consulta actual en memoria. Mostrar un aviso para que el usuario omita DNI, contraseñas, OTP o identificadores privados. Evitar el eco del texto y limpiar el campo después de procesar y al cerrar el widget. Suprimir el envío nativo del formulario y disponer de un modo FAQ que no pueda enviar texto al servidor. Evitar almacenamiento local, cookies del asistente, telemetría de chat y consultas a APIs, bases de datos o archivos privados. Abrir y usar el widget no cuenta como actividad de sesión en el servidor.

## Risks / Trade-offs

- Los términos cortos o cercanos pueden ser ambiguos. Verificar sinónimos, plurales, frases específicas y entradas desconocidas. Ante solicitudes de operaciones o información personal, orientar a las pantallas autorizadas sin resolver casos particulares.
- El catálogo puede quedar desactualizado. Reutilizar las fuentes de valores operativos y verificar textos, disponibilidad de rutas y afirmaciones de cada área en Apply. El diseño prescinde de medición de consultas, servicios adicionales y costo marginal por inferencia en Azure.
- Comprobar reflujo, contraste, teclado, foco, etiquetas y anuncios de una sola respuesta nueva en ambos temas siguiendo los criterios vigentes del portal.

## Refinamiento visual aprobado

- Usar el nombre «Asistente MiPartida» y el icono local en el activador y el encabezado. Dibujar el marco de 2 px con un gradiente cónico de colores suaves sobre la superficie temática, con una vuelta lineal de 12 segundos. Mantenerlo estático ante movimiento reducido y usar un borde sólido en colores forzados o sin soporte del gradiente. Una casilla nativa pausa ambos bordes mediante CSS durante la página actual y funciona sin JavaScript.
- Definir en `site.css` los degradados de cabecera a 110° (claro `#115E59 → #164E63 → #233D59`, oscuro `#1C2533 → #30304D → #4A365E`) y fondo a 135° (claro `#EBF0EF → #DDE7E5`, oscuro `#151B28 → #202735`). Las cabeceras comparten un borde inferior dorado de 2 px y texto claro con contraste en cada parada. El lateral y los botones primarios usan degradados discretos a partir de sus colores vigentes. Los estados interactivos del botón primario y las superficies de tarjetas, tablas y formularios conservan fondos sólidos. El marco cónico del asistente mantiene sus propios estilos. El refinamiento se incorpora en el cambio abierto mediante un delta del portal y conserva el historial de `v2-interfaz-visual`.

## Identidad municipal

- La identidad visual utiliza los dos recursos municipales entregados por el usuario, optimizados como JPEG locales sin recortar, deformar ni recolorear las imágenes. El escudo acompaña a la marca en las cabeceras y el logotipo completo conserva su superficie clara original en acceso y pie. La portada presenta los pasos buscar, confirmar, pagar y descargar. Los iconos de los indicadores son decorativos y mantienen sus etiquetas y valores. Se conserva el aviso académico en portada y pie.

## Inicio ciudadano

- La bienvenida orienta sobre las acciones disponibles. Las tarjetas enlazan a los destinos vigentes y destacan «Solicitar partida» cuando el perfil tiene disponible ese acceso.
- El servicio de solicitudes calcula en una consulta agregada por propietario los cupos disponibles, los trámites activos según la clasificación de Mis trámites y las partidas en estado entregado. Los expedientes legados se incluyen solo si la cuenta ya tiene el vínculo verificado que exige Mis trámites. La segunda consulta recupera solo el tipo, la última actualización, el estado y el identificador de enlace de los tres trámites más recientes. Las fechas se presentan en horario peruano y la referencia íntegra se consulta en el detalle.

## Decisión aprobada

- Orientar al área de Registro Civil de la Municipalidad Provincial de Huamanga para consultas fuera de alcance y actas históricas sin DNI. Para estas actas sigue pendiente un procedimiento digital. La orientación omite teléfonos, correos y otros canales no autorizados. El catálogo aprobado cubre también los tipos de partidas, el máximo de solicitudes activas y la descarga privada.
