# Proposal

## Why

MiPartida Digital necesita una interfaz institucional coherente para los servicios de Registro Civil de la Municipalidad Provincial de Huamanga. La segunda ronda consolidó los flujos existentes y dejó para el incremento 16 los menús por permisos, la carga automática del catálogo y las mejoras de presentación.

## What Changes

- Establecer temas claro y oscuro persistentes, componentes Razor reutilizables y una interfaz adaptable con objetivo WCAG 2.2 AA.
- Separar la cabecera pública y ciudadana del menú lateral institucional. Organizar navegación, accesos rápidos y acciones contextuales según las capacidades vigentes.
- Rediseñar el inicio público, identidad y perfil, búsqueda y solicitud, pago, seguimiento, descargas, devolución y verificación. Mantener separados el acceso por DNI con autenticación y la búsqueda avanzada pública neutral. Mostrar cupos, plazos y eventos reales del expediente.
- Rediseñar catálogo, importaciones, originales, atención, firma simulada, caja, personal, supervisión y bitácora. Presentar los indicadores administrativos existentes con filtros y equivalentes accesibles.
- Añadir carga automática al catálogo sobre los lotes SQL de 25, con «Cargar más» siempre disponible mientras queden resultados. Unificar mensajes, notificaciones, fechas en horario peruano y correos institucionales.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `registro-civil-mvc-flows` — navegación por políticas efectivas, temas, accesibilidad, inicio por perfil y presentación institucional adaptable.
- `registry-catalog-management` — carga automática y manual sobre la misma paginación acotada.
- `citizen-requests` — inicio, tarjetas y cronología de solicitudes propias basados en hechos persistidos.
- `municipal-administration` — presentación accesible de indicadores vigentes.
- `workflow-notifications` — campana y bandeja privada con contador autorizado.
- `transactional-email` — presentación institucional accesible para mensajes existentes.

## Impact

- El futuro Apply afecta vistas y parciales Razor, CSS y JavaScript local, composición de modelos de presentación y plantillas de correo. Reutiliza rutas, servicios, políticas, consultas y mecanismos de envío del portal. La propuesta parte de `a528da8` con [la segunda ronda archivada](../archive/2026-12-04-v2-correcciones-ronda2/tasks.md).
- Se mantienen ASP.NET Core MVC, Bootstrap, .NET 9, EF Core 9, ocho módulos, dos DbContext y una base física por entorno. Los 134 registros del catálogo, 100 PDF, emisiones, QR y hashes históricos se conservan. El diseño prescinde de migraciones, nuevos frameworks e integraciones. Asistente, pruebas integrales y despliegue Azure pertenecen a sus incrementos.
- Trazabilidad principal: RF-30, HU-30, CU-17, UI-01/UI-30 y CP-30. La presentación conserva RF-02/03/04/07/12/15/23/27/33, RN-19/31/34/43/44, RNF-01/02/05/07/08/12 y DEC-03 según PD-07. PD-02/03/05/06/08/09/10 conservan cupos, plazos, identidad, privacidad, correo, accesibilidad y base física. [Matriz de trazabilidad](../../../analisis-de-sistema/20-matriz-de-trazabilidad.md) · [Decisiones aprobadas](../../../preparacion-openspec/04-decisiones-aprobadas.md)
