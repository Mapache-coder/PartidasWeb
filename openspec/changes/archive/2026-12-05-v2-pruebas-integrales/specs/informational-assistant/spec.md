## MODIFIED Requirements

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

## ADDED Requirements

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
