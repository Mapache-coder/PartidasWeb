# 12. Matriz de auditoría documental y operativa — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. Conserva AUD-01 a AUD-23 como registro de hallazgos y decisiones documentales, agrega AUD-24 a AUD-30 y un catálogo de eventos operativos EVT-01 a EVT-30. No equivale a una auditoría ejecutada ni a una certificación de la implementación.

## 1. Propósito y alcance

Distinguir dos responsabilidades:

- **Auditoría documental:** identificar inconsistencias entre requisitos, arquitectura, OpenSpec y código; mantener decisiones y evidencias de cierre. Identificadores AUD.
- **Auditoría operativa:** reconstruir acciones relevantes sobre cuentas, actas, trámites, pagos, firma, entrega, devolución y administración. Identificadores EVT.

M08 Administración y control permite consultar eventos según permisos. Todos los módulos producen eventos mediante un contrato interno de auditoría. No implica crear un microservicio, nueva base física o proyecto separado; la estructura de persistencia se decide en PD-10.

## 2. Historial de hallazgos documentales

La tabla conserva el significado de los hallazgos originales y registra cómo se reinterpretan para el alcance v2. «Documentado» indica que existe una especificación, no que el código haya sido validado. No renumerar identificadores históricos.

| ID | Severidad original | Hallazgo original | Tratamiento v2 | Estado documental |
| --- | --- | --- | --- | --- |
| AUD-01 | Alta | Catálogo mezclaba dominios ajenos a Registro Civil. | Ocho módulos de soporte y negocio para las tres partidas de una municipalidad. | Documentado; verificar arquitectura. |
| AUD-02 | Alta | Operador sin escaneo/OCR definido. | Escaneo y verificación manual para los tres tipos; OCR diferido. RF-20, CU-08. | Documentado. |
| AUD-03 | Alta | Seguridad y avisos excesivos para alcance previo. | Simplificar infraestructura, conservar controles esenciales y correo de cuenta obligatorio. RF-11 a RF-15, RF-18, RF-19, RF-34. | Documentado. |
| AUD-04 | Alta | Faltaba regla explícita de duplicidad registral. | RF-17; distinguir duplicado exacto, coincidencia potencial y duplicidad de solicitud. Clave final PD-06. | Parcial; decisión pendiente. |
| AUD-05 | Media | Faltaba autorregistro y recuperación. | HU-13, HU-15, HU-16, CU-09, SEG-12 a SEG-14. | Documentado; implementación por verificar. |
| AUD-06 | Media | Fronteras externas no uniformes. | SAT y RENIEC simulados; firma local real de prueba; correo e IA mediante adaptadores. | Pendiente reconciliar arquitectura/C4. |
| AUD-07 | Media | Mecanismo de OCR no identificado. | Azure Functions y OCR dejan de ser obligatorios; RF-16 diferido. | Diferido, conservar antecedente Git. |
| AUD-08 | Media | Validador omitía referencias fuera del alcance. | Revisar script, reglas, identificadores y pruebas negativas conforme v2. | Pendiente inspección del script. |
| AUD-09 | Baja | Documentación y README no sincronizados. | Revisar bloques y corregir REQ-NF-04 si aún dice MVC tradicional; reconciliar arquitectura y OpenSpec. | En curso. |
| AUD-10 | — | Limitar dominio a Registro Civil. | Una municipalidad, nacimiento, matrimonio y defunción. | Decisión confirmada. |
| AUD-11 | — | Contratos externos sin secretos. | Adaptadores y configuración segura; simulaciones explícitas en demo. | Decisión de diseño documentada. |
| AUD-12 | — | RPO/RTO pendientes de aprobación institucional. | Documento 11 incorpora metas propuestas solo para demo; política real pendiente. | Pendiente PD-09 e institucional. |

## 3. Decisiones y hallazgos vigentes

Las áreas responsables son propuestas para revisión. Los nombres OpenSpec son candidatos, no cambios ya creados ni autorización para modificar código.

