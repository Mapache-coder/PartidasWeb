# Estilo arquitectónico — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** reglas de diseño objetivo. La arquitectura de monolito modular con MVC en un proyecto web está aprobada. Las carpetas, interfaces, límites de compilación, persistencia y mecanismos técnicos concretos son candidatos sujetos a PD-10. No ejecutar refactorización ni crear clases desde este documento sin propuesta OpenSpec.

## 1. Estilo y patrón

El monolito modular define una única unidad de despliegue de aplicación, dividida en módulos con responsabilidad de negocio, propiedad de datos y contratos explícitos. ASP.NET Core MVC separa control de peticiones, presentación Razor y modelos de interacción. Los servicios de aplicación ejecutan casos de uso y reglas de negocio fuera de los controladores. Las Areas, si se adoptan, organizan rutas y vistas por perfil; no son módulos de dominio ni mecanismos de seguridad por sí mismas.

La base de datos y los archivos pueden compartirse físicamente sin que sus datos sean de libre acceso entre módulos. Se mantiene `PartidasWeb.Tests` separado del proyecto publicable. No se exige una Clean Architecture estricta ni proyectos separados por capa o módulo.

## 2. Catálogo canónico de módulos y equivalencias

| ID | Módulo | Propiedad de datos | RF propios |
| --- | --- | --- | --- |
| M01 | Identidad y acceso | Usuarios, roles, sesión y verificación. | RF-01, RF-11, RF-12, RF-18, RF-19 |
| M02 | Registro civil | Personas registrales, actas, índice y originales versionados. | RF-02, RF-16 (diferido), RF-17, RF-20 |
| M03 | Gestión de trámites | Solicitudes, cupos, asignaciones, observaciones, plazos. | RF-03, RF-05, RF-14, RF-21, RF-22, RF-23, RF-33 |
| M04 | Gestión financiera | Tarifa, órdenes, pagos, comprobantes y devoluciones. | RF-04, RF-24, RF-25, RF-26, RF-32 |
| M05 | Certificación y entrega | Preparados, firmas, emisión, QR y descargas. | RF-06, RF-07, RF-27, RF-31 |
| M06 | Comunicaciones | Avisos, plantillas, estados de envío. | RF-15, RF-34 |
| M07 | Asistencia inteligente | Base de conocimiento y configuración IA. | RF-28 |
| M08 | Administración y control | Auditoría, reportes y configuración transversal. | RF-08, RF-09, RF-10 (diferido), RF-13, RF-29 |
| Transversal | Presentación MVC | Preferencia visual y componentes compartidos. | RF-30 |

Fuente canónica: `../analisis-de-sistema/14-modulos-funcionales.md`. Las siguientes equivalencias conservan el significado de los nueve identificadores anteriores sin reinterpretarlos como nuevos módulos.

| ID V1 | Nombre anterior | Destino V2 |
| --- | --- | --- |
| MOD-01 | Identidad y acceso | M01 |
| MOD-02 | Catálogo y búsqueda | M02 |
| MOD-03 | Expedientes | M03 |
| MOD-04 | Pagos | M04 |
| MOD-05 | Validación y OCR | M02 y M03; OCR diferido |
| MOD-06 | Firma y entrega | M05 |
| MOD-07 | Auditoría | M08 e infraestructura de recuperación |
| MOD-08 | Integraciones | Adaptadores propietarios de cada módulo |
| MOD-09 | Documentos | M02, M05 y adaptador de almacenamiento |

M06 y M07 son capacidades nuevas del catálogo. M08 no es equivalente a MOD-08 histórico. Utilizar M01–M08 en las vistas C4 y especificaciones nuevas.

## 3. Organización física candidata

