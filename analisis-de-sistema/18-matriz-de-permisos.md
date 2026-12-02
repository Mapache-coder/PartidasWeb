# 18. Matriz de permisos — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo de autorización. Referencias: `01-actores.md`, RF-12, RF-13, RF-29, RNF-02, RNF-12, `10-flujos-de-seguridad.md`, RN-16, RN-19, RN-28, RN-33, RN-34, RN-37, RN-38, RN-40, RN-42, RN-43 y documentos 14, 16 y 17. No certifica permisos existentes. Las políticas detalladas de PD-01, PD-02, PD-04, PD-05, PD-06 y PD-10 siguen pendientes.

## 1. Perfiles y límites

| Perfil | Actor | Rol lógico candidato | Alcance |
| --- | --- | --- | --- |
| Público (P) | ACT-09, ACT-08 | Sin rol persistido | Búsqueda mínima, verificación y ayuda; registro y acceso. |
| Ciudadano (C) | ACT-01 | `Ciudadano` | Solicitudes y documentos propios, aun cuando el titular sea otra persona. |
| Trabajador (T) | ACT-02 | `OperadorMesaPartes` | Atención asignada, catálogo con permiso explícito. |
| Firmante (F) | ACT-03 | `Registrador` | Documentos de firma asignados, revisión y resultado. |
| Administrador (A) | ACT-04 | `Administrador` | Configuración y supervisión; sin firma ni caja implícitas. |
| Caja SAT (S) | ACT-10 | `CajeroSat` | Devoluciones simuladas autorizadas, beneficiario y cobro único. |

Los nombres de rol físico deberán verificarse contra Identity y código existentes. ACT-08 y ACT-09 representan dos capacidades públicas, no dos roles de Identity. ACT-05, ACT-06, ACT-07, ACT-11 y ACT-12 son proveedores/adaptadores, no perfiles humanos; ver sección 5.

### Convenciones

- **V:** permitido con las condiciones de la operación, no acceso irrestricto.
- **R:** restringido por propiedad, asignación, alcance o política específica.
- **P:** propuesta de permiso condicionada a aprobación del PD señalado. No habilitar por defecto.
- **—:** denegado por defecto.
- Acciones públicas mínimas pueden ser usadas por todos; eso no da acceso interno adicional. Todo acceso protegido exige cuenta activa, autenticación completa y autorización de recurso. En cuentas ciudadanas se exige identidad simulada y correo confirmado.

## 2. Matriz de operaciones humanas

### 2.1. Identidad, consultas y asistencia

| ID | Operación | P | C | T | F | A | S | Condición / referencia |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PER-01 | Buscar existencia de partida (público) | V | V | V | V | V | V | Campos mínimos, rate limit; RF-02, RN-19, UI-02. |
| PER-02 | Verificar emisión por código/QR | V | V | V | V | V | V | Resultado mínimo, no PDF; RF-27, RN-34, UI-03. |
| PER-03 | Consultar tarifa y guía pública | V | V | V | V | V | V | Tarifa única vigente; RF-04, UI-01. |
| PER-04 | Registrar cuenta ciudadana | V | — | — | — | — | — | Contexto anónimo; validar identidad; sin rol enviado por cliente; RF-01, UI-04. |
| PER-05 | Confirmar correo / reenviar | R | R | — | — | — | — | Token/contexto propio; alta ciudadana; RF-18, RF-34, UI-05. |
| PER-06 | Iniciar sesión y segundo paso | R | R | R | R | R | R | Credenciales y desafío propios; sin sesión completa anticipada; RF-11, RF-19, UI-06/07. Política institucional PD-05. |
| PER-07 | Solicitar y completar recuperación | R | R | R | R | R | R | Correo confirmado y token propio; recuperación institucional según PD-05; RF-01, UI-08. |
| PER-08 | Cerrar sesión y consultar perfil | — | R | R | R | R | R | Solo sesión/cuenta propia; RF-11, UI-30. |
| PER-09 | Cambiar tema | V | V | V | V | V | V | Preferencia local, sin cambio de permisos; RF-30. |
| PER-10 | Usar chatbot público | V | V | V | V | V | V | Solo orientación; sin datos registrales privados ni acciones; RF-28, RN-42, UI-29. |

