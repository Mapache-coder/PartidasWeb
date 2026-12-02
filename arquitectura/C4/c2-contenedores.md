# C4 - Nivel C2: Contenedores

**Proyecto:** MiPartida Digital / PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** diseño objetivo. Referencias: `c1-contexto.md`, `../arquitectura-inicial.md`, `../enfoque-arquitectonico.md`, `../estilo-arquitectonico.md`, `../../analisis-de-sistema/14-modulos-funcionales.md` y `21-validacion-del-analisis.md` de la carpeta de análisis.

## 1. Alcance y criterio de descomposición

En C4, un contenedor es una aplicación ejecutable o un almacén de datos. No equivale necesariamente a un contenedor Docker, proyecto .NET, recurso de Azure o módulo de negocio. C2 muestra tres contenedores dentro de la frontera lógica del sistema: una aplicación MVC, una base de datos relacional y un almacén documental privado. SQL y archivos pueden alojarse en servicios administrados separados sin transformar el monolito en microservicios.

Razor y Bootstrap se sirven desde el mismo host MVC; no existe una SPA desplegable separada. El navegador es entorno de interacción de las personas; no se inventa una aplicación cliente adicional. Identidad, reportes, simuladores, trabajos persistentes y adaptadores se ejecutan dentro del host. `PartidasWeb.Tests` no es contenedor productivo.

## 2. Catálogo activo

Un contenedor web y una base física por entorno. `IdentityDbContext` y `AuditoriaDbContext` conservan historiales separados dentro de la misma base.

| ID | Contenedor | Responsabilidad | Tecnología objetivo | Referencias |
| --- | --- | --- | --- | --- |
| C4-C2-02 | Aplicación web PartidasWeb | Presentación, ocho módulos de negocio, identidad, autorización, coordinación, simuladores, notificaciones, procesamiento interno y adaptadores. | ASP.NET Core MVC .NET 9, Razor, Bootstrap 5, EF Core 9, Identity | DEC-01, DEC-07, RF-01 a RF-34 (RF-10 y RF-16 diferidos) |
| C4-C2-05 | Base de datos relacional | Cuentas, actas, solicitudes, asignaciones, pagos, devoluciones, metadatos, notificaciones y auditoría. | SQL Server local / Azure SQL Database | DEC-05, DEC-08, DEC-10, RNF-06, RF-13 |
| C4-C2-06 | Almacén documental privado | Bytes de originales, preparados y emitidos con claves internas y versionado lógico. | Directorio privado fuera de wwwroot / Azure Blob Storage privado | DEC-11, RNF-07, SEG-16, RF-06, RF-07, RF-20 |

Los metadatos, hashes, estados y auditoría se guardan en SQL por el propietario correspondiente; no se confunden con bytes del archivo. El nombre de la base, los esquemas y la estrategia concreta de migración quedan pendientes PD-10. Un único almacén SQL físico es la base objetivo, no un cambio ya ejecutado.

## 3. Relaciones de contenedores

| ID | Origen | Destino | Interacción / tecnología | Control |
| --- | --- | --- | --- | --- |
| C4-C2-15 | Personas de C1 | C4-C2-02 | Navegador, HTTPS en Azure; formularios y respuestas HTML/Razor. | Autorización servidor, antifalsificación en cambios de estado, datos mínimos. |
| C4-C2-11 | C4-C2-02 | C4-C2-05 | EF Core/proveedor SQL, conexión protegida y parametrizada. | Propiedad lógica, transacciones, restricciones y auditoría. |
| C4-C2-13 | C4-C2-02 | C4-C2-06 | API de archivos privados local / SDK de Blob por HTTPS. | Sin acceso público, verificar hash, versión y permiso. |
| C4-C2-16 | C4-C2-02 | C4-C1-20 | Adaptador de correo; SMTP o API segura según proveedor. | No registrar secretos ni tokens; reintentos acotados. |
| C4-C2-17 | C4-C2-02 | C4-C1-21 | Adaptador de IA por API HTTPS si se habilita. | Minimización, límites de uso y fallback. |
| C4-C2-18 | C4-C1-04 | C4-C1-08 | Relación histórica futura, fuera del flujo demo. | Aprobación activa dentro de PartidasWeb. |

SAT y RENIEC son simuladores internos. El firmante revisa y aprueba en el portal. Los usuarios acceden a través de la aplicación.

## 4. Diagrama C2