| ID | Hallazgo o decisión | Responsable propuesto | Estado y evidencia requerida | Cambio OpenSpec candidato |
| --- | --- | --- | --- | --- |
| AUD-13 | Visibilidad pública, acceso a partidas de terceros y autorización por recurso. | Registro Civil / privacidad | Búsqueda pública limitada y solicitud por registrado aprobadas para demo; campos exactos y restricciones reales pendientes PD-06. Evidencia RF-02, SEG-11, SEG-15 y pruebas de acceso. | `define-registry-access` |
| AUD-14 | Ciclo de solicitudes, observaciones, plazos y estados terminales. | Registro Civil | Máximo tres, una copia, dos días calendario aprobados; reserva, expiración, disparador de cierre y subsanación pendientes PD-02/PD-03. CU-10, CU-11; documentos 13 y 16. | `define-request-lifecycle` |
| AUD-15 | Duplicado exacto frente a coincidencia potencial. | Responsable de datos | RF-17 y ERR-04/ERR-10; clave registral definitiva y cotejo de datos heredados pendientes PD-06/PD-10. | `refactor-registry-catalog` |
| AUD-16 | Ciclo de cuentas, RENIEC y recuperación. | Identidad / TI | DNI y fecha de emisión simulados; confirmación y segundo paso por correo, recuperación por correo aprobados. Parámetros, cambio de correo, baja y factor institucional pendientes PD-05. CU-09 y SEG-12 a SEG-14. | `complete-citizen-identity` |
| AUD-17 | Tarifa y excepciones de pago SAT. | Tesorería de prueba | Tarifa única inicial S/ 13.40, pago por partida y SAT simulado aprobados; expiración y conciliación pendientes PD-02/PD-04. Sin tarifa internacional en MVP. | `simulate-sat-payments` |
| AUD-18 | Artefacto firmado y verificación pública. | Firmante / TI | DNIe y lector para prueba real sobre documentos ficticios. PDF/A no obligatorio; formato, software y política de certificados pendientes PD-07. CU-04, CU-14, SEG-17. | `implement-digital-signature` |
| AUD-19 | Origen, indexación y calidad documental. | Registro Civil | 75 % digitalizado como supuesto, no inventario real; índice de prueba y escaneo de los tres tipos; OCR diferido. PD-06/PD-07 pendientes. | `implement-document-management` |
| AUD-20 | Reportes, avisos y trazabilidad. | Administración / auditoría | RF-08 a RF-10, RF-13, RF-15; indicadores y eventos definidos, retención y fórmulas definitivas pendientes. Exportación diferida. | `implement-audit-trail` |
| AUD-21 | Condiciones de medición y accesibilidad. | TI | Metas preliminares p95, 50 VU y accesibilidad; validar ambiente y resultados con pruebas. PD-09. | `validate-system-quality` |
| AUD-22 | Continuidad de identidad, SQL, auditoría y documentos. | TI | RCV-01 a RCV-12 y pruebas propuestas; RPO/RTO, retención y restauración medida pendientes. | `validate-backup-restore` |
| AUD-23 | Validador y cobertura HU/RF/RNF. | Mantenimiento repositorio | Conservar referencias; revisar script original, ejecutar casos positivos/negativos y matriz final. No validado en repositorio. | `reconcile-project-specifications` |
| AUD-24 | Arquitectura contradictoria en algunos documentos v2. | Desarrollo | Confirmado monolito modular con MVC en un único proyecto web; corregir referencias a MVC tradicional como estilo alternativo y revisar diagramas C4. PD-10: límites físicos y DbContext. | `establish-modular-architecture` |
| AUD-25 | Asignación manual y ruta de atención universal. | Registro Civil | Automática y derivación directa a firmante de acta apta aprobadas; menor carga, desempate y reasignación pendientes PD-01. RF-21, RF-22. | `implement-automatic-routing` |
| AUD-26 | Devolución excepcional y doble cobro. | Administrador / caja SAT simulada | Código de barras de uso único aprobado; aprobación separada, Code 128, vigencia e identidad de caja pendientes PD-04. RF-24 a RF-26. | `implement-simulated-refunds` |
| AUD-27 | Asistente inteligente y datos de contexto. | Desarrollo / privacidad | Chatbot aprobado; proveedor Azure, modelo y cuota pendientes PD-08. Sin acciones privilegiadas; respaldo informativo. RF-28, SEG-20. | `implement-ai-assistant` |
| AUD-28 | Identidad visual y accesibilidad. | Desarrollo | Morado, claro/oscuro y diseño minimalista aprobados. RF-30; verificar vistas y recorridos. | `implement-purple-ui-theme` |
| AUD-29 | Código y migraciones heredados. | Desarrollo | README anterior declara contextos, roles y adaptadores existentes. No inspeccionados en esta revisión; conservar respaldo Git y revisar PD-10 antes de refactorizar. | `review-legacy-implementation` |
| AUD-30 | Entorno de demostración y coste. | Desarrollo / TI | Azure for Students, un día, datos ficticios; verificar cuotas, runtime .NET 9, correo y presupuesto. RCV-12; no autorizar producción sin soporte vigente. | `prepare-azure-demo` |

