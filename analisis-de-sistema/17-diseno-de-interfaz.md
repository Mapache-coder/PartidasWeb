# 17. Diseño de interfaz — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación de diseño objetivo. La dirección visual morada, minimalista, con tema claro y oscuro está aprobada; tokens, nombres de vistas y distribución concreta son propuestas de implementación. Referencias: RF-01 a RF-34, AC-05, AC-07, RNF-05, RNF-08, RNF-12, documentos 13 a 16 y 18. No implica reemplazar todavía las vistas existentes.

## 1. Objetivos y principios

- Facilitar búsqueda gratuita, solicitud sin escrito, confirmación de datos, pago simulado y descarga en pocos pasos.
- Separar portal público/ciudadano de bandejas institucionales; no mostrar controles de roles ajenos.
- Mantener una interfaz institucional moderna con espacios en blanco, jerarquía tipográfica y acciones principales claras.
- Priorizar contenido legible en móvil, teclado y lector de pantalla; objetivo WCAG 2.2 AA según documento 04, sujeto a comprobación.
- Usar ASP.NET Core MVC, Razor Views, Bootstrap 5, CSS personalizado y JavaScript progresivo. Lucide e Inter son candidatos; conservar dependencias existentes útiles y evitar una SPA adicional.
- Usar datos ficticios, y rotular pagos, devoluciones y documentos de la demo como pruebas sin valor oficial o monetario. No incorporar tarifas internacionales.

## 2. Sistema visual propuesto

| Token | Claro | Oscuro | Uso |
| --- | --- | --- | --- |
| `--surface-page` | `#F8F7FC` | `#10111B` | Fondo general |
| `--surface-card` | `#FFFFFF` | `#1C1D2C` | Tarjetas, formularios |
| `--text-primary` | `#1F2030` | `#F3F0FF` | Texto principal |
| `--text-secondary` | `#475569` | `#B4B7C9` | Texto auxiliar |
| `--brand-primary` | `#7C3AED` | `#A78BFA` | Enlaces, acentos y foco |
| `--button-primary` | `#6D28D9` | `#6D28D9` | Botón con texto blanco |
| `--brand-soft` | `#EDE9FE` | `#352653` | Selección y fondos suaves |
| `--border` | `#D8D4E1` | `#45445B` | Separación visual |
| `--success-text` | `#166534` | `#86EFAC` | Éxito acompañado de texto |
| `--warning-text` | `#92400E` | `#FCD34D` | Atención requerida |
| `--error-text` | `#B91C1C` | `#FCA5A5` | Error o denegación |

- Tipografía candidata: Inter o pila de fuentes de sistema, texto base 16 px, auxiliares 14 px, títulos 24–32 px en escritorio, ajustados a móvil. Espaciado base 4/8 px; bordes 8–12 px; sombras discretas.
- Botones: primario morado para la acción principal; secundario con borde; peligro solo para acciones destructivas o denegaciones. Confirmación explícita de operaciones sensibles; no usar solo color.
- Tema: claro, oscuro y preferencia del sistema; selector accesible en cabecera; conservar preferencia local sin información sensible; evitar destellos iniciales; no altera permisos ni estados.
- Contraste: probar texto normal 4.5:1, texto grande y elementos no textuales relevantes 3:1; no dar por certificados los colores antes de verificar combinaciones, estados hover/foco/deshabilitado. Foco visible y no oculto; objetivo de área táctil 44 px cuando sea viable.
- No incluir logos oficiales sin autorización. Nombre visible MiPartida Digital; leyenda «Demostración — datos ficticios» en entornos de prueba.

## 3. Layouts y navegación

| Layout candidato | Usuarios | Composición |
| --- | --- | --- |
| Público | Visitante/verificador | Cabecera con marca, buscar, verificar, ayuda, acceso y tema; contenido centrado; pie informativo y chatbot. |
| Cuenta | Registro/acceso | Formulario breve, instrucciones, enlaces de recuperación y regreso; sin menú interno. |
| Ciudadano | Ciudadano autenticado | Cabecera y navegación: Mis solicitudes, nueva solicitud, notificaciones y perfil; chatbot. |
| Institucional | Trabajador/firmante/admin/caja | Menú lateral según permisos, cabecera con rol activo y tema; bandeja, filtros, detalle, alertas. |

