# MiPartida Digital

**PartidasWeb — Plataforma web de trámites de Registro Civil**

Proyecto de demostración para la Municipalidad Provincial de Huamanga, Ayacucho. Permite consultar la existencia de actas de nacimiento, matrimonio y defunción, solicitar copias certificadas, gestionar pagos virtuales y entregar documentos firmados digitalmente.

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
| Certificación y entrega | Preparación del PDF, revisión, firma digital, validación, descarga autorizada y verificación pública mediante QR. |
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

- La búsqueda es gratuita. Si un acta no está indexada, no se podrá solicitar ni pagar por ella; la ausencia de coincidencias no demuestra que el acta física no exista.
- Solo un ciudadano registrado y con identidad y correo verificados podrá solicitar partidas, respetando las restricciones de acceso aplicables. Se registrará quién solicita cada documento.
- Cada solicitud corresponde a una partida, una copia certificada y un pago independiente.
- Máximo tres solicitudes activas en total por ciudadano, independientemente del tipo de partida. El control se realizará en el servidor.
- Tarifa nacional única inicial: **S/ 13.40**, configurable y conservada como importe histórico de cada operación. No existe selección de tarifa internacional en esta versión.
- El ciudadano confirmará los datos antes de pagar. Solo un pago confirmado por el proveedor simulado habilitará la atención.
- Plazo máximo de atención: dos días calendario desde la confirmación del pago (interpretación operativa propuesta: 48 horas consecutivas). La entrega puede realizarse el mismo día.
- Las partidas digitalizadas, verificadas y aptas para emisión pasarán directamente a la bandeja de firma. Las demás se asignarán automáticamente a un trabajador.
- El escenario inicial supone un 75 % de partidas digitalizadas; no representa una medición real del archivo municipal. Se mantendrá la capacidad de digitalizar y corregir documentos.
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
    O --> P[Firmar PDF de prueba con DNIe]
    P --> Q[Validar firma e integridad]
    Q --> R[Notificar y habilitar descarga]
```

## Arquitectura y tecnologías objetivo

| Componente | Selección |
| --- | --- |
| Arquitectura | Monolito modular con ASP.NET Core MVC, en un único proyecto web; módulos delimitados por negocio y contratos internos. |
| Framework | .NET 9 y C# (decisión del proyecto para la demostración). |
| Persistencia | Entity Framework Core 9 y SQL Server local; Azure SQL Database para demostración. |
| Administración de BD | SQL Server Management Studio (SSMS). |
| Identidad | ASP.NET Core Identity. |
| Presentación | Razor Views, Bootstrap 5, HTML, CSS y JavaScript. |
| Diseño visual | Minimalista, morado como color principal, modo claro y oscuro, diseño adaptable. |
| Documentos | Almacenamiento privado local y Azure Blob Storage mediante adaptador. |
| Firma | DNI electrónico, lector y software compatible; integración institucional futura si se requiere. |
| Correo | Servicio abstraído por interfaz; proveedor local de pruebas y proveedor autorizado para demostración, por seleccionar. |
| IA | Microsoft Foundry; modelo y disponibilidad pendientes de comprobar. Respuestas predefinidas como respaldo. |
| Nube | Azure App Service, Azure SQL y Blob Storage, sujetos a disponibilidad y crédito estudiantil. |
| Desarrollo | Visual Studio, Visual Studio Code, Git, GitHub y OpenSpec (SDD). |

.NET 9 se conserva por decisión del proyecto. Al haber finalizado su soporte, deberá reevaluarse antes de cualquier uso institucional en producción. Redis y OCR no son dependencias obligatorias de la nueva versión.

### Límites modulares

El proyecto `PartidasWeb` conserva la plantilla MVC. Los ocho módulos se organizan por responsabilidad de negocio dentro del mismo proyecto web; MVC Areas, controladores y vistas atienden la presentación. Los módulos exponen contratos y servicios, poseen sus reglas y operaciones de persistencia, y no acceden directamente a los datos internos de otros módulos. Se evita la dependencia circular. No se requieren bibliotecas independientes ni microservicios. La estructura física de carpetas y la estrategia de DbContext se detallarán en arquitectura tras revisar el código existente.

## Estado del código heredado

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

No utilizar datos registrales reales, credenciales institucionales ni dinero real. No almacenar contraseñas, PIN del DNIe, claves privadas ni tokens de recuperación en logs o en el repositorio. Los archivos registrales serán privados y cada descarga exigirá autorización. Los documentos de prueba deberán identificarse como tales.

La demostración se planifica para un día en Azure for Students. La disponibilidad de servicios, cuotas, costes y proveedor de correo debe comprobarse antes del despliegue. Los recursos que generen consumo se retirarán al finalizar, previa conservación de los resultados necesarios.

## Fuera del alcance actual

- Tarifas internacionales.
- Integraciones reales con SAT, RENIEC o la base de datos municipal.
- Integración entre municipalidades o a nivel departamental.
- OCR obligatorio, digitalización masiva y firma por lotes.
- Microservicios y servicios distribuidos innecesarios.
- Emisión de documentos oficiales o devoluciones monetarias reales.

## Próximos pasos

1. Reconciliar los documentos de `analisis-de-sistema/` y definir reglas, estados y permisos.
2. Actualizar `arquitectura/` y el modelo de datos independiente de actas y solicitudes.
3. Revisar código, migraciones, pruebas y especificaciones existentes de OpenSpec.
4. Implementar cambios incrementales, empezando por identidad y correo.
5. Validar los flujos completos y desplegar la demostración.

Quedan pendientes de aprobación los detalles del algoritmo de asignación, expiración de pagos, autorización de devoluciones, plazos de tokens, modelo de datos y proveedor de correo e IA. Los requisitos detallados se establecerán en los documentos correspondientes.
