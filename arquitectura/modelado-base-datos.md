# Modelado de base de datos — MiPartida Digital

**Proyecto:** PartidasWeb · MiPartida Digital | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** una base física por ambiente aprobada por el usuario; modelo lógico candidato, no DDL ni migración. Sustituye el diseño original de `AuditoriaDB` de cuatro tablas. Fuentes internas: modelo original, README original, `13-reglas-de-negocio.md`, `14-modulos-funcionales.md`, `16-estados-y-transiciones.md`, `18-matriz-de-permisos.md`, `19-datos-de-prueba.md`, `21-validacion-del-analisis.md`, DEC-05, DEC-07, DEC-08, DEC-10 y DEC-11.

## 1. Decisión de persistencia

Se conservan `IdentityDbContext` y `AuditoriaDbContext` con sus historiales. Los nombres físicos de este diseño siguen siendo candidatos. Cupo retenido para pago incierto hasta conciliación y para devolución hasta cobro simulado completado. Autorizar o anular una devolución sin cobro mantiene el cupo. La emisión se publica una sola vez con modo SIMULADO y hash SHA-256 de bytes finales.

- Una única base SQL Server local y una única Azure SQL Database en la demo (ambientes separados, no dos bases para una ejecución). Conservar el nombre `AuditoriaDB` si resulta compatible con el repositorio; nombre final pendiente PD-10. Identity, negocio y auditoría comparten la misma base. No una base por módulo ni base exclusiva para IA o SAT.
- Los ocho módulos poseen sus tablas lógicamente. Esquemas SQL por módulo son candidatos, no un requisito de migración inmediata. Una sola base no autoriza consultas o escrituras arbitrarias entre módulos.
- PDF, escaneos y PDF emitidos de prueba permanecen en almacenamiento privado local o Blob Storage; SQL guarda metadatos, referencias y hashes. No almacenar PIN, clave privada, contraseña en claro, tokens de acceso en auditoría ni secretos de conexión. Los simuladores contienen exclusivamente datos ficticios.
- M03 coordina trámites; M02 posee actas independientes, M04 pagos/devoluciones, M05 certificación. No copiar la totalidad del registro civil por cada trámite. La cuenta solicitante y la persona titular son conceptos distintos.

## 2. Evolución del modelo anterior

| Tabla original | Modelo V2 | Cambio y tratamiento |
| --- | --- | --- |
| Expedientes | tramites.Expedientes | Conserva identificador y número; incorpora FK ActaRegistralId y solicitante Identity. Tipo de acta deriva del catálogo; si existe snapshot histórico, declararlo como tal. |
| ActasRegistrales | registro.ActasRegistrales | Eliminar dependencia lógica de ExpedienteId tras migración verificada; titularidad N:M y originales versionados. Una acta física no requiere archivo ni hash. |
| PagosSat | finanzas.PagosSat | Conserva evidencia de operación; separar órdenes e intentos; a lo sumo un éxito por expediente. |
| AuditoriaLogs | control.AuditoriaLogs | Ampliar actor, módulo, resultado, estado, correlación y evidencia; no borrar histórico. |
| Campos OCR del acta | Legado preservado hasta revisión | RF-16 diferido; no exigir OCR para validar ni eliminar columnas sin inventario. |

## 3. Convenciones del diccionario lógico

`G` = uniqueidentifier; `U` = tipo real de PK Identity (habitualmente string, verificar antes de mapear; FK debe coincidir en tipo y longitud); `T(n)` = nvarchar(n); `A(n)` = varchar(n) para códigos ASCII; `DT` = datetimeoffset en UTC; `D` = date; `M` = decimal(12,2); `I` = int; `B` = bit; `H` = char(64) SHA-256 hexadecimal; `RV` = rowversion SQL Server (8 bytes, no fecha). Campos sin `?` requeridos salvo campos generados por proveedor. PK de tablas de negocio G salvo indicación; claves compuestas explícitas. Los nombres de esquemas/columnas son candidatos. Fechas de vencimiento pueden ser futuras; fechas de hechos no deben preceder a su antecedente. Validar fechas en servicio, no imponer un CHECK dependiente del reloj para toda la base.

