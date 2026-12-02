# 14. Módulos funcionales — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación funcional objetivo. Complementa `requerimientos.md`, `03-requisitos-funcionales.md`, `06-drivers-arquitectonicos.md` y `13-reglas-de-negocio.md`. La estructura física y contratos de código son propuestas hasta revisar PD-10. No exige reestructurar ahora la solución ni crear bibliotecas independientes.

## 1. Principios de modularidad

Dos contextos existentes, `IdentityDbContext` y `AuditoriaDbContext`, comparten una BD física por entorno e historiales separados. M03 conserva cupo y plazo; M04 conserva pago y devolución; M05 controla publicación idempotente `SIMULADO`; M06 notifica después de confirmar el estado. Aplican las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md).

- Un monolito modular con ASP.NET Core MVC .NET 9, un proyecto web `PartidasWeb`, un proceso de aplicación y un despliegue. `PartidasWeb.Tests` permanece separado como proyecto de pruebas, no como servicio.
- Los ocho módulos representan capacidades de negocio, no perfiles de usuario, carpetas técnicas o servicios desplegables independientemente.
- MVC Areas organiza la presentación por rol; los controladores consumen contratos de aplicación, no acceden a entidades persistentes de otros módulos.
- Cada módulo posee sus reglas, sus cambios de estado y sus datos de negocio. Las interfaces internas intercambian identificadores, DTO y resultados explícitos, no entidades EF rastreadas de otros módulos.
- La base SQL puede compartirse físicamente. Esquemas, DbContext, migraciones y claves entre módulos se definirán en arquitectura después de inspeccionar el código (PD-10).
- No introducir microservicios, broker, Redis, colas externas ni Azure Functions obligatorios. La cola de atención y los reintentos pueden persistirse en SQL dentro del mismo proceso.
- Auditoría, autorización y observabilidad atraviesan módulos mediante contratos mínimos; no convertir `Shared` ni M08 en un módulo que controle toda la lógica.

## 2. Catálogo y cobertura de requisitos

| ID | Módulo | RF propios | CU principales |
| --- | --- | --- | --- |
| M01 | Identidad y acceso | RF-01, RF-11, RF-12, RF-18, RF-19 | CU-06, CU-09 |
| M02 | Registro civil | RF-02, RF-16 (diferido), RF-17, RF-20 | CU-01, CU-03, CU-08 |
| M03 | Gestión de trámites | RF-03, RF-05, RF-14, RF-21, RF-22, RF-23, RF-33 | CU-01, CU-03, CU-07, CU-10, CU-11 |
| M04 | Gestión financiera | RF-04, RF-24, RF-25, RF-26, RF-32 | CU-02, CU-12, CU-13, CU-18 |
| M05 | Certificación y entrega | RF-06, RF-07, RF-27, RF-31 | CU-04, CU-14 |
| M06 | Comunicaciones | RF-15, RF-34 | CU-07, CU-09, CU-11 |
| M07 | Asistencia inteligente | RF-28 | CU-15 |
| M08 | Administración y control | RF-08, RF-09, RF-10 (diferido), RF-13, RF-29 | CU-05, CU-06, CU-16 |
| Transversal | Presentación | RF-30 | CU-17 |

## 3. Especificación por módulo

### M01. Identidad y acceso

