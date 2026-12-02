# Diseño — Identidad y correo V2

## Context

CuentaController usa UserManager, SignInManager y RoleManager. IdentityData ya define ApplicationUser y el índice único de DNI. Program configura contraseña mínima de ocho, unicidad de correo en Identity, bloqueo y proveedores de tokens predeterminados. La cookie actual se emite tras contraseña. PortalAccess resuelve la cuenta por ID interno y relee roles y concesiones. El vínculo de expedientes heredados exige una prueba separada. PortalAuditMiddleware captura resultados correlacionados y guarda la auditoría en un ámbito independiente. IdentityIntegrationTests y SecurityWorkflowTests aportan una base en memoria; no acreditan carreras SQL ni la entrega real de correo.

## Goals / Non-Goals

**Objetivos.** Reutilizar Identity, cookies, antifalsificación, bloqueo y retorno local. Completar el ciclo ciudadano y el transporte autorizado en M01 y M06. Mantener las guardas archivadas de M02/M03 y la auditoría en M08.

**Fuera del alcance.** Factor institucional nuevo, vinculación de expedientes históricos, trámites, finanzas, digitalización, certificación, devoluciones e IA.

## Decisions

### Alta y confirmación

- M01 invoca CT-01 contra un catálogo determinista ficticio por entorno. Usar una fixture versionada no productiva para DNI y fecha de emisión. El cotejo devuelve coincidencia y solo los datos mínimos para el alta. La fecha se usa para el cotejo y queda fuera de la auditoría. Registrar evidencia mínima del cotejo, separada del campo Dni y de cualquier concesión de acceso a expedientes.
- UserManager normaliza identificadores y guarda hash de contraseña. Alinear el límite de 12 en el modelo y en Identity sin debilitar las protecciones existentes. Conservar el índice de DNI y añadir unicidad relacional para correo normalizado aplicable, compatible con cuentas sin correo. Validar duplicados antes del guardado como ayuda, con el índice como garantía concurrente. Usar una transacción Identity para guardar cuenta, evidencia y rol Ciudadano. Ante un fallo, conservar estado seguro y responder sin indicar qué identificador ya existía.
- Emitir un enlace de confirmación de 24 horas con un proveedor de tokens de Identity de propósito exclusivo y un registro de consumo. Vincular ID interno, correo normalizado actual y versión de seguridad. Construir la URL desde el origen confiable del entorno y transportar el token en el fragmento para evitar que aparezca en el GET. Un GET presenta la confirmación y el POST con antifalsificación consume el enlace. Confirmación, rotación y consumo compiten mediante guarda transaccional. Persistir el último envío con una espera mínima de 60 segundos por cuenta y propósito, también en recuperación.

### Sesión ciudadana y OTP

- Verificar DNI de la cuenta, rol, estado, correo y contraseña con Identity y sus controles de bloqueo. Usar una verificación de contraseña que no emita la cookie de aplicación. Mantener mensaje genérico para credenciales, cuenta o perfil inválidos y validar el retorno local en el servidor, también al finalizar.
- Emitir solo un contexto temporal protegido, con propósito exclusivo de segundo paso y referencia opaca a un flujo durable. Ese contexto no autentica rutas protegidas. Tras el consumo atómico del OTP, verificar de nuevo estado, rol, correo y versión de seguridad y emitir la cookie de aplicación con ID interno y evidencia de sesión ciudadana completa. Ante fallo después del consumo, exigir un flujo válido de nuevo; una repetición nunca entrega otra cookie a partir del mismo OTP.
- Mantener un único flujo activo por cuenta y propósito. Los accesos paralelos confluyen en el contador vigente. Generar seis dígitos con un generador criptográfico y guardar un verificador con clave protegida, ligado al flujo. El código vence a los cinco minutos, se consume una vez y admite cinco intentos como máximo. El reenvío exige 60 segundos, sustituye el verificador e invalida el anterior dentro de la misma transición, sin reiniciar el presupuesto. Validar, rotar e incrementar bajo control de concurrencia en SQL. El quinto fallo inicia un bloqueo durable de 15 minutos. Al vencer el bloqueo, solo una nueva verificación de DNI y contraseña puede abrir otro desafío. Guardar el contador, el bloqueo y el último envío en SQL para conservarlos ante reinicios.
- La política Ciudadano y los puntos de entrada ciudadanos exigen evidencia de sesión completa. Una cookie anterior sin dicha evidencia requiere volver a autenticarse. Conservar las capacidades institucionales vigentes y exigir el perfil correcto para esas rutas. Una cookie de perfil institucional no satisface el acceso ciudadano. PortalAccess resuelve roles y propiedad desde el identificador interno. El cotejo simulado no emite un claim Dni para vincular trámites anteriores.

### Recuperación y revocación

Cada OTP consumido para un acceso ciudadano crea una sesión identificada en el ticket protegido y en Identity SQL. Se guarda solo la última actividad UTC, ligada al ID interno. El reloj de servidor controla el límite inclusivo de 60 minutos. Se toma como actividad un resultado MVC ciudadano exitoso en una navegación iniciada por el usuario, indicada por Fetch Metadata. Los POST pasan los controles antifalsificación existentes. Las consultas públicas, recursos estáticos, solicitudes con error o denegadas y peticiones sin señal de navegación interactiva no renuevan. Identity sigue validando el security stamp y conservando su cookie. El perfil institucional conserva su comportamiento.

Una escritura optimista compara la última actividad observada. Una solicitud que observa caducidad puede eliminar la fila vencida y las renovaciones en curso deben releer el estado confirmado. La renovación solo actualiza una sesión vigente, nunca crea una fila. Las sesiones ausentes requieren un nuevo acceso completo. La tabla SQL evita depender del tiempo de la cookie o del proceso para conservar concurrencia y reinicios.