## 4. Diccionario de tablas de negocio

Las tablas siguientes son un catálogo objetivo, no un inventario físico observado. Las tablas estándar de ASP.NET Core Identity no se cuentan en este catálogo; su esquema real se inspeccionará (usuarios, roles, relaciones, claims, logins y tokens según configuración). No duplicar almacenamiento de credenciales de Identity.

| Módulo / tabla candidata | PK y campos principales | FK / restricciones y propósito |
| --- | --- | --- |
| M01 identidad.PerfilesCiudadanos | UsuarioId U PK; Dni A(8); IdentidadVerificadaUtc DT; Habilitado B; RV | UsuarioId a Identity; DNI ficticio único normalizado; correo y contraseña permanecen en Identity. |
| M01 identidad.Personal | UsuarioId U PK; Codigo T(40); Disponible B; Activo B; UltimaAsignacionUtc DT?; RV | UsuarioId a Identity; código único; rol desde Identity, disponibilidad no concede rol. |
| M01 identidad.ReniecSimulado | Id G; Dni A(8); FechaEmision D; Habilitado B | DNI ficticio único; tabla de fixtures de simulación, sin conexión real. |
| M01 identidad.DesafiosAcceso | Id G; UsuarioId U; Proposito A(32); VerificadorProtegido T(512)?; CreadoUtc DT; ExpiraUtc DT; ConsumidoUtc DT?; InvalidadoUtc DT?; Intentos I; RV | UsuarioId a Identity; desafíos ligados a propósito e intento de acceso; no OTP claro; usar primitivas Identity/protección con clave externa, no hash simple de 6 dígitos. |
| M02 registro.PersonasRegistrales | Id G; Nombres T(150); Apellidos T(150); Dni A(8)?; FechaNacimiento D?; RV | Identidad registral no equivale a cuenta; DNI opcional y no fusionar por similitud. |
| M02 registro.ActasRegistrales | ActaRegistralId G; TipoActa A(20); NumeroActa T(40); Anio I; Libro T(40)?; Folio T(40)?; ClaveRegistral T(160); UbicacionFisica T(250)?; Elegibilidad A(24); Indexada B; FechaRegistroUtc DT; RV | unicidad tipo, número y año en demo; alcance histórico pendiente; sin FK a expediente; aptitud se determina con original vigente verificado y política de acceso. |
| M02 registro.ActaPersonas | ActaId G; PersonaId G; RolRegistral A(30) | PK compuesta ActaId, PersonaId, RolRegistral; FK acta/persona; roles según tipo; datos públicos minimizados. |
| M02 registro.OriginalesDigitales | Id G; ActaId G; Version I; Estado A(32); Vigente B; RefArchivo T(300); Hash H; Bytes bigint; CargadoPor U; CargadoUtc DT; VerificadoPor U?; VerificadoUtc DT?; Motivo T(500)?; RV | FK acta y cuentas; único ActaId+Version, máximo un vigente; ORI-*; fuente inmutable, sin fila para acta solo física. |
| M03 tramites.Expedientes | ExpedienteId G; NumeroExpediente T(40); ActaRegistralId G; SolicitanteId U; Estado A(40); FechaCreacionUtc DT; PagoConfirmadoUtc DT?; FechaLimiteUtc DT?; DisponibleUtc DT?; CierreUtc DT?; RV | FK acta y cuenta; número único; SOL-*; cantidad 1 implícita; pago y plazo no se reinician. |
| M03 tramites.CuposCiudadano | UsuarioId U; Slot I; ExpedienteId G?; ReservaExpiraUtc DT?; RV | PK UsuarioId+Slot, CHECK Slot entre 1 y 3; FK usuario y expediente; unique filtrado ExpedienteId no nulo; 3 filas por usuario o creación controlada; ocupación y estado en misma transacción. |
| M03 tramites.Asignaciones | Id G; ExpedienteId G; Etapa A(20); ResponsableId U?; Estado A(32); Activa B; CreadaUtc DT; InicioUtc DT?; FinUtc DT?; Motivo T(500)?; RV | FK expediente y personal; unique filtrado ExpedienteId+Etapa si Activa=1; ASG-*; cola sin responsable. |
| M03 tramites.Observaciones | Id G; ExpedienteId G; AsignacionId G?; ActorId U; Motivo T(1000); Respuesta T(1000)?; CreadaUtc DT; RespondidaUtc DT?; ResueltaUtc DT?; RV | FK expediente/asignación/cuenta; cambios posteriores con historial; no nuevo cobro. |
| M03 tramites.HistorialSolicitudes | Id G; ExpedienteId G; EstadoAnterior A(40)?; EstadoNuevo A(40); ActorId U?; Motivo T(500)?; CorrelacionId G; FechaUtc DT | FK expediente; append-only lógico, historial de transiciones; correlación no necesariamente única. |
| M04 finanzas.Tarifas | Id G; Importe M; Moneda A(3); VigenteDesdeUtc DT; VigenteHastaUtc DT?; CreadaPor U?; RV | PEN y valor inicial 13.40; configuración futura PD-02; evitar periodos solapados; no modificar importe de órdenes existentes. |
| M04 finanzas.OrdenesPago | Id G; ExpedienteId G; TarifaId G; Importe M; Moneda A(3); Estado A(32); OrdenSatRef T(100); IdempotencyKey A(100); CreadaUtc DT; ExpiraUtc DT?; RV | FK expediente/tarifa; un orden lógico por expediente para demo; refs y clave únicas; PAG-*; reintentos sobre misma orden tras rechazo definitivo. |
| M04 finanzas.PagosSat | PagoSatId G; OrdenId G; ExpedienteId G; IdempotencyKey A(100); TransaccionRef T(100)?; Importe M; Moneda A(3); Estado A(32); Exitoso B; FechaOperacionUtc DT; FechaConciliacionUtc DT?; CodigoRespuesta A(40)?; RespuestaHash H?; RV | FK orden y expediente coherentes (FK compuesta candidata); unique clave y referencia si no nula; único éxito por expediente; intentos fallidos/inciertos conservados. |
| M04 finanzas.Devoluciones | Id G; PagoSatId G; Estado A(32); BeneficiarioId U; Importe M; Motivo T(500); PropuestoPor U; AutorizadoPor U?; FechaAutorizacionUtc DT?; CodigoHash H?; CodigoProtegido T(512)?; ExpiraUtc DT?; Vigente B; RV | FK pago y cuentas; código opaco aleatorio de alta entropía, hash único; representación protegida solo si requiere redescarga; derecho vigente único por pago; DEV-*; reevaluación PD-04. |
| M04 finanzas.CobrosDevolucion | Id G; DevolucionId G; PagoSatId G; CajeroId U; Importe M; FechaUtc DT; BeneficiarioVerificado B; CorrelacionId G | FK devolución/pago coherentes y cajero; UNIQUE DevolucionId y PagoSatId; registro único simulado, no dinero real. |
| M05 certificacion.Certificaciones | Id G; ExpedienteId G; OriginalId G; Version I; Estado A(32); Vigente B; CodigoQr A(80); RefPreparado T(300); HashPreparado H; FechaPreparacionUtc DT; RV | FK expediente/original; unique ExpedienteId+Version y CodigoQr; máximo una vigente; CER-*; preparado no se sobrescribe. |
| M05 certificacion.IntentosFirma | Id G; CertificacionId G; FirmanteId U; Version I; Modo A(24); FechaUtc DT; CorrelacionId G; Resultado A(32); Motivo T(500)?; RV | Evidencia de aprobación SIMULADO o fallo; sin validación de certificado en demo. |
| M05 certificacion.Emisiones | Id G; ExpedienteId G; CertificacionId G; IntentoFirmaId G; FechaEmisionUtc DT; Modo A(24); RefFinal T(300); HashFinal H; PrimeraDescargaUtc DT?; RV | FK expediente, certificación e intento válido coherentes; unique ExpedienteId, CertificacionId, IntentoFirmaId en MVP; QR de preparación habilitado públicamente solo al emitir; bytes inmutables. |
| M06 comunicaciones.Notificaciones | Id G; DestinatarioId U; ExpedienteId G?; Tipo A(40); TextoSeguro T(1000); CreadaUtc DT; LeidaUtc DT?; ClaveEvento A(100); RV | FK usuario y expediente opcional; unique destinatario+ClaveEvento; buzón independiente de correo. |
| M06 comunicaciones.EnviosCorreo | Id G; DestinatarioId U; NotificacionId G?; Proposito A(40); ClaveEvento A(100); Estado A(24); Intentos I; ProximoIntentoUtc DT?; FechaEnvioUtc DT?; RV | FK usuario/notificación opcional; unique clave; datos sensibles de correo de autenticación no se persisten en claro; proveedor aceptado no implica lectura. |
| M07 asistente.Conocimientos | Id G; Titulo T(160); Contenido nvarchar(max); Version I; Publicado B; ActualizadoUtc DT; ActualizadoPor U; RV | Solo contenido de orientación autorizado, sin actas ni datos personales; versionar fuente. |
| M08 control.AuditoriaLogs | AuditoriaLogId G; ExpedienteId G?; ActorId U?; RolContexto A(40)?; Modulo A(8); TipoEvento A(80); RecursoId T(100)?; Resultado A(24); Motivo T(500)?; EstadoAnterior A(40)?; EstadoNuevo A(40)?; CorrelationId G; FechaUtc DT; ReferenciaEvidencia T(300)? | FK expediente opcional restrict; actor lógico puede ser sistema; conservar registro append-only, índices fecha/correlación/recurso. |
| M08 control.Configuraciones | Clave A(100) PK; Valor T(1000); Version I; ActualizadoPor U; ActualizadoUtc DT; RV | Solo configuración transversal no secreta; no duplicar tarifa ni reglas propias del módulo; auditar cambios. |
| Infraestructura control.TrabajosPendientes | Id G; Modulo A(8); Tipo A(50); ClaveEvento A(100); RecursoId G; Estado A(24); Intentos I; DisponibleUtc DT; LeaseHastaUtc DT?; RV | ClaveEvento única por módulo/tipo; cola SQL técnica candidata; payload mínimo sin secretos; procesamiento por servicio propietario. |

