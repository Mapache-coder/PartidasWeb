## 1. Diagnóstico y corrección

- [x] 1.1 Contrastar el respaldo y clasificar los 12 fallos del TRX contra las capacidades vigentes.
- [x] 1.2 Aislar cada comprobación de persistencia y verificar la clave normalizada en EF Core y SQL.
- [x] 1.3 Verificar y corregir el guardado autorizado del acta, la privacidad del seguimiento y la revocación de sesiones.
- [x] 1.4 Acreditar los avisos adicionales por tipo, destinatario, expediente y unicidad.

## 2. Validación

- [x] 2.1 Compilar y ejecutar primero las pruebas dirigidas.
- [x] 2.2 Ejecutar la suite integral en LocalDB desechable y Mailpit, conservar el TRX nuevo y registrar los recuentos.
- [x] 2.3 Ejecutar OpenSpec estricto, el validador documental y la comprobación de espacios de Git.

La compilación terminó con 0 errores y 0 advertencias. Las 14 pruebas dirigidas aprobaron con LocalDB desechable, incluida la cobertura de historial de participantes, unicidad concurrente y ausencia de escrituras parciales.

La suite integral aprobó las 124 pruebas originales, sin fallos ni omisiones. El TRX quedó en `%TEMP%\MiPartidaDigital-Pruebas\SuiteCompleta-Correccion-2e82cf5-88db35cd42ef41f3a3e83025d0fe5007.trx`. También pasaron el cambio OpenSpec, las 13 especificaciones consolidadas, el validador documental y `git diff --check`.
