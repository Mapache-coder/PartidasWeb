# Design

## Context

El layout actual usa Bootstrap 5 y Bootswatch Flatly, pero solo muestra enlaces condicionados para usuarios ya autenticados y no existe `CuentaController` ni `Views/Cuenta/Login.cshtml`. `Program.cs` ya configura autenticación por cookie con `LoginPath = "/Cuenta/Login"` y políticas para Ciudadano y personal institucional. Las vistas Home, Mesa de Partes y Registro Civil ya tienen modelos de presentación y acciones, por lo que el cambio debe ampliar la experiencia sin exponer entidades EF ni mover reglas de autorización a Razor.

## Goals / Non-Goals

**Goals:**

- Crear una entrada pública clara para ciudadanos y personal municipal.
- Mostrar navegación y acciones según sesión y rol, conservando autorización del servidor.
- Proporcionar un login accesible, responsive y seguro para los dos perfiles.
- Mantener coherentes Home, Mesa de Partes y Registro Civil con el tema Flatly y sus rutas actuales.
- Verificar la superficie Razor, antiforgery, mensajes de error y enlaces principales.

**Non-Goals:**

- No implementar un proveedor externo de identidad ni cambiar el esquema de base de datos.
- No crear un sistema de registro real si el proyecto no dispone de servicio de identidad; la vista y las rutas deberán dejar explícito el endpoint disponible o la integración pendiente.
- No permitir que el rol enviado desde el navegador determine permisos.
- No modificar reglas de OCR, pagos SAT, firma digital o persistencia de actas.

## Decisions

### Autenticación con ASP.NET Core Identity

Se añadirá ASP.NET Core Identity como proveedor autorizado para usuarios, contraseñas y roles, y se conectará su cookie con las políticas existentes. El controlador `Cuenta` emitirá claims solo después de validar credenciales y la vista nunca aceptará un rol oculto como autoridad. Se descarta implementar autenticación simulada o guardar contraseñas en tablas propias.

### Perfil seleccionado como intención de acceso

El selector Ciudadano/Personal Municipal cambiará etiquetas, texto de ayuda y destino esperado del formulario, pero el servidor validará que el usuario realmente pertenece al perfil. Se descarta duplicar dos formularios independientes porque compartirían validación y elevarían el riesgo de divergencia.

### Navegación por rol y defensa en profundidad

El layout usará `User.Identity.IsAuthenticated`, `User.IsInRole` y enlaces generados por Tag Helpers para orientar al usuario. Esto es solo UX: controladores y políticas seguirán siendo la autoridad. El nombre se tomará de `User.Identity.Name` y el rol mostrado se derivará de claims permitidos, evitando imprimir valores arbitrarios enviados por formularios.

### Dashboard público y autenticado

Home recibirá un modelo de dashboard seguro con métricas agregadas y tarjetas separadas por perfil. Los visitantes no verán datos operativos; los operadores podrán acceder a bandeja y reportes; los ciudadanos verán búsqueda, solicitud y seguimiento. Se reutilizarán modelos existentes y estados vacíos, sin números ficticios.

### Verificación pública

`MesaPartes/Validar.cshtml` conservará una consulta anónima limitada a autenticidad y firma, mientras que las decisiones internas permanecerán protegidas por rol. El servidor decidirá qué campos devolver en cada contexto; la vista no podrá habilitar acciones internas por sí sola.

### Pruebas estructurales y de seguridad

Se ampliarán las pruebas de superficie para comprobar archivos, rutas, enlaces por perfil, inputs de login, antiforgery, ausencia de `TODO` y no exposición de datos internos en la navegación anónima. Se añadirán pruebas de integración de Identity para credenciales inválidas, roles y logout.

## Risks / Trade-offs

- **[Riesgo]** Identity requiere almacenamiento y configuración adicionales → **Mitigación:** usar el contexto existente o una migración separada, configurar opciones seguras y validar la migración antes de activar login.
- **[Riesgo]** La navegación puede ocultar un enlace legítimo por claims incompletos → **Mitigación:** centralizar nombres de roles y probar los perfiles Ciudadano, OperadorMesaPartes, Registrador y Administrador.
- **[Riesgo]** El dashboard puede mostrar métricas sensibles a visitantes → **Mitigación:** construir el modelo en servidor y devolver métricas públicas neutras o cero cuando no haya autorización.
- **[Riesgo]** Logout o login sin antiforgery → **Mitigación:** usar POST para operaciones mutables y validar tokens en formularios.

## Migration Plan

1. Añadir Identity, modelos y acciones de Cuenta alineados con la cookie existente.
2. Actualizar `_Layout.cshtml` y Home con enlaces públicos y condicionados.
3. Crear Login y revisar las vistas principales sin cambiar contratos de persistencia.
4. Añadir pruebas de superficie y ejecutar build/test.
5. Ejecutar la migración de Identity de forma controlada, probar login/logout y verificar que las políticas existentes siguen funcionando.
