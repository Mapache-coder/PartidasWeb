# 10. Flujos de seguridad — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. Conserva SEG-01 a SEG-12; incorpora controles adicionales para las nuevas funciones. Complementa RF-01, RF-11 a RF-13, RF-18, RF-19 y RF-34, RNF-02, RNF-06, RNF-07, RNF-12 y CU-09. No implica que el código heredado ya cumpla estos controles.

## 1. Principios y límites

- Monolito modular con ASP.NET Core MVC en un proyecto web. Identidad y acceso administra cuentas y autorización; cada módulo verifica permisos de negocio sobre sus recursos. Comunicaciones entrega correo, pero no decide autenticación.
- Usar ASP.NET Core Identity para contraseñas, tokens y sesiones; no implementar algoritmos criptográficos propios. HTTPS, cookies Secure/HttpOnly y SameSite apropiado, protección CSRF en operaciones que cambian estado, validación en servidor y codificación de salida.
- Solo datos registrales y pagos ficticios; RENIEC y SAT simulados incluso en Azure demo. Correo de prueba controlado o proveedor autorizado. DNIe real solo para firmar documentos ficticios sin valor oficial; no conservar PIN ni claves privadas.
- Denegar por defecto, minimizar datos visibles y registrar las acciones relevantes sin secretos. El rol administrativo no implica permiso para firmar, cobrar devoluciones ni consultar indiscriminadamente documentos civiles.

## 2. Catálogo de controles

| ID | Control | Flujo o decisión | Evidencia esperada |
| --- | --- | --- | --- |
| SEG-01 | Cuenta | Validar identidad simulada, unicidad, credenciales, recuperación y estado. | Resultado, fecha UTC y correlación. |
| SEG-02 | Sesión | Crear sesión completa solo tras controles exigidos; renovar, cerrar, expirar y revocar. | Inicio, cierre y causa; sin cookie ni token. |
| SEG-03 | Roles | Verificar rol y política de operación antes de procesar. | Decisión permitida o denegada. |
| SEG-04 | Auditoría | Registrar autenticación, consultas, estados, asignaciones, pagos, firma y devoluciones. | Evento según documento 12. |
| SEG-05 | Recuperación | Validar token temporal y actualizar contraseña mediante Identity. | Solicitud y resultado sin secretos. |
| SEG-06 | Incidentes | Contener anomalías, bloquear temporalmente según política, revocar sesiones comprometidas y escalar. | Motivo general, responsable y cierre. |
| SEG-07 | Acceso autorizado | Exigir cuenta habilitada, permiso y recurso dentro de ámbito cuando la operación no sea pública. | Actor, recurso y correlación. |
| SEG-08 | Acceso denegado | Respuesta genérica sin confirmar existencia de recurso protegido; sin efecto de negocio. | Motivo general y resultado. |
| SEG-09 | Recuperación completada | Invalidar tokens de recuperación ya usados y sesiones anteriores; exigir nuevo acceso. | Cuenta, resultado y revocación. |
| SEG-10 | Fallos repetidos | Limitar intentos, reenvíos y consultas; evitar enumeración y automatización abusiva. | Bloqueo temporal y alerta cuando proceda. |
| SEG-11 | Permiso por recurso | Verificar propietario, asignación vigente, versión documental y estado; no confiar en identificadores del navegador. | Pruebas de acceso autorizado y cruzado. |
| SEG-12 | Ciclo de cuenta | Verificar alta, acceso, recuperación, desactivación y cambio de roles. | Historial de decisiones y vínculos preservados. |
| SEG-13 | Confirmación de correo | Validar control del correo antes de habilitar cuenta ciudadana. | Envío, confirmación y resultado sin token. |
| SEG-14 | Segundo paso ciudadano | Validar código temporal enviado al correo confirmado después de contraseña y antes de sesión completa. | Desafío, resultado y consumo sin código. |
| SEG-15 | Consulta pública | Búsqueda de existencia y verificación de emisión con datos mínimos; limitar abuso. | Consulta minimizada y bloqueos. |
| SEG-16 | Archivos privados | Autorizar carga, lectura, descarga y cada versión; inspeccionar archivo y límites. | Referencia, hash, versión, resultado. |
| SEG-17 | Firma digital | Verificar firmante autorizado y correspondencia del PDF firmado con documento preparado; validar certificado e integridad. | Resultado de validación, versión y hash final. |
| SEG-18 | Consistencia financiera | Validar importe histórico y estado en servidor; idempotencia, cupos y consumo atómico de devolución. | Operación, transición y resultado. |
| SEG-19 | Integraciones y secretos | Configuración por ambiente, credenciales fuera de Git y navegador; contratos de acceso mínimo. | Resultado técnico y configuración no secreta versionada. |
| SEG-20 | Asistente IA | No enviar datos civiles innecesarios, secretos ni documentos; impedir acciones privilegiadas y acceso cruzado. | Resultado y versión de conocimiento sin texto sensible. |