## 4. Modelo de evento operativo

| Campo lógico | Regla |
| --- | --- |
| EventoId | Identificador único e inmutable. |
| TipoEvento | Código EVT y acción específica normalizada. |
| FechaUtc | Instante registrado por servidor, no por navegador; mostrar hora peruana en interfaz. |
| ActorId / TipoActor | ID interno de cuenta, sistema o contexto anónimo minimizado; no DNI completo. |
| RolContexto | Rol efectivo para la acción, cuando corresponda; no confiar en rol enviado por cliente. |
| Modulo | M01 a M08 según responsable de la acción. |
| RecursoTipo / RecursoId | Referencia interna mínima y versión si aplica. |
| Resultado | Exitoso, denegado, fallido, pendiente o reconciliado según operación. |
| Motivo | Código ERR o motivo estructurado; sin trazas ni texto sensible en auditoría funcional. |
| CorrelacionId | Une acciones de un mismo flujo, petición o integración; no usar token de sesión. |
| EstadoAnterior / EstadoNuevo | Solo campos relevantes de transición; no guardar objetos completos. |
| ReferenciaEvidencia | ID de pago, orden, asignación, archivo, hash u otra evidencia autorizada. |

Separar auditoría funcional de logs técnicos. La auditoría no sustituye tablas de pagos ni documentos; no guardar contraseñas, PIN, tokens, códigos OTP, enlaces de recuperación, código de barras secreto, claves, tarjetas, cuerpos de correo, PDF, texto libre de chatbot ni filtros con datos personales completos. Usar referencia interna de orden y documento, no el valor del código de acceso. Minimizar datos de red y aplicar retención aprobada si se necesitan para seguridad.

## 5. Matriz de eventos operativos

En la columna actor, «Sistema» indica proceso interno, no un nuevo rol. El módulo indicado es propietario del evento; M08 administra consulta protegida y controles de conservación. Registrar éxito, fallo o denegación cuando corresponda, evitando duplicar un efecto por cada reintento.