```mermaid
flowchart TB
    U["Visitante, ciudadano, trabajador,<br/>administrador y cajero SAT simulado<br/>Personas de C1"]
    F["Firmante autorizado<br/>Persona"]


    U -->|"HTTPS / navegador"| APP
    F -->|"HTTPS / revisar y aprobar"| APP
    subgraph SYS["MiPartida Digital - frontera del sistema"]
      APP["PartidasWeb<br/>Contenedor de aplicación<br/>ASP.NET Core MVC .NET 9"]
      DB[("Base de datos relacional<br/>SQL Server / Azure SQL")]
      DOC[("Almacén documental privado<br/>Archivos locales / Blob Storage")]
      APP -->|"EF Core / SQL"| DB
      APP -->|"Archivos privados / SDK"| DOC
    end
    APP -->|"SMTP o API segura candidata"| MAIL["Proveedor de correo<br/>Sistema externo"]
    APP -. "HTTPS / orientación opcional" .-> AI["Proveedor de IA<br/>Sistema externo candidato"]
    classDef container fill:#ede9fe,color:#4c1d95,stroke:#7c3aed
    classDef external fill:#f1f5f9,color:#334155,stroke:#64748b
    classDef person fill:#e0f2fe,color:#0c4a6e,stroke:#0369a1
    class APP,DB,DOC container
    class MAIL,AI external
    class U,F person
```

Agrupación de personas solo para legibilidad; C1 detalla cada perfil. C3 amplía exclusivamente C4-C2-02. La vista muestra responsabilidades de ejecución y almacenamiento, no una topología de red ni una lista definitiva de recursos Azure.

## 5. Correspondencia por entorno (no diagrama de despliegue)

| Contenedor | Local | Demostración Azure |
| --- | --- | --- |
| Aplicación | Visual Studio / host ASP.NET Core | Azure App Service, un proyecto web publicado |
| Persistencia | SQL Server gestionado con SSMS | Azure SQL Database |
| Documentos | Directorio privado con permisos | Contenedor Blob privado |
| Correo externo | Proveedor de prueba candidato | SMTP/API autorizada por seleccionar |
| IA externa | Adaptador de prueba o fallback | Microsoft Foundry candidato o fallback |
| Aprobación simulada | Proveedor interno en PartidasWeb | Mismo modo, habilitado en servidor solo en demo |

No se garantiza disponibilidad de runtime, cuota, modelos o coste; se verificará en despliegue. .NET 9 se conserva por decisión del proyecto y riesgo de soporte registrado. No hay cambio automático de framework.

## 6. Equivalencia histórica

| ID V1 | Representación anterior | Destino V2 |
| --- | --- | --- |
| C4-C2-01 | Interfaz web | Integrada en C4-C2-02; presentación en C4-C3-29. |
| C4-C2-02 | Aplicación de trámites | Conservado y ampliado a todo el host MVC. |
| C4-C2-03 | Identidad y roles | Componente M01 dentro de C4-C2-02. |
| C4-C2-04 | Reportes y OCR | Reportes M08; OCR diferido M02. |
| C4-C2-05 | Persistencia transaccional | Conservado como almacén SQL. |
| C4-C2-06 | Auditoría y documentos | Reformulado como almacén de bytes; auditoría en SQL/M08. |
| C4-C2-07 | Caché Redis | No obligatorio; histórico, sin nodo activo. |
| C4-C2-08 | Adaptadores externos | Componentes internos en C3. |
| C4-C2-09 / 10 | Interfaz a aplicación / identidad | Colaboraciones internas MVC y M01 en C3. |
| C4-C2-11 | Aplicación a persistencia | Conservada. |
| C4-C2-12 | Aplicación a reportes/OCR | Reportes internos; OCR diferido. |
| C4-C2-13 | Aplicación a auditoría/documentos | Conservada para bytes; auditoría usa C4-C2-11. |
| C4-C2-14 | Aplicación a adaptadores | Interna en C3; proveedores reales externos se muestran por separado. |

## 7. Consistencia y seguridad en los límites

- SQL concentra invariantes de concurrencia: tres solicitudes activas, confirmación única de pago, una asignación activa por etapa y devolución de uso único. Reserva de 15 minutos, plazo de 48 h desde pago confirmado y liberación solo al emitir, cerrar sin pago conciliado o completar devolución.
- No asumir atomicidad entre SQL y archivos. Guardar, verificar y conciliar antes de publicar; si el archivo falta, no habilitar descarga. No mantener transacciones SQL abiertas durante guardado de archivos, correo o IA.
- Los trabajos pendientes de asignación, conciliación y notificación deben ser durables; el mecanismo concreto es candidato, no un cuarto contenedor ni un broker obligatorio.
- Autorización por rol, propiedad, asignación y estado. Los enlaces QR no apuntan a Blob ni contienen datos personales innecesarios.
- Respaldar SQL y bytes de manera coherente y probar recuperación antes de aceptar pagos o devoluciones tras restauración. RPO/RTO siguen como metas propuestas.

**Criterios de revisión:** tres contenedores activos; una sola aplicación ejecutable; sin clientes de SQL/Blob en navegador; C1 y C3 coherentes; sin afirmar infraestructura ya aprovisionada. Revisar código y renderizar Mermaid antes de cierre.
