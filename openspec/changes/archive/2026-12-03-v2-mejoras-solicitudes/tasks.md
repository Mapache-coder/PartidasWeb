# Tareas

- [x] 1.1 Identificar fuentes de cierre, publicación, ocupación y cola. Aplicar el tratamiento aprobado de datos heredados y la revisión de subsanación (RF-03/05/21/23).
- [x] 2.1 Integrar cancelación del propietario con ausencia definitiva certificada por SAT e idempotencia. Verificar concurrencia con cobro, vencimiento y evidencia tardía (RF-03/04/13).
- [x] 2.2 Agregar filtros calculados de activas, recientes y archivadas. Verificar sus umbrales y conservar acceso directo, historial y descarga autorizada (RF-07/23).
- [x] 2.3 Mostrar cupos persistidos, titulares autorizados, estado, reserva, plazo y hora peruana. Verificar propiedad y privacidad (RF-03/23/33).
- [x] 3.1 Reutilizar el despacho y el aviso institucional en ausencia de personal elegible. Verificar reintentos, prioridad y deduplicación (RF-15/21/23).
- [x] 3.2 Incorporar subsanación interna con autorización, revisión y trazabilidad sin alterar el plazo original (RF-05/13/23).
- [x] 4.1 Compilar, ejecutar pruebas dirigidas en LocalDB desechable y validar OpenSpec, documentación y diferencias. Preservar historial financiero, documentos y avisos vigentes.

## Evidencia

- Seis pruebas nuevas en LocalDB desechable cubren propiedad e idempotencia de cancelación, incertidumbre y cobros tardíos, concurrencia con caja y vencimiento, liberación del cupo, cortes exactos de 24 horas y 90 días, heredados sin fecha, obligaciones financieras, plazos, descargas y aviso deduplicado al supervisor. También prueban la subsanación con PDF sustituido y la ratificación de una versión íntegra, ambas con nueva aprobación.
- Tres regresiones dirigidas de atención y certificación aprobaron la concurrencia con observación, protección de versiones privadas y separación entre preparador y firmante.
- Compilación con cero advertencias y errores, sin cambios pendientes del modelo de EF, OpenSpec estricto, validador documental y `git diff --check` satisfactorios.