| ID | Módulo | Acción / evento | Actor | Evidencia específica | RF / CU |
| --- | --- | --- | --- | --- | --- |
| EVT-01 | M01 | Alta y verificación de identidad simulada | ACT-01, ACT-06 | Cuenta interna, resultado de coincidencia; sin fecha DNI ni respuesta completa. | RF-01; CU-09 |
| EVT-02 | M01 | Confirmación de correo / reenvío | ACT-01, Sistema | Cuenta, propósito, resultado; sin dirección completa ni token. | RF-18, RF-34; CU-09 |
| EVT-03 | M01 | Validación de credenciales | Usuario autenticable | Resultado y motivo genérico; contexto minimizado si no existe cuenta. | RF-11; CU-09 |
| EVT-04 | M01 | Segundo paso de acceso | ACT-01 | Referencia de desafío no secreta, emisión/consumo/fallo, intentos. | RF-19; CU-09 |
| EVT-05 | M01 | Solicitud y resultado de recuperación | ACT-01, Sistema | Propósito, cambio de credencial y revocación; sin token. | RF-01; CU-09 |
| EVT-06 | M01 | Sesión, bloqueo y revocación | Usuario, Sistema | Inicio/cierre/bloqueo y causa; sin cookie. | RF-11; CU-06, CU-09 |
| EVT-07 | M01 | Acceso denegado a operación o recurso | Cualquier actor | Política, recurso mínimo, motivo; no exponer contenido. | RF-12; CU-06 |
| EVT-08 | M02 | Búsqueda pública o interna y límites | ACT-09, ACT-01, ACT-02 | Tipo de acta, resultado agregado y límite; sin filtros sensibles. | RF-02; CU-01, CU-08 |
| EVT-09 | M02 | Alta, corrección e intento de duplicado registral | ACT-02 | Referencia de acta, versión, decisión de coincidencia. | RF-17; CU-08 |
| EVT-10 | M02 | Carga, digitalización y verificación documental | ACT-02 | Acta, archivo, hash, versión y resultado de calidad. | RF-20; CU-08 |
| EVT-11 | M03 | Confirmación y creación de solicitud | ACT-01 | Solicitante interno, acta, tarifa histórica, cupo; una copia. | RF-03, RF-33; CU-01 |
| EVT-12 | M03 | Conflicto de cupo o solicitud duplicada | ACT-01, Sistema | Decisión transaccional y motivo. | RF-03; CU-01 |
| EVT-13 | M04 | Orden de pago, intento y expiración | ACT-01, ACT-05 | Orden, importe histórico, estado; sin tarjeta. | RF-04; CU-02 |
| EVT-14 | M04 | Confirmación, conciliación o repetición de pago | ACT-05, Sistema | Transacción, importe, resultado idempotente, transición. | RF-04, RF-32; CU-02, CU-18 |
| EVT-15 | M03 | Derivación, asignación y reasignación | Sistema, ACT-04 | Ruta, etapa, responsable, criterio y motivo. | RF-21, RF-22; CU-10 |
| EVT-16 | M03 | Evaluación, aceptación, observación o rechazo | ACT-02 | Solicitud, transición, motivo y referencia de evidencia. | RF-05, RF-14; CU-03, CU-07 |
| EVT-17 | M03 | Subsanación, alertas y vencimiento | ACT-01, ACT-02, Sistema | Estado, motivo, fecha límite y escalamiento. | RF-14, RF-23; CU-07, CU-11 |
| EVT-18 | M05 | Preparación y envío a firma | Sistema, ACT-02 | Versión de fuente, preparada, hash y solicitud. | RF-06, RF-22; CU-04, CU-10 |
| EVT-19 | M05 | Firma, validación u observación | ACT-03, ACT-07 | Identificador interno firmante, versión, hash y resultado; sin PIN. | RF-06, RF-31; CU-04 |
| EVT-20 | M05 | Emisión, publicación autorizada y cambio de estado | Sistema, ACT-03 | ID de emisión, versión final, validación y fecha. | RF-07; CU-04 |
| EVT-21 | M05 | Descarga de partida | ACT-01 | Emisión y solicitud propias, resultado; primera descarga separada de posteriores. | RF-07; CU-04 |
| EVT-22 | M05 | Verificación pública QR / validación solicitada | ACT-08, ACT-09, ACT-01 | Resultado y referencia interna si existe; no registrar código íntegro. | RF-27; CU-14 |
| EVT-23 | M04 | Propuesta y autorización/denegación de devolución | ACT-02, ACT-04 | Pago, importe, orden, motivo y aprobador; autorización PD-04. | RF-24; CU-12 |
| EVT-24 | M04 | Generación/descarga de constancia de devolución | Sistema, ACT-01 | Orden interna y estado; sin código de cobro. | RF-25; CU-12 |
| EVT-25 | M04 | Verificación y consumo de devolución | ACT-10 | Orden, beneficiario interno, cajero, importe, resultado atómico; intento repetido. | RF-26; CU-13 |
| EVT-26 | M06 | Correo transaccional y notificación interna | Sistema, ACT-11 | Tipo, referencia, estado de entrega y reintento; sin contenido secreto. | RF-15, RF-34; CU-07, CU-09, CU-11 |
| EVT-27 | M07 | Solicitud de asistencia y respaldo | ACT-09, ACT-01, ACT-12 | Categoría general, proveedor y resultado; sin prompt ni respuesta sensible. | RF-28; CU-15 |
| EVT-28 | M08 | Alta/baja de personal, roles, disponibilidad y tarifa | ACT-04 | Campo autorizado, valor operativo previo/nuevo, razón; no credenciales. | RF-29, RF-12; CU-06, CU-16 |
| EVT-29 | M08 | Consulta de reportes, auditoría y exportación diferida | ACT-02, ACT-04 | Tipo de reporte, período, filtros no sensibles, resultado. Exportación solo futura. | RF-08, RF-09, RF-10, RF-13; CU-05, CU-06 |
| EVT-30 | M08 | Respaldo, restauración y cierre de incidente | Operador TI autorizado, Sistema | ID de conjunto, alcance, corte, resultado y evidencia protegida. | RF-13; RNF-03, RNF-04, RCV-05 a RCV-08 |

