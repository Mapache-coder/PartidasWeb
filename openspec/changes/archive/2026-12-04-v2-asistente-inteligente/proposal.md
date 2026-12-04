# Proposal

## Why

El incremento 17 del roadmap incorpora orientación institucional al portal. M07 está definido en el análisis y la arquitectura. La navegación vigente ofrece destinos para realizar consultas y trámites, y este cambio propone reunir la orientación en el widget previsto por UI-29.

## What Changes

- Ofrecer a visitantes y ciudadanos un widget flotante, adaptable a ambos temas, con preguntas frecuentes seleccionables, texto libre y navegación por teclado.
- Resolver preguntas generales mediante reglas deterministas en español y un catálogo centralizado de respuestas autorizadas. Cubrir requisitos, tarifa, plazos, solicitud, pago virtual simulado, devolución, seguimiento, acceso, recuperación de contraseña y verificación QR.
- Presentar alternativas al no reconocer una consulta, ante ambigüedad o si se solicitan datos particulares. Enlazar a las pantallas vigentes con su autorización habitual.
- Limitar el alcance a orientación académica. El texto permanece en memoria local durante la interacción. Las operaciones, datos privados, conversaciones persistentes y proveedores o modelos de IA quedan fuera del incremento.

## Capabilities

### New Capabilities

- `informational-assistant` — orientación de M07 con contenido institucional y clasificación local de intenciones.

### Modified Capabilities

- `registro-civil-mvc-flows` — refinamiento visual compartido de cabeceras, fondo, lateral y botones principales, identidad municipal, orientación en la portada y mejoras de presentación en pie e indicadores.
- `citizen-requests` — inicio ciudadano con orientación, indicadores propios, accesos rápidos y actividad reciente.

## Impact

- El Apply incorporaría un parcial Razor, estilos y JavaScript locales, y un catálogo de M07. Reutilizará los temas, el perfil efectivo y las rutas MVC sin cambiar sus políticas. Se mantienen .NET 9, EF Core 9, el monolito modular, las dependencias y la base física existentes.
- El análisis contempla un proveedor candidato y la arquitectura contempla almacenamiento de conocimiento y seguimiento propio opcionales. Esta primera versión adopta el respaldo local como único mecanismo. La evaluación de PD-08 y la consulta particular quedan fuera de alcance. Se evita costo adicional de cómputo de IA, almacenamiento y servicios en Azure.
- Trazabilidad: REQ-RC-17, RF-28, HU-28, CU-15, RN-42, UI-29, CP-28, SEG-20 y CT-22. La orientación a Registro Civil aprobada para consultas fuera de alcance y actas históricas sin DNI se explica en el diseño. [Roadmap](../../../../preparacion-openspec/roadmap-v2.md) · [Backlog](../../../../preparacion-openspec/backlog-pruebas-manuales.md)
