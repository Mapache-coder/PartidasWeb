# Mapeo EF Core — MiPartida Digital

**Proyecto:** PartidasWeb · MiPartida Digital | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** diseño objetivo para EF Core 9 y SQL Server/Azure SQL. La auditoría estática `812f93e` confirmó los dos contextos y una clave lógica común en ejecución. PD-10 aprueba conservarlos con sus historiales y una BD física por entorno. Esquemas y estrategia de migración quedan pendientes.

## 1. Contextos y composición recomendada

| Elemento | Responsabilidad | Regla |
| --- | --- | --- |
| `IdentityDbContext` existente | Usuarios, roles, claims, autenticación y perfil de identidad si compatible. | Conservar claves y configuración actuales hasta inspección. |
| `AuditoriaDbContext` existente | Contexto de negocio compartido: registro, trámites, pagos, certificación, comunicaciones, IA y auditoría. | Configuraciones por propietario; tablas de perfil/personal se mapean solo en un contexto propietario acordado. |
| Conexión lógica `ConnectionStrings:DefaultConnection` confirmada en Program.cs | Mismo catálogo SQL para ambos contextos. | Local mediante secretos/configuración; Azure mediante configuración segura. No publicar cadenas. |
| Historial de migraciones | Negocio usa el historial EF predeterminado; Identity configura `dbo.__IdentityMigrationsHistory`. | Verificar nombres existentes y mantenerlos; no cambiar historial ni aplicar migración inicial duplicada. |
| Alternativa considerada | Contexto único | Se conserva la separación aprobada; el diseño no depende de migrar o fusionar historiales. |

No se crearán ocho DbContext. Un proyecto web y una base física siguen siendo compatibles con dos contextos. La propiedad lógica de cada tabla y las dependencias se comprueban con pruebas y revisión, no con el nombre del contexto. Un contexto compartido no habilita acceso directo de controladores o módulos ajenos. Las relaciones Identity-negocio se implementarán mediante FK físicas compatibles o referencias verificadas por contrato cuando separar los modelos EF; una sola migración es propietaria de cada restricción física. No duplicar mapeos que creen/modifiquen la misma tabla.

```mermaid
flowchart TD
    MVC[Presentacion MVC] --> Servicios[Servicios por modulo]
    Servicios --> Identidad[IdentityDbContext candidato]
    Servicios --> Negocio[AuditoriaDbContext candidato]
    Negocio --> Config[Configuraciones por propietario]
    Identidad --> DB[(Una base SQL)]
    Config --> DB
```

## 2. Convenciones de Fluent API

| Tema | Configuración candidata | Criterio |
| --- | --- | --- |
| PK negocio | Guid con generación coherente | Nunca regenerar al repetir comando; Identity conserva su tipo real. |
| Tabla y esquema | ToTable(nombre, esquema) | Esquemas lógicos del modelo; mantener nombres físicos heredados si evita migración innecesaria. |
| Texto | HasMaxLength, IsUnicode según diccionario | Unicode para nombres; normalizar búsquedas y claves con collation elegida, sin truncar. |
| Importes | HasPrecision(12,2) | decimal CLR; restricciones de importe positivo y PEN. |
| Fechas | DateTimeOffset, UTC | DateOnly para fecha de emisión/nacimiento; fecha límite futura legítima. |
| Hash | HasMaxLength(64), IsFixedLength, ASCII | SHA-256 de bytes; archivos y tokens con finalidades distintas. |
| Estados | Convertidor explícito a códigos del documento 16 | No ordinal numérico ni conversión silenciosa a valor por defecto; CHECK de catálogo en columnas críticas. |
| Concurrencia | IsRowVersion en SQL Server | Token binario generado por base; captura DbUpdateConcurrencyException y recarga. |
| Relaciones | HasForeignKey, DeleteBehavior.NoAction/Restrict | Evitar cascadas en historia; validar referencias opcionales y compuestas. |
| Índices | HasIndex, IsUnique, HasFilter cuando aplique | Invariantes se prueban sobre SQL Server real, no solo EF InMemory. |
| Configuración | IEntityTypeConfiguration por entidad; registro explícito o descubrimiento restringido | No aplicar por accidente configuraciones de Identity en negocio o viceversa. |

