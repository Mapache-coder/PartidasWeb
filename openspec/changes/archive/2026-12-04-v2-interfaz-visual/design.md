# Design

## Context

En `a528da8`, `Views/Shared/_Layout.cshtml` combina las tres navegaciones y carga Bootstrap local y Flatly desde CDN. `Home/Index` mezcla accesos públicos y municipales. Ya hay parciales para mensajes, estado, participantes y páginas del catálogo, además de consultas de solicitudes propias, indicadores, avisos y visores privados. [Propuesta](proposal.md) · [Diseño de interfaz de análisis](../../../analisis-de-sistema/17-diseno-de-interfaz.md)

## Goals / Non-Goals

- Componer los distintos entornos sobre un solo sistema de diseño, políticas existentes y modelos de presentación acotados.
- Conservar las rutas por compatibilidad, el comportamiento de la sesión, el tratamiento de datos y las reglas de cada módulo. Mantener las emisiones históricas y las constancias existentes. El trabajo de presentación queda dentro del portal y sus correos, con el alcance acotado por la propuesta.

## Decisions

### Temas y composición Razor

| Token de base | Claro | Oscuro |
| --- | --- | --- |
| Principal | `#115E59` | `#7156B0` |
| Enlaces | `#115E59` | `#C4B5FD` |
| Fondo | `#EBF0EF` | `#151B28` |
| Superficie | `#F8FAF9` | `#202938` |
| Cabecera pública | `#115E59` | `#1C2533` |
| Barra municipal | `#F8FAF9` | `#1C2533` |
| Menú lateral | `#F3F6F5` | `#1C2533` |
| Texto principal | `#243B42` | `#E8EDF4` |
| Texto secundario | `#536970` | `#B4BECE` |
| Borde decorativo | `#D5DFDD` | `#364254` |
| Selección activa | `#DFEBE7` | `#302B43` |
| Detalle dorado | `#BFA14A` | `#D1B570` |

- Mantener Bootstrap local y sustituir la hoja Flatly externa por tokens semánticos y estilos compartidos sobre `wwwroot/css/site.css`. Definir también texto secundario, bordes interactivos, foco, estados e impresión. Seleccionar combinaciones de primer plano y fondo medidas antes de usar los acentos en texto o botones.
- Tras la revisión visual de fase 2, limitar el dorado a líneas finas, selección del menú y tarjetas destacadas. El selector anuncia el tema que activará. Acotar el ancho del lateral plegado y comprobar el contraste de enlaces y ayudas.
- Aplicar `data-bs-theme` antes del primer pintado con un inicializador local que solo lee el tema. Persistir la preferencia en el navegador, separada de la sesión. Como valor propuesto para una primera visita, respetar el tema del sistema con claro como respaldo, incluso cuando el almacenamiento no esté disponible. Emplear Inter local si puede distribuirse con su licencia, fuentes del sistema como respaldo e iconografía lineal con alternativa textual. Usar la marca tipográfica institucional mientras no haya un recurso gráfico autorizado.
- Compartir estructura HTML, pie, mensajes y grupos de scripts. Separar cabecera pública y ciudadana, lateral institucional y barra superior en parciales dentro de `Views/Shared`. Reutilizar `_Alert`, `_ErrorMessage`, `_ResultadoOperacion`, `_EstadoExpediente`, `_ValidationScriptsPartial`, `_ParticipantesActa` y `_PaginaCatalogo`. Extender un parcial por patrón que se repita, con variantes Bootstrap y CSS común. Mantener el orden jQuery, jQuery Validation, unobtrusive y `tipo-partida.js` cuando aplique. Separar el inicializador de tema, la interacción de navegación y la paginación en los scripts locales pertinentes.
- La cabecera pública y ciudadana permanece visible durante el desplazamiento. El lateral municipal está inicialmente expandido en escritorio y tiene un control manual. En celular funciona como panel superpuesto con cierre por Escape y devolución del foco. La barra municipal reúne contexto, tema, perfil vigente, cierre de sesión y campana si corresponde.

### Matriz de navegación por permisos

En `/Home/Index` se compone el inicio por perfil vigente y se muestran solo accesos rápidos autorizados. Cada enlace usa la misma política que la acción, mediante `IAuthorizationService` y los controles vigentes de cuenta y sesión. Mostrar permisos simultáneos solo dentro del perfil autenticado. El destino sigue revalidando sesión, capacidad y recurso. Las acciones contextuales se resuelven con el estado, propiedad, asignación y versión pertinentes.

