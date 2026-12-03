# MiPartida Digital

**PartidasWeb — Plataforma web de trámites de Registro Civil**

Proyecto de demostración para la Municipalidad Provincial de Huamanga, Ayacucho. Permite consultar la existencia de actas de nacimiento, matrimonio y defunción, solicitar copias certificadas, gestionar pagos simulados y entregar copias de prueba mediante aprobación simulada.

> Estado: redefinición funcional y arquitectónica en la rama `desarrollo-v2`. Las características descritas como alcance objetivo no implican que estén implementadas o verificadas. La demostración utilizará exclusivamente datos ficticios y operaciones financieras simuladas; no emitirá partidas oficiales.

## Objetivos

- Simplificar la solicitud de partidas sin exigir al ciudadano redactar una solicitud.
- Reducir el tiempo de atención mediante la reutilización de documentos digitalizados y la asignación automática de trámites.
- Garantizar la trazabilidad, el control de acceso y la integridad de los documentos.
- Demostrar el flujo completo en Azure, con firma digital de documentos de prueba mediante DNI electrónico y lector compatible.

## Alcance funcional de la nueva versión

| Módulo | Funciones previstas |
| --- | --- |
| Identidad y acceso | Registro ciudadano, verificación de DNI simulada, confirmación de correo, inicio de sesión, segundo paso por correo y recuperación de contraseña. |
| Registro civil | Consulta de existencia de actas, índice registral, búsqueda interna, digitalización, carga y verificación documental. |
| Gestión de trámites | Solicitudes directas, confirmación previa al pago, asignación automática, seguimiento, observaciones y atención de excepciones. |
| Pagos y devoluciones | Tarifa única, pasarela SAT simulada, comprobantes y órdenes de devolución de un solo uso mediante código de barras. |
| Certificación y entrega | Preparación del PDF, revisión, aprobación simulada, integridad, descarga autorizada y consulta pública mínima mediante QR. |
| Comunicaciones | Avisos de estado y correo electrónico para autenticación y recuperación. |
| Asistencia inteligente | Chatbot orientativo basado en información del sistema, mediante Microsoft Foundry si está disponible. |
| Administración y control | Usuarios institucionales, roles, disponibilidad, tarifas, auditoría e indicadores de atención. |

## Actores

| Actor | Responsabilidad |
| --- | --- |
| Visitante | Consultar la existencia de partidas y verificar documentos emitidos sin acceder a información personal innecesaria. |
| Ciudadano | Registrarse, solicitar partidas propias o de terceros permitidas, pagar, consultar y descargar sus documentos. |
| Trabajador municipal | Atender trámites asignados, localizar, digitalizar, verificar y preparar documentos. |
| Firmante autorizado | Revisar, firmar digitalmente o devolver documentos para corrección. |
| Cajero SAT simulado | Verificar órdenes de devolución y registrar su uso único sin movimiento de dinero real. |
| Administrador | Gestionar cuentas institucionales, permisos, configuración, supervisión y auditoría. |

## Reglas principales del negocio

Las [decisiones aprobadas](preparacion-openspec/04-decisiones-aprobadas.md) rigen la demo. La reserva dura 15 minutos. El cupo se libera al publicar, cerrar sin pago tras conciliar o completar la devolución. Un pago incierto requiere conciliación. La asignación selecciona personal disponible con menor carga activa y desempata por mayor tiempo sin asignación. La cola prioriza el vencimiento.

