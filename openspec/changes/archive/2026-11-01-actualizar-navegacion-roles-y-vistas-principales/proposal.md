# Proposal

## Why

La aplicación ya dispone de vistas funcionales para Registro Civil y Mesa de Partes, pero la navegación no diferencia claramente el acceso ciudadano del institucional y no existe una vista de login unificada. La experiencia inicial debe comunicar la identidad de MuniHuamanga, orientar a cada perfil y conservar la presentación responsive basada en Bootstrap 5 y Bootswatch Flatly.

## What Changes

- Actualizar `Views/Shared/_Layout.cshtml` con navbar institucional, enlaces principales, acceso ciudadano, acceso institucional y estado de sesión con nombre y rol.
- Crear `Views/Cuenta/Login.cshtml` con selector de perfil Ciudadano/Personal Municipal, campos de identificación y contraseña, validación y mensajes seguros.
- Consolidar `Views/Home/Index.cshtml` como dashboard público y autenticado con hero, accesos diferenciados y métricas generales.
- Revisar las vistas de Mesa de Partes para mantener filtros, badges, comparación, OCR, observaciones, reportes y verificación pública de firmas.
- Mantener y mejorar las vistas CRUD de Registro Civil para nacimiento, matrimonio y defunción.
- Añadir o ajustar modelos, controlador de Cuenta, rutas y pruebas de superficie/autorización cuando sean necesarios para que los enlaces sean operativos.
- Mantener el alcance en ASP.NET Core MVC, Razor, Bootstrap 5 y Flatly, sin introducir una SPA ni marcadores `TODO`.

## Capabilities

### New Capabilities

<!-- No se crea una capacidad nueva; login y navegación pertenecen al flujo MVC existente. -->

### Modified Capabilities

- `registro-civil-mvc-flows`: ampliar navegación por roles, autenticación visual, dashboard público y consistencia de las vistas principales.

## Impact

- **Vistas:** `Views/Shared/_Layout.cshtml`, `Views/Cuenta/Login.cshtml`, Home, Mesa de Partes y Registro Civil.
- **Backend MVC:** posible `CuentaController`, view models de login y acciones de autenticación/logout alineadas con la cookie existente y sus políticas.
- **Autorización:** enlaces visibles según sesión/rol sin sustituir la autorización del servidor.
- **Pruebas:** superficie Razor, rutas de login, antiforgery, mensajes de validación, navegación anónima y navegación autenticada.
- **Compatibilidad:** se preservan las rutas y flujos existentes; no se modifica AuditoriaDB ni las integraciones OCR/SAT/Firma.
