# Plataforma Digital de Tramites de Partidas - MuniHuamanga

Sistema web institucional para la gestion, emision y verificacion con firma digital de copias certificadas de actas del estado civil para la Municipalidad Provincial de Huamanga, Ayacucho.

## Caracteristicas principales

- Gestion ciudadana: busqueda indexada de actas civiles y solicitudes de copias certificadas en linea.
- Pasarela de pagos municipal: integracion con el sistema de recaudacion (SAT) para conciliar tasas administrativas.
- Verificacion y validacion: revision de expedientes por operadores de Mesa de Partes.
- Firma digital PKI: emision de copias certificadas en PDF/A con firma digital y codigo QR.
- Trazabilidad y auditoria: registro de eventos sobre consultas y modificaciones.

## Arquitectura y tecnologias

- Backend: ASP.NET Core MVC sobre .NET 9.
- Persistencia: Entity Framework Core 9.0.0 y SQL Server 2025 (`AuditoriaDB`).
- Cache y sesiones: Redis.
- Infraestructura: Microsoft Azure.
- Frontend: Razor Views y Bootstrap.

## Metodologia de desarrollo

El proyecto utiliza Spec-Driven Development (SDD) con OpenSpec. Las especificaciones y el analisis se gestionan como Markdown; la solucion ASP.NET Core se compila y ejecuta desde Visual Studio o Visual Studio Code.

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
│   └── 07-requisitos-no-funcionales.md
├── PartidasWeb/
└── README.md
```

## Validacion del analisis del sistema

La documentacion oficial esta compuesta por los siete archivos Markdown de `analisis-de-sistema/`. Para comprobar que existen, mantienen tablas, identificadores y referencias validas, ejecute desde la raiz:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1
```

El validador devuelve codigo de salida distinto de cero y senala el archivo, la regla y la correccion esperada cuando encuentra un problema.