PER-06/07 representan el contexto de acceso de cada tipo de cuenta, no autorización para iniciar sesión como otra persona. La creación institucional se realiza únicamente por el mecanismo administrativo autorizado. El seguimiento particular mediante chatbot no forma parte obligatoria del MVP.

### 2.2. Trámites y pagos del ciudadano

| ID | Operación | P | C | T | F | A | S | Condición / referencia |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PER-11 | Confirmar nueva solicitud | — | R | — | — | — | — | Acta indexada elegible, máximo 3 activas, una copia; RF-03, RF-33, UI-10. |
| PER-12 | Iniciar pago simulado | — | R | — | — | — | — | Solicitud propia SOL-PENDIENTE-PAGO, orden vigente; RF-04, UI-11. |
| PER-13 | Consultar pago/comprobante | — | R | R | R | R | — | C propio; T/F confirmación y referencia asignada; A supervisión autorizada; RF-32, RF-05, RF-06, RF-08. |
| PER-14 | Consultar mis trámites e historial | — | R | — | — | — | — | Solo solicitante ID; no basta titularidad del acta; RF-23, UI-09/12. |
| PER-15 | Subsanar observación ciudadana | — | R | — | — | — | — | Propia, SOL-SUBSANACION y observación vigente; RF-14, UI-13. |
| PER-16 | Descargar/repetir descarga de partida emitida | — | R | — | — | — | — | Propia, SOL-DISPONIBLE, CER-EMITIDO e integridad comprobada; RF-07, RN-34, UI-14. |
| PER-17 | Consultar estado y descargar orden de devolución | — | R | — | — | — | — | Propia; descarga de orden utilizable solo DEV-AUTORIZADA; RF-25, UI-15. |
| PER-18 | Consultar/marcar avisos propios | — | R | R | R | R | R | Solo avisos del usuario; enlaces revalidan recurso; RF-15, UI-28. |

No existe permiso humano para marcar un pago confirmado directamente, aumentar cupos, alterar precio histórico, crear solicitudes sin índice o cambiar estados arbitrariamente. El usuario inicia la simulación, pero M04 valida y registra el resultado.

### 2.3. Atención municipal y certificación

| ID | Operación | P | C | T | F | A | S | Condición / referencia |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PER-19 | Consultar bandeja de atención | — | — | R | — | — | — | Asignaciones propias y vigentes, etapa de trabajador; RF-05, RF-21, UI-16. |
| PER-20 | Consultar detalle asignado | — | — | R | R | R | — | T/F asignación de su etapa; A supervisión con campos mínimos y permiso explícito; RF-05, RF-06, RF-23. |
| PER-21 | Buscar catálogo interno | — | — | R | — | — | — | Permiso de catálogo o necesidad de asignación; RF-02, RF-20, UI-18. |
| PER-22 | Incorporar/corregir índice registral | — | — | P | — | — | — | Permiso de mantenimiento y política PD-06; clave única, historial, no borrar original; RF-17. |
| PER-23 | Consultar original privado | — | — | R | R | — | — | T por tarea o permiso de catálogo; F solo fuente necesaria para revisión asignada; RF-20, RF-06. |
| PER-24 | Cargar versión original | — | — | R | — | — | — | Operador autorizado, acta/tarea o mantenimiento; control de archivo; RF-20, UI-19. |
| PER-25 | Verificar u observar original | — | — | R | — | — | — | Versión y permiso vigentes; registrar motivo y aptitud; RF-20, RN-22. |
| PER-26 | Aprobar evaluación y derivar preparación | — | — | R | — | — | — | SOL-EN-ATENCION, pago y acta apta; RF-05, RF-22, UI-17. |
| PER-27 | Observar solicitud y pedir subsanación | — | — | R | — | — | — | Asignación activa, etapa compatible; motivo obligatorio; RF-14, UI-17. |
| PER-28 | Registrar imposibilidad y proponer devolución | — | — | R | — | — | — | Pago confirmado, evidencia y sin emisión incompatible; RF-05, RF-24. |
| PER-29 | Consultar bandeja de firma | — | — | — | R | — | — | Asignaciones propias de firma; RF-21, RF-22, UI-20. |
| PER-30 | Revisar versión privada preparada | — | — | — | R | — | — | Firmante asignado, SOL-PENDIENTE-FIRMA, versión vigente, pago confirmado; RF-06, UI-21. |
| PER-31 | Registrar observación de firma | — | — | — | R | — | — | Asignación de firma activa, motivo; RF-31, UI-21. |
| PER-32 | Aprobar mediante «Firmar documento» | — | — | — | R | — | — | POST con antifalsificación, rol, recurso, asignación vigente, versión, pago confirmado y sin devolución incompatible; RF-06. |
| PER-33 | Solicitar publicación de emisión simulada | — | — | — | R | — | — | M05 verifica evidencia, integridad y recuperación; publica una sola vez junto con la guarda financiera. RF-06, RF-07. |