```text
PartidasWeb.sln
PartidasWeb/
  Areas/
    Ciudadano/
    Trabajador/
    Firmante/
    Sat/
    Administrador/
  Controllers/                     # Acceso y portal publico segun rutas
  Views/                           # Razor publico y compartido
  Modules/
    Identity/
    Registry/
    Requests/
    Payments/
    Certification/
    Notifications/
    Assistant/
    Administration/
  Shared/                          # Contratos transversales minimos
  Infrastructure/                  # Adaptadores y servicios tecnicos
  Data/                            # Composicion de persistencia si aplica
  wwwroot/                         # Recursos publicos, nunca PDFs privados
  Program.cs                       # Punto de composicion
PartidasWeb.Tests/
analisis-de-sistema/
arquitectura/
openspec/
README.md
```

Es una estructura objetivo, no un inventario del repositorio. Reutilizar carpetas, nombres y clases útiles existentes. `Data/` puede contener configuración común, sin convertirse en API libre de entidades de todos los módulos. Cada módulo decide organización interna en función de su tamaño. Ejemplo candidato:

```text
Modules/Requests/
  Contracts/      # DTO, comandos, resultados e interfaces publicas
  Application/    # Casos de uso, coordinacion y servicios
  Domain/         # Entidades y reglas de tramite
  Persistence/    # Consultas y configuracion propias si procede
```

No crear carpetas vacías ni interfaces para cada clase por obligación. La composición registra las implementaciones por DI. Se prefieren contratos estables donde exista una frontera real y modelos de vista independientes del modelo EF.

## 4. Dependencias permitidas y prohibidas

### 4.1. Colaboraciones funcionales

| Consumidor | Proveedor | Contrato candidato / intercambio | Restricción |
| --- | --- | --- | --- |
| MVC y M03 | M01 | `IAccessPolicy`, contexto del usuario | Rol, recurso y estado comprobados en servidor. |
| M03 | M02 | `IRegistryQuery`, elegibilidad y versión | No modificar tablas de actas. |
| M03 | M04 | `IPaymentService`, `IPaymentStatusQuery`, `IRefundService` | M04 valida importes y resultados; M03 actualiza solicitud. |
| M03 | M05 | `ICertificationService`, `IIssuanceQuery` | Preparación y emisión con datos mínimos y versión original. |
| M05 | M02 | `IOriginalDocumentService` | Lectura de versión autorizada; no actualizar el original. |
| M01 y módulos de negocio | M06 | `IEmailService`, `INotificationService` | Peticiones mínimas, sin credenciales en logs. |
| M07 | M04 | `ITariffQuery` | Solo lectura; sin acceso financiero de escritura. |
| M07 (opcional) | M03 | `IRequestStatusQuery` | Solo estado propio con autorización; no necesario para MVP. |
| M08 | M01/M02/M03/M04/M05 | Consultas y comandos administrativos explícitos | No escritura directa ajena; respetar separación de funciones. |
| Todos | Puerto de auditoría | `IAuditWriter` | Contrato mínimo, no depender del servicio de reportes. |

Los nombres son candidatos, no interfaces existentes. Los módulos M01, M04, M05, M06 y M07 consumen los adaptadores RENIEC, SAT, firma, correo e IA según su responsabilidad. Las colaboraciones son llamadas o resultados de aplicación, no referencias recíprocas entre implementaciones.

```mermaid
flowchart TD
    UI[MVC] --> ID[M01 Identidad]
    UI --> RG[M02 Registro civil]
    UI --> TR[M03 Tramites]
    UI --> FN[M04 Finanzas]
    UI --> CF[M05 Certificacion]
    UI --> AD[M08 Administracion]
    UI --> IA[M07 Asistente]
    TR --> ID
    TR --> RG
    TR --> FN
    TR --> CF
    CF --> RG
    TR --> CO[M06 Comunicaciones]
    ID --> CO
    IA --> FN
    AD --> ID
    AD --> RG
    AD --> TR
    AD --> FN
    AD --> CF
```

