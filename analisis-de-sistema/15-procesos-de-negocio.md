# 15. Procesos de negocio — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. Los procesos PN complementan los casos de uso CU sin sustituirlos. Diagramas Mermaid de flujo lógico, no diagramas BPMN formales ni código ejecutable. Las decisiones PD se conservan pendientes. Referencias: `03-requisitos-funcionales.md`, `08-casos-de-uso.md`, `09-gestion-de-errores.md`, `10-flujos-de-seguridad.md`, `12-matriz-de-auditoria.md`, `13-reglas-de-negocio.md` y `14-modulos-funcionales.md`.

## 1. Mapa de procesos

| ID | Proceso | Responsable funcional | CU | RF principales |
| --- | --- | --- | --- | --- |
| PN-01 | Registrar y verificar identidad | M01 / M06 | CU-09 | RF-01, RF-18, RF-34 |
| PN-02 | Autenticar y recuperar acceso | M01 / M06 | CU-09 | RF-01, RF-11, RF-19, RF-34 |
| PN-03 | Consultar acta y confirmar solicitud | M02 / M03 | CU-01 | RF-02, RF-03, RF-12, RF-33 |
| PN-04 | Procesar y conciliar pago simulado | M04 / M03 | CU-02, CU-18 | RF-04, RF-32 |
| PN-05 | Derivar y asignar atención | M03 | CU-10 | RF-21, RF-22 |
| PN-06 | Localizar, digitalizar y evaluar acta | M02 / M03 | CU-03, CU-08 | RF-05, RF-17, RF-20 |
| PN-07 | Gestionar observaciones y subsanación | M03 / M05 | CU-07, CU-04 | RF-14, RF-15, RF-31 |
| PN-08 | Preparar, firmar y emitir | M05 / M03 | CU-04 | RF-06, RF-07, RF-31 |
| PN-09 | Entregar, descargar y verificar | M05 / M06 | CU-04, CU-14 | RF-07, RF-12, RF-27, RF-15 |
| PN-10 | Evaluar y registrar devolución | M04 / M03 | CU-12, CU-13 | RF-24, RF-25, RF-26 |
| PN-11 | Controlar plazos, notificar y supervisar | M03 / M06 / M08 | CU-05, CU-06, CU-11, CU-16 | RF-08, RF-09, RF-13, RF-15, RF-23, RF-29 |
| PN-12 | Orientar mediante asistente | M07 | CU-15 | RF-28 |

RF-30 y CU-17 son transversales a las vistas de todos los procesos. RF-16 (OCR) y RF-10 (exportación) permanecen diferidos; no condicionan los flujos. RNF y SEG se aplican de forma transversal.

## 2. Flujo integral del trámite

```mermaid
flowchart TD
    A[Consultar indice registral] --> B{Acta elegible encontrada}
    B -->|No| C[Orientar a Registro Civil sin cobro]
    B -->|Si| D[Autenticar y confirmar solicitud]
    D --> E{Cupo disponible}
    E -->|No| F[Informar limite de tres]
    E -->|Si| G[Generar orden de pago independiente]
    G --> H{Pago confirmado}
    H -->|No| I[Conciliar o gestionar fallo]
    H -->|Si| J{Original verificado y apto}
    J -->|Si| K[Preparar copia con QR]
    J -->|No| L[Asignar trabajador o mantener en cola]
    L --> M[Localizar digitalizar y evaluar]
    M --> N{Emision posible}
    N -->|Si| K
    N -->|Subsanable| O[Observar y corregir]
    O --> M
    N -->|Sin solucion| P[Evaluar devolucion]
    K --> Q[Asignar firmante o mantener en cola]
    Q --> R[Revisar y firmar con DNIe]
    R --> S{Firma e integridad validas}
    S -->|No| T[Corregir o reintentar sin liberar PDF]
    T --> Q
    S -->|Si| U[Emitir y habilitar descarga]
    U --> V[Notificar y registrar descargas]
    P --> W[Autorizar y generar orden de devolucion]
    W --> X[Verificar y registrar uso unico en caja]
```

El flujo de cobro de devolución se realiza únicamente tras autorización. La observación del firmante que afecte el original o la preparación devuelve el trabajo al responsable correspondiente según PN-07. Un fallo técnico de firma por sí solo no justifica rechazo definitivo. Los diagramas no fijan nombres físicos de estados: el documento 16 definirá transiciones y terminales.

## 3. Procesos detallados

### PN-01. Registrar y verificar identidad