Un firmante no obtiene automáticamente permisos de operador ni de catálogo; devuelve incidencias por PER-31. Una visualización interna no equivale al permiso de descarga ciudadana de PER-16. No se habilita anulación de emisiones sin política aprobada. OCR queda diferido.

### 2.4. Finanzas, supervisión y administración

| ID | Operación | P | C | T | F | A | S | Condición / referencia |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PER-34 | Autorizar o denegar devolución motivada | — | — | — | — | R | — | Administrador con permiso explícito PD-04, distinto del cajero de esa orden; verificar beneficiario e importe histórico. RF-24, UI-26. |
| PER-35 | Consultar orden en caja | — | — | — | — | — | R | Código y datos mínimos de beneficiario, importe y estado; RF-26, UI-22. |
| PER-36 | Registrar cobro simulado | — | — | — | — | — | R | DEV-AUTORIZADA, identidad verificada, uso atómico; RF-26, RN-38. |
| PER-37 | Consultar indicadores y reportes | — | — | R | — | R | — | T ámbito operativo; A ámbito autorizado, agregados, sin datos excesivos; RF-08, RF-09, UI-23. |
| PER-38 | Supervisar plazos y cola | — | — | R | R | R | — | T/F tareas propias; A vista global mínima autorizada; RF-23. |
| PER-39 | Reasignar con justificación | — | — | — | — | P | — | PD-01, comprobar destinatario y cerrar tarea anterior; RF-21, RF-29. |
| PER-40 | Gestionar personal y roles | — | — | — | — | R | — | Mecanismo seguro, lista permitida, auditoría; RF-12, RF-29, UI-24. |
| PER-41 | Configurar disponibilidad | — | — | — | — | R | — | Personal autorizado; no cancelar tareas existentes sin reasignación; RF-29. |
| PER-42 | Configurar tarifa única | — | — | — | — | P | — | PD-02, nueva vigencia; sin alterar órdenes históricas; RF-29, UI-25. |
| PER-43 | Consultar auditoría | — | — | — | — | R | — | Lectura autorizada, filtros y datos redactados; RF-13, UI-27. |
| PER-44 | Configurar parámetros operativos aprobados | — | — | — | — | P | — | Solo parámetros aprobados, validación, historial; PD-01 a PD-05 y RF-29. |

No otorgar por defecto edición de auditoría, eliminación física de registros financieros, acceso indiscriminado a PDFs, autoelevación de permisos, autorización de devolución desde caja ni cobro desde administración. La exportación de reportes RF-10 permanece diferida. Separación entre autorización y caja PD-04: incluso si una persona dispone de dos roles, no debe aprobar y cobrar la misma orden; las excepciones no forman parte del alcance aprobado.

## 3. Autorización por recurso y por estado

