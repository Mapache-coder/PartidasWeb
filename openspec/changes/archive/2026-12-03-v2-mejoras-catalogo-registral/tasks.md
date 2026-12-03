# Tareas

- [x] 1.1 Incorporar los criterios ratificados y comprobar compatibilidad con datos existentes.
- [x] 1.2 Extender el modelo y verificar `20261203145623_RegistryParticipantsV2` en LocalDB desechable.
- [x] 2.1 Agregar consulta autenticada, proyección autorizada de titulares, límites y auditoría. Comprobar separación de la consulta pública.
- [x] 2.2 Revalidar solicitudes propias y de terceros conforme a la política ficticia. Mostrar titulares autorizados en el seguimiento y conservar sus controles de propiedad.
- [x] 3.1 Extender el mantenimiento con incorporación, edición, suspensión y rehabilitación. Verificar el efecto sobre cobros, conciliación, atención y emisión.
- [x] 3.2 Implementar validación, confirmación y reporte de lotes Excel/CSV con control de duplicados y revisión de aptitud de PDF por el flujo existente.
- [x] 4.1 Verificar privacidad, autorización, concurrencia, historial y fixture. Ejecutar compilación, pruebas dirigidas, auditoría NuGet, OpenSpec estricto, validador documental y `git diff --check`.

## Evidencia

- Doce pruebas distintas aprobadas en LocalDB desechable. Cubren participantes y búsqueda por ambos contrayentes, años distintos, coincidencias y datos históricos, propiedad, límites, permisos y auditoría, importación en ambos formatos y duplicados concurrentes, suspensión y rehabilitación, carrera de cobro y conservación de plazos, operaciones inciertas, emisión y archivos. También verifican unicidad, concurrencia de cupos, conservación de ambos historiales y los 100 PDF de la fixture aislada.
- El script generó CSV temporales reproducibles de 134 y 1.000 actas, con 100 y 750 digitalizadas previstas. Conservó las claves iniciales e incluyó coincidencias de matrimonio y actas sin DNI.
- Compilación con cero advertencias y errores, sin cambios pendientes en el modelo de EF, auditoría NuGet sin vulnerabilidades informadas, validación OpenSpec estricta, validador documental y `git diff --check` correctos.
- Verificación de cierre. Cinco pruebas dirigidas en LocalDB desechable cubren los eventos de revisión por expediente, retroceso provocado por fallo de auditoría, reintentos, concurrencia con cobro, coordenadas Excel inválidas o repetidas y regresiones de importación Excel/CSV y de rehabilitación. La compilación terminó sin advertencias ni errores.