## 3. Matriz de acceso preliminar por recurso

Las políticas exactas se consolidarán en el documento 18. ACT-08 y ACT-09 son perfiles públicos, no roles persistidos. Los proveedores externos ACT-05 a ACT-07, ACT-11 y ACT-12 no adquieren permisos de un ciudadano.

| Operación | Actor | Condición de recurso | Efecto o datos permitidos |
| --- | --- | --- | --- |
| Buscar partidas | ACT-09, ACT-01; ACT-02 en consulta interna | Índice registral y política de visibilidad; limitar intentos. | Existencia y referencia mínima para distinguir coincidencia; sin PDF, DNI completo, nombres de padres u otros campos innecesarios en público. Campos definitivos PD-06/AUD-13. |
| Consultar QR | ACT-08, ACT-09, ACT-01 y personal | Referencia pública opaca válida. | Estado de emisión y datos mínimos aprobados. No concede acceso al PDF ni prueba por sí sola la firma de un archivo presentado. |
| Solicitar partida propia o ajena | ACT-01 | Identidad simulada verificada, correo confirmado, sesión completa, acta indexada elegible y cupo. | Crear solicitud a nombre del usuario autenticado; una copia; máximo tres activas totales. |
| Pagar, subsanar y seguir | ACT-01 | Solicitud vinculada a su propia cuenta y estado compatible. | Importe S/ 13.40 inicial, estado, comprobante y acciones permitidas; no editar tarifa ni estado directamente. |
| Descargar emisión o constancia | ACT-01 | Solicitud propia; emisión válida o constancia habilitada. | Archivo autorizado; descarga auditada; no cobrar por nueva descarga de la misma emisión. |
| Evaluar, escanear y observar | ACT-02 | Solicitud asignada y etapa vigente, o permiso explícito de mantenimiento de catálogo. | Consultar fuente, cargar versión y revisar; no firmar ni cobrar. |
| Firmar o devolver a corrección | ACT-03 | Asignación vigente, pago confirmado, documento preparado y versión identificada. | Revisar, firmar localmente, cargar resultado o registrar observación. |
| Proponer devolución | ACT-02; ACT-03 deriva incidencia | Trámite asignado con problema no solucionable. | Registrar motivo y evidencia; no autorizar ni cobrar por ese solo permiso. |
| Autorizar devolución | ACT-04 (propuesta PD-04) | Solicitud pagada, motivo válido y sin devolución previa ni emisión incompatible. | Autorizar orden por importe efectivamente pagado; no registrar cobro como administrador. |
| Cobrar devolución simulada | ACT-10 | Orden autorizada, no usada, identidad del beneficiario verificada. | Consultar mínimo necesario y consumir orden atómicamente; sin dinero real. |
| Administrar personal, tarifa y auditoría | ACT-04 | Permiso administrativo específico. | Alta/baja lógica, roles, disponibilidad, tarifa futura y eventos autorizados; sin modificar historia financiera ni auditoría. |
| Chatbot | ACT-09, ACT-01 | Información general; seguimiento privado solo mediante servicio autorizado de la cuenta. | Orientación; no aprobar, pagar, descargar por terceros, cambiar roles ni firmar. |

## 4. Alta y confirmación del correo (CU-09)

1. El ciudadano ingresa DNI y fecha de emisión. Validar formato y consultar el adaptador RENIEC simulado desde servidor; no usar datos reales ni revelar información de registros ajenos.
2. Ante coincidencia, continuar con correo y contraseña. Comprobar unicidad de cuenta e identificadores normalizados. El alta pública solo concede rol ciudadano; rechazar roles suministrados por cliente.
3. Crear cuenta pendiente de confirmación. Generar token asociado a usuario, correo y propósito; construir enlace desde origen confiable configurado, no desde encabezados no validados.
4. Comunicaciones envía confirmación. Si falla, mantener cuenta no confirmada y permitir reenvío limitado. No guardar tokens en auditoría ni mostrar enlace de recuperación en una interfaz pública de producción o demo.
5. Validar token vigente y asociado al correo actual; marcar confirmado y consumir/inutilizar el desafío. Un token ajeno, alterado, expirado o reutilizado no habilita una nueva cuenta.
6. Habilitar acceso conforme a SEG-14. Verificación de correo demuestra control del buzón, no identidad civil; la verificación RENIEC de prueba tampoco acredita identidad real.