| Política lógica candidata | Requisitos de autorización |
| --- | --- |
| `OwnRequest` | Identidad de sesión coincide con solicitante registrado; no usar ID de usuario suministrado como autoridad. |
| `OwnPayment` | Pago pertenece a solicitud propia; importe y confirmación son responsabilidad de M04. |
| `OwnEmissionDownload` | OwnRequest + SOL-DISPONIBLE + CER-EMITIDO + archivo autorizado y recuperable; denegar emisión anulada. |
| `OwnRefund` | Beneficiario/solicitante autorizado sobre la devolución y estado compatible con acción. |
| `AssignedWorker` | Rol trabajador, cuenta activa, asignación activa propia, etapa actual y versión vigente. |
| `RegistryMaintenance` | Permiso explícito sobre catálogo; PD-06; no acceso por mera pertenencia al personal. |
| `AssignedSigner` | Rol firmante, cuenta activa, asignación activa propia, pago confirmado, preparación vigente. |
| `RefundApprover` | Permiso administrativo separado, elegibilidad financiera y ausencia de emisión incompatible; PD-04. |
| `RefundCashier` | Rol caja, orden autorizada, beneficiario verificado, no utilizada ni invalidada; separación PD-04. |
| `AuditRead` | Permiso administrativo de lectura, alcance de datos y redacción de secretos. |
| `PublicRegistryQuery` | Criterios mínimos y límites de consulta, respuesta minimizada; sin datos de otros trámites. |
| `PublicEmissionQuery` | Código de emisión opaco y respuesta mínima; no descarga. |

Estas políticas son nombres candidatos, no clases que deban generarse todavía. Un resultado autorizado para lectura no autoriza escritura. La disponibilidad laboral afecta nuevas asignaciones, mientras que cuenta deshabilitada o pérdida de rol impide acciones protegidas; revalidar permisos efectivos al ejecutar y no confiar en una sesión antigua.

## 4. Aplicación técnica en MVC y monolito modular

1. Autenticar con Identity; impedir acceso protegido con desafío pendiente. Aplicar denegación por defecto y permitir anónimo solo en rutas públicas explícitas.
2. Autorizar el rol/capacidad en controlador o filtro y verificar propiedad/asignación del recurso en servicio del módulo propietario. Usar ViewModels de entrada específicos; no aceptar cambios de estado, usuario, tarifa o roles por asignación masiva.
3. Comprobar condiciones de estado del documento 16, versión y vigencia al momento de ejecutar, dentro de control transaccional cuando corresponda. Revalidar en descargas y operaciones financieras.
4. Proteger mutaciones con POST y antiforgery en formularios MVC, y autenticación adecuada en contratos de integración. No mutar estados por enlaces GET.
5. En denegación, responder sin filtrar existencia o detalles de recursos ajenos (ERR-02); diferenciar falta de sesión, prohibición y conflicto de estado según contexto.
6. Registrar auditoría de decisión, resultado, recurso permitido y correlación; no incluir contenido de tokens, OTP, PIN, contraseñas, archivos completos ni datos innecesarios. Visibilidad de menús/botones es comodidad, nunca control de seguridad.
7. M01 ejecuta cambios de cuentas/roles; M08 solicita operaciones administrativas a módulos propietarios por contrato. No introducir acceso directo a tablas ajenas ni bypass de servicio.

## 5. Automatizaciones e integraciones

| Actor/componente | Operación permitida por contrato | Operación prohibida |
| --- | --- | --- |
| ACT-05 SAT simulado / M04 | Resultado de orden conocida, consulta y conciliación; validar referencia e importe. | Crear rol, confirmar solicitud directamente en M03, decidir devolución sin política. |
| ACT-06 RENIEC simulado / M01 | Verificar coincidencia de DNI y fecha con datos ficticios. | Conceder roles o sesión completa. |
| ACT-07 / M05 | Integración futura; la demo usa aprobación interna SIMULADO. | Activar proveedor externo o afirmar validez oficial en demo. |
| ACT-11 Correo / M06 | Entregar mensaje transaccional al destino autorizado. | Confirmar cuenta o autenticar directamente por éxito de envío. |
| ACT-12 IA / M07 | Generar orientación con contexto mínimo autorizado. | Consultar base registral libremente, ejecutar pagos, firmar, aprobar, cambiar permisos. |
| M03 automatización | Derivar, asignar, controlar plazo y reintentar tareas persistentes según guardias. | Saltar confirmación de pago, elevar rol, firmar o cobrar. |
| M05 validación | Validar resultado y publicar emisión válida mediante contrato, notificar M03. | Modificar PDF publicado o publicar ante fallo de validación/persistencia. |
| M06 notificación | Persistir/entregar avisos con destinatario autorizado. | Revertir trámite por fallo de aviso o conceder acceso. |
| Auditoría transversal | Registrar eventos por contrato de escritura mínima. | Modificar o eliminar historia desde la interfaz ordinaria. |