Los nombres de Areas y rutas son candidatos. `Areas/Ciudadano`, `Areas/Trabajador`, `Areas/Firmante`, `Areas/Administrador`, `Areas/Sat` separan presentación; los ocho módulos residen en el mismo proyecto web y no se confunden con las Areas. Reutilizar el acceso `/Cuenta/` existente si es compatible (PD-10).

```mermaid
flowchart TD
    Inicio --> Busqueda
    Inicio --> VerificacionPublica
    Inicio --> Acceso
    Acceso --> Registro
    Acceso --> Recuperacion
    Acceso --> SegundoPaso
    SegundoPaso --> PortalCiudadano
    SegundoPaso --> PortalInstitucional
    Busqueda --> Resultado
    Resultado --> Confirmacion
    Confirmacion --> PagoSimulado
    PagoSimulado --> Seguimiento
    PortalCiudadano --> Seguimiento
    Seguimiento --> Descarga
    Seguimiento --> Subsanacion
    Seguimiento --> Devolucion
    PortalInstitucional --> BandejaRol
```

El diagrama muestra navegación, no autorización automática. La redirección exige sesión completa y rol correspondiente; confirmación vuelve a autenticación si es necesario y retoma solo una referencia validada del resultado, nunca datos confiados al navegador.

## 4. Inventario de vistas

| ID | Vista / pantalla | Actor | RF / CU |
| --- | --- | --- | --- |
| UI-01 | Inicio y servicios | Público | RF-02, RF-28, RF-30; CU-01 |
| UI-02 | Búsqueda y resultados | Público, ciudadano | RF-02, RF-33; CU-01 |
| UI-03 | Verificación pública QR | Público | RF-27; CU-14 |
| UI-04 | Registro ciudadano | Público | RF-01; CU-09 |
| UI-05 | Confirmación de correo | Titular de cuenta pendiente | RF-18, RF-34; CU-09 |
| UI-06 | Inicio de sesión | Usuarios | RF-11; CU-09 |
| UI-07 | Segunda verificación | Cuenta con desafío válido | RF-19, RF-34; CU-09 |
| UI-08 | Olvidé / restablecer contraseña | Público, titular del token | RF-01, RF-34; CU-09 |
| UI-09 | Panel y mis solicitudes | Ciudadano | RF-03, RF-23; CU-11 |
| UI-10 | Confirmación de trámite | Ciudadano | RF-03, RF-33, RF-04; CU-01 |
| UI-11 | Pago simulado y resultado | Ciudadano | RF-04, RF-32; CU-02, CU-18 |
| UI-12 | Detalle y seguimiento | Ciudadano | RF-23, RF-15; CU-11 |
| UI-13 | Subsanación | Ciudadano | RF-14; CU-07 |
| UI-14 | Emisión y descargas | Ciudadano | RF-07; CU-04 |
| UI-15 | Devolución y constancia | Ciudadano | RF-25, RF-26; CU-12, CU-13 |
| UI-16 | Bandeja del trabajador | Trabajador | RF-05, RF-21, RF-23; CU-03, CU-10 |
| UI-17 | Evaluación y observación | Trabajador asignado | RF-05, RF-14, RF-24; CU-03, CU-07, CU-12 |
| UI-18 | Catálogo y detalle registral | Trabajador con permiso | RF-02, RF-17, RF-20; CU-08 |
| UI-19 | Digitalización y versiones | Trabajador autorizado | RF-20; CU-08 |
| UI-20 | Bandeja del firmante | Firmante | RF-21, RF-22, RF-23; CU-04, CU-10 |
| UI-21 | Visor, firma y validación | Firmante asignado | RF-06, RF-07, RF-31; CU-04 |
| UI-22 | Caja SAT simulada | Cajero SAT | RF-26; CU-13 |
| UI-23 | Panel e indicadores | Administrador, trabajador limitado | RF-08, RF-09; CU-05 |
| UI-24 | Personal y roles | Administrador | RF-12, RF-29; CU-06, CU-16 |
| UI-25 | Tarifa y configuración | Administrador | RF-29; CU-16 |
| UI-26 | Evaluación de devoluciones | Administrador autorizado (PD-04) | RF-24, RF-25; CU-12 |
| UI-27 | Auditoría | Administrador autorizado | RF-13; CU-06 |
| UI-28 | Buzón de notificaciones | Usuarios autenticados, según rol | RF-15; CU-07, CU-11 |
| UI-29 | Chatbot / ayuda | Público, ciudadano | RF-28; CU-15 |
| UI-30 | Perfil, tema y cierre de sesión | Usuarios autenticados; tema público | RF-11, RF-30; CU-09, CU-17 |