Se omiten puertos transversales y colaboradores opcionales por legibilidad. El diagrama no afirma que existan clases con esos nombres. Un proveedor puede devolver un resultado al llamador sin depender de su implementación. La coordinación de tareas se realiza por M03 o un orquestador del host que invoque contratos, nunca mediante llamadas recursivas entre módulos. Para evitar ciclos M08 → M03 → M08, separar el puerto de escritura de auditoría de la implementación de administración y consultas, registrado por DI.

### 4.2. Reglas del estilo

| ID | Regla | Motivo | Evidencia esperada |
| --- | --- | --- | --- |
| EST-01 | Exponer solo contratos públicos necesarios. | Acoplamiento controlado. | DTO y revisión de referencias. |
| EST-02 | No acceder directamente a persistencia interna ajena. | Preservar invariantes. | Revisión de SQL, EF y escrituras. |
| EST-03 | Integraciones externas por adaptadores. | Sustituibilidad. | Pruebas de contrato. |
| EST-04 | Operaciones críticas auditadas. | Evidencia. | Correlación y auditoría consistente. |
| EST-05 | Correlacionar y verificar respuestas externas antes de transiciones. | Idempotencia y fiabilidad. | Repeticiones y conciliación. |
| EST-06 | Archivos privados con hash y versión. | Integridad y recuperación. | Validación y restauración. |
| EST-07 | Controladores delgados; lógica en servicios y reglas del propietario. | Testeabilidad. | Pruebas sin dependencia de UI. |
| EST-08 | Evitar ciclos de implementación; composición en host. | Evolución modular. | Grafo de dependencias. |
| EST-09 | Autorización por rol, recurso y estado en servidor. | Evitar acceso directo indebido. | Pruebas de propiedad y asignación. |
| EST-10 | Estados separados, transiciones con guardas atómicas. | Consistencia concurrente. | Pruebas de cupo, pago, emisión y devolución. |
| EST-11 | Trabajo pendiente durable; reintentos idempotentes. | Recuperación tras reinicio. | Fallos inducidos y reinicio. |
| EST-12 | Secretos fuera del repositorio y datos mínimos en DTO/log. | Privacidad. | Inspección de configuración y registros. |
| EST-13 | Cambios incrementales trazables por OpenSpec. | Control de alcance. | Propuesta, tareas, pruebas y revisión. |
| EST-14 | Un proyecto web publicable; sin nuevos servicios distribuidos obligatorios. | Simplicidad operativa. | Build, publicación y prueba de humo. |

EST-01 a EST-06 conservan las reglas V1. EST-07 a EST-14 desarrollan los acuerdos de V2; no constituyen evidencia de implementación.

## 5. Patrones y mecanismos candidatos

| Patrón / mecanismo | Aplicación | Límite |
| --- | --- | --- |
| MVC + Areas | Presentación por perfil y rutas. | No sustituye autorización. |
| Service Layer | Casos de uso y coordinación. | Evitar un servicio global que concentre todos los módulos. |
| Dependency Injection | Composición de servicios y adaptadores. | No usar localizador global de servicios como regla. |
| Adapter / Strategy | Proveedores simulados, correo, IA y archivos. | No imponer microservicios ni llamadas HTTP internas. |
| DTO y resultados explícitos | Fronteras internas y ViewModels. | No entregar entidades EF rastreadas ni secretos. |
| Máquina de estados | Solicitud, pago, original, certificación, asignación y devolución. | Usar estados de 16; no inventar una sola enumeración global. |
| Transacciones e idempotencia | Cupos, pago, asignación y devolución. | No depender de locks en memoria como única garantía. |
| Cola lógica persistente / outbox candidata | Avisos, tareas pendientes y conciliación. | Decidir si hace falta tras inventario; no broker obligatorio. |

No exigir MediatR, CQRS, event sourcing, repositorio genérico o Clean Architecture estricta. EF Core puede proveer persistencia y unidad de trabajo; un repositorio específico se justifica cuando protege una frontera o consulta relevante. Selección final tras PD-10.

## 6. Consistencia y persistencia