**Responsabilidad:** acreditar identidad simulada, gestionar cuentas, credenciales, sesiones y permisos. La identidad de una persona en un acta no equivale a una cuenta autenticada.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-01, ACT-04, ACT-06, ACT-11 y cuentas institucionales ACT-02, ACT-03, ACT-10. |
| Funciones | Registrar ciudadano, validar DNI/fecha de emisión, confirmar correo, iniciar y cerrar sesión, segundo paso, recuperación, autorización, administración técnica de cuentas y roles. |
| Datos propios | Usuario, roles, identidad verificada, estado de correo, desafíos/tokens y sesión según Identity. |
| Entrada | Datos de registro, credenciales, código o token; solicitud administrativa autorizada. |
| Salida | Resultado de verificación, cuenta, contexto autenticado, resultado de autorización. |
| Contratos candidatos | `IIdentityVerification`, `IAccountService`, `IAccessPolicy`, proveedor de correo M06. |
| Vistas | Registro, login, confirmación, OTP, olvidé contraseña, restablecer contraseña y perfil. |
| Límites | No posee actas, pagos ni documentos; no envía correo directamente desde controladores; M08 inicia gestión de usuarios, M01 ejecuta cambios autorizados. |
| Reglas y errores | RN-12, RN-15 a RN-18, RN-43; SEG-01 a SEG-14 según aplicación; ERR-11 a ERR-14, ERR-22. |
| Aceptación | Sesión completa solo tras segundo paso; token inválido no cambia contraseña; rol público no escala privilegios. |

### M02. Registro civil

**Responsabilidad:** mantener índice registral independiente, documentos originales y sus versiones. El 75 % digitalizado es escenario ficticio, no cobertura real ni una restricción a nuevos registros.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-09, ACT-01, ACT-02, ACT-04 con permisos específicos. |
| Funciones | Buscar existencia, gestionar catálogo, localizar original físico, cargar, verificar, detectar duplicidad y actualizar aptitud. OCR diferido. |
| Datos propios | Persona registral, acta, oficina, libro/folio, versión original, estado y verificación de archivo. |
| Entrada | Criterios de búsqueda autorizados, referencia registral y archivo original. |
| Salida | Resumen mínimo público, referencia interna, elegibilidad y versión verificada del original. |
| Contratos candidatos | `IRegistryQuery`, `IActRecordService`, `IOriginalDocumentService`. |
| Vistas | Buscador público, resultados mínimos, catálogo interno, detalle del acta, visor y digitalización. |
| Límites | No crea solicitud ni determina pago; no prepara copia certificada ni firma; almacenamiento físico privado mediante adaptador común, permisos y metadatos bajo M02. |
| Reglas y errores | RN-01, RN-09, RN-19 a RN-23; SEG-15, SEG-16; ERR-15 y errores de archivo del documento 09. |
| Aceptación | Sin resultado no se habilita solicitud; un original verificado se reutiliza; duplicado exacto bloqueado. |

### M03. Gestión de trámites

**Responsabilidad:** coordinar el ciclo de vida de una solicitud y las rutas de atención. Es propietario del estado del trámite, no del pago ni del certificado.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-01, ACT-02, ACT-03, ACT-04 y automatización interna. |
| Funciones | Confirmar solicitud directa, validar cupos, activar tras pago, seleccionar ruta, asignar, reasignar según política, evaluar, observar, subsanar, controlar plazos y seguimiento. |
| Datos propios | Solicitud, solicitante ID, acta ID, confirmación, fecha límite, asignación, historial, observación y resolución. |
| Entrada | Acta elegible, ciudadano autenticado, confirmación de pago, resultado de evaluación o emisión. |
| Salida | Código de seguimiento, tarea asignada, estado, requerimiento de preparación, solicitud motivada de devolución. |
| Contratos candidatos | `IRequestService`, `IRequestStatusQuery`, `IAssignmentService`, `IRequestWorkflow`. |
| Vistas | Confirmación, mis solicitudes, detalle, historial, subsanación, bandejas y alertas. |
| Límites | No confirma pagos por sí mismo, no modifica originales de M02 directamente, no firma ni autoriza cobro en caja. |
| Reglas y errores | RN-02 a RN-04, RN-06 a RN-08, RN-13, RN-14, RN-27 a RN-31; ERR-16, ERR-18, ERR-19, ERR-25. |
| Aceptación | Cuarta solicitud bloqueada; ruta directa solo para acta apta; una asignación activa por etapa; cola persistente si no hay personal. |

### M04. Gestión financiera

