## Why

La segunda ronda manual reveló problemas de navegación, filtros, selección registral y presentación del estado de trámite. Este mantenimiento correctivo se propone antes de `v2-interfaz-visual` y conserva los 19 incrementos del roadmap.

## What Changes

- Corregir la condición del layout para conservar el menú autenticado en páginas públicas. Verificar continuidad de sesión, inactividad sin renovación automática, OTP y bandeja ciudadana sin debilitar controles ni alertas municipales.
- Paginar el catálogo autorizado en SQL Server en lotes de 25, con orden estable, filtros conservados y «Cargar más» accesible sin peticiones simultáneas. La carga automática al desplazarse queda para `v2-interfaz-visual`. Filtrar por tipo, original digital vigente y estado registral habilitado o suspendido, con independencia del expediente. Adaptar los participantes al tipo y preservar su historial.
- Abrir la búsqueda por tipo, DNI y año del hecho directamente desde «Solicitar partida» y desde la ruta histórica de navegación. Mostrar los datos autorizados antes de confirmar. Retirar la búsqueda autenticada ciudadana y las rutas de alta por clave registral. Conservar las búsquedas institucionales autorizadas. El procedimiento ciudadano para actas históricas sin DNI queda pendiente.
- Presentar «Consultar partida» con tipo y DNI como acceso principal al formulario protegido. Exigir la sesión ciudadana antes de buscar y recuperar los criterios de forma temporal y segura. Conservar «Búsqueda avanzada» pública por tipo, número normalizado y año obligatorio de inscripción o del hecho, con etiquetas por tipo y orientación neutral.
- Ajustar el seguimiento de plazos y devoluciones, los mensajes posteriores a operaciones, las etiquetas de años, los estados y acciones por rol y la presentación de fechas en hora peruana.

## Capabilities

### Modified Capabilities

- `registro-civil-mvc-flows`: navegación, privacidad, criterios de búsqueda, etiquetas y presentación funcional.
- `registry-catalog-management`: filtros, paginación y formularios por tipo sin pérdida de historia.
- `citizen-requests`: selección autorizada, confirmación y presentación del plazo.
- `simulated-sat-refunds`: visibilidad de las acciones de seguimiento y constancia según el caso.
- `citizen-identity`: distinción entre confirmación de correo, OTP y navegación con sesión vigente.
- `workflow-notifications`: comprobación de la bandeja ciudadana a partir de hechos persistidos.

## Impact

ASP.NET Core MVC, monolito modular, .NET 9, EF Core 9, ambos DbContext y una base física por entorno. Las futuras pruebas relacionales se harán en LocalDB desechable. Se preservan `MiPartidaDigitalV2_Demo` y `MiPartidaDigitalV2_Ronda2`, sus archivos privados, respaldos e historial. La propuesta se limita a mantenimiento funcional. La presentación institucional, modo oscuro y otras mejoras visuales quedan en su incremento.