Conservar `IdentityDbContext` y `AuditoriaDbContext` y sus historiales sobre una sola BD física por entorno. Ambos leen `ConnectionStrings:DefaultConnection` en ejecución. Los límites de módulo se aplican por propiedad de datos y contrato. El proveedor interno `SIMULADO` queda en M05. La forma física y la transición siguen pendientes PD-10.

La base física puede ser una sola SQL Server/Azure SQL. La propiedad lógica es independiente del número de `DbContext`. Un contexto común puede ser viable al inicio si se controla el acceso por módulo; múltiples contextos son alternativa para reforzar límites, con mayor coste de migraciones y coordinación. No se decide aún la topología ni se renombran los contextos heredados.

| Invariante | Mecanismo candidato | Verificación |
| --- | --- | --- |
| Máximo tres solicitudes activas | Transacción con bloqueo o aislamiento apropiado por ciudadano y revalidación de cupo; política de reservas PD-02. | Dos operaciones concurrentes por el último cupo: una sola prospera. |
| Pago confirmado único | Referencia única, guarda de transición, importe histórico y conciliación. | Confirmación duplicada conserva resultado. |
| Una asignación activa por etapa | Restricción/guarda SQL y selección atómica; algoritmo PD-01. | Reintento no genera segunda asignación. |
| Catálogo único e independiente | Clave registral por definir y restricción de unicidad, sin FK obligatoria del acta hacia solicitud. | Dos solicitudes históricas pueden referir la misma acta. |
| Emisión y devolución incompatibles | Coordinación transaccional o estado persistente con reconciliación, bloqueando carreras entre propietarios. | Nunca emitir y devolver indebidamente por operaciones simultáneas. |
| Uso único de devolución | Actualización condicional en transacción y verificación de identidad. | Dos cajas concurrentes: máximo un éxito. |
| Archivos íntegros | Guardado privado, verificación de hash y publicación solo tras confirmar metadatos y firma. | Fallos parciales no publican PDF inválido. |

SQL y Blob/archivos no comparten una transacción física; usar pasos durables, verificación y conciliación. No mantener transacciones SQL abiertas durante correo, IA, acceso a archivos o llamadas lentas. Para operación crítica, estado y evidencia deben quedar coherentes mediante transacción local o mecanismo persistente equivalente; no asumir transacciones distribuidas. Un proceso reiniciado debe poder retomar trabajos pendientes. El plazo es 48 horas desde el pago confirmado. El cupo de devolución se mantiene hasta completar el cobro simulado.

## 7. Controles de arquitectura antes de implementar

| Control | Comprobación prevista |
| --- | --- |
| Inventario del proyecto | Identificar controladores, servicios, entidades, dependencias, configuraciones, contextos y migraciones reales. |
| Mapa de propiedad | Asignar cada operación y entidad a M01–M08; identificar cruces heredados sin mover código todavía. |
| Referencias internas | Comprobar namespaces y dependencias de implementación; evitar ciclos, no confiar solo en carpetas. |
| Límites de datos | Revisar accesos de EF, SQL y adaptadores; probar escrituras por propietario. |
| Autorización | Probar rutas, recursos y estados; negar por defecto. |
| Consistencia | Pruebas con SQL real de concurrencia, conciliación, reinicio y fallos de almacenamiento. |
| Despliegue | Compilar y publicar un único proyecto web; verificar ambiente, secretos y runtime. |
| SDD | Reconciliar documentos, OpenSpec y validador; no borrar especificaciones previas ni forzar ramas. |

Referencias: `../analisis-de-sistema/14-modulos-funcionales.md`, `16-estados-y-transiciones.md`, `18-matriz-de-permisos.md`, `19-datos-de-prueba.md`, `20-matriz-de-trazabilidad.md` y `21-validacion-del-analisis.md`. Los documentos de arquitectura V1 que todavía mencionan MOD, ARQ, OCR, Redis y PDF/A obligatorio se actualizarán en los bloques siguientes. Este documento no demuestra cumplimiento de EST ni sustituye revisión de código.
