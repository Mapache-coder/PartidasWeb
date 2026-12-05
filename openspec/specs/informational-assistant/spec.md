# informational-assistant Specification

## Purpose

Ofrecer orientación institucional general en MiPartida Digital mediante un asistente local que ayude a encontrar información y pantallas existentes del portal.

## Requirements

### Requirement: Presentar el asistente informativo accesible del portal

El portal SHALL ofrecer el widget de M07 a visitantes y ciudadanos, con temas vigentes, preguntas frecuentes seleccionables y consultas de texto libre (RF-28, CU-15, UI-29).

#### Scenario: Visibilidad según el perfil efectivo

- **WHEN** una persona visita una pantalla del portal como visitante o con sesión ciudadana, o navega con perfil municipal
- **THEN** el activador aparece abajo a la derecha para visitante y ciudadano y se omite en el entorno municipal
- **AND** se mantiene flotante cuando hay espacio y entra en el flujo de la página en anchos reducidos para mantener visibles y operables los controles en ambos temas

#### Scenario: Operación con teclado y anuncio de respuesta

- **WHEN** se abre el widget con teclado y se selecciona una pregunta o se cierra con Escape
- **THEN** el foco pasa al panel al abrir, se conserva visible durante la interacción y vuelve al activador al cerrar
- **AND** los controles tienen etiquetas comprensibles y la respuesta nueva se anuncia sin mover el foco ni volver a leer todas las respuestas

#### Scenario: Refinamiento visual y control de movimiento

- **WHEN** se presenta el widget con movimiento habilitado
- **THEN** el activador y el encabezado muestran «Asistente MiPartida» con iconografía decorativa local, y un borde cónico multicolor de 2 px gira suavemente cada 12 segundos alrededor del activador y del panel
- **AND** el usuario puede detener y reanudar el giro mediante un control de teclado etiquetado. Si prefiere movimiento reducido o el efecto no está disponible, conserva un borde estático
- **AND** el efecto no invade los controles, el contenido ni el desplazamiento interno en ambos temas y tamaños de pantalla

### Requirement: Resolver preguntas generales con conocimiento institucional controlado

El asistente SHALL usar preguntas frecuentes y clasificación determinista mediante normalización, palabras clave y sinónimos sobre un catálogo centralizado de M07 (RF-28, HU-28, RN-42, CT-22).

#### Scenario: Intención reconocida o pregunta frecuente seleccionada

- **WHEN** se selecciona una pregunta frecuente o se escribe una paráfrasis reconocible con variaciones de acentos, mayúsculas o sinónimos
- **THEN** el asistente presenta la respuesta aprobada para el mismo tema y ofrece el enlace interno pertinente si corresponde
- **AND** cubre tipos de partidas, requisitos, tarifa, plazos, cupos, solicitudes, pago simulado, devoluciones, seguimiento, descarga, acceso, recuperación y verificación QR
- **AND** los valores y mensajes preservan las reglas vigentes y distinguen la simulación académica de una operación o firma real

#### Scenario: Entrada desconocida o ambigua

- **WHEN** la pregunta no coincide, admite varias interpretaciones o excede el límite de entrada
- **THEN** el widget ofrece preguntas frecuentes, temas afines o rutas existentes de orientación sin inventar una respuesta
- **AND** ante consultas fuera de alcance o actas históricas sin DNI, orienta al área de Registro Civil de la Municipalidad Provincial de Huamanga sin prometer un trámite digital para esas actas ni publicar contactos no autorizados

#### Scenario: Clasificador indisponible

- **WHEN** el script del asistente no se carga o el clasificador no inicia
- **THEN** el widget permite abrir las preguntas frecuentes y usar sus enlaces vigentes sin ofrecer un campo de texto que pueda enviar datos al servidor

### Requirement: Proteger la privacidad y respetar los límites operativos

El asistente SHALL procesar texto de manera local y efímera, limitarse a informar y preservar la autorización de las rutas existentes (RF-28, RN-42, SEG-20).

#### Scenario: Consulta particular, dato sensible o intento de operación

- **WHEN** se ingresa texto con datos personales, credenciales, HTML o instrucciones para consultar un expediente, obtener un PDF o ejecutar una operación
- **THEN** el asistente usa únicamente contenido controlado y, cuando corresponde, dirige al flujo autorizado sin mostrar datos particulares, interpretar el texto como HTML ni ejecutar la operación
- **AND** el texto no se transmite, persiste, registra ni se incorpora a enlaces, y el asistente no consulta servicios privados, expedientes, documentos ni un proveedor de IA

#### Scenario: Apertura de un destino recomendado

- **WHEN** el visitante o ciudadano sigue un enlace del catálogo
- **THEN** el destino es una ruta interna existente generada desde un conjunto controlado sin parámetros derivados del texto
- **AND** la pantalla de destino conserva sus verificaciones de autenticación, propiedad y permisos, y el uso local previo no prolonga la sesión

### Requirement: Orientar sobre consulta rápida y solicitud autenticada

El asistente SHALL explicar la consulta rápida pública del catálogo ficticio y la autenticación con año del hecho para continuar con la solicitud.

#### Scenario: Consulta sobre cómo encontrar una partida

- **WHEN** se pregunta cómo consultar una partida
- **THEN** el asistente distingue el resultado público por tipo y DNI de la búsqueda protegida con año del hecho y conserva la orientación para actas históricas sin DNI

### Requirement: Orientar sobre actas históricas y ofrecer conversación temporal

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-012, HAL-013).

#### Scenario: Historial efímero y consulta histórica

- **WHEN** el visitante o ciudadano consulta por actas antiguas o usa el asistente repetidamente
- **THEN** el asistente MUST priorizar la orientación histórica sobre la búsqueda general y mostrar un historial temporal local sin persistencia, transmisión ni exposición de entradas sensibles