## 5. Modelo entidad-relación principal

Vista resumida (no sustituye diccionario; las FK cruzadas son restricciones de integridad, no permisos de acceso):

```mermaid
erDiagram
    USUARIOS ||--o| PERFIL_CIUDADANO : tiene
    USUARIOS ||--o{ EXPEDIENTES : solicita
    USUARIOS ||--o{ CUPOS_CIUDADANO : dispone
    ACTAS ||--o{ EXPEDIENTES : origina
    ACTAS ||--o{ ACTA_PERSONAS : identifica
    PERSONAS ||--o{ ACTA_PERSONAS : participa
    ACTAS ||--o{ ORIGINALES : versiona
    EXPEDIENTES ||--o{ ASIGNACIONES : recibe
    EXPEDIENTES ||--o{ OBSERVACIONES : registra
    EXPEDIENTES ||--o{ HISTORIAL : conserva
    EXPEDIENTES ||--o| ORDEN_PAGO : genera
    TARIFAS ||--o{ ORDEN_PAGO : aplica
    ORDEN_PAGO ||--o{ PAGOS_SAT : intenta
    PAGOS_SAT ||--o{ DEVOLUCIONES : evalua
    DEVOLUCIONES ||--o| COBRO_DEVOLUCION : consume
    EXPEDIENTES ||--o{ CERTIFICACIONES : prepara
    ORIGINALES ||--o{ CERTIFICACIONES : fundamenta
    CERTIFICACIONES ||--o{ INTENTOS_FIRMA : recibe
    CERTIFICACIONES ||--o| EMISIONES : publica
    EXPEDIENTES ||--o| EMISIONES : obtiene
    EXPEDIENTES ||--o{ AUDITORIA_LOGS : relaciona
    USUARIOS ||--o{ NOTIFICACIONES : recibe
```