- La búsqueda es gratuita. Si un acta no está indexada, no se podrá solicitar ni pagar por ella; la ausencia de coincidencias no demuestra que el acta física no exista.
- Solo un ciudadano registrado y con identidad y correo verificados podrá solicitar partidas, respetando las restricciones de acceso aplicables. Se registrará quién solicita cada documento.
- Cada solicitud corresponde a una partida, una copia certificada y un pago independiente.
- Máximo tres solicitudes activas en total por ciudadano, independientemente del tipo de partida. El control se realizará en el servidor.
- Tarifa nacional única inicial: **S/ 13.40**, conservada como importe histórico de cada operación. La autoridad de cambio de tarifa sigue pendiente. La tarifa internacional está fuera del alcance.
- El ciudadano confirmará los datos antes de pagar. Solo un pago confirmado por el proveedor simulado habilitará la atención.
- Plazo máximo de atención: 48 horas consecutivas desde la confirmación del pago, con alertas a las 24 y 36 horas. La entrega puede realizarse el mismo día.
- Las partidas digitalizadas, verificadas y aptas para emisión pasarán directamente a la bandeja de firma. Las demás se asignarán automáticamente a un trabajador.
- La demostración usa las 134 actas ficticias y los 100 PDF privados existentes, cerca del 75 % digitalizado. El perfil separado de 1.000 actas queda reservado para capacidad y rendimiento. Consulta la [distribución y cobertura de prueba](analisis-de-sistema/19-datos-de-prueba.md#2-perfiles-de-datos-de-prueba).
- Los casos pagados sin solución podrán generar una devolución autorizada en caja SAT simulada. El código de barras no autoriza por sí solo el cobro y solo podrá utilizarse una vez.
- Solo se habilitará la descarga de documentos cuya firma e integridad hayan sido verificadas. El chatbot no puede aprobar, rechazar, pagar ni firmar trámites.

## Flujo general

```mermaid
flowchart TD
    A[Buscar acta] --> B{Acta indexada?}
    B -->|No| C[Informar y orientar a Registro Civil]
    B -->|Sí| D[Autenticar y validar cupo]
    D --> E[Confirmar datos y tarifa]
    E --> F[Pago SAT simulado]
    F --> G{Pago confirmado?}
    G -->|No| H[Gestionar pago pendiente o fallido]
    G -->|Sí| I{Documento verificado y apto?}
    I -->|Sí| J[Preparar PDF]
    I -->|No| K[Asignar trabajador automáticamente]
    K --> L[Localizar, digitalizar y verificar]
    L --> M{Emisión posible?}
    M -->|No| N[Gestionar excepción y eventual devolución]
    M -->|Sí| J
    J --> O[Asignar firmante y revisar]
    O --> P[Aprobar emisión simulada con Firmar documento]
    P --> Q[Validar firma e integridad]
    Q --> R[Notificar y habilitar descarga]
```

## Arquitectura y tecnologías objetivo

`IdentityDbContext` y `AuditoriaDbContext` comparten `ConnectionStrings:DefaultConnection` en ejecución y conservan sus historiales de migración. Una base física por entorno y archivos privados. .NET 9 y EF Core 9 se conservan exclusivamente para una demostración restringida de un día.

| Componente | Selección |
| --- | --- |
| Arquitectura | Monolito modular con ASP.NET Core MVC, en un único proyecto web; módulos delimitados por negocio y contratos internos. |
| Framework | .NET 9 y C# (decisión del proyecto para la demostración). |
| Persistencia | Entity Framework Core 9 y SQL Server local; Azure SQL Database para demostración. |
| Administración de BD | SQL Server Management Studio (SSMS). |
| Identidad | ASP.NET Core Identity. |
| Presentación | Razor Views, Bootstrap 5, HTML, CSS y JavaScript. |
| Diseño visual previsto | Claro verde petróleo y blanco, oscuro morado y diseño adaptable. |
| Documentos | Almacenamiento privado local. Azure Blob Storage privado es el objetivo de despliegue. |
| Firma | Aprobación simulada con QR y SHA-256 del PDF emitido. Integración institucional futura si se requiere. |
| Correo | Servicio abstraído por interfaz; proveedor local de pruebas y proveedor autorizado para demostración, por seleccionar. |
| Asistente previsto | Preguntas frecuentes institucionales. Microsoft Foundry es un candidato para una integración futura. |
| Nube | Azure App Service, Azure SQL y Blob Storage, sujetos a disponibilidad y crédito estudiantil. |
| Desarrollo | Visual Studio, Visual Studio Code, Git, GitHub y OpenSpec (SDD). |

.NET 9 se conserva por decisión del proyecto. Al haber finalizado su soporte, deberá reevaluarse antes de cualquier uso institucional en producción. Redis y OCR no son dependencias obligatorias de la nueva versión.

La demostración funciona con proveedores simulados. La [estrategia de integración municipal](arquitectura/integraciones-externas.md#9-evolución-de-proveedores) y la [política de caché](arquitectura/enfoque-arquitectonico.md#caché-en-el-proceso) se aplican conforme al [roadmap](preparacion-openspec/roadmap-v2.md).

### Límites modulares

El proyecto `PartidasWeb` conserva la plantilla MVC. Los ocho módulos se organizan por responsabilidad de negocio dentro del mismo proyecto web; MVC Areas, controladores y vistas atienden la presentación. Los módulos exponen contratos y servicios, poseen sus reglas y operaciones de persistencia, y no acceden directamente a los datos internos de otros módulos. Se evita la dependencia circular. No se requieren bibliotecas independientes ni microservicios. La estructura física de carpetas y la estrategia de DbContext se detallarán en arquitectura tras revisar el código existente.

## Estado del código heredado

La auditoría estática en `812f93e` confirmó ambos contextos, la dependencia heredada de acta hacia expediente y el uso incorrecto del estado OCR como validez de firma. También detectó permisos de catálogo demasiado amplios. Son brechas de implementación abiertas.

El README anterior declaraba una primera implementación con `AuditoriaDbContext`, `IdentityDbContext`, registro en `/Cuenta/Register`, roles institucionales, CRUD de actas, dashboard, bandeja, OCR, duplicidades y pruebas automatizadas. También documentaba Bootstrap con Bootswatch Flatly, Redis y restricciones de integración externa fuera del entorno local.

Estas características pertenecen al estado anterior y requieren revisión del código y pruebas antes de calificarlas como funcionales o compatibles con el nuevo alcance. La actualización documental no elimina dependencias, modifica migraciones ni cambia configuraciones de ejecución. Las instrucciones anteriores de instalación y migración se conservan en el historial Git y en la rama de respaldo hasta validar las instrucciones correspondientes a la nueva versión.

## Organización del repositorio

```text
PartidasWeb/
├── analisis-de-sistema/   # Requisitos, actores, casos de uso y calidad
├── arquitectura/         # Diseño técnico, datos, integraciones y vistas C4
├── openspec/             # Especificaciones y cambios SDD
├── PartidasWeb/          # Aplicación ASP.NET Core MVC existente
├── PartidasWeb.Tests/    # Pruebas automatizadas
├── scripts/              # Automatización y validación documental
├── PartidasWeb.sln
└── README.md
```

Documentación de referencia: [análisis del sistema](analisis-de-sistema/), [arquitectura](arquitectura/) y [OpenSpec](openspec/). Estos documentos se reconciliarán progresivamente con el nuevo alcance; mientras tanto pueden contener decisiones anteriores.

## Metodología y ramas

El proyecto utiliza Spec-Driven Development (SDD) con OpenSpec. Se actualizarán primero el análisis y la arquitectura, luego se reconciliarán las especificaciones existentes y se implementarán cambios incrementales con criterios de aceptación y pruebas.

- `master`: rama principal, sin modificaciones durante la redefinición.
- `respaldo-version-anterior`: respaldo del trabajo previamente confirmado.
- `desarrollo-v2`: rama de trabajo de la nueva versión.

Cada propuesta deberá respetar las decisiones aprobadas, identificar requisitos afectados y verificar la compilación y las pruebas antes de archivar el cambio. No se deben inventar reglas de negocio ni introducir dependencias sin justificación.

## Seguridad y demostración

El firmante asignado revisa u observa el PDF ficticio. Con «Firmar documento» aprueba una emisión `SIMULADO` privada e idempotente, con leyenda visible, SHA-256 de bytes finales y QR de estado mínimo sin titular ni descarga pública. DNIe, ReFirma y certificado de prueba quedan fuera del flujo obligatorio. Mailpit se usará localmente y la demo Azure requiere correo autorizado. La IA dispone de FAQ de respaldo.

No utilizar datos registrales reales, credenciales institucionales ni dinero real. No almacenar contraseñas, claves privadas ni tokens de recuperación en logs o en el repositorio. Los archivos registrales serán privados y cada descarga exigirá autorización. Los documentos de prueba deberán identificarse como tales.

La demostración se planifica para un día en Azure for Students. La disponibilidad de servicios, cuotas, costes y proveedor de correo debe comprobarse antes del despliegue. Los recursos que generen consumo se retirarán al finalizar, previa conservación de los resultados necesarios.

## Fuera del alcance actual

- Tarifas internacionales.
- Integraciones reales con SAT, RENIEC o la base de datos municipal.
- Integración entre municipalidades o a nivel departamental.
- OCR obligatorio, digitalización masiva y firma por lotes.
- Microservicios y servicios distribuidos innecesarios.
- Emisión de documentos oficiales o devoluciones monetarias reales.

## Próximos pasos

Los primeros diez incrementos están archivados. El siguiente cambio propuesto aborda el catálogo registral. El estado de cada incremento, las mejoras pendientes y las decisiones que requieren ratificación figuran en el [roadmap](preparacion-openspec/roadmap-v2.md) y el [backlog](preparacion-openspec/backlog-pruebas-manuales.md).