## 3. Mapeo por módulo

| Módulo | Configuraciones conceptuales | Decisiones críticas |
| --- | --- | --- |
| M01 | PerfilCiudadano, Personal, ReniecSimulado, DesafioAcceso; configuración Identity | Unicidad DNI/correo según política, FK tipo exacto, protección de verificadores, consumo concurrente. |
| M02 | PersonaRegistral, ActaRegistral, ActaPersona, OriginalDigital | PK compuesta en participantes; clave registral única; versión vigente filtrada; quitar FK histórica del acta a expediente tras migración. |
| M03 | Expediente, CupoCiudadano, Asignacion, Observacion, HistorialSolicitud | FK al acta; slots 1..3; asignación activa por etapa; estados SOL/ASG; historial append-only. |
| M04 | Tarifa, OrdenPago, PagoSat, Devolucion, CobroDevolucion | Importe histórico, claves idempotentes, refs únicas, un éxito/cobro por pago o trámite según modelo. |
| M05 | Certificacion, IntentoFirma, Emision | FK a original versionado; QR opaco único; preparado y PDF de prueba emitido versionados; una emisión por expediente. |
| M06 | Notificacion, EnvioCorreo | Deduplicación por evento; fecha próxima e intentos; separar entrega de negocio. |
| M07 | Conocimiento | Versionado y contenido autorizado, sin consulta directa de datos civiles. |
| M08 | AuditoriaLog, Configuracion | Registro durable sin modificaciones por UI; configuración no secreta. |
| Infraestructura | TrabajoPendiente | Dedupe y leasing de procesamiento persistente candidato; no broker obligatorio. |

## 4. Restricciones candidatas a verificar en SQL Server

| Clave / índice lógico | Tabla | Semántica |
| --- | --- | --- |
| UX_Actas_ClaveRegistral | ActasRegistrales | Unicidad de identidad registral normalizada tras PD-06. |
| UX_Original_ActaVersion | OriginalesDigitales | (ActaId, Version). |
| UX_Original_Vigente | OriginalesDigitales | ActaId WHERE Vigente=1. |
| UX_Expediente_Numero | Expedientes | Número visible único. |
| PK_Cupo / CK_Cupo_Slot | CuposCiudadano | (UsuarioId, Slot), Slot BETWEEN 1 AND 3. |
| UX_Cupo_Expediente | CuposCiudadano | ExpedienteId WHERE ExpedienteId IS NOT NULL. |
| UX_Asignacion_Activa | Asignaciones | (ExpedienteId, Etapa) WHERE Activa=1. |
| UX_Orden_Expediente | OrdenesPago | Una orden lógica por expediente (candidato PD-02). |
| UX_Orden_Idempotencia / UX_Orden_Ref | OrdenesPago | Clave y ref únicas. |
| UX_Pago_Idempotencia / UX_Pago_Ref | PagosSat | Clave única, referencia de transacción única cuando no nula. |
| UX_Pago_Exitoso | PagosSat | ExpedienteId WHERE Exitoso=1; coherencia con evidencia y estado. |
| UX_Devolucion_Vigente | Devoluciones | PagoSatId WHERE Vigente=1; cobro no permite crear nuevo derecho. |
| UX_Devolucion_Codigo | Devoluciones | CodigoHash WHERE CodigoHash IS NOT NULL. |
| UX_Cobro_Pago / UX_Cobro_Orden | CobrosDevolucion | Una fila por pago y devolución. |
| UX_Certificacion_Version / UX_Certificacion_Vigente | Certificaciones | (ExpedienteId, Version); ExpedienteId WHERE Vigente=1. |
| UX_Certificacion_QR | Certificaciones | CodigoQr único opaco. |
| UX_Emision_Expediente / UX_Emision_Intento | Emisiones | Una emisión por trámite y un uso por intento válido. |
| UX_Notificacion_Evento / UX_Trabajo_Evento | Notificaciones / TrabajosPendientes | Dedupe por destinatario o propietario y evento. |

