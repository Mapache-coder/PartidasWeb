# Spec Delta

## MODIFIED Requirements

### Requirement: Presentar temas persistentes y componentes accesibles

El portal SHALL ofrecer temas claro y oscuro persistentes en el navegador y componentes operables con teclado, adaptables y perceptibles en ambos temas, con objetivo WCAG 2.2 AA (RF-30, RNF-05, RNF-08, PD-09).

#### Scenario: Restaurar la preferencia visual

- **WHEN** una persona cambia el tema, navega o vuelve a ingresar desde el mismo navegador
- **THEN** se aplica la preferencia antes de mostrar la página y el selector comunica el estado y ofrece un nombre accesible

#### Scenario: Operar formularios, bandejas y menús en ambos temas

- **WHEN** una persona usa teclado, pantalla estrecha o preferencia de movimiento reducido
- **THEN** los controles conservan foco visible sin quedar ocultos, nombres y mensajes comprensibles, contraste suficiente y estados distinguibles por texto además del color
- **AND** los formularios, tablas y visores se adaptan sin desbordar la página y mantienen accesibles las acciones autorizadas

#### Scenario: Presentar contexto y resultados sin anticipar efectos

- **WHEN** un formulario valida participantes, fechas, estados o resultados de una operación
- **THEN** conserva validaciones dinámicas de titulares y del servidor, distingue el año del hecho según el tipo de partida, presenta los instantes en horario peruano con UTC en persistencia y muestra confirmaciones solo por resultados efectivos

#### Scenario: Usar un visor de PDF autorizado

- **WHEN** un usuario autorizado abre un original, una vista previa o una descarga existente desde una pantalla adaptable
- **THEN** conserva el acceso privado con las guardas de capacidad, asignación, versión, integridad o propiedad que apliquen y sigue disponible su acción de descarga autorizada
- **AND** los documentos emitidos previamente, sus hashes y sus QR se preservan, y la verificación pública mantiene los datos mínimos de RF-27

#### Scenario: Presentar degradados institucionales con contraste

- **WHEN** el portal muestra una cabecera pública o municipal, fondo, menú lateral o botón primario en tema claro u oscuro
- **THEN** aplica los degradados del tema mediante variables CSS compartidas y añade una línea inferior dorada de 2 px a las cabeceras
- **AND** conserva el contraste de texto, controles y foco a lo largo de los degradados, la adaptación a pantallas estrechas, las superficies sólidas de tarjetas, tablas y formularios y el borde propio del asistente

#### Scenario: Presentar identidad municipal y orientación de solicitud

- **WHEN** se abre una cabecera, la portada, la pantalla de acceso o el panel administrativo en cualquiera de los temas
- **THEN** las cabeceras muestran el escudo municipal local y acceso y pie presentan el logotipo completo en sus proporciones originales
- **AND** la portada describe los pasos buscar, confirmar, pagar y descargar con texto e iconos. Los indicadores administrativos conservan sus etiquetas y valores junto con iconos decorativos
- **AND** la presentación se adapta a pantallas estrechas y mantiene legible el aviso de demostración académica sin valor oficial
