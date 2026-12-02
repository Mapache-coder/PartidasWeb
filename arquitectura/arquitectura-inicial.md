# Arquitectura inicial — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** arquitectura objetivo de la demostración académica. No describe una implementación verificada ni autoriza cambios ejecutables. Sustituye la vista conceptual V1 de MuniHuamanga; conserva referencias históricas ARQ e INT.

## 1. Propósito y alcance

MiPartida Digital permite consultar la existencia de actas de nacimiento, matrimonio y defunción, solicitar una copia por trámite, confirmar el pago simulado y entregar un PDF privado de prueba con aprobación simulada e integridad comprobada. Se diseña para una sola municipalidad y una demostración con datos ficticios. El catálogo registral es independiente de las cuentas y solicitudes. La indexación, digitalización, verificación y aptitud para emitir son conceptos distintos.

La arquitectura aprobada es **monolito modular con ASP.NET Core MVC en un único proyecto web** `PartidasWeb`. Existe un único artefacto web desplegable; `PartidasWeb.Tests` es un proyecto de pruebas separado, no un servicio. La persistencia y proveedores pueden operar fuera del proceso. No se crearán proyectos independientes por módulo como requisito del diseño.

Fuentes de diseño: `../analisis-de-sistema/06-drivers-arquitectonicos.md`, `13-reglas-de-negocio.md`, `14-modulos-funcionales.md`, `15-procesos-de-negocio.md`, `16-estados-y-transiciones.md`, `18-matriz-de-permisos.md` y `21-validacion-del-analisis.md` (todos en `../analisis-de-sistema/`), además de `../README.md`. El catálogo M01–M08 de 14 es la referencia canónica.

## 2. Contexto y límites

| Elemento | Referencia | Responsabilidad | Frontera |
| --- | --- | --- | --- |
| MiPartida Digital | PartidasWeb | Gestionar identidad, registro civil, trámites, finanzas, certificación, avisos, asistencia y control. | Sistema bajo diseño. |
| Visitante / verificador público | ACT-09 / ACT-08 | Buscar existencia y verificar código QR con información mínima. | Humano externo. |
| Ciudadano | ACT-01 | Registrarse, solicitar actas propias o de terceros permitidos, pagar, seguir y descargar. | Humano externo. |
| Trabajador municipal | ACT-02 | Atender asignaciones, digitalizar, verificar, observar y proponer resolución excepcional. | Humano externo. |
| Firmante autorizado | ACT-03 | Revisar, observar o aprobar una emisión simulada asignada. | Humano externo. |
| Administrador | ACT-04 | Gestionar cuentas y supervisar; autorizar devolución con permiso explícito; facultad tarifaria pendiente. | Humano externo. |
| Cajero SAT simulado | ACT-10 | Verificar beneficiario y registrar devolución única, sin dinero real. | Humano externo. |
| SAT y RENIEC simulados | ACT-05 / ACT-06 | Confirmación financiera y verificación de identidad mediante adaptadores locales. | Fronteras lógicas simuladas dentro del host; no servicios reales. |
| Herramienta de firma futura | ACT-07 | Integración oficial fuera del flujo obligatorio. | Requiere autorización y especificación posterior. |
| Correo | ACT-11 | Entregar mensajes transaccionales. | Proveedor por seleccionar, PD-05/08. |
| IA | ACT-12 | Responder orientación limitada, con alternativa local. | Microsoft Foundry candidato, PD-08. |

```mermaid
flowchart LR
    V[Visitante y verificador] --> WEB[MiPartida Digital]
    C[Ciudadano] --> WEB
    T[Trabajador] --> WEB
    F[Firmante] -->|Revisa y aprueba| WEB
    A[Administrador] --> WEB
    S[Cajero SAT] --> WEB


    WEB --> MAIL[Proveedor de correo]
    WEB --> AI[Proveedor IA opcional]
    WEB -. frontera simulada interna .-> SIM[Adaptadores SAT y RENIEC]
```

Vista conceptual, no sustituye los diagramas C4 que se actualizarán en el bloque 02. Los simuladores pertenecen al sistema desplegado y no representan conexiones a instituciones reales.

## 3. Módulos de negocio