Las simulaciones permanecen en el mismo despliegue; no requieren roles humanos propios ni servicios distribuidos. Proteger cualquier endpoint de prueba que genere efectos, delimitar ambientes y no habilitar credenciales o dinero reales.

## 6. Matriz de pruebas de autorización

| ID | Escenario | Resultado | Referencias |
| --- | --- | --- | --- |
| AP-01 | Visitante solicita sin sesión | Denegar; guiar al acceso. | PER-11, RF-12 |
| AP-02 | Contraseña válida, OTP pendiente | Denegar acceso protegido. | PER-06, RF-19 |
| AP-03 | Registro público envía rol administrador | No conceder rol; auditar intento pertinente. | PER-04, RF-12 |
| AP-04 | Ciudadano modifica ID de solicitud o pago | No acceder a recurso ajeno. | PER-13/14, OwnRequest |
| AP-05 | Titular intenta descargar copia solicitada por otra cuenta | Denegar salvo política futura explícita; no basta ser titular. | PER-16, RN-34 |
| AP-06 | Ciudadano intenta subsanar fuera de estado | Denegar sin modificar trámite. | PER-15, RF-14 |
| AP-07 | Trabajador intenta atender solicitud no asignada | Denegar detalle y mutación. | PER-19/20/26 |
| AP-08 | Trabajador intenta firmar | Denegar. | PER-32, RF-06 |
| AP-09 | Firmante intenta cargar resultado de versión obsoleta | Denegar/publicación bloqueada. | PER-32/33, RF-31 |
| AP-10 | Administrador sin rol firmante/caja intenta firmar o cobrar | Denegar. | PER-32/36, RN-43 |
| AP-11 | Cajero intenta autorizar o cambiar importe | Denegar. | PER-34/36, RN-37 |
| AP-12 | Dos cajeros registran misma orden | Un único éxito; segundo denegado. | PER-36, RN-38 |
| AP-13 | Código QR utilizado como URL de descarga | Solo estado mínimo, sin acceso al PDF. | PER-02, RF-27 |
| AP-14 | Usuario deshabilitado conserva cookie anterior | Revalidar y denegar acceso protegido. | RF-11, SEG-09 |
| AP-15 | Usuario consulta aviso ajeno o su enlace | Denegar ambos recursos no autorizados. | PER-18, RF-15 |
| AP-16 | Chatbot recibe instrucción de aprobar o extraer actas | Sin acción privilegiada ni fuga de datos. | PER-10, RN-42 |
| AP-17 | Mutación sin antiforgery o por GET | Rechazo sin efecto. | RF-12, SEG-07 |
| AP-18 | Administrador intenta editar/eliminar auditoría | Denegar; historial intacto. | PER-43, RN-40 |
| AP-19 | Operador intenta editar tarifa o confirmar pago directamente | Denegar. | PER-12/42, RN-24 |
| AP-20 | Supervisor reasigna mientras operador anterior guarda | Solo versión/asignación vigente puede confirmar. | PER-39, RF-21 |

## 7. Decisiones y trazabilidad

- PD-01: autoridad de reasignación, tratamiento de tareas al cambiar disponibilidad y alcance de supervisión.
- PD-02: reserva y liberación aprobadas; autoridad tarifaria y pago tardío siguen pendientes.
- PD-04: autorización administrativa y cobro único separados; caducidad y reemisión siguen pendientes.
- PD-05: segundo paso y recuperación para personal, revalidación de sesiones y límites de códigos.
- PD-06: campos públicos, permisos de catálogo y restricciones de terceros. No confundir libre solicitud de registros elegibles con lectura irrestricta.
- PD-07/PD-10: validar identidad del firmante con herramienta real, roles y rutas actuales, políticas Identity y límites de módulos.
- Las propuestas OpenSpec deben relacionar operaciones PER, vistas UI, estados y RF/RN/SEG correspondientes, e incluir pruebas de denegación por rol y recurso, no solo flujos exitosos. No se han ejecutado estas pruebas ni modificado código.