Cardinalidades relevantes: acta 1:N expedientes y 1:N versiones (0 si física); expediente 1:0..1 orden y 1:N intentos a través de orden; máximo un pago exitoso y una emisión en MVP. Una devolución puede requerir reevaluaciones históricas (PD-04), nunca dos cobros por pago. Identity no implica que cada usuario sea ciudadano o personal. La emisión y devolución incompatible se excluyen mediante guarda transaccional, no por simple cardinalidad.

## 6. Invariantes y controles físicos candidatos

| ID | Control | Mecanismo y evidencia | Referencias |
| --- | --- | --- | --- |
| BD-01 | Una base física | Comprobar destino SQL común de Identity y negocio, sin revelar cadena; respaldo único de datos. | DEC-07, DEC-08 |
| BD-02 | Identidad registral | Índice único de clave normalizada tras PD-06, revisión de duplicados antes de migrar. | RF-17, RN-20, RN-23 |
| BD-03 | Tres cupos totales | Tres slots por usuario con PK y CHECK; asignación/liberación transaccional, verificar estados y propietario. No COUNT aislado. | RF-03, RN-04, RN-27 |
| BD-04 | Un pago exitoso | UNIQUE filtrado por Exitoso, claves idempotentes y verificación de importe/moneda/ref; preservar incertidumbre. | RF-04, RN-24 a RN-26 |
| BD-05 | Una asignación por etapa | UNIQUE filtrado por Activa; CHECK de coherencia estado/activo/responsable; reintento ante conflicto. | RF-21, RN-28 |
| BD-06 | Original vigente | UNIQUE filtrado por Vigente, comprobar estado verificado y aptitud antes de derivar/firmar. | RF-20, RF-22, RN-22 |
| BD-07 | Una emisión | UNIQUE ExpedienteId; validar firma, versión, archivo y exclusión de devolución dentro de unidad de trabajo. | RF-06, RF-07, RN-11 |
| BD-08 | Una devolución cobrada | UNIQUE PagoSatId y DevolucionId en cobro; consumo de estado autorizado con concurrencia. | RF-26, RN-38 |
| BD-09 | Integridad relacional | FK y Restrict/NoAction en historia; referencias coherentes entre expediente, acta, orden, pago y emisión. | RNF-06, RNF-07 |
| BD-10 | Auditoría e historial | Registro durable en misma transacción de efectos críticos; denegaciones en registro separado; sin modificación por UI. | RF-13, RN-40 |
| BD-11 | Importes | DECIMAL(12,2), CHECK positivo, moneda PEN; no aceptar valores del navegador. | RN-05, RN-24 |
| BD-12 | Entrega privada | Hash final y referencia no secreta, autorización por recurso, almacenamiento confirmado. | SEG-16, SEG-17 |