| ID | Módulo | Responsabilidad y datos propios | Colaboración principal |
| --- | --- | --- | --- |
| M01 | Identidad y acceso | Cuentas, verificación, roles, sesiones y autorización. | M06, adaptador RENIEC. |
| M02 | Registro civil | Índice, personas registrales, actas, versiones originales, aptitud. | Almacenamiento privado. |
| M03 | Gestión de trámites | Solicitudes, cupos, asignaciones, observaciones, historial y plazos. | M01, M02, M04, M05, M06. |
| M04 | Gestión financiera | Tarifa, órdenes, pagos, conciliación y devoluciones. | Adaptador SAT. |
| M05 | Certificación y entrega | Preparados, firmas, emisiones, QR y descargas. | M02, almacenamiento y validación de firma. |
| M06 | Comunicaciones | Avisos, correo, estado de envíos. | Proveedor de correo. |
| M07 | Asistencia inteligente | Contenido informativo y configuración de IA. | M04 mediante consulta limitada, proveedor IA. |
| M08 | Administración y control | Auditoría, reportes y configuración transversal. | Contratos administrativos y consultas de otros módulos. |

Presentación MVC, persistencia, auditoría mediante puerto mínimo, almacenamiento y adaptadores son capacidades transversales; no constituyen módulos adicionales. Cada módulo posee sus cambios de estado y no escribe directamente las tablas de otro.

### 3.1. Equivalencia histórica ARQ (no utilizar como nuevo catálogo de módulos)

| ID V1 | Nombre anterior | Destino V2 | Tratamiento |
| --- | --- | --- | --- |
| ARQ-01 | Acceso ciudadano | M01 | Conservado y ampliado. |
| ARQ-02 | Búsqueda y expedientes | M02, M03 | Separado: catálogo independiente del trámite. |
| ARQ-03 | Pagos | M04 | Incluye devoluciones. |
| ARQ-04 | Validación y OCR | M02, M03 | Revisión y digitalización manual; OCR diferido. |
| ARQ-05 | Firma y entrega | M05 | Aprobación simulada e integridad del PDF. |
| ARQ-06 | Auditoría y soporte | M08, infraestructura | Auditoría y recuperación separadas de lógica de negocio. |
| ARQ-07 | Integraciones externas | Adaptadores de cada módulo | Transversal, no módulo autónomo. |
| ARQ-08 | Almacenamiento documental | Infraestructura, M02 y M05 | Medio común; metadatos con propietario. |

## 4. Vista lógica de la solución

```mermaid
flowchart TB
    Browser[Navegador] --> MVC
    subgraph Host[PartidasWeb - unico proyecto web]
        MVC[ASP.NET Core MVC - Areas y Razor]
        MVC --> APP[Contratos y casos de uso]
        APP --> MOD[Ocho modulos M01 a M08]
        MOD --> PORT[Puertos de persistencia e integracion]
        INF[Adaptadores e infraestructura] -. implementa .-> PORT
        BOOT[Program.cs - composicion DI] -. configura .-> MVC
        BOOT -. configura .-> INF
    end
    INF --> DB[(SQL Server o Azure SQL)]
    INF --> FS[Archivos privados o Blob Storage]
    INF --> EXT[Correo e IA]
```

Las flechas representan colaboración conceptual. El host configura dependencias; no se impone un patrón de repositorio genérico sobre EF Core. La ubicación de los contratos, los `DbContext`, el esquema SQL y las migraciones se decidirán tras PD-10.

## 5. Integraciones y límites

| ID | Interfaz / servicio | Origen | Objetivo | Estado y control |
| --- | --- | --- | --- | --- |
| INT-01 | SAT | M04 | Orden, confirmación, conciliación y devolución simuladas. | Vigente simulado; RF-04, RF-24 a RF-26. |
| INT-02 | RENIEC | M01 | Validar DNI y fecha de emisión ficticios. | Vigente simulado; RF-01. |
| INT-03 | Aprobación simulada | M05 / firmante asignado | Revisar, observar o aprobar con «Firmar documento». | Servidor verifica guardas, registra evidencia y publica PDF privado marcado con QR y hash final. RF-06. |
| INT-04 | Azure Functions OCR | M02 | Reconocimiento automático. | Histórico diferido; RF-16, no dependencia obligatoria. |
| INT-05 | Correo | M06 | Confirmación, segundo paso, recuperación y avisos. | Proveedor candidato PD-05/08; RF-34. |
| INT-06 | IA | M07 | Orientación a partir de conocimiento permitido. | Proveedor candidato PD-08; RF-28, fallback. |
| INT-07 | Almacenamiento | M02 / M05 | Guardar originales, preparados y emitidos de forma privada. | Adaptador local/Azure candidato; RN-32 a RN-35, SEG-16. |