| Perfil o ámbito | Navegación principal y destino MVC | Política o guarda efectiva | Accesos rápidos y acciones contextuales |
| --- | --- | --- | --- |
| Visitante | Inicio `/`, Consultar partida `/RegistroCivil/Buscar`, Verificar documento `/MesaPartes/Validar`, `/Cuenta/Login` con perfil ciudadano o municipal | GET público autorizado por el controlador. Con `FictionalCitizenSearch`, el formulario principal usa `POST /RegistroCivil/ConsultarPartida` con antifalsificación y acceso ciudadano antes de buscar | Solicitud y seguimiento con acceso ciudadano, verificación neutral y `/RegistroCivil/BusquedaAvanzada` como alternativa |
| Ciudadano | Inicio `/`, Solicitar partida `/RegistroCivil/BuscarAutenticada`, Mis trámites `/RegistroCivil/Seguimiento`, Verificar documento `/MesaPartes/Validar`, perfil `/Cuenta/Perfil`, `/Notificaciones` | `Ciudadano` con sesión completa donde aplique. `FictionalCitizenSearch` en la solicitud y ámbito de propietario en expedientes, pagos, entregas y devoluciones | Búsqueda directa, consultar cupos e historial, cancelar, pagar o descargar donde corresponda. Cierre en `POST /Cuenta/Logout` con antifalsificación |
| Trabajador | `/MesaPartes/Bandeja`, `/RegistroCivil/Index`, `/MesaPartes/ReportesAsignados`, `/Atencion/Bandeja` | `Trabajador` para Mesa y reportes propios, `CatalogoLectura` para el catálogo y `AtenderExpediente` para atención | Revisar expedientes asignados y sus plazos. Altas, ediciones, importaciones y originales requieren `CatalogoEscritura` o `CatalogoAptitud` según la acción |
| Firmante | `/Certificacion/Bandeja` | `FirmarEmisionSimulada` y asignación vigente, con separación del preparador | Abrir pendientes autorizados, vista previa y firma simulada. El inicio reutiliza información disponible en la bandeja |
| Cajero SAT | `/PagosSat/Caja`, `/Devoluciones/Bandeja` | `CajaSatPago` y `EjecutarDevolucionSat`, respectivamente | Evidencia SAT y devoluciones virtuales autorizadas mediante sus contratos existentes |
| Administración de personal y panel | `/Administracion/Index`, `/Personal/Index` | `ConsultarPanelAdministrativo`, `GestionarPersonal`, respectivamente | Indicadores, personal y permisos con delegación acotada. `/MesaPartes/Reportes` conserva la política y redirección al panel |
| Supervisión y evaluación | `/Administracion/Supervision`, `/Atencion/Supervision`, `/Devoluciones/Administracion`, `/Devoluciones/Imposibilidades` | `SupervisarPlazos`, `ReasignarExpediente`, `AutorizarDevolucionSat`, `ResolverImposibilidadEmision`, respectivamente | Consultar plazos, reasignar, evaluar devoluciones e imposibilidades según la capacidad y las guardas vigentes |
| Consultas administrativas | `/Administracion/Pagos`, `/Administracion/Devoluciones`, `/Administracion/Incidencias`, `/Administracion/Auditoria` | `ConsultarFinanzas`, `ConsultarIncidencias` o `ConsultarAuditoria` según la ruta | Consultas acotadas y de solo lectura financiera y de auditoría |
| Sesión municipal vigente | `/Notificaciones` y `POST /Cuenta/Logout` | Perfil institucional habilitado. La bandeja revalida capacidad y asignación por aviso. Cierre autenticado con antifalsificación | Campana y acceso de usuario en la barra superior |

Los enlaces se generan por acción MVC. Los alias de entrada siguen resolviendo al flujo canónico. La consulta de verificación conserva la misma ruta y los QR existentes. El perfil municipal se identifica en la barra a partir de la sesión. Las opciones de historial de firma o de cuenta se ofrecen solo cuando exista una ruta vigente y autorizada. OCR sigue diferido.

### Inventario de pantallas y componentes