OCR RF-16 y exportación RF-10 diferidos: no aparecen como funciones habilitadas del MVP. UI-24 no obliga a implementar editor de permisos arbitrarios; roles permitidos se verifican contra Identity existente.

## 5. Especificación de pantallas y comportamiento

### 5.1. Público y acceso (UI-01 a UI-08)

| Vista | Contenido mínimo | Acción / validación | Alternativa |
| --- | --- | --- | --- |
| UI-01 | Título «Tus partidas, sin salir de casa», tres tarjetas nacimiento/matrimonio/defunción, tarifa inicial S/ 13.40, plazo dos días calendario, acceso y verificación. | Buscar partida; ayuda; iniciar sesión. | No afirmar disponibilidad universal ni mostrar datos personales. |
| UI-02 | Tipo de acta, nombres/apellidos y datos de búsqueda permitidos; año y número de acta como candidatos. | Validar criterios mínimos PD-06, límites y coincidencia elegible. Mostrar solo datos mínimos para distinguir. | Sin resultado: verificar datos o contactar Registro Civil; sin orden de pago. Coincidencia ambigua: solicitar precisión. |
| UI-03 | Código opaco de emisión, resultado mínimo y condición de demo. | Consultar registro de emisión; distinguir estado de registro de validación criptográfica de archivo. | Código desconocido/anulado: no verificable o no vigente; sin PDF público. |
| UI-04 | DNI, fecha de emisión, correo, contraseña y confirmación; aviso de privacidad. | RENIEC simulado valida identidad; correo único según política; solo rol ciudadano; no pedir rol institucional. | Datos no coincidentes, validación de formulario y reintento limitado. |
| UI-05 | Estado de confirmación y correo enmascarado cuando el contexto lo permita. | Validar enlace temporal; permitir reenvío controlado. | Token expirado o inválido, guía para solicitar otro; sin activar por fallo de envío. |
| UI-06 | DNI o correo (según mecanismo implementado), contraseña, enlace «¿Olvidaste tu contraseña?», registro. | Credenciales válidas abren desafío, no sesión completa. | Mensaje genérico ante error; límites; no enumerar usuarios. |
| UI-07 | Código temporal de seis dígitos candidato PD-05, indicación de destino enmascarado, reenvío. | Permitir pegar código completo, autocompletado seguro; validar desafío en servidor. | Expiración, límite de intentos o correo fallido; no omitir segundo paso. |
| UI-08 | Solicitar enlace por correo y formulario separado de contraseña nueva/confirmación. | Respuesta genérica; validar token, cambiar contraseña y revocar sesiones previas. | Token usado/expirado: solicitar otro; volver a acceso. |

Wireframe textual (UI-01/UI-02):

```text
[MiPartida Digital]     Buscar | Verificar | Ayuda | Acceder | Tema

              Tus partidas, sin salir de casa
       Copia digital · S/ 13.40 · Hasta 2 días calendario
                       [Buscar partida]

 [Nacimiento]       [Matrimonio]       [Defunción]
 [Consultar]        [Consultar]        [Consultar]

 Buscar partida
 Tipo [selector]  Nombres y apellidos [________________]
 Año / referencia [________]            [Buscar]
 Resultado: coincidencia mínima autorizada [Continuar]

 [Aviso de demostración]                                  [Ayuda]
```

