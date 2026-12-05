# Proposal

## Why

El incremento 18 de 19 verifica la versión actual de MiPartida Digital antes del despliegue. Las 14 especificaciones vigentes y las pruebas anteriores ofrecen una base de comparación. Siguen pendientes el alta efectiva de personal, el recorrido anónimo por DNI, la revisión con lector de pantalla y otras comprobaciones físicas del backlog.

## What Changes

Organizar la verificación en siete fases, con trazabilidad entre cada especificación, los recorridos y sus evidencias.

1. Inventariar las pruebas y preparar `MiPartidaDigitalV2_Integral` con almacenamiento privado independiente, datos ficticios y Mailpit local.
2. Ejecutar la suite completa de la versión actual, incluidas las pruebas condicionadas por variables de entorno.
3. Verificar los recorridos de visitante, ciudadano, trabajador municipal, firmante, cajero SAT y administrador.
4. Verificar seguridad, privacidad, permisos, revocaciones, sesiones, concurrencia, idempotencia e integridad documental.
5. Medir humo, carga, estrés y concurrencia con k6. El objetivo inicial de carga es 50 VU simultáneos, p95 inferior a 2 s y errores inesperados inferiores al 1 %.
6. Evaluar accesibilidad y compatibilidad con axe-core, teclado, lector de pantalla interactivo, ambos temas y tamaños representativos.
7. Corregir hallazgos reproducibles dentro de las reglas vigentes, repetir las regresiones afectadas y entregar un informe de aceptación.

En la fase 3 se autorizó una consulta rápida pública por tipo y DNI, limitada al catálogo ficticio. La solicitud sigue requiriendo autenticación y año del hecho. También se refinó el contador de tareas municipales.

## Capabilities

### New Capabilities

- `integral-verification` — protocolo de verificación, evidencia y criterios de cierre del incremento.

### Modified Capabilities

Las correcciones de la fase 3 abarcan `municipal-administration`, `citizen-identity`, `registro-civil-mvc-flows`, `informational-assistant`, `simulated-certification-delivery`, `registry-catalog-management` y `workflow-notifications`. Conservan las reglas, permisos y 19 incrementos vigentes.

## Impact

- Las pruebas usarán el monolito MVC .NET 9 y EF Core 9 con los DbContext e historiales vigentes. La base y los archivos de Demo y Ronda2 quedan protegidos. Mailpit, el SAT simulado y RENIEC simulado cubren los flujos sin conectarse a proveedores reales.
- La aprobación comprende verificación, correcciones acotadas y la consulta rápida autorizada. Quedan para sus incrementos correspondientes los cambios funcionales o visuales ajenos a este alcance y el despliegue en Azure. La suite, los perfiles de k6 y las herramientas de accesibilidad se ejecutarán durante Apply.
- Trazabilidad transversal de rendimiento, seguridad, accesibilidad, concurrencia, integridad y usabilidad (RNF-01/02/05/06/07/08, CP-NF-01/02/05/06/07/08, PD-09). [Roadmap](../../../../preparacion-openspec/roadmap-v2.md) · [Backlog](../../../../preparacion-openspec/backlog-pruebas-manuales.md) · [Matriz de trazabilidad](../../../../analisis-de-sistema/20-matriz-de-trazabilidad.md)