| Superficie | Vistas y rutas de referencia | Reutilización prevista |
| --- | --- | --- |
| Inicio y consulta pública | `Home/Index`, `Home/Privacy`, `RegistroCivil/Buscar`, `RegistroCivil/BusquedaAvanzada`, `MesaPartes/Validar` | Compartir el formulario POST de tipo y DNI con la continuación protegida de `ConsultarPartida`. Etiquetas dinámicas para año del hecho o de inscripción. Verificación neutral por referencia y QR |
| Identidad y perfil | `Views/Cuenta` con `Login`, `Register`, `VerifyCode`, `ConfirmEmail`, `ResendConfirmation`, `ForgotPassword`, `ResetPassword`, `Perfil` y `ConfirmarCambioCorreo`. `Personal/ConfirmarAcceso` para activación o recuperación municipal | Campos, `_AccountLinkToken`, mensajes de validación y `aviso-sesion.js`. Mantener alertas, OTP, reenvío, cambio seguro de credenciales y sus límites |
| Solicitud, pago y seguimiento | `RegistroCivil/BuscarAutenticada`, `SeleccionarActa` y `Solicitar`. `PagosSat/Orden` para vista `Virtual` o histórica, `PagosSat/Constancia`, `RegistroCivil/Seguimiento` y `Descargar`, `Devoluciones/Estado` y `Constancia` | Cotización y revisión del servidor, `pago-virtual.js`, tarjetas y cronología del propietario, presentación imprimible de constancias y enlaces de descarga autorizados |
| Catálogo y PDF registrales | `RegistroCivil/Index`, `Details`, `Create`, `Edit`, `Importar`, `Originales` y `LeerOriginal` | `_ParticipantesActa`, `tipo-partida.js`, `_PaginaCatalogo`, `catalogo-paginado.js`, validación y confirmación de CSV/Excel, visor privado |
| Atención, firma y finanzas | `MesaPartes/Bandeja`, `Revisar`, `Duplicidad` y `ReportesAsignados`. `Atencion/Bandeja`, `Detalle`, `Supervision`, `Pdf` y `Subsanar`. `Certificacion/Bandeja` y `Original`. `PagosSat/Caja`. `Devoluciones/Bandeja`, `Caja`, `Administracion`, `Revision` e `Imposibilidades` | Tablas y filtros, formularios de acciones existentes, plazos reales, visor privado con salida accesible y enlace de descarga autorizado cuando ya exista |
| Personal y control | `Personal/Index` y `Editar`. `Administracion/Index`, `Supervision`, `Pagos`, `Devoluciones`, `Incidencias` y `Auditoria` | `_Filtro`, `_Filas`, `ConsultasAdministrativas`, paginación y filtros. Tarjetas de métricas y gráficos con valores equivalentes en texto o tabla |
| Notificaciones y mensajes | `Notificaciones/Index`, `Detalle` y `Leer`, vistas de error y aviso pasivo de sesión, plantillas de correo de identidad y avisos operativos | `AvisosOperativos.NoLeidosAsync`, bandeja autorizada, mensajes por resultado y renderizado HTML con texto plano |

### Datos públicos, seguimiento e indicadores

- Inicio público compacto con acceso a solicitud, seguimiento y verificación. Exponer la tarifa de `SolicitudesCiudadanas.Tarifa`, moneda y duración desde las fuentes vigentes en un modelo de vista. El plazo se muestra como 48 horas desde pago confirmado y la tarifa como S/ 13.40 por una copia. Reusar el POST autorizado y la continuación protegida para DNI. La búsqueda avanzada exige tipo, número normalizado y uno de los dos criterios de año vigentes. Usar etiquetas por tipo y una respuesta neutral ante ambigüedad. Excluir el DNI de URL, redirecciones, registros y renderizados públicos de resultados.
- Inicio ciudadano con `CuposDisponiblesAsync` y un resumen propio acotado. `ConsultarAsync` y `HistorialAsync` son las fuentes de propiedad, estado e hitos. Mostrar importe histórico, titulares permitidos y plazos según estado. La representación de expediente conserva `NumeroExpediente` íntegro, incluido el `V2-…` existente, con ajuste de línea, copia y agrupación visual. Los enlaces y búsquedas siguen usando los identificadores vigentes. Los filtros de entregadas y finalizadas se derivan de estados y hechos actuales y conservan la visibilidad de obligaciones financieras pendientes y trámites heredados sin fecha fiable.
- Los accesos al listado general de Mis trámites desde el detalle y la cabecera omiten explícitamente el identificador heredado de la ruta MVC.
- Inicios municipales con resultados acotados de asignación, firma, devolución o supervisión según alcance de las consultas vigentes. Mostrar urgencia desde el plazo persistido. Para el panel, reutilizar `ConsultasAdministrativas`, el mes actual peruano de forma predeterminada y filtros de fecha y tipo. Las nueve medidas se presentan en tarjetas y gráficos simples con HTML, CSS o SVG accesible. Distinguir agregados del periodo de carga actual, mostrar cero cuando sea un dato válido e indicar falta de datos cuando no pueda calcularse el indicador.