### 5.2. Portal ciudadano (UI-09 a UI-15)

| Vista | Contenido y acciones | Condiciones y estados |
| --- | --- | --- |
| UI-09 | Indicador de cupos activos (ej. 2/3), botón nueva solicitud, tabla/tarjetas con código, tipo, fecha, estado, acción. | Solo propias; si 3 activas, explicar límite; validar servidor; no ocultar historial. |
| UI-10 | Resumen mínimo de acta seleccionada, una copia, solicitante autenticado, importe S/ 13.40 inicial, plazo, casilla de conformidad. Botón «Confirmar y pagar». | Sin solicitud escrita, sin selector de tarifa internacional; revalidar acta, sesión, tarifa y cupo. Si cambió el precio, reconfirmar. |
| UI-11 | Orden, referencia, importe, simulación de éxito/rechazo/timeout según ambiente, resultado y comprobante. | No pedir tarjetas reales ni datos bancarios. Pago incierto: consultar misma orden, no inducir segundo cobro; mostrar éxito solo confirmado. |
| UI-12 | Línea de tiempo, estado actual, fecha límite, alertas, siguiente acción y referencias de pago. | Derivación directa o manual según documento 16; no mostrar asignaciones internas innecesarias; vencimiento no implica cancelación. |
| UI-13 | Motivo subsanable y evidencia requerida, formulario y adjuntos si proceden. | Solo propia en SOL-SUBSANACION; conservar versión; sin nuevo pago. Límites de archivo PD-06. |
| UI-14 | Listado de emisiones, fecha y botón de descarga/descarga nuevamente. | SOL-DISPONIBLE y CER-EMITIDO, archivo íntegro y autorizado; sin cobro adicional. Nunca mostrar PDF preparado como final. |
| UI-15 | Estado de evaluación, importe histórico, orden autorizada, código de barras y guía de caja simulada. | Descargar solo propia DEV-AUTORIZADA; mostrar cobrada como histórica, no como reutilizable. No valor monetario. |

```text
Mi cuenta                                      Tema | Notificaciones
Mis solicitudes                     [Nueva solicitud]
[2 de 3 activas] [Disponibles] [Historial]
Código       Tipo         Estado            Acción
TRAM-DEMO-01  Nacimiento   Para firma        Ver detalle
TRAM-DEMO-02  Defunción    En atención       Ver detalle
TRAM-DEMO-03  Matrimonio   Disponible        Descargar

Detalle TRAM-DEMO-01
✓ Pago confirmado → ✓ Preparado → • Pendiente de firma → ○ Disponible
Fecha límite: [fecha y hora]   Próximo paso: revisión del firmante
```

El indicador de cupos y la liberación al publicar son candidatos PD-02; no basar la lógica únicamente en el contador visual.

### 5.3. Trabajador y firmante (UI-16 a UI-21)

| Vista | Contenido y acciones | Condiciones y estados |
| --- | --- | --- |
| UI-16 | Bandeja asignada, filtros por estado/tipo/fecha límite, prioridad, conteos y detalle. | Solo asignaciones activas propias y datos autorizados; no permitir autoasignación arbitraria. |
| UI-17 | Solicitud, acta y referencia de pago en lectura; historial, original, registrar aprobación, observación o imposibilidad. | SOL-EN-ATENCION con asignación; motivo obligatorio al observar o no emitir; no editar monto ni firmar. |
| UI-18 | Índice registral, búsqueda interna, libro/folio/año, versiones y aptitud. | Permiso explícito de catálogo; campos exactos y actualización PD-06; bloquear duplicado exacto; no fusionar personas automáticamente. |
| UI-19 | Archivo original, carga privada, previsualización, metadatos, verificación y versión vigente. | Comprobar archivo, correspondencia y legibilidad; preservar original; OCR no obligatorio; no cargar en wwwroot. |
| UI-20 | Bandeja de documentos asignados, ruta directa/manual, fecha límite, pendientes y observados. | Solo asignaciones propias vigentes; no firmar en masa en MVP. |
| UI-21 | Visor de PDF preparado, versión, solicitud, estado de validación, descarga para firma local, carga de resultado y observación motivada. | Pago confirmado y preparación vigente; DNIe y PIN solo en herramienta local, nunca pedir PIN web; validar resultado y archivo antes de publicar. |

