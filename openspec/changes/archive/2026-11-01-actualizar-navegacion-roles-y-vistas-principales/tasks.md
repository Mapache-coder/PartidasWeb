# Tasks

## 1. Identity y contratos de autenticación

- [x] 1.1 Añadir las dependencias y configuración de ASP.NET Core Identity con almacenamiento seguro, cookie `/Cuenta/Login`, roles Ciudadano, OperadorMesaPartes, Registrador y Administrador; verificar compilación y que la configuración no contenga credenciales.
- [x] 1.2 Crear modelos de login, registro y recuperación de contraseña con validaciones de DNI/usuario, contraseña, perfil y mensajes seguros; verificar que nunca se enlacen entidades EF directamente al formulario.
- [x] 1.3 Crear `CuentaController` con Login GET/POST, Registro, recuperación y Logout POST usando Identity, antiforgery, redirección local segura y auditoría; verificar credenciales inválidas, perfil incompatible y logout sin revelar información.
- [x] 1.4 Crear pruebas de integración de Identity para login válido, credenciales inválidas, roles, antiforgery y cierre de sesión; verificar que los endpoints protegidos rechazan usuarios sin rol.

## 2. Navegación y autenticación visual

- [x] 2.1 Actualizar `Views/Shared/_Layout.cshtml` con identidad MuniHuamanga, enlaces Inicio/Buscar Acta/Validar Firma, botones Acceso Ciudadano e Institucional, nombre/rol autenticado y menú responsive Flatly; verificar los enlaces para visitante, Ciudadano y personal municipal.
- [x] 2.2 Crear `Views/Cuenta/Login.cshtml` con selector Ciudadano/Personal Municipal, campos accesibles de identificación y contraseña, registro, recuperación, validación y mensajes genéricos; verificar antiforgery, ausencia de `TODO` y no exposición de credenciales.
- [x] 2.3 Añadir o ajustar parciales de alertas, identidad y estados para reutilización en layout y login; verificar que compilen sin referencias inexistentes y soporten mensajes TempData seguros.
- [x] 2.4 Ampliar pruebas de superficie para layout/login y verificar menú colapsable, roles visibles, rutas de login y ausencia de enlaces institucionales para visitantes no autorizados.

## 3. Dashboard y vistas principales

- [x] 3.1 Actualizar `Views/Home/Index.cshtml` para separar accesos ciudadanos e institucionales, mantener hero y métricas agregadas seguras; verificar que visitantes no reciben datos operativos y que cada rol ve sus accesos.
- [x] 3.2 Revisar `MesaPartes/Bandeja.cshtml`, `Duplicidad.cshtml`, `Observaciones.cshtml`, `Ocr.cshtml`, `Reportes.cshtml` y `Validar.cshtml` para conservar filtros, badges, antiforgery, comparación, OCR, indicadores y verificación pública; verificar build Razor y autorización servidor.
- [x] 3.3 Revisar `RegistroCivil/Index.cshtml`, `Create.cshtml`, `Edit.cshtml` y `Details.cshtml` para mantener CRUD de nacimiento, matrimonio y defunción, validación, control de concurrencia y acciones por rol; verificar formularios seguros y estados vacíos.
- [x] 3.4 Ampliar pruebas MVC para Home, Mesa de Partes y Registro Civil, incluyendo navegación anónima, perfiles, componentes Flatly, estados, validación y ausencia de `TODO`; verificar las vistas solicitadas por archivo y ruta.

## 4. Integración y migración

- [x] 4.1 Crear y revisar la migración de Identity separada de `AuditoriaDB`, sin eliminar tablas existentes; verificar el script SQL y la aplicación controlada en una base aislada.
- [x] 4.2 Actualizar `README.md` y configuración de desarrollo con el procedimiento de creación de usuarios/roles y variables seguras; verificar que la documentación coincide con las rutas implementadas.
- [x] 4.3 Ejecutar `dotnet build PartidasWeb.sln --no-restore` y `dotnet test PartidasWeb.Tests`; verificar cero advertencias nuevas y suite completa exitosa.
- [x] 4.4 Ejecutar `openspec validate "actualizar-navegacion-roles-y-vistas-principales" --type change --strict` y `git diff --check`; verificar formato OpenSpec y ausencia de errores de whitespace.

## Workflow follow-up

- Archivar el cambio después de completar la revisión funcional y de seguridad.
- Validar las especificaciones archivadas y las migraciones finales.