## 6. Persistencia, consulta y seguridad de la auditoría

- Acceso de escritura limitado al servicio interno autorizado; ningún controlador de usuario debe ofrecer edición o borrado de eventos. Administrador consulta según ámbito y no altera el historial. Privilegios de infraestructura deben restringirse y vigilarse; no afirmar inmutabilidad absoluta frente a administradores de base de datos.
- Para transiciones financieras, firma, emisión y cambios de permisos, conservar evidencia durable junto con el cambio de negocio mediante transacción local cuando sea posible o mecanismo persistente de reconciliación. Si no puede garantizarse evidencia crítica, no confirmar éxito. Fallo de un aviso no revierte una transacción ya confirmada.
- Reintentos de una misma operación pueden generar eventos de intento, pero no nuevos efectos de negocio. Usar correlación y referencia de idempotencia no secreta. Si SQL o auditoría no están disponibles, tratar el resultado como incierto cuando proceda y reconciliar antes de repetir.
- Los eventos de denegación o fallos de login deben tener límites de volumen y minimización; no permitir que el registro se convierta en vía de exposición o agotamiento de recursos.
- Vista administrativa: filtros por período, módulo, tipo, actor interno y resultado; paginación, orden y detalle restringido. Consulta de auditoría también genera evento sin recursión ilimitada. Exportación RF-10 diferida.
- Retención de auditoría de demo: conservar durante validación y exposición, y eliminar de manera controlada conforme política aprobada; propuesta de revisión a siete días alineada al documento 11, no plazo legal ni política aprobada. Para una instalación real, aprobar retención por categoría y procedimiento de preservación ante incidentes.

```mermaid
flowchart LR
    A[Modulo ejecuta operacion] --> B[Valida actor recurso y estado]
    B --> C[Genera evento estructurado]
    C --> D[Servicio interno de auditoria]
    D --> E[(Persistencia protegida)]
    E --> F[Consulta administrativa autorizada]
    F --> G[Evento de consulta]
```

## 7. Criterios de aceptación de auditoría

| Prueba | Resultado esperado |
| --- | --- |
| PA-AUD-01 | Reconstruir una solicitud desde creación, pago, asignación, firma hasta entrega por ID y correlación, incluyendo actores y transiciones. |
| PA-AUD-02 | Una solicitud de tercero conserva identidad interna del solicitante y referencia del titular sin exponer datos civiles innecesarios en logs. |
| PA-AUD-03 | Una cuenta ciudadana no consulta auditoría global; el administrador sin permiso de firma o caja no puede ejecutar esas acciones. |
| PA-AUD-04 | Los intentos de acceso cruzado, código inválido y recuperación quedan registrados sin secretos ni enumeración pública. |
| PA-AUD-05 | Dos intentos de cobro concurrentes muestran un solo efecto confirmado y evidencia de denegación/repetición. |
| PA-AUD-06 | Firma inválida o archivo cambiado produce evidencia de fallo y no genera entrega válida. |
| PA-AUD-07 | Cambio de tarifa conserva importe de pagos históricos; evento identifica actor, cambio y motivo. |
| PA-AUD-08 | Fallo de persistencia crítica no muestra éxito sin evidencia durable; reconciliación no duplica efectos. |
| PA-AUD-09 | Restauración conserva correspondencia de auditoría, estados y hashes o registra desviaciones sin habilitar operaciones inseguras. |
| PA-AUD-10 | Consultar los eventos mediante filtros autorizados es trazable, sin modificación o eliminación desde interfaz. |

## 8. Revisión documental y cierre de hallazgos

Un hallazgo pasa de pendiente a documentado cuando la regla se especifica y se vincula con requisitos; pasa a implementado solo con revisión del código; pasa a validado con evidencia de prueba reproducible y aceptación. Diferido no significa eliminado del historial. Los AUD no son nuevas funcionalidades por sí mismos.

Antes de cerrar el análisis: verificar identificadores, enlaces, referencias HU/RF/RNF/CU, reglas de negocio y permisos; corregir REQ-NF-04 en `requerimientos.md` si sigue desactualizado. Reconciliar `arquitectura/`, README, OpenSpec y el validador heredado. Conservar master y respaldo; no modificar código en este bloque. El archivo original y los documentos v2 son fuentes de análisis; no se inspeccionó el repositorio remoto ni se ejecutaron pruebas de la aplicación.