**Inicio:** visitante decide crear cuenta. **Responsables:** ciudadano, M01, RENIEC simulado y M06. **Entrada:** DNI/fecha de emisión ficticios, correo, contraseña. **Salida:** cuenta confirmada, o registro pendiente/no verificado.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | Ciudadano | Ingresar datos de DNI y fecha de emisión. | Petición de verificación. |
| 2 | M01 | Consultar RENIEC simulado y comprobar coincidencia. | Identidad verificada o rechazo. |
| 3 | Ciudadano / M01 | Registrar correo, contraseña y aceptación de condiciones aplicables. | Cuenta pendiente de confirmación, sin roles institucionales. |
| 4 | M01 / M06 | Generar token de confirmación y enviar al correo. | Envío registrado sin exponer token en auditoría. |
| 5 | Ciudadano / M01 | Abrir enlace y validar token. | Correo confirmado y cuenta habilitada según política. |

**Alternativas:** DNI no coincidente: no verificar (ERR-11); correo ya registrado: respuesta segura; fallo de envío: reintento limitado, sin confirmar cuenta (ERR-22); enlace inválido/vencido: solicitar nuevo enlace según PD-05. Confirmar correo no sustituye comprobación DNI. **Reglas:** RN-12, RN-15 a RN-18, RN-41. **Evidencia:** alta, resultado de verificación y confirmación, sin secretos. **Aceptación:** cuenta no confirmada no puede solicitar partidas.

### PN-02. Autenticar y recuperar acceso

**Inicio:** usuario accede a login o selecciona olvidé contraseña. **Responsables:** M01 y M06; ciudadano. **Salida:** sesión completa o contraseña restablecida sin sesión automática.

```mermaid
flowchart TD
    A[Inicio de sesion] --> B{Recuerda contrasena}
    B -->|Si| C[Validar credenciales y correo confirmado]
    C --> D{Credenciales validas}
    D -->|No| E[Denegar con respuesta segura]
    D -->|Si| F[Enviar codigo temporal por correo]
    F --> G[Ingresar y validar codigo]
    G --> H{Codigo valido y no usado}
    H -->|No| I[Denegar acceso completo y limitar intentos]
    H -->|Si| J[Crear sesion y aplicar permisos]
    B -->|No| K[Solicitar recuperacion por correo]
    K --> L[Responder genericamente]
    L --> M[Enviar enlace si cuenta elegible]
    M --> N{Token valido}
    N -->|No| O[Rechazar y ofrecer nueva solicitud]
    N -->|Si| P[Cambiar contrasena e invalidar sesiones]
    P --> A
```

**Controles:** no crear sesión completa entre contraseña y OTP; no enumerar cuentas; no guardar tokens/códigos en logs; limitar intentos y reenvíos; validar recuperación de uso único. **Excepciones:** ERR-12, ERR-13, ERR-14, ERR-22. **Reglas:** RN-12, RN-17, RN-18, RN-41. Los tiempos y la política de factor institucional permanecen en PD-05; este diagrama describe el acceso ciudadano. **Aceptación:** recuperación exitosa exige nuevo acceso con segundo paso.

### PN-03. Consultar acta y confirmar solicitud

**Inicio:** visitante o ciudadano busca nacimiento, matrimonio o defunción. **Responsables:** M02, M03 y M01. **Salida:** solicitud confirmada elegible para pago o consulta sin trámite.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | Visitante | Seleccionar tipo y criterios autorizados. | Consulta gratuita. |
| 2 | M02 | Buscar índice y filtrar resultados mínimos. | Coincidencia elegible o ausencia. |
| 3 | Ciudadano | Seleccionar acta e iniciar sesión si procede. | Solicitante autenticado. |
| 4 | M03 | Revalidar acta, restricciones y cupo. | Elegibilidad comprobada. |
| 5 | M03 / M04 | Mostrar una copia, tarifa única y datos mínimos. | Resumen previo al pago. |
| 6 | Ciudadano | Confirmar expresamente la solicitud. | Confirmación registrada. |
| 7 | M03 | Registrar solicitud y controlar cupo de forma atómica; reservar según PD-02. | Referencia para PN-04. |

**Alternativas:** sin resultado: orientar sin afirmar inexistencia física; ambigüedad: pedir criterios adicionales sin exponer datos; tres activas: bloquear; acta restringida: no permitir solicitud; duplicado activo del mismo usuario: bloqueo propuesto PD-02. Si la tarifa o el acta cambia antes de crear orden, volver a mostrar confirmación. **Reglas:** RN-01 a RN-06, RN-13, RN-14, RN-19 a RN-21, RN-27. **Errores:** ERR-15, ERR-16. **Aceptación:** no se puede iniciar pago de acta no indexada ni superar cupo mediante peticiones simultáneas.

### PN-04. Procesar y conciliar pago simulado

**Inicio:** solicitud confirmada y cupo válido. **Responsables:** M04, SAT simulado, M03 y ciudadano. **Salida:** confirmación de un pago o resultado pendiente/fallido/expirado, sin movimiento monetario.

```mermaid
flowchart TD
    A[Calcular tarifa en servidor] --> B[Generar orden unica]
    B --> C[Procesar pago SAT simulado]
    C --> D{Resultado verificable}
    D -->|Confirmado| E[Validar orden importe moneda y referencia]
    E --> F{Confirmacion coherente}
    F -->|Si| G[Persistir pago de forma idempotente]
    G --> H[Entregar comprobante y comunicar resultado a tramites]
    F -->|No| I[Retener y conciliar inconsistencia]
    D -->|Fallido| J[Mostrar fallo y permitir reintento controlado]
    D -->|Incierto| K[Consultar misma orden antes de reintentar]
    K --> D
```

**Controles:** no confiar en el navegador; importe inicial S/ 13.40, moneda PEN; conservar orden e importe histórico; un único pago exitoso por solicitud; una confirmación repetida no duplica solicitud ni atención. **Excepciones:** timeout o error de persistencia: consultar orden y conciliar; expiración y pago tardío: retener para resolución segura, sin activar cuarta solicitud ni perder evidencia (PD-02). Si pago confirmado y solicitud no activada por fallo, reanudar desde confirmación persistida sin cobrar otra vez. **Reglas:** RN-03 a RN-06, RN-14, RN-24 a RN-27. **Errores:** ERR-17. **Aceptación:** dos confirmaciones de la misma operación producen un único avance de trámite.

### PN-05. Derivar y asignar atención

**Inicio:** M03 recibe confirmación persistida y coherente. **Responsables:** M03, M02, M05; personal autorizado. **Salida:** tarea de trabajador o preparación/cola de firma.

```mermaid
flowchart TD
    A[Validar pago confirmado y estado de solicitud] --> B[Consultar elegibilidad y version original]
    B --> C{Digitalizada verificada y apta}
    C -->|Si| D[Solicitar preparacion a certificacion]
    D --> E[Seleccionar firmante autorizado]
    C -->|No| F[Seleccionar trabajador autorizado]
    E --> G{Personal disponible}
    F --> G
    G -->|No| H[Persistir cola de etapa]
    H --> I[Reevaluar al cambiar disponibilidad]
    I --> G
    G -->|Si| J[Registrar asignacion unica y notificar]
```

**Reglas:** RN-07, RN-22, RN-28, RN-29. No contar como lista para firma una copia aún no preparada; si preparación falla, registrar incidencia y reintentar sin asignar archivo incompleto. Selección por menor carga, desempate, reintentos y reasignación son candidatos PD-01. La cola conserva etapa, fecha límite y correlación. **Errores:** ERR-18. **Aceptación:** pago confirmado de acta apta no pasa por revisión del trabajador; sin personal no se pierde el trámite; dos despachos concurrentes no duplican asignación.

### PN-06. Localizar, digitalizar y evaluar acta

**Inicio:** trabajador recibe asignación manual. **Responsables:** ACT-02, M02, M03. **Entrada:** acta indexada y solicitud pagada. **Salida:** versión original verificada, observación o imposibilidad motivada.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | Trabajador | Abrir solicitud asignada y consultar índice interno. | Referencia de acta y localización. |
| 2 | M02 / trabajador | Comprobar si otra atención ya generó una versión apta. | Reutilizar o localizar archivo físico. |
| 3 | Trabajador | Escanear o cargar original, si corresponde. | Archivo privado pendiente de verificación. |
| 4 | M02 | Validar formato, contenido, duplicidad y almacenamiento. | Versión registrada con hash y origen. |
| 5 | Trabajador | Revisar legibilidad, integridad, páginas y correspondencia. | Verificado y apto, observado o no apto. |
| 6 | M03 | Registrar decisión, evidencia y nueva ruta. | PN-08, PN-07 o PN-10 según resultado. |