Usar el flujo de tokens y cambio de contraseña de Identity, con un proveedor dedicado de recuperación de **30 minutos** y consumo durable. Confirmar cambio de contraseña, consumo y actualización del security stamp en una transacción Identity. Revocar desafíos pendientes de la versión anterior. Verificar el stamp contra el valor vigente en la siguiente petición protegida, sin depender del intervalo predeterminado de revalidación. Componer la validación con eventos de cookie ya instalados. Comprobar que dos consumos concurrentes confirman un solo cambio y que un fallo de envío o de transacción preserva credenciales y sesiones válidas.

### Transporte y auditoría

M06 implementa CT-21. M01 controla cuándo se emite cada artefacto y su elegibilidad. Mailpit es captura local y Azure requiere proveedor autorizado. La validación de arranque revisa solo las opciones habilitadas y exige un correo válido cuando se habilitan estos flujos. Los proveedores heredados inactivos quedan fuera del arranque. Mantener secretos y claves de protección fuera de Git. Evaluar la persistencia segura de claves en Azure para que enlaces y cookies se comporten según lo previsto entre reinicios.

Enviar fuera de la transacción con espera acotada. Usar respuestas públicas genéricas y tratamiento equivalente para solicitudes de reenvío o recuperación elegibles y no elegibles. Si falla o resulta incierta la entrega, conservar confirmación, contraseña y sesión en su estado anterior y permitir solo el reintento previsto. Mantener el contenido sensible en memoria durante el envío. Si se adopta una cola durable en el futuro, especificar protección, expiración y limpieza del contenido antes de introducirla.

Las solicitudes públicas sintácticamente válidas de reenvío y recuperación siguen el mismo camino HTTP. El controlador intenta encolar correo, propósito, ruta de retorno del enlace, instante y correlación en un canal en memoria acotado. Un trabajador del mismo host comprueba elegibilidad y cooldown y solo entonces emite el artefacto y espera al SMTP. La cola carece de durabilidad, descarta trabajos con dos minutos de antigüedad y aplica la misma respuesta pública cuando se satura. Un reinicio puede perder solicitudes pendientes. No se almacenan enlaces ni contraseñas en la cola. La identidad del destinatario permanece en memoria el tiempo necesario y queda fuera de diagnósticos. La verificación comprueba que el HTTP finaliza con SMTP retenido y compara resultados observables; subsisten posibles diferencias por carga y recursos compartidos.

Registrar propósito, resultado efectivo y correlación utilizando PortalAuditMiddleware y el resultado explícito de negocio, incluido el estado pendiente. Correlacionar M01 y M06 con la referencia compartida de la operación y evitar duplicar eventos. Usar ID interno minimizado o contexto anónimo. Excluir contraseñas, códigos, tokens, enlaces completos, destinatarios y DNI innecesarios de logs, errores y eventos.

### Persistencia y compatibilidad previstas

| Elemento | Propuesta |
| --- | --- |
| ApplicationUser | Reutilizar DNI, correo, confirmación y security stamp. Añadir evidencia mínima de cotejo o un registro dependiente 1:1 por UserId, según el mapeo aprobado. No duplicar un perfil ciudadano para datos que Identity ya guarda. |
| Desafío de acceso | FK a UserId, propósito, versión del código, verificador protegido, vigencia, último envío, intentos restantes, fin del bloqueo, estado, versión de seguridad y token de concurrencia. Restricción para un flujo activo por cuenta y propósito. |
| Consumo de enlace | FK a UserId, propósito, identificador o huella protegida, vencimiento, consumo, sustitución y control de concurrencia. Separar confirmación de recuperación y validar el correo y la versión vinculados. |
| RENIEC simulado | Fixture ficticia bajo el adaptador CT-01. Una tabla o perfil registral duplicado carece de justificación para este incremento. |
| Auditoría | Mantener AuditoriaDbContext y la persistencia existente. Identity conserva la propiedad de estados de autenticación. Ambos contextos comparten la base física por entorno y mantienen sus historiales. |

La migración CitizenIdentityV2 pertenece a IdentityDbContext y se probó en SQL Server desechable con ambos historiales. El guardado del índice único se detiene si hay colisiones de correo normalizado. Se conservan claves y credenciales existentes. Las cuentas anteriores sin evidencia requieren recotejo y confirmación mediante el acceso ciudadano, sin autoasignación de expedientes. El inventario de un entorno existente y las colisiones o vínculos ambiguos quedan para revisión autorizada.

## Risks / Trade-offs

- **Diferencias entre memoria y SQL Server.** Probar unicidad, consumo concurrente, reenvío y revocación en instancia desechable. Las pruebas MVC locales cubren cookies y las rutas protegidas.
- **Correo y claves no disponibles.** Verificar Mailpit en desarrollo y el proveedor autorizado y las claves persistentes en Azure antes de la demo. Preservar el rechazo seguro ante fallo.
- **Validez anterior y reintentos.** Usar relojes controlables y comprobar límites de expiración, doble envío, cuentas previas y fallos intermedios. No dejar secretos reutilizables en registros.

## Open Questions

- PD-05 mantiene pendientes el factor institucional adicional y los límites acumulados contra abuso que exceden las ventanas de reenvío y bloqueo aquí aprobadas. La inactividad ciudadana quedó fijada en 60 minutos en la corrección de verificación.
- PD-08 mantiene pendientes el proveedor Azure, remitente, disponibilidad y presupuesto. La implementación local puede comprobarse con Mailpit bajo autorización separada.
- PD-10 mantiene pendientes el inventario autorizado de datos heredados y la aplicación de la migración fuera del entorno desechable. El detalle de auditoría conserva las restricciones del esquema existente.