**Responsabilidad:** manejar tarifa única, órdenes, confirmación, conciliación y devoluciones ficticias.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-01, ACT-05, ACT-02, ACT-04, ACT-10. |
| Funciones | Calcular precio, generar orden, simular pago, comprobar confirmación, emitir comprobante, evaluar devolución, generar código, registrar uso único. |
| Datos propios | Tarifa vigente e historial, orden, intentos, transacción, comprobante, devolución, uso de código. |
| Entrada | Identificador de solicitud/cupo válido, resultado SAT simulado, solicitud motivada de devolución y autorización. |
| Salida | Referencia y estado del pago, importe histórico, constancia, resultado de devolución. |
| Contratos candidatos | `IPaymentService`, `IPaymentStatusQuery`, `ITariffQuery`, `IRefundService`, `ISatProvider`. |
| Vistas | Confirmación de importe, pasarela de prueba, comprobante, devolución, caja simulada y consulta de tarifa inicial. |
| Límites | No activa trámites directamente en tablas M03; notifica resultado confirmado por contrato; no modifica documentos ni concede permisos. No dinero real. |
| Reglas y errores | RN-03, RN-05, RN-06, RN-10, RN-24 a RN-26, RN-36 a RN-39; ERR-17, ERR-21. |
| Aceptación | Tarifa inicial S/ 13.40; confirmar dos veces no duplica; una devolución solo se registra una vez. |

### M05. Certificación y entrega

**Responsabilidad:** preparar PDF ficticio desde original verificado, gestionar revisión y aprobación simulada, comprobar integridad, publicar y entregar bytes inmutables.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-03, ACT-07, ACT-01, ACT-08, ACT-09, ACT-02 para corrección autorizada. |
| Funciones | Preparar PDF y QR, revisar, observar, aprobar por botón mediante proveedor simulado interno, validar versión, integridad y recuperabilidad, habilitar emisión, descargar, verificar código. |
| Datos propios | Versión preparada y emitida, evidencia SIMULADO, SHA-256, código público, descargas. |
| Entrada | Solicitud pagada apta, referencia a original verificado, asignación vigente del firmante. |
| Salida | Observación, resultado de firma, emisión válida o fallida, descarga autorizada, información pública mínima. |
| Contratos candidatos | `ICertificationService`, `ISignatureValidator`, `IIssuanceQuery`, `IDeliveryService`. |
| Vistas | Bandeja de firma, visor PDF, botón de aprobación, observaciones, descarga y verificación pública. |
| Límites | No controla precio ni reemplaza original registral; no recibe PIN ni clave privada; QR no expone PDF. No afirmar validez oficial de la demo. |
| Reglas y errores | RN-11, RN-30, RN-32 a RN-35, RN-39; SEG-16, SEG-17; ERR-19, ERR-20, ERR-24. |
| Aceptación | Una aprobación incoherente, obsoleta o con PDF irrecuperable bloquea la entrega; redescarga no genera pago; código público no da acceso a PDF privado. |

### M06. Comunicaciones

**Responsabilidad:** entregar avisos por rol y correo transaccional solicitado por módulos de negocio.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-01, ACT-02, ACT-03, ACT-04, ACT-11. |
| Funciones | Crear notificación interna, marcar lectura, enviar confirmación, OTP y recuperación, registrar estado de envío y reintentos limitados. |
| Datos propios | Aviso, destinatario ID, plantilla, estado de entrega y referencia de correlación; no conservar secretos en historial. |
| Entrada | Evento confirmado o petición de envío autorizada con contenido mínimo. |
| Salida | Resultado de entrega o fallo; aviso persistido. |
| Contratos candidatos | `INotificationService`, `IEmailService`. |
| Vistas | Campana de notificaciones, bandeja de avisos y preferencias permitidas. |
| Límites | No genera ni valida tokens de identidad; no cambia estado de negocio por un fallo de aviso; no consulta datos ajenos directamente. |
| Reglas y errores | RN-12, RN-41; RF-15, RF-34; ERR-22. |
| Aceptación | Fallo de correo no concede acceso; fallo de aviso no revierte pago; reintento no duplica acción de negocio. |

### M07. Asistencia inteligente