```text
[Menú institucional] | Pendientes de firma                    [Tema]
                     | TRAM-DEMO-01 · Nacimiento · vence [fecha]
                     | [Visor PDF preparado] | Versión: 2
                     | [Marca de prueba]     | Pago: confirmado
                     |                       | [Descargar para firmar]
                     |                       | [Cargar PDF firmado]
                     |                       | [Registrar observación]
                     | Resultado de validación: pendiente
```

La alternativa manual de firmar y volver a cargar es PD-07; una integración web autorizada puede sustituirla sin cambiar los controles de revisión. No afirmar firma válida por el simple éxito de una carga.

### 5.4. Administración, caja y comunicaciones (UI-22 a UI-30)

| Vista | Contenido y acciones | Restricciones |
| --- | --- | --- |
| UI-22 | Campo código de barras (lector o digitación), beneficiario mínimo, importe, estado, confirmación de identidad y botón «Registrar devolución simulada». | Solo CajeroSat; verificar código y beneficiario en servidor; confirmación atómica; si ya usado, denegar. No autorizar ni editar importe. |
| UI-23 | Solicitudes por tipo/estado, tiempos, vencimientos, archivo digitalizado, recaudación simulada y devoluciones; filtro periodo. | Trabajador solo alcance operativo autorizado; administrador agregados y supervisión; indicar denominador y fuente. |
| UI-24 | Listado de personal, alta administrativa, roles permitidos, activar/desactivar, disponibilidad, historial. | No editar contraseñas directamente, no asignar roles desde formulario público, no otorgar firma/caja automáticamente. |
| UI-25 | Tarifa única inicial, vigencia y auditoría de cambios; parámetros aprobados. | PD-02 y RF-29; cambios solo a órdenes futuras según política; no introducir tarifa internacional. |
| UI-26 | Solicitud de devolución, motivo, pago histórico, beneficiario y evaluación. | Administrador con permiso específico (PD-04); no cobrar ni aprobar caso incompatible con emisión. |
| UI-27 | Eventos por actor, fecha, módulo, acción, resultado y correlación; filtros y detalle redactado. | Solo lectura; sin secretos ni edición o borrado de auditoría. |
| UI-28 | Avisos propios, no leídos, fecha, enlace a recurso y marcar leído. | Validar autorización en enlace; fallo de aviso no revierte operación; no mostrar notificaciones ajenas. |
| UI-29 | Botón flotante accesible, preguntas frecuentes, respuestas con información autorizada y enlaces internos. | No aprobar, pagar, firmar ni exponer actas; aviso de IA y fallback; no solicitar DNI/PIN ni credenciales. |
| UI-30 | Datos de cuenta permitidos, tema, cierre de sesión. | No exponer tokens; cambios de correo/identidad requieren política aprobada; sin autogestión de roles. |

## 6. Componentes reutilizables y estados visuales

| Componente candidato | Reglas de diseño |
| --- | --- |
| Cabecera y menú por rol | Navegación adaptativa, indicador de sección, acceso a tema y sesión; permisos verificados en servidor. |
| Formulario y resumen de errores | Etiquetas explícitas, mensajes vinculados a campos, foco al primer error; no borrar datos válidos salvo secretos. |
| Tarjeta de servicio y resumen | Título, descripción breve, precio vigente, acción única; sin promesa de disponibilidad antes de verificar. |
| Tabla / bandeja | Encabezados semánticos, filtros, paginación, estado textual, detalle; vista móvil por tarjetas cuando convenga. |
| Estado y línea de tiempo | Icono y texto, no solo color; mapa de etiquetas de documento 16; separar estado de pago, trámite y devolución. |
| Visor de PDF | Acceso autorizado, alternativa de descarga solo según rol/etapa, control de error de carga; no URL pública. |
| Modal de confirmación | Resumen, consecuencia y opción cancelar; foco contenido y restaurado; no preconfirmar pagos ni devoluciones. |
| Notificación | Mensaje breve y siguiente paso; anuncio accesible de cambios, conservar aviso en buzón. |
| Carga y error | Indicador de progreso y texto; bloquear doble envío visualmente y aplicar idempotencia en servidor; reintentos según ERR. |
| Estado vacío | Explicar ausencia de resultados, filtros o tareas; proponer siguiente acción permitida. |