## 7. Índices de lectura y retención

- Actas: clave registral, tipo/año/número y búsqueda autorizada; personas DNI normalizado si existe. No habilitar búsqueda masiva ni exponer claves internas.
- Expedientes: (SolicitanteId, Estado, FechaCreacionUtc), (Estado, FechaLimiteUtc); asignaciones por responsable/estado/etapa. Pagos por orden, transacción y estado; certificaciones por expediente y QR; devoluciones por pago y código hash.
- Avisos/trabajos por estado y próxima fecha; auditoría por fecha, módulo, correlación y recurso. Evitar índices redundantes; medir con CP-NF y k6 antes de optimizar.
- No borrar actas, pagos, originales, emisiones o auditoría como efecto de cierre o baja de usuario. Desactivación lógica; retención y purga de datos ficticios al final de demo según documento 11. Conservar evidencia de restauración conjunta de SQL y archivos.

## 8. Pendientes antes de migrar

PD-02 (reserva/liberación y pago tardío), PD-03 (fecha límite), PD-04 (autoridad y reevaluación devolución), PD-05 (desafíos), PD-06 (clave registral y visibilidad), PD-07 (firma), PD-10 (inventario de contexto y datos). Resolver las guardas en OpenSpec antes de implementar. No se ha inspeccionado C#, SQL real ni migrations; el número de tablas, esquemas y nombres no son obligaciones rígidas. Ver `mapeo-ef-core.md` y `contratos-integracion-datos.md`.