**Alternativas:** archivo ilegible: volver a escanear; diferencia con índice: corregir mediante proceso autorizado conservando versiones; acta física no localizada: investigación y justificación; imposibilidad sin solución: evaluar devolución; archivo malicioso/no permitido: rechazar carga. Coordinar solicitudes concurrentes sobre la misma acta para no sobrescribir originales ni repetir digitalización innecesariamente. OCR no es prerrequisito. **Reglas:** RN-09, RN-20 a RN-23, RN-30, RN-36. **Aceptación:** documento no verificado no puede pasar por ruta automática.

### PN-07. Gestionar observaciones y subsanación

**Inicio:** trabajador o firmante identifica un defecto corregible. **Responsables:** ACT-02, ACT-03, ACT-01 si requiere datos y M03/M05. **Salida:** corrección validada y vuelta a etapa pertinente, o imposibilidad motivada.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | Trabajador / firmante | Registrar motivo y versión afectada. | Observación trazable, sin liberar PDF. |
| 2 | M03 | Identificar quién puede corregir. | Tarea interna o requerimiento al ciudadano. |
| 3 | M06 | Notificar de forma persistente. | Aviso visible. |
| 4 | Responsable autorizado | Corregir datos o preparar nueva versión. | Evidencia vinculada a solicitud original. |
| 5 | Trabajador / firmante | Revisar corrección. | Retorno a digitalización/preparación/firma o nueva observación. |
| 6 | M03 | Si no hay solución, registrar motivo y remitir a PN-10. | Evaluación excepcional. |

**Controles:** mantener pago y cupo mientras corresponda; no generar nuevo cobro; no extender plazo automáticamente (PD-03); no alterar archivo firmado para corregir; una nueva versión requiere revisión y nueva firma. **Reglas:** RN-30, RN-31, RN-33. **Errores:** ERR-19, ERR-25. **Aceptación:** solo interesado o responsable autorizado subsana; no se entrega versión observada.

### PN-08. Preparar, firmar y emitir

**Inicio:** solicitud pagada, original verificado y apto. **Responsables:** M05 y firmante autorizado, coordinación M03. **Salida:** emisión de prueba validada y almacenada, o tarea observada/fallida.

```mermaid
flowchart TD
    A[Obtener version original verificada] --> B[Preparar PDF de prueba con QR]
    B --> C[Guardar version preparada y referencia]
    C --> D[Asignar firmante y revisar PDF]
    D --> E{Documento conforme}
    E -->|No| F[Registrar observacion y derivar correccion]
    E -->|Si| G[Firmar localmente con DNIe y lector]
    G --> H[Recibir PDF firmado por canal autorizado]
    H --> I{Firma certificado integridad y correspondencia validos}
    I -->|No| J[Rechazar resultado y corregir o reintentar]
    I -->|Si| K[Persistir firmado evidencia y emision]
    K --> L{Archivo recuperable y emision confirmada}
    L -->|No| M[Conciliar persistencia sin liberar descarga]
    L -->|Si| N[Comunicar resultado a tramites]
```

**Controles:** QR incorporado antes de firma; versión preparada vinculada a acta y solicitud; validar que la firma cubre el contenido entregado y corresponde a la versión autorizada, no exigir igualdad de hash entre preparado y firmado porque la firma modifica el PDF; calcular y conservar hash del firmado final. PIN y clave privada permanecen en dispositivo/herramienta local; no se envían a Azure. La selección de herramienta, confianza y revocación es PD-07. No afirmar emisión oficial. **Reglas:** RN-11, RN-32, RN-33, RN-39. **Errores:** ERR-19, ERR-20. **Aceptación:** firma inválida, contenido distinto, fallo de almacenamiento o certificado no aceptado impiden emisión.

### PN-09. Entregar, descargar y verificar

**Inicio:** emisión válida y archivo firmado recuperable, o tercero presenta código de verificación. **Responsables:** M05, M06, ciudadano/verificador. **Salida:** descarga autorizada, evento de acceso o respuesta pública mínima.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | M05 / M03 | Confirmar disponibilidad de emisión y estado de trámite. | Descarga habilitada. |
| 2 | M06 | Notificar al solicitante. | Aviso persistido. |
| 3 | Ciudadano / M05 | Solicitar descarga y validar sesión y propiedad del recurso. | Archivo exacto firmado o acceso denegado. |
| 4 | M05 | Registrar primera descarga y siguientes accesos. | Historial sin nuevo pago. |
| 5 | Verificador / M05 | Consultar código o QR. | Respuesta mínima de registro de emisión y estado. |