Etiquetas ciudadanas candidatas: SOL-PENDIENTE-PAGO «Pendiente de pago»; SOL-PAGADA «Pago confirmado»; SOL-COLA-TRABAJADOR «En espera de atención»; SOL-EN-ATENCION «En atención»; SOL-SUBSANACION «Requiere tu atención»; SOL-PREPARACION «Preparando documento»; SOL-COLA-FIRMANTE/SOL-PENDIENTE-FIRMA «Pendiente de firma»; SOL-CORRECCION «En corrección»; SOL-DISPONIBLE «Disponible para descargar»; SOL-NO-EMITIBLE «En evaluación de resolución»; SOL-DEVOLUCION «Devolución autorizada»; SOL-DEVUELTA «Devolución registrada»; SOL-CERRADA-SIN-PAGO «Cerrada sin pago». Mostrar alertas de plazo aparte. No presentar un pago incierto como fallido o confirmado.

## 7. Responsive, accesibilidad y seguridad

- Probar al menos 320, 375, 768 y 1280 px como anchos candidatos; sin desbordamiento horizontal general, formularios en una columna en móvil, menús colapsables, tablas con alternativa accesible.
- Navegación completa por teclado, orden lógico, etiquetas, contraste, texto alternativo, títulos jerárquicos, enlace saltar contenido y avisos accesibles. Mantener zoom y reducción de movimiento.
- Formularios POST con antiforgery, validación del servidor y ViewModels específicos; no enlazar entidades persistentes desde formularios. Errores genéricos de acceso/recuperación.
- Mantener QR público mínimo, documentos privados y descargas autorizadas; no persistir DNI, contraseñas, PIN, OTP ni tokens en almacenamiento local de navegador, analítica o logs.
- Las operaciones sensibles validan política de rol y recurso según documento 18; ocultar botón es solo UX. Usar mensajes y estados de documento 09.

## 8. Aceptación de interfaz

| ID | Prueba | Resultado esperado |
| --- | --- | --- |
| UX-01 | Buscar sin cuenta y sin coincidencia | No se crea solicitud ni pago; orientación clara. |
| UX-02 | Registrarse, confirmar correo, OTP y recuperar | Flujo navegable y mensajes accesibles; sin acceso prematuro. |
| UX-03 | Confirmar trámite | Una copia, tarifa inicial visible, conformidad explícita; sin tarifa internacional. |
| UX-04 | Alcanzar tres cupos | Explicar límite y bloquear en servidor. |
| UX-05 | Pago incierto | Estado real, consulta de orden, sin doble cobro. |
| UX-06 | Atención directa y manual | Bandeja y acciones coherentes con estado y rol. |
| UX-07 | Firma observada/inválida | Sin descarga final, motivo y corrección autorizada. |
| UX-08 | Descargar y verificar QR | Descarga propia; verificación pública mínima. |
| UX-09 | Caja SAT | Identidad y confirmación, uso único, sin dinero real. |
| UX-10 | Tema claro/oscuro y tamaños | Legibilidad, preferencia conservada y navegación sin cambios de permiso. |
| UX-11 | Solo teclado y lector de pantalla | Recorridos principales operables; foco y errores comprensibles. |
| UX-12 | IA no disponible | Respuesta de respaldo; trámite principal operativo. |
| UX-13 | Acceso cruzado por URL | Denegación del servidor, no solo ausencia de botón. |

No se han construido ni probado estas vistas. Las rutas, componentes Razor y estilos definitivos se decidirán después de revisar código existente (PD-10); PD-05/06/07/08 condicionan formularios, archivos, firma y proveedores. Referenciar UI y UX en propuestas OpenSpec sin convertir los wireframes en pantallas certificadas.