### Paginación, sesión y comunicaciones

- Conservar `RegistroCivil/Index`, `MvcWorkflowServices.GetActasAsync`, el cursor protegido vinculado a filtros, el orden por fecha y desempate por identificador, y `_PaginaCatalogo`. SQL obtiene un elemento adicional para decidir si hay continuación y presenta hasta 25. Usar `IntersectionObserver` sobre un punto al final de los resultados y la misma operación para el botón. Mantener una solicitud activa por listado, cancelar o descartar respuestas al cambiar filtros, adjuntar un lote por cursor vigente y detenerse ante fin o pérdida de acceso. Comunicar carga, error, reintento y final en un estado accesible, conservar filas y foco si el fallo es recuperable y dejar el botón disponible cuando el observador falle o se desactive.
- Tratar fragmentos automáticos, estado de sesión, pago y posibles consultas de avisos como lecturas sin actividad en el servidor. Verificar la clasificación del filtro de actividad y mantener la comprobación de autorización en cada petición. Renderizar el contador con la consulta vigente al cargar la página y actualizarlo tras un marcado confirmado. El diseño no requiere polling adicional. Mantener 60 minutos ciudadanos, 30 municipales y aviso pasivo a dos minutos. Las sesiones expiradas requieren autenticación y la continuación sigue siendo voluntaria.
- Compartir la presentación del correo con HTML y texto plano sobre el transporte vigente `SmtpIdentityMail` y el despacho existente. Aplicar codificación de texto y enlaces del portal mediante su base configurada y validada. Permitir solo credenciales temporales y datos ya previstos en los correos de identidad correspondientes. Conservar destinatarios, reintentos, confirmaciones y protección de diagnósticos. Validar entrega local en Mailpit con datos ficticios.

## Risks / Trade-offs

- La cabecera y los accesos rápidos pueden mostrar destinos incorrectos tras una revocación. Usar políticas vigentes compartidas y probar revocación, rutas directas y combinaciones de permisos.
- La carga progresiva puede mezclar filtros o contabilizarse como actividad. Verificar peticiones, cursores, filas y marcas de sesión bajo carga lenta y cambios de filtro en navegador.
- Cabeceras fijas, tablas y visores pueden ocultar el foco o producir desbordamiento. Probar ambos temas a 320, 375, 768, 1024 y 1440 px, reflujo con zoom, navegación por teclado y lectura de estados. Medir contraste de 4.5:1 para texto normal, 3:1 para texto grande y componentes relevantes, y objetivos de puntero de 24 × 24 CSS px o su excepción aplicable. Comprobar `aria-expanded`, nombres accesibles, mensajes anunciados y movimiento reducido. Registrar hallazgos y evidencia frente al objetivo AA. [WCAG 2.2 del W3C](https://www.w3.org/TR/WCAG22/)
- Una etiqueta o gráfico podría sugerir un hecho sin respaldo, o un correo exponer datos de más. Probar el mapeo a hechos reales, falta de denominador, HTML y texto, y minimizar resultados públicos y payloads.

## Migration Plan

El futuro Apply se despliega como cambio de interfaz y recursos, con datos y esquemas existentes. El retorno a la versión web anterior deja los identificadores, documentos y enlaces vigentes utilizables. Las pruebas relacionales dirigidas usan LocalDB desechable y archivos ficticios aislados. Demo, Ronda2, respaldos y originales quedan fuera de la ejecución.

## Open Questions

- Confirmar qué recursos gráficos institucionales cuentan con autorización de uso. La variante tipográfica permite avanzar mientras se confirma.
- La revisión de esta fase usa Edge y Chrome. Por decisión del usuario, la comprobación con lector de pantalla interactivo se realizará en `v2-pruebas-integrales`. WCAG 2.2 AA se mantiene como objetivo.
- Siguen pendientes en pruebas integrales el último recorrido manual anónimo → acceso con OTP → precarga → búsqueda con año y el aviso de validación cuya causa no se confirmó. El procedimiento ciudadano para actas históricas sin DNI queda pendiente de decisión funcional. [Backlog](../../../preparacion-openspec/backlog-pruebas-manuales.md) · [Evidencia de la segunda ronda](../archive/2026-12-04-v2-correcciones-ronda2/tasks.md#pendientes-de-pruebas-integrales)
