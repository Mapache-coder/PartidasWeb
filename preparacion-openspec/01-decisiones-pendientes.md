# Consolidación de decisiones — MiPartida Digital V2

Rama objetivo: `desarrollo-v2`. Estado: propuesta para revisión; no sustituye todavía la línea base de los 35 documentos. Fuente principal: `analisis-de-sistema/21-validacion-del-analisis.md` (PD-01 a PD-10), complementada por el bloque final de arquitectura y la conversación posterior.

## Decisiones confirmadas

- Monolito modular, ASP.NET Core MVC en `PartidasWeb`, ocho módulos y un despliegue web.
- Una base de datos física por entorno: SQL Server local y Azure SQL en demostración. Número de DbContext pendiente de inspección; archivos privados fuera de la base relacional.
- Datos ficticios, RENIEC y SAT simulados, tarifa inicial S/ 13.40 nacional, una copia por solicitud, máximo tres activas, atención en dos días calendario, derivación automática a firmante si el acta está apta.
- Confirmación de correo, segundo paso por correo y recuperación; devoluciones excepcionales de uso único; IA informativa; demo de un día en Azure.
- .NET 9 sigue en la línea base por decisión previa, sin soporte vigente; evaluar migración a .NET 10 LTS antes de despliegue. No modificar dependencias todavía.

## Decisiones por ratificar

| ID | Recomendación para la demo | Condición / riesgo | Estado |
| --- | --- | --- | --- |
| PD-01 | Menor carga activa por etapa; desempate por última asignación más antigua; cola ordenada por fecha límite y un único responsable activo por etapa. | Selección atómica, personal disponible, reasignación auditada; definir cómputo de carga. | Propuesta |
| PD-02 | Reserva de 15 min; liberar al publicar, cerrar sin pago confirmado o completar devolución. Mantener reserva ante pago incierto; evitar duplicado activo de la misma acta por ciudadano. | Conciliar pagos tardíos sin superar 3 cupos; tarifa configurable solo con permiso explícito; evaluar retención del cupo durante devolución. | Propuesta |
| PD-03 | 48 h consecutivas desde pago confirmado, UTC persistido, presentación America/Lima, alertas a 24 y 36 h; sin cancelación automática por vencimiento. | Ratificar interpretación de dos días calendario y resolución de imposibilidad. | Propuesta |
| PD-04 | Administrador autoriza devolución motivada, cajero separado registra uso único, Code 128 opaco, importe original; verificar beneficiario. | Definir caducidad, anulación/reemisión y no coexistencia con emisión. | Propuesta |
| PD-05 | OTP 6 dígitos, 5 min, 5 intentos, reenvío 60 s; recuperación 30 min, confirmación 24 h, contraseña mínima 12; inactividad 60/30 min. | Límites por cuenta y origen, consumo único, invalidación de sesiones, secretos protegidos; política institucional adicional pendiente. | Propuesta |
| PD-06 | Dataset ficticio de 1,000 actas, 750 digitalizadas de las cuales 700 aptas; clave registral única candidata; búsqueda pública mínima. | Confirmar atributos históricos, restricciones y permisos antes de migraciones. | Propuesta |
| PD-07 | Botón único Firmar documento en entorno académico. Preferir simulación explícita; opcional firma criptográfica con certificado de prueba si resulta viable. Integración DNIe institucional futura; prueba manual separada opcional. | Cambio de alcance respecto a RF-06/RN-33/DEC-03. No afirmar firma IOFE ni usar certificados institucionales sin permiso. Ver propuesta 02. | Pendiente de ratificación |
| PD-08 | Mailpit local y proveedor autorizado en Azure; modelo pequeño de IA si disponible, fallback FAQ; App Service, Azure SQL y Blob privados. | Verificar correo, cuota, región, costes y runtime; presupuesto a ratificar. | Propuesta |
| PD-09 | 50 VU, p95 menor a 2 s, fallos inesperados menor a 1 %, disponibilidad objetivo 99.5 % en ventana definida, RPO 1 h/RTO 2 h. | Medir en ambiente acordado; no declarar resultados antes de pruebas; revisar accesibilidad. | Propuesta |
| PD-10 | Conservar solución y rama; inspeccionar contextos, migraciones, módulos y OpenSpec antes de refactor. | Una BD confirmada; conservar dos contextos si viable o justificar alternativa; sin migraciones destructivas. | Parcial: BD confirmada, código pendiente |

## Cierre de preparación

1. Ratificar el alcance de la firma de demostración y los parámetros que afecten reglas de negocio.
2. Ejecutar la auditoría de solo lectura propuesta en `03-prompt-auditoria-codex.md`.
3. Revisar el informe, resolver contradicciones en los documentos propietarios manteniendo IDs (incluidos VAL-01 a VAL-16).
4. Inspeccionar configuración y versión instalada de OpenSpec; definir contexto y cambios incrementales a partir de evidencia.

No se ha auditado código real, ni verificado saldo Azure ni ejecutado pruebas. Este archivo no concede aprobación implícita a las propuestas.