```mermaid
flowchart TD
    A[Ingresar DNI y fecha de emision] --> B{Coincide en RENIEC simulado?}
    B -- No --> C[Informar fallo sin revelar datos]
    B -- Si --> D[Crear cuenta pendiente]
    D --> E[Enviar confirmacion al correo]
    E --> F{Token valido y vigente?}
    F -- No --> G[Conservar pendiente y permitir reenvio controlado]
    G --> E
    F -- Si --> H[Confirmar correo]
    H --> I[Acceso con segundo paso]
```

## 5. Inicio y cierre de sesión

1. Recibir identificador admitido (DNI o correo como propuesta) y contraseña; verificar mediante Identity. Respuesta genérica ante error, bloqueo, inexistencia o credenciales incorrectas; aplicar límites.
2. Comprobar cuenta activa y correo confirmado. Para ciudadano, crear contexto temporal limitado al segundo paso; no emitir sesión con acceso a trámites todavía.
3. Generar desafío de correo ligado a cuenta, intento de acceso y propósito. Entregar código solo al correo confirmado. Verificar vigencia, intentos y consumo de forma resistente a concurrencia; no almacenar código en texto claro ni en logs.
4. Si el código es válido, consumirlo una vez, emitir sesión completa y redirigir por rol. Si falla, mantener acceso restringido; nuevo desafío invalida el anterior según política.
5. Cerrar sesión mediante operación protegida, invalidar contexto temporal; impedir acceso de cuentas desactivadas, roles revocados o sesiones invalidadas, incluso si conservan una cookie anterior. Verificar mecanismo de revocación de Identity en pruebas, no asumir revocación inmediata por defecto.

```mermaid
flowchart TD
    A[Identificador y contraseña] --> B{Credenciales y cuenta validas?}
    B -- No --> X[Denegar y limitar intentos]
    B -- Si --> C{Correo confirmado?}
    C -- No --> D[Solicitar confirmacion]
    C -- Si --> E[Desafio temporal sin sesion completa]
    E --> F[Enviar codigo al correo]
    F --> G{Codigo valido y no consumido?}
    G -- No --> H[Denegar acceso y aplicar limites]
    G -- Si --> I[Consumir desafio y emitir sesion]
```

Para personal institucional, aprovisionamiento administrativo y cuentas individuales son obligatorios. Segundo factor institucional y política de contingencia están pendientes PD-05; se recomienda factor más resistente que correo antes de producción. El correo de segundo paso ciudadano es un control de la demo y no se presenta como autenticación de alta garantía institucional.

## 6. Recuperación de contraseña

1. Desde «¿Olvidaste tu contraseña?», recibir correo normalizado. Responder de manera uniforme exista o no cuenta; limitar solicitudes y evitar diferencias observables innecesarias.
2. Si la cuenta es elegible y el correo está confirmado, generar token de restablecimiento de Identity con vigencia definida y enviar enlace mediante proveedor autorizado.
3. Validar cuenta, propósito, vigencia y uso único al presentar enlace. No iniciar sesión automáticamente. Solicitar nueva contraseña y confirmación; aplicar política de contraseñas.
4. Al completar, invalidar token y sesiones anteriores mediante actualización de seguridad y mecanismo de revocación comprobado. Notificar cambio al correo confirmado sin exponer contraseña ni token.
5. Si falla la entrega, no modificar la contraseña. Si el enlace expiró o fue consumido, permitir solicitar otro. Si el ciudadano perdió acceso al correo, derivar a procedimiento de recuperación de identidad pendiente; no omitir controles ni cambiar correo por datos de DNI solamente.

```mermaid
flowchart TD
    A[Solicitar recuperacion por correo] --> B[Respuesta publica uniforme]
    B --> C{Cuenta elegible?}
    C -- No --> X[Sin efecto de cuenta]
    C -- Si --> D[Enviar enlace temporal]
    D --> E{Token valido y no usado?}
    E -- No --> F[Solicitar nuevo enlace]
    E -- Si --> G[Validar y cambiar contraseña]
    G --> H[Revocar sesiones previas y notificar]
    H --> I[Nuevo inicio de sesion]
```

## 7. Parámetros pendientes de aprobación (PD-05)

| Parámetro | Propuesta inicial | Observación |
| --- | --- | --- |
| Código segundo paso | 6 dígitos, 5 minutos | Debe consumirse una vez y estar ligado al desafío. |
| Reenvío | Espera de 60 segundos | Limitar también volumen por cuenta y contexto de red. |
| Intentos | 5 por desafío | Definir ventana, bloqueo y recuperación; evitar bloqueo permanente por terceros. |
| Recuperación | Enlace de 30 minutos | Uso único, invalidación tras cambio. |
| Confirmación de correo | 24 horas | Propuesta nueva; reenvío limitado y validación del correo actual. |
| Contraseña | Mínimo 12 caracteres | Permitir frases largas y gestores de contraseñas; definir límite y política de contraseñas comprometidas. |
| Sesión | 30 minutos de inactividad para personal, 60 para ciudadano | Propuesta nueva; definir duración absoluta y revocación. |
| Proveedor | Mailpit local; correo autorizado en Azure | Evaluar ACS Email o SMTP autorizado; no exponer bandeja de captura en internet. |

