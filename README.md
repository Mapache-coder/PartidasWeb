# 🏛️ Plataforma Digital de Trámites de Partidas - MuniHuamanga

Sistema web institucional para la gestión, emisión y verificación con firma digital de copias certificadas de actas del estado civil (Nacimiento, Matrimonio y Defunción) para la Municipalidad Provincial de Huamanga, Ayacucho.

---

## 📌 Características Principales

- **Gestión Ciudadana:** Búsqueda indexada de actas civiles y solicitudes de copias certificadas en línea.
- **Pasarela de Pagos Municipal:** Integración con el sistema de recaudación (SAT) para la conciliación en tiempo real de tasas administrativas.
- **Verificación y Validación:** Módulo para operadores de Mesa de Partes para el cotejo de datos y revisión de expedientes.
- **Firma Digital PKI:** Emisión de copias certificadas en PDF/A firmadas digitalmente por el Registrador Civil con incorporación de código QR de autenticidad pública.
- **Trazabilidad y Auditoría:** Registro pormenorizado de eventos sobre las operaciones de consulta y modificación.

---

## 🛠️ Arquitectura y Tecnologías

El proyecto sigue una arquitectura monolítica modular en **ASP.NET Core MVC** apoyada en microservicios auxiliares y almacenamiento en caché.

- **Framework Backend:** .NET 9 (C#) / ASP.NET Core MVC
- **Persistencia de Datos:** Entity Framework Core 9.0.0
- **Motor de Base de Datos:** SQL Server 2025 (`AuditoriaDB`)
- **Caché y Sesiones:** Redis
- **Infraestructura Cloud:** Microsoft Azure
- **Frontend:** Razor Views + Bootstrap (Bootswatch Darkly)

---

## 📐 Metodología de Desarrollo: Spec-Driven Development (SDD)

El desarrollo de este proyecto se rige estrictamente bajo **Spec-Driven Development (SDD)** utilizando **OpenSpec**, lo que garantiza que todo código fuente esté previamente definido por especificaciones funcionales y criterios de aceptación formalizados.

### Flujo de Trabajo Dual (IDE)
- **Visual Studio Code ("El Azul"):** Gestión de especificaciones en Markdown (`.openspec/` y `analisis-de-sistema/`), control del ciclo SDD y documentación técnica.
- **Visual Studio 2025 ("El Morado"):** Compilación del backend, modelado del `DbContext`, migraciones con EF Core y ejecución del servidor.

---

## 📂 Estructura del Repositorio

```text
├── .openspec/              # Configuración y estado de especificaciones SDD
├── analisis-de-sistema/    # Documentación conceptual (Actores, HU, RF, RNF, CU)
│   ├── 01-actores.md
│   ├── 02-historias-de-usuario.md
│   ├── 03-requisitos-funcionales.md
│   ├── 04-requisitos-no-funcionales.md
│   ├── 05-restricciones.md
│   ├── 06-drivers.md
│   ├── 07-casos-de-usuario.md
│   └── 08-glosario.md
├── PartidasWeb/            # Solución principal ASP.NET Core MVC .NET 9
└── README.md               # Documentación general del proyecto