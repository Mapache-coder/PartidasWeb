# Propuesta

## Why

Los cambios de estado de un trámite ya se confirman en SQL. El ciudadano necesita consultar sus avisos y el personal autorizado necesita conocer el riesgo de vencimiento incluso tras un reinicio o un fallo de correo.

## What Changes

- Persistir avisos de solicitud registrada, pago confirmado, documento disponible y devolución autorizada, denegada o completada. Enviar además correo por pago confirmado, documento disponible y devolución autorizada o completada. Ofrecer una bandeja propia con avisos leídos y no leídos.
- Generar una alerta interna a las 24 horas al responsable vigente, y alertar a las 36 horas y al vencer las 48 horas al responsable y al supervisor autorizado. Si falta asignación vigente, notificar al supervisor. Conservar el plazo inicial y excluir expedientes definitivamente cerrados.
- Revisar pendientes cada 60 segundos, deduplicar efectos mediante claves persistentes y recuperar trabajo tras reinicios. El correo admite hasta tres intentos, con reintentos tras uno y cinco minutos, fuera de las transacciones de negocio.
- Reusar el transporte configurado y Mailpit. Minimizar el contenido y auditar resultados efectivos, incluidos rechazo, incertidumbre y recuperación.

## Capabilities

### New Capabilities

- `workflow-notifications` define avisos del trámite, bandeja, alertas, escalamiento y auditoría de M06.

### Modified Capabilities

- `registro-civil-mvc-flows` incorpora el acceso a la bandeja de avisos propios.
- `paid-request-processing` vincula el plazo original con los hitos de comunicación de M06.
- `transactional-email` incorpora el despacho de correo operativo con un flujo separado del de identidad.

## Impact

- Conservar ASP.NET Core MVC, .NET 9, EF Core 9, una base física, ambos DbContext y sus historiales. El procesamiento en segundo plano se mantiene en el monolito con SQL.
- Alcance M06 y contratos de eventos de M03, M04 y M05 (RF-13/15/23/34, PD-03/08, RN-08/31/40/41, CT-20/21/23, PER-18/38). Quedan fuera identidad, OTP, recuperación de contraseña, infraestructura distribuida y backlog de mejoras manuales.