**Alternativas:** QR desconocido o emisión anulada: no mostrar válida; archivo no recuperable o hash no coincide: no entregar; fallo de notificación: reintentar sin revertir emisión. El QR no verifica por sí mismo el archivo presentado por otra persona; la validación criptográfica de ese archivo es una operación distinta, según PD-07. Disponibilidad y primera descarga se registran separadamente; liberación terminal del cupo queda PD-02/PD-03. **Reglas:** RN-11, RN-34, RN-35, RN-41. **Errores:** ERR-24 y controles SEG-11/SEG-16. **Aceptación:** ciudadano ajeno no descarga; redescarga conserva archivo original firmado.

### PN-10. Evaluar y registrar devolución

**Inicio:** solicitud pagada con imposibilidad motivada y sin emisión incompatible. **Responsables:** trabajador, administrador, M04/M03, ciudadano y caja SAT simulada. **Salida:** devolución ficticia registrada una vez o evaluación denegada motivada.

```mermaid
flowchart TD
    A[Registrar imposibilidad de emision] --> B[Consultar pago e importe historico]
    B --> C{Pago confirmado y devolucion elegible}
    C -->|No| D[Denegar con motivo y escalar si corresponde]
    C -->|Si| E[Evaluar y autorizar segun politica]
    E --> F{Autorizada}
    F -->|No| D
    F -->|Si| G[Generar orden con codigo unico]
    G --> H[Ciudadano descarga constancia de prueba]
    H --> I[Cajero consulta codigo y verifica beneficiario]
    I --> J{Orden autorizada vigente y no usada}
    J -->|No| K[Denegar registro de cobro]
    J -->|Si| L[Registrar uso atomico y resultado simulado]
    L --> M[Notificar y conservar evidencia]
```

**Controles:** devolución por importe efectivamente pagado, no tarifa vigente; separación autorización/caja propuesta PD-04; código opaco, candidato Code 128; verificación de identidad sin confiar en código como autorización; no registrar cobro real. Si autorización denegada, conservar decisión y escalar caso; no presentar como atendido sin resolución. Caducidad, anulación y reemisión pendientes PD-04. Si fallo incierto al registrar cobro, consultar orden antes de reintentar. **Reglas:** RN-10, RN-36 a RN-39. **Errores:** ERR-21. **Aceptación:** dos peticiones simultáneas sobre la misma orden permiten un solo uso confirmado.

### PN-11. Controlar plazos, notificar y supervisar

**Inicio:** pago confirmado, cambio de estado o revisión programada. **Responsables:** M03, M06, M08 y personal autorizado. **Salida:** fecha límite, alertas, indicadores y decisiones administrativas trazables.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | M03 | Registrar fecha de confirmación y calcular límite según política. | Plazo de dos días calendario. |
| 2 | M03 | Consultar pendientes y detectar riesgo de vencimiento. | Prioridad y alerta candidata. |
| 3 | M06 | Publicar aviso a personal y ciudadano según permisos. | Aviso interno persistido. |
| 4 | M08 | Consultar vencimientos, cola, pagos, devoluciones e indicadores. | Supervisión por periodo. |
| 5 | Administrador | Si procede, cambiar disponibilidad o solicitar reasignación justificada. | Comando al módulo propietario y auditoría. |
| 6 | M03 | Registrar vencimiento sin cancelar automáticamente. | Trámite sigue en atención o resolución. |

**Alternativas:** falta de personal: conservar cola; caída de avisos: reintento; cambio de tarifa: solo nuevas órdenes según política, nunca alterar importe histórico. **Reglas:** RN-05, RN-08, RN-29, RN-31, RN-40, RN-41, RN-43, RN-44. **Errores:** ERR-18, ERR-25, ERR-26. **Aceptación:** el plazo sigue visible aun vencido; supervisión no otorga facultad de firmar o cobrar. PD-03 mantiene pendiente interpretación 48 h, umbrales y subsanaciones.

### PN-12. Orientar mediante asistente

**Inicio:** visitante o ciudadano abre chatbot. **Responsables:** M07 y proveedor IA candidato. **Salida:** orientación basada en información autorizada o respuesta de respaldo.

| Paso | Responsable | Actividad | Resultado |
| --- | --- | --- | --- |
| 1 | Usuario | Formular pregunta sobre el trámite. | Petición informativa. |
| 2 | M07 | Clasificar necesidad y recuperar conocimiento autorizado. | Contexto mínimo. |
| 3 | M07 | Consultar tarifa o información oficial de demo mediante contratos de lectura. | Datos controlados. |
| 4 | M07 / proveedor | Generar respuesta; si falla, usar orientación predefinida. | Información y enlaces internos. |
| 5 | M07 | Si pregunta excede alcance, orientar a atención humana. | Sin modificación de trámite. |