**Responsabilidad:** orientar sobre el servicio mediante información autorizada y proveedor IA intercambiable.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-09, ACT-01, ACT-12; ACT-04 para contenido autorizado si se habilita. |
| Funciones | Explicar requisitos, tarifa y plazo; guiar navegación; responder preguntas frecuentes; fallback si el proveedor falla. Consulta personal de seguimiento solo si se habilita con autorización específica. |
| Datos propios | Base de conocimiento autorizada y configuración no secreta; métricas mínimas de operación. |
| Entrada | Pregunta y contexto estrictamente necesario. |
| Salida | Respuesta informativa y enlaces internos autorizados. |
| Contratos candidatos | `IAssistantService`, `IAiProvider`, `IKnowledgeSource`. |
| Vistas | Chatbot flotante público y ciudadano. |
| Límites | No accede a SQL registral ni recibe credenciales, DNI completo o PDF; no ejecuta pagos, firma, devoluciones ni decisiones administrativas. |
| Reglas y errores | RN-42; SEG-20; ERR-23. |
| Aceptación | Si falla IA, muestra orientación conocida; ninguna instrucción de usuario otorga privilegios. |

### M08. Administración y control

**Responsabilidad:** supervisión, configuración de políticas autorizadas, auditoría e indicadores. No sustituye a los propietarios de datos de otros módulos.

| Elemento | Definición |
| --- | --- |
| Actores | ACT-04, ACT-02 para reportes autorizados. |
| Funciones | Panel de gestión, gestionar personal mediante M01/M03, tarifa mediante M04, consulta de auditoría, reportes e indicadores; exportación diferida. |
| Datos propios | Registro de auditoría, configuración transversal y proyecciones/reportes permitidos. La disponibilidad pertenece al proceso de asignación M03; tarifa a M04; roles a M01. |
| Entrada | Evento auditado, filtros de reporte y cambio administrativo autorizado. |
| Salida | Indicadores, historial, resultado de comandos dirigidos a módulos propietarios. |
| Contratos candidatos | `IAuditWriter`, `IAuditQuery`, `IReportingService`, `IAdministrationService`. |
| Vistas | Dashboard, personal, roles, tarifa, devoluciones a autorizar, auditoría e indicadores. |
| Límites | No firma ni registra cobro por ser administrador; no modifica estados financieros o registrales mediante SQL directo; auditoría no editable por UI. |
| Reglas y errores | RN-40, RN-43, RN-44; ERR-26. |
| Aceptación | Cambios auditados, segregación de funciones, indicadores reconciliables y datos ficticios identificados. |

## 4. Colaboración entre módulos

Los siguientes contratos son conceptuales, no clases existentes. Las dependencias de ejecución y las referencias de código no son equivalentes: un resultado puede volver al coordinador sin una referencia circular. La composición de dependencias pertenece al host web.

| Consumidor o coordinador | Proveedor | Intercambio mínimo | Condición |
| --- | --- | --- | --- |
| MVC/M03 | M01 | Contexto de actor y autorización | Toda operación protegida. |
| M03 | M02 | ID de acta, elegibilidad y versión verificada | Revalidar antes de pagar o preparar. |
| M03 | M04 | Orden, estado e importe de pago | Confirmación idempotente; M03 actualiza su estado. |
| M03 | M05 | Solicitud apta y versión original autorizada | M05 devuelve resultado de emisión u observación. |
| M05 | M02 | Lectura autorizada de versión original inmutable | Sin escribir el catálogo directamente. |
| M03 | M04 | Referencia de solicitud y motivo de devolución | M04 evalúa su propio pago y orden. |
| M01 y módulos de negocio | M06 | Petición de aviso o correo con datos mínimos | Fallos de envío tratados por separado. |
| M07 | M04 y conocimiento autorizado | Tarifa actual y contenido informativo | Solo lectura, sin operaciones financieras. |
| M07 (opcional) | M03 | Estado de solicitud propia | Solo tras validar sesión y recurso; no obligatorio. |
| M08 | M01, M03, M04, M05, M02 | Comandos de administración y consultas limitadas | No acceso directo a tablas ajenas. |
| Todos | Contrato de auditoría M08 | Evento, correlación, recurso y resultado | Escritura por puerto mínimo sin depender del servicio de reportes. |