Los filtros físicos anteriores son especificaciones, no scripts. Usar CHECK para coherencia de columnas de la misma fila (estado/flags, importe, rangos, versión); reglas entre tablas se validan con FK compuestas donde convenga y transacciones de aplicación. Los índices únicos no sustituyen autorización, guardas ni reconciliación.

## 5. Unidades de trabajo y concurrencia

| Operación | Unidad de trabajo propuesta | Reintentos / fallos |
| --- | --- | --- |
| Confirmar solicitud y reservar cupo | M03 valida identidad y elegibilidad, reclama uno de tres slots atómicamente y crea expediente/orden vía contrato M04. FK slot al expediente y propietario coherente. | Si dos compiten por último cupo, solo una confirma; rollback no deja orden pagable ni slot huérfano. PD-02. |
| Confirmar pago | M04 comprueba orden, importe, moneda, ref e idempotencia; M03 registra SOL-PAGADA y plazo una vez, historial, trabajo pendiente. | Repetición retorna mismo resultado; timeout consulta evidencia antes de reintentar. Pago tardío se concilia sin reactivar automáticamente. |
| Asignar / reasignar | M03 valida disponibilidad/rol vía M01; cambia asignación y solicitud dentro de transacción. | Índice de activa y RV; conflicto se recarga y revalida; cola si no hay personal. |
| Aprobar original / preparar | M02 verifica versión, M05 conserva la versión y hash exactos en preparado. | No mantener transacción SQL durante carga; persistir archivo privado primero y comprobarlo; si cambia original, revalidar. |
| Publicar o autorizar devolución | Ambos caminos serializan sobre la misma fila Expediente (actualización condicional RV o bloqueo transaccional controlado); consultan estados del otro módulo mediante contratos y escriben dentro de la misma unidad de trabajo. | Dos caminos concurrentes no deben confirmar resultados incompatibles. Actualizar historial y liberar slot según PD-02. No asumir que UNIQUE de tablas separadas resuelve exclusión. |
| Cobrar devolución | M04 verifica código, beneficiario, pago y estado; inserta cobro único y consume orden; M03 actualiza trámite. | Una transacción; un solo ganador, segundo intento se deniega y audita. |
| Notificar | Persistir evento o trabajo de entrega junto al cambio de negocio; M06 envía fuera de transacción. | Reintento acotado y dedupe lógico; no prometer envío exactamente una vez si proveedor no lo garantiza. |

### 5.1. Reglas de ejecución EF

- Si módulos comparten el contexto de negocio, el coordinador controla `SaveChanges` y commit; servicios propietarios aplican sus cambios sin commit independiente dentro del mismo caso de uso. No mantener transacción abierta mientras el usuario firma ni durante llamadas de red.
- Cuando dos contextos deban participar en la misma transacción relacional, una cadena común no basta: compartir `DbConnection` y `DbTransaction` con `UseTransaction` donde sea viable. De otro modo diseñar pasos durables e idempotentes con reconciliación, sin afirmar atomicidad entre contextos. Revisar estrategia de ejecución/reintentos del proveedor para ejecutar toda la unidad de trabajo como una operación coherente.
- Para cupos, prediseñar tres filas por usuario o crearlas bajo control de concurrencia; reservar mediante actualización condicional de slot libre y confirmar expediente en la misma transacción. No liberar reserva incierta por reloj sin conciliación M04. Mantener estados y slots consistentes.
- Los errores de unicidad se traducen a conflicto de negocio apropiado después de inspeccionar la restricción; no tratar cualquier DbUpdateException como duplicado. Las lecturas de proyección usan NoTracking cuando no se modifica la entidad; los cambios usan seguimiento del propietario.
- La auditoría de éxito crítico comparte commit con el cambio. Denegaciones y errores se registran aparte después del rollback; no ocultar fallos de auditoría. Evitar logging de parámetros sensibles, especialmente en Azure.
- SQL y Blob Storage no comparten una transacción atómica. Usar refs versionadas, hash, almacenamiento previo verificable, estado recuperable, limpieza de huérfanos controlada y trabajo de reconciliación; no publicar si el archivo falta.