Estos valores no son decisiones aprobadas. No convertirlos en requisitos rígidos ni usar la configuración por defecto de Identity como prueba de que se cumplen.

## 8. Protección transversal y ciclo de cuenta

- Consultas EF Core parametrizadas, validación de entrada, view models limitados para evitar asignación masiva, protección XSS/CSRF y validación de redirecciones locales. Autorización en cada controlador y servicio de negocio relevante.
- Cargas: aceptar solo formatos y límites aprobados PD-06/PD-07; verificar contenido, no confiar en extensión, nombre ni MIME declarados. Almacenar fuera de `wwwroot` o Blob privado; nombres internos opacos, cuarentena/rechazo y control de acceso. Descarga autorizada en servidor, sin URL permanente pública.
- Firma: incorporar QR antes de firmar; no editar PDF firmado; validar integridad, correspondencia con preparación, certificado y firmante. Si falla, no emitir. El lector permanece en el equipo del firmante; nunca recibir PIN en el servidor.
- Pagos/devoluciones: comprobar actor, importe, referencia y estado; transacciones e idempotencia. El código de barras identifica una orden, no autentica al beneficiario ni autoriza por sí solo. El QR no es firma criptográfica.
- Desactivar cuentas y retirar roles mediante operación administrativa auditada; conservar relaciones históricas. Rehabilitación y cambio de correo requieren procedimiento controlado (PD-05/AUD-16); validar nuevo canal y notificar al anterior cuando proceda.
- Proteger claves de ASP.NET Core Data Protection y configuración por ambiente; planificar persistencia y rotación en Azure. No registrar cookies, códigos, enlaces con tokens, claves API, DNI completos, PIN, PDF o cuerpos de correo en telemetría.
- Aplicar límites a búsquedas públicas y chatbot; los datos del usuario y las respuestas de IA no son instrucciones de autorización. Proveedor IA recibe solo contexto mínimo autorizado.

## 9. Pruebas de aceptación de seguridad

| Prueba | Resultado esperado | Referencias |
| --- | --- | --- |
| Alta con DNI simulado incorrecto o correo duplicado | No habilitar cuenta indebida. | RF-01, ERR-11, SEG-01 |
| Acceso con correo pendiente | No iniciar trámite; confirmar o reenviar. | RF-18, ERR-12, SEG-13 |
| Contraseña válida sin código | Ninguna acción protegida disponible. | RF-19, ERR-13, SEG-14 |
| Código incorrecto, vencido o reutilizado concurrentemente | No conceder sesión adicional; registrar intento. | RNF-12, ERR-13 |
| Recuperación con correo desconocido | Respuesta uniforme, sin cambio de cuenta. | RF-01, ERR-14 |
| Restablecimiento válido y segundo uso del enlace | Cambiar una vez, invalidar sesiones previas y rechazar reutilización. | SEG-05, SEG-09 |
| Cambiar ID de solicitud, archivo o comprobante | Acceso ajeno denegado sin filtrar contenido. | RF-12, ERR-02, SEG-11 |
| Cuenta desactivada o rol retirado con sesión abierta | Denegar siguiente operación protegida según política de revocación. | SEG-02, SEG-12 |
| Formularios sin antiforgery o rol inyectado | Rechazar sin efecto. | RNF-02, SEG-03 |
| PDF inválido, alterado o de otra solicitud | Rechazar carga/emisión; no descargar como certificado. | RF-06, RF-20, ERR-05, ERR-20 |
| Cuarto cupo, pago repetido o doble cobro | No superar cupo ni duplicar efecto, incluso concurrentemente. | RNF-06, ERR-16, ERR-21 |
| Correo o IA indisponible | No omitir autenticación; orientación de respaldo para IA. | ERR-22, ERR-23 |
| Consulta de logs | No aparecen secretos ni datos civiles innecesarios. | RF-13, SEG-04 |

## 10. Trazabilidad y decisiones

PD-01 a PD-04 afectan asignaciones, cupos, plazos y devolución; PD-05/PD-08, correo y sesiones; PD-06/PD-07, visibilidad, archivos y firma; PD-10, roles físicos y adaptación del código. AUD-13, AUD-16, AUD-18 y AUD-20 conservan decisiones relacionadas. No se ha revisado el código actual ni confirmado entrega real de correo. La revisión previa consignada en el documento original identificaba recuperación incompleta; verificar nuevamente antes de refactorizar.