**Controles:** no enviar credenciales, DNI completo, PDF o datos de terceros al modelo; no ejecutar acciones privilegiadas; consulta de seguimiento propio solo como capacidad adicional autorizada, no requisito del MVP. **Reglas:** RN-42. **Errores:** ERR-23. **Aceptación:** caída de IA no impide buscar, pagar ni descargar.

## 4. Puntos de control entre procesos

| Control | Frontera | Evidencia esperada | Regla |
| --- | --- | --- | --- |
| CP-01 | PN-01 a PN-02 | Identidad simulada y correo confirmado, segundo paso válido. | RN-12, RN-17 |
| CP-02 | PN-03 a PN-04 | Acta elegible, cupo, confirmación y orden. | RN-01, RN-04, RN-06 |
| CP-03 | PN-04 a PN-05 | Pago confirmado persistido y referencia única. | RN-25, RN-26 |
| CP-04 | PN-05 a PN-06/08 | Ruta y asignación única, original apto si ruta directa. | RN-07, RN-22, RN-28 |
| CP-05 | PN-06/07 a PN-08 | Versión verificada y decisión motivada. | RN-22, RN-30 |
| CP-06 | PN-08 a PN-09 | Firma válida, evidencia, archivo recuperable. | RN-11, RN-33 |
| CP-07 | PN-09 | Propiedad de recurso y registro de descarga. | RN-34, RN-35 |
| CP-08 | PN-06/07 a PN-10 | Pago confirmado, imposibilidad, sin emisión incompatible. | RN-36 |
| CP-09 | PN-10 caja | Orden autorizada, beneficiario y uso atómico. | RN-10, RN-38 |
| CP-10 | Todos | Actor, correlación, resultado, auditoría sin secretos. | RN-40 |

## 5. Escenarios de demostración integral

| ID | Escenario | Recorrido | Resultado verificable |
| --- | --- | --- | --- |
| DEM-01 | Registro ciudadano y recuperación | PN-01, PN-02 | Correo confirmado, OTP y cambio de contraseña funcionan. |
| DEM-02 | Partida digital apta | PN-03, PN-04, PN-05, PN-08, PN-09 | Un pago, sin tarea de digitalización, firma válida y descarga. |
| DEM-03 | Partida física indexada | PN-03 a PN-06, PN-08, PN-09 | Original escaneado, verificado, reutilizable y emisión. |
| DEM-04 | No indexada | PN-03 | Sin orden ni pago. |
| DEM-05 | Límite y concurrencia | PN-03, PN-04 | Nunca más de tres activas. |
| DEM-06 | Pago incierto y repetido | PN-04, PN-05 | Conciliación y una sola activación. |
| DEM-07 | Observación de firma | PN-07, PN-08 | Corrección, nueva revisión y firma sin nuevo cobro. |
| DEM-08 | Imposibilidad definitiva | PN-06, PN-10 | Devolución de prueba y rechazo de segundo uso. |
| DEM-09 | Cola, alerta y vencimiento | PN-05, PN-11 | Trámite preservado y supervisado. |
| DEM-10 | Acceso indebido y QR | PN-09 | Sin descarga ajena; verificación mínima. |
| DEM-11 | IA o correo no disponible | PN-02, PN-12 | Acceso protegido; orientación de respaldo sin bloquear negocio. |

Estos escenarios se refinarán con los datos de prueba del documento 19. No son resultados de pruebas ejecutadas.

## 6. Decisiones pendientes y relación con OpenSpec

- PD-01 a PD-04: asignación, cupos/órdenes, cómputo de plazo y devolución. Deben resolverse antes de aplicar cambios dependientes; los diagramas no convierten candidatos en reglas aprobadas.
- PD-05 a PD-08: correo, campos e índice, herramienta de firma y proveedor IA/infraestructura.
- PD-09/PD-10: métricas, pruebas, persistencia, revisión de código y organización física.
- La próxima especificación `16-estados-y-transiciones.md` separará los estados de solicitud, pago, documento y devolución y determinará transiciones autorizadas. Las vistas y permisos se detallarán en documentos 17 y 18.
- Cada propuesta OpenSpec deberá indicar los PN, CU, RF y RN afectados, identificar cambios de estados, invariantes y pruebas, y conservar el historial existente.
