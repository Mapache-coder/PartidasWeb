# Plataforma Digital de Tramites de Partidas - MuniHuamanga

Sistema web institucional para la gestion, emision y verificacion con firma digital de copias certificadas de actas del estado civil para la Municipalidad Provincial de Huamanga, Ayacucho.

## Caracteristicas principales

- Gestion ciudadana: busqueda indexada de actas y solicitudes de copias certificadas.
- Pasarela de pagos municipal: integracion con el sistema de recaudacion SAT.
- Verificacion y validacion: revision de expedientes por operadores de Mesa de Partes.
- Firma digital PKI: emision de PDF/A con firma digital y codigo QR.
- Trazabilidad y auditoria: registro de eventos sobre consultas y modificaciones.

## Arquitectura y tecnologias de referencia

- Backend: ASP.NET Core MVC sobre .NET 9.
- Persistencia: Entity Framework Core 9.0.0 y SQL Server 2025 (`AuditoriaDB`).
- Cache y sesiones: Redis.
- Infraestructura: Microsoft Azure.
- Frontend: Razor Views y Bootstrap.

La arquitectura documentada es descriptiva y no sustituye la implementacion. Las vistas se encuentran en [arquitectura/](arquitectura/).

## Implementacion actual

La primera vertical implementada se encuentra en `PartidasWeb/`: `Data/` contiene `AuditoriaDbContext` e `IdentityDbContext`, `Models/` las entidades y view models, `Options/` la configuración validada por ambiente, `Services/` los casos de uso y adaptadores externos, y `Controllers/`/`Views/` los flujos de Ciudadano y Mesa de Partes. Las vistas incluyen el dashboard institucional, bandeja filtrable, revisión OCR, duplicidades, reportes, validación, CRUD de actas y acceso unificado por perfiles. El tema visual usa Bootstrap 5 y Bootswatch Flatly.

Las claves de OCR y SAT deben configurarse mediante User Secrets, variables de entorno o un proveedor seguro. La aplicación no ejecuta migraciones automáticamente; para aplicar la migración inicial de forma controlada:

```powershell
dotnet ef database update --project .\PartidasWeb\PartidasWeb.csproj
```

Identity usa una migración y un historial separados de AuditoriaDB. Para crear las tablas de usuarios, roles y tokens de forma controlada:

```powershell
dotnet ef database update --context IdentityDbContext --project .\PartidasWeb\PartidasWeb.csproj --startup-project .\PartidasWeb\PartidasWeb.csproj
```

La aplicación registra cuentas ciudadanas desde `/Cuenta/Register`. Las cuentas institucionales y los roles `OperadorMesaPartes`, `Registrador` y `Administrador` deben ser provisionados por un administrador mediante el mecanismo operativo seguro de Identity; nunca se aceptan roles enviados desde el navegador.

En entornos no locales se exige una API key externa y se rechaza el sandbox de firma. La prueba automatizada usa SQL Server LocalDB aislado y valida el índice único registral.

## Metodologia de desarrollo

El proyecto utiliza Spec-Driven Development (SDD) con OpenSpec. Las especificaciones, el analisis y la arquitectura se gestionan como Markdown; la solucion ASP.NET Core se compila y ejecuta desde Visual Studio o Visual Studio Code.

## Estructura del repositorio

```text
├── .openspec/
├── analisis-de-sistema/
│   ├── 01-actores.md
│   ├── 02-historias-de-usuario.md
│   ├── 03-requisitos-funcionales.md
│   ├── 04-atributos-de-calidad.md
│   ├── 05-restricciones.md
│   ├── 06-drivers-arquitectonicos.md
│   ├── 07-requisitos-no-funcionales.md
│   ├── 08-casos-de-uso.md
│   ├── 09-gestion-de-errores.md
│   ├── 10-flujos-de-seguridad.md
│   ├── 11-respaldo-y-recuperacion.md
│   ├── 12-matriz-de-auditoria.md
│   └── requerimientos.md
├── arquitectura/
│   ├── arquitectura-inicial.md
│   ├── enfoque-arquitectonico.md
│   ├── estilo-arquitectonico.md
│   ├── almacenamiento-documental.md
│   ├── integraciones-externas.md
│   ├── modelado-base-datos.md
│   ├── mapeo-ef-core.md
│   ├── contratos-integracion-datos.md
│   └── C4/
│       ├── c1-contexto.md
│       ├── c2-contenedores.md
│       └── c3-componentes.md
├── PartidasWeb/
└── README.md
```

## Validacion documental

La documentacion oficial esta compuesta por trece archivos de analisis, ocho archivos arquitectonicos y tres vistas C4. El archivo `requerimientos.md` consolida el alcance del modulo de Registro Civil para actas de nacimiento, matrimonio y defuncion, junto con OCR, pagos, firma, calidad e integraciones. Los documentos de modelado detallan `AuditoriaDB`, EF Core y los contratos logicos de OCR y SAT. Para comprobar tablas, identificadores, referencias y diagramas Mermaid, ejecute desde la raiz:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1
```

El validador devuelve codigo de salida distinto de cero y senala el archivo, la regla y la correccion esperada cuando encuentra un problema.