## 6. Plan de transición desde el modelo heredado

Antes de cualquier migración, verificar destinos de ejecución y diseño. La fábrica de negocio puede usar `AUDITORIADB_MIGRATION_CONNECTION` y un destino alternativo de diseño. Preservar las dos migraciones iniciales y snapshots en la revisión conceptual.

| Paso | Actividad | Criterio de salida |
| --- | --- | --- |
| MIG-01 | Inventariar csproj, Program.cs, contextos, opciones, entidades, snapshots y migraciones; comprobar catálogos reales y tablas de historial. | Lista de propiedad y conexiones sin contraseñas. |
| MIG-02 | Respaldar base local y archivos, exportar conteos y detectar claves duplicadas, registros sin referencia y actas por expediente. | Copia restaurable aislada, inventario de anomalías. |
| MIG-03 | Definir clave registral con PD-06 y mapa expediente-acta; decidir cómo tratar expedientes heredados con cero o varias actas. | Casos ambiguos separados para revisión, nunca escoger un acta arbitrariamente. |
| MIG-04 | Diseñar migraciones aditivas: nuevas tablas y FK de expediente a acta inicialmente nullable, rellenar/validar datos y conservar evidencia. | Integridad de conteos, mapeo y datos; sin cambios destructivos automáticos. |
| MIG-05 | Cuando estén resueltas anomalías, hacer FK requerida, retirar dependencia inversa solo con aprobación y proteger índices. Migrar pagos y estados con tabla de equivalencias explícita; desconocidos se revisan. | SQL generado revisado, restore probado, no perder histórico OCR ni financiero. |
| MIG-06 | Configurar misma base para contextos, comprobar historiales distintos y orden de creación; aplicar sobre copia y posteriormente base limpia de demo. | Ambos modelos convergen a un catálogo; sin tablas duplicadas ni migraciones pendientes inesperadas. |
| MIG-07 | Ejecutar pruebas de integración y concurrencia, revisar rollback y evidencias. | CP y ET relevantes superados antes de activar demo. |

No ejecutar `dotnet ef database update`, `EnsureCreated`, borrado de migraciones, drop de tablas, reset de base ni cambios de paquetes durante esta etapa documental. Si se decide base limpia de demostración, separar explícitamente datos ficticios del respaldo anterior; no sobrescribir una base con datos no verificados. Generar scripts revisables en propuesta OpenSpec aprobada.

## 7. Pruebas de aceptación de persistencia

| ID | Escenario | Resultado |
| --- | --- | --- |
| EF-01 | Conexiones de Identity y negocio | Un mismo catálogo SQL por ambiente, ambos modelos operativos. |
| EF-02 | Acta física y varios expedientes | Existe acta sin PDF y sin expediente; solicitudes independientes conservan FK. |
| EF-03 | Duplicidad registral concurrente | Solo una clave única persiste. |
| EF-04 | Dos operaciones por último cupo | Solo una reserva/activación válida; máximo tres. |
| EF-05 | Pago repetido o incierto | Sin nuevo éxito ni plazo reiniciado. |
| EF-06 | Asignación concurrente | Una activa por etapa. |
| EF-07 | Edición con RV antiguo | Conflicto controlado, sin sobrescritura. |
| EF-08 | Firma inválida o archivo no disponible | No emisión publicada. |
| EF-09 | Emisión y devolución concurrentes | No resultados incompatibles. |
| EF-10 | Doble cobro de devolución | Un único registro de cobro. |
| EF-11 | Fallo de notificación después de commit | Emisión/pago válido permanece; reintento durable. |
| EF-12 | Migración sobre copia | FK, conteos, historiales y estados coherentes; restauración verificada. |

Trazabilidad: BD-01 a BD-12, RNF-02/06/07/10, ET-01 a ET-15, CP funcionales correspondientes al documento 19. Los nombres de clases, filtros, contexto y estrategia migratoria son candidatos; no se ejecutaron pruebas ni se inspeccionó el código.
