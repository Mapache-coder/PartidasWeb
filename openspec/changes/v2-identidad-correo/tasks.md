# Tareas — Identidad y correo V2

## 1. Persistencia de identidad

- [x] 1.1 Auditar datos heredados y preparar la evolución de IdentityDbContext para unicidad de correo, evidencia de cotejo, desafíos y consumo de enlaces. Probar compatibilidad y restricciones sobre SQL Server desechable y comprobar que se preservan los dos historiales (RF-01/19, PD-06/10, CP-01/19).
- [x] 1.2 Integrar RENIEC simulado y alta transaccional con rol Ciudadano y contraseña mínima de 12. Verificar cotejo válido, DNI inexistente, fecha incorrecta, duplicidad concurrente de DNI/correo, contraseña inválida y petición de rol institucional (RF-01/12, CP-01/12).

## 2. Transporte y confirmación

- [x] 2.1 Crear el adaptador M06 y validar solo proveedores habilitados. Verificar captura local con Mailpit, resumen de entrega minimizado, rechazo de configuración inválida y arranque de identidad con OCR, SAT externo y firma oficial deshabilitados (RF-34, PD-08, CP-34).
- [x] 2.2 Implementar confirmación por correo con vigencia de 24 horas y reenvío con mínimo de 60 segundos, propósito específico y consumo durable. Probar enlace válido, manipulado, expirado, sustituido o usado, doble confirmación y equivalencia de respuestas públicas (RF-18/34, CP-18/34).

## 3. Acceso en dos pasos

- [x] 3.1 Verificar DNI y contraseña sin emitir cookie de aplicación. Conservar bloqueo, retorno local y perfil institucional. Probar contraseña incorrecta, correo pendiente, retorno externo y acceso directo con contexto temporal o cookie ciudadana heredada (RF-11/12, CP-11/12).
- [x] 3.2 Implementar OTP protegido de seis dígitos, cinco minutos, hasta cinco intentos y 60 segundos de reenvío. Verificar código válido, incorrecto, expirado, reemplazado o usado, reenvío prematuro, persistencia del contador y bloqueo de 15 minutos ante reinicios, y reapertura solo con DNI y contraseña verificados (RF-19, PD-05, CP-19).
- [x] 3.3 Aplicar guardas SQL al consumo y a la rotación del OTP. Probar dos consumos concurrentes y una carrera entre consumo y reenvío. Verificar que solo se emite sesión tras consumo confirmado y que propiedad y capacidades permanecen protegidas (RF-11/12/19, CP-11/12/19).

## 4. Recuperación y auditoría

- [x] 4.1 Implementar solicitud genérica y recuperación mediante token de 30 minutos, reenvío con mínimo de 60 segundos, cambio transaccional y revocación comprobada. Verificar correo existente o ausente, contraseña inválida, token expirado, reutilizado y simultáneo, y rechazo de la cookie anterior en la siguiente petición protegida (RF-01/11, CP-01/11).
- [x] 4.2 Integrar auditoría correlacionada de identidad y M06. Verificar resultados efectivos, ausencia de contraseñas, códigos, tokens, enlaces y DNI innecesarios, y tratamiento seguro ante fallo de auditoría (RF-13/34, CP-13/34).
- [x] 4.3 Probar caída o respuesta incierta de correo en confirmación, OTP y recuperación. Comprobar estados conservados, ausencia de bypass y reenvío sujeto a política (RF-18/19/34, CP-18/19/34).

## 5. Verificación integrada

- [x] 5.1 Ejecutar la matriz CP-01/11/12/13/18/19/34 con datos ficticios, reloj controlado y SQL Server desechable para las garantías relacionales. Registrar por separado evidencia de autenticación HTTP, carreras, correo y regresión de seguridad archivada.

## 6. Correcciones de verificación

- [x] 6.1 Implementar y verificar inactividad ciudadana de 60 minutos con reloj controlado, actividad válida, peticiones automáticas excluidas, concurrencia, reinicio, rechazo de reutilización, nuevo acceso con OTP y conservación de SecurityStamp.
- [x] 6.2 Desacoplar elegibilidad y SMTP de respuestas públicas. Comparar estados, cabeceras, contenido y múltiples ejecuciones con latencia retenida, fallos y resultados inciertos. Documentar límites.
- [x] 6.3 Verificar auditoría M01/M06 de alta, confirmación, OTP, bloqueo, inactividad, recuperación, revocación, correo y fallo de auditoría. Comprobar correlación y ausencia de secretos y datos personales innecesarios.
- [x] 6.4 Probar la migración adicional de Identity en LocalDB desechable y actualizar SQL, preflight y guía local. Compilar, ejecutar regresiones, validar y simular la incorporación de los cuatro deltas.

## Evidencia de verificación

| Alcance | Resultado |
| --- | --- |
| HTTP y autorización en memoria, CP-01/11/12/13/18/19/34 | Alta ficticia, rol Ciudadano, confirmación, caducidad y sustitución de enlaces, antifalsificación, OTP y reapertura, revocación de cookie, resultados de auditoría, respuestas genéricas y regresión de acceso y propiedad. |
| SQL Server LocalDB desechable, CP-01/11/18/19/34 | Migración rechazada ante correo duplicado, dos historiales preservados, unicidad de DNI y correo, alta sin escrituras parciales, confirmación y recuperación concurrentes, inicio y consumo concurrentes de OTP, carrera con reenvío y persistencia de límites en otra instancia de la aplicación. Incluye la regresión registral. |
| Correo local, CP-34 | Mailpit 1.34.1 capturó confirmación, OTP y recuperación. Los mensajes permitieron completar los tres pasos por HTTP y se correlacionaron con los eventos M06. La instancia temporal usó SMTP 1025 y HTTP 8025 en loopback, con destinatarios ficticios. |
| Arranque | HTTP 200 con correo habilitado y OCR, SAT externo y firma oficial deshabilitados. Las opciones inválidas de proveedores habilitados se comprobaron en pruebas. |

Las comprobaciones de LocalDB usaron catálogos nuevos y desechables. El inventario de datos y la aplicación de la migración fuera de esos catálogos requieren un entorno autorizado. El proveedor real de Azure y sus credenciales quedan pendientes de selección.

Las correcciones aprobaron 25 pruebas de aplicación y correo, incluidas las nuevas comprobaciones HTTP de expiración, concurrencia, reinicio, equivalencia y auditoría. También se verificaron 9 pruebas relacionales en LocalDB desechable con la migración de sesiones. La simulación de OpenSpec preservó los escenarios base. [Informe de las correcciones](../../../preparacion-openspec/v2-identidad-correo-verificacion/informe.md#verificación-de-las-correcciones)