Para evitar un ciclo de dependencias entre M08 y los módulos auditados, separar el puerto de escritura de auditoría de los servicios de administración y reportes. M03 coordina las transiciones; los demás módulos devuelven resultados y no invocan recursivamente la coordinación del trámite. La ubicación concreta de contratos y composición se definirá en PD-10. Para eventos críticos, guardar estado y evidencia de auditoría de forma coherente mediante transacción local o mecanismo persistente equivalente. No imponer un bus distribuido.

```mermaid
flowchart TD
    UI[Presentacion MVC y Areas] --> ID[M01 Identidad]
    UI --> TR[M03 Tramites]
    UI --> RG[M02 Registro civil]
    UI --> CF[M05 Certificacion]
    UI --> FN[M04 Finanzas]
    UI --> IA[M07 Asistente]
    UI --> AD[M08 Administracion]
    TR --> RG
    TR --> FN
    TR --> CF
    CF --> RG
    ID --> CO[M06 Comunicaciones]
    TR --> CO
    IA --> FN
    AD --> ID
    AD --> TR
    AD --> FN
    AD --> CF
    AD --> RG
```

Diagrama de consultas y comandos de alto nivel; los puertos transversales de autorización, auditoría y almacenamiento se omiten por legibilidad. No representa una matriz de referencias entre ensamblados.

## 5. Organización interna candidata

```text
PartidasWeb/
  Areas/                         # Presentacion por perfil
  Controllers/                   # Rutas publicas y cuenta segun diseno
  Views/                         # Vistas compartidas y publicas
  Modules/
    Identity/
    Registry/
    Requests/
    Payments/
    Certification/
    Notifications/
    Assistant/
    Administration/
  Shared/                        # Contratos/elementos transversales minimos
  Infrastructure/                # Adaptadores tecnicos y composicion
  Data/                          # Configuracion de persistencia segun PD-10
  wwwroot/                       # Solo recursos publicos CSS/JS/iconos
  Program.cs
```

Dentro de cada módulo, agrupar contratos, servicios/casos de uso, modelos de dominio y persistencia de acuerdo con su complejidad. No duplicar carpetas vacías ni mover código heredado sin propuesta OpenSpec. Los originales y PDF privados nunca se ubican en `wwwroot`.

## 6. Controles de modularidad y aceptación

| Control | Evidencia prevista |
| --- | --- |
| Propiedad de datos | Revisión de escrituras y consultas por módulo, sin acceso directo a tablas ajenas. |
| Contratos | DTO y resultados explícitos; sin exponer secretos ni entidades rastreadas fuera del propietario. |
| Dependencias | Revisión del grafo, sin ciclos entre implementaciones; composición por DI. |
| Consistencia | Pruebas de cupos, pago, asignación, emisión y devolución concurrentes. |
| Sustitución | Adaptadores RENIEC/SAT simulados y almacenamiento local/Azure sin cambiar reglas de negocio. |
| Despliegue | Un único proyecto web publicable; pruebas separadas. |
| Aislamiento de fallos | Error de IA/aviso no bloquea ruta principal; error de identidad/pago/firma no concede acceso o entrega. |

## 7. Trazabilidad y decisiones pendientes

El catálogo de la sección 2 cubre RF-01 a RF-34 exactamente una vez como propietario funcional o transversal. RF-10 y RF-16 se conservan diferidos. Las relaciones CU son de colaboración y pueden repetirse. PD-01 a PD-09 controlan detalles de negocio y de proveedores; PD-10 controla estructura física, migraciones y código heredado. Las áreas MVC, nombres de interfaces y estrategias de persistencia son candidatos para la etapa arquitectónica, no una orden para reorganizar el código actual. La matriz de permisos definitiva se desarrollará en `18-matriz-de-permisos.md`.
