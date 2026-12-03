# Tareas

- [x] 1.1 Incorporar los canales, destinatarios, recuperación de hitos y política de reintentos aprobados.
- [x] 1.2 Diseñar y verificar persistencia incremental de avisos, marcas de lectura, hechos y trabajos de correo, índices únicos y recuperación en LocalDB desechable.
- [x] 2.1 Integrar los seis hechos confirmados de M03, M04 y M05, incluidos publicación durable y devoluciones por cobros distintos.
- [x] 2.2 Habilitar la bandeja y la marca de lectura propia. Probar propiedad, enlaces, antifalsificación y concurrencia.
- [x] 2.3 Incorporar hitos de 24 y 36 horas y escalamiento a las 48, con el horizonte original. Probar reinicios y carreras con cierre.
- [x] 2.4 Reusar transporte SMTP y Mailpit. Probar reintentos, recuperación, incertidumbre, minimización y auditoría sin dependencia de SMTP para confirmar el trámite.
- [x] 3.1 Compilar, ejecutar pruebas dirigidas y validar OpenSpec y documentación. Preservar identidad y verificar ambos historiales sin usar la base de demostración.

## Evidencia

- `20261203040452_WorkflowNotificationsV2` añade `AvisosTramite`, `HitosComunicacion` y `CorreosTramite`. Las pruebas SQL verificaron la migración y ambos historiales en LocalDB desechable.
- Cuatro pruebas relacionales cubren eventos idempotentes, propiedad, destinatarios y concurrencia, cierre antes de los hitos restantes, recuperación de intentos y fallo definitivo. Una de ellas comprobó un correo operativo sin adjuntos en Mailpit temporal. La prueba de metadatos MVC confirmó autenticación, no almacenamiento en caché y antifalsificación en el POST.
- Compilación limpia, OpenSpec estricto, validador documental y `git diff --check` satisfactorios.
- La corrección de cierre añade `20261203042138_NotificationObligationsV2` para separar las entregas institucionales y conservar el historial anterior. Pasaron dos escenarios nuevos de revocación, reasignación, acceso directo, lectura, escalamiento, concurrencia y cierre, y tres regresiones seleccionadas de bandeja, hitos y MVC.