Los INT son identificadores de esta vista, no sustituyen los EXT o ALM existentes. Se reconciliarán en los respectivos documentos de integración y almacenamiento. Ningún adaptador otorga permisos ni modifica directamente estados de negocio ajenos.

## 6. Escenarios de ejecución

| Escenario | Secuencia objetivo | Garantía requerida |
| --- | --- | --- |
| Consulta y solicitud | MVC → M01/M02/M03 → M04 | Búsqueda mínima, elegibilidad y tres cupos como máximo; tarifa inicial S/ 13.40 calculada en servidor. |
| Pago confirmado y acta apta | M04 resultado → M03 coordina → M05 prepara y asignación por M03 | Sin revisión manual redundante del original; sí revisión del firmante. |
| Acta física o no apta | M03 asigna → trabajador opera M02 → M03 reevalúa → M05 | Cola persistente, original versionado y una asignación activa por etapa. |
| Emisión | M05 prepara QR y leyenda → firmante asignado aprueba → M05 almacena y comprueba integridad → M03 libera cupo → M06 avisa | Una publicación durable y privada, sin alterar bytes emitidos. |
| Imposibilidad de emisión | M03 registra motivo → M04 evalúa devolución → caja registra uso único | No devolver pagos fallidos ni coexistir con emisión incompatible; aprobación PD-04. |
| Recuperación de acceso | M01 solicita correo M06 → usuario utiliza token → M01 valida | No revelar cuenta, no omitir segundo paso; parámetros PD-05. |
| Fallo de proveedor | Módulo propietario conserva estado → reintento o conciliación | IA y avisos no bloquean negocio confirmado; pago o firma inciertos nunca habilitan atención o entrega. |

## 7. Entornos objetivo

Las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md) conservan una BD física por entorno, `IdentityDbContext` y `AuditoriaDbContext` con historiales existentes, y .NET 9/EF Core 9 exclusivamente para la demo restringida de un día.

| Componente | Desarrollo local | Demostración en Azure |
| --- | --- | --- |
| Aplicación | ASP.NET Core MVC .NET 9 | App Service, runtime o publicación compatible por verificar. |
| Persistencia | SQL Server / EF Core 9, SSMS | Azure SQL Database. |
| Archivos | Directorio privado fuera de wwwroot | Contenedor privado Blob Storage. |
| Identidad | Identity, RENIEC simulado | Mismo contrato, sin identidad real institucional. |
| Finanzas | SAT simulado persistente | Mismo simulador, sin dinero real. |
| Firma | Proveedor interno SIMULADO | Mismo flujo privado dentro de la aplicación demo. |
| Correo e IA | Adaptadores de prueba | Proveedores autorizados si disponibles, fallback de IA. |
| Secretos | Configuración segura fuera del repositorio | Configuración segura de Azure; identidad administrada si viable. |

.NET 9 se conserva por decisión del proyecto, con riesgo de ciclo de soporte ya registrado. Verificar runtime y dependencias antes de publicar; no se cambia el framework automáticamente. Crédito estudiantil declarado no garantiza disponibilidad o coste. No se requieren Redis, OCR, Azure Functions, broker ni microservicios. El bloque de despliegue verificará compatibilidad, presupuesto y retiro de recursos.

## 8. Estado y próximos pasos

La auditoría estática de `812f93e` confirmó ambos contextos, su clave común `ConnectionStrings:DefaultConnection`, la dependencia del acta respecto del expediente y el cliente OCR sin flujo integrado. Siguen abiertas las brechas de autorización y validez pública. El destino efectivo y el plan de migración quedan pendientes.
