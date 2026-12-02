# Propuesta — Identidad y correo V2

## Why

Identity ya gestiona usuarios, contraseñas, roles y bloqueo. El acceso ciudadano todavía emite una sesión tras la contraseña, el alta carece de cotejo y confirmación efectivos, y la recuperación solo muestra una respuesta. Este cambio habilita el ciclo de cuenta aprobado antes de ampliar los trámites.

## What Changes

- Validar DNI y fecha de emisión mediante RENIEC simulado, impedir duplicaciones concurrentes y conceder solo Ciudadano en el alta pública.
- Confirmar correo mediante enlace de propósito exclusivo con vigencia de 24 horas. Exigir DNI, contraseña y OTP para emitir una sesión ciudadana completa. Tras cinco intentos fallidos de OTP, bloquear el flujo durante 15 minutos y exigir DNI y contraseña para iniciar otro desafío. Mantener retorno local y políticas archivadas de autorización y propiedad.
- Entregar confirmación, OTP y recuperación mediante un adaptador de correo. Usar Mailpit local y dejar un proveedor autorizado configurable para Azure. La recuperación consume un token de 30 minutos y revoca sesiones anteriores. Aplicar 60 segundos de espera entre envíos de confirmación o recuperación por cuenta y propósito.
- Registrar resultados efectivos de identidad y entrega con la auditoría correlacionada existente. Validar proveedores habilitados por entorno y permitir que identidad arranque con OCR, SAT externo y firma oficial deshabilitados.
- Expirar en el servidor la sesión ciudadana al alcanzar 60 minutos sin actividad válida, con revocación previa preservada. Desacoplar del HTTP la búsqueda de elegibilidad y el SMTP de las solicitudes públicas de recuperación y reenvío. Verificar auditoría M01/M06 sin secretos.

| RF | Trazabilidad |
| --- | --- |
| RF-01 | RN-12/15/18, HU-13, CU-09, SEG-12, PER-04/07, CP-01 |
| RF-11 y RF-19 | RN-17, HU-08/13/16, CU-09, SEG-12/14, PER-06/08, CP-11/19 |
| RF-18 | RN-12, HU-15, CU-09, SEG-13, PER-05, CP-18 |
| RF-34 | RN-12/18/41, HU-13/15/16, CU-09, SEG-19, PER-05/07, CP-34 |
| RF-12 y RF-13 | RN-16/40, HU-08/17, CU-06/09, SEG-11/12, PER-43, CP-12/13 |

Aplican RNF-02/06/10/12 y DEC-07/09/12/13, con PD-05, PD-08 y PD-10. Se conserva el cambio archivado de seguridad.

## Capabilities

### New Capabilities

- `citizen-identity` — Registro, confirmación, acceso en dos pasos, recuperación y revocación de sesiones ciudadanas.
- `transactional-email` — Transporte de mensajes de identidad por proveedor seleccionado en servidor.

### Modified Capabilities

- `registro-civil-mvc-flows` — Entrada ciudadana por DNI y guardas de sesión completa.
- `integration-options` — Validación al inicio de los proveedores habilitados y sus credenciales, con independencia de integraciones heredadas inactivas.

## Impact

Afectará CuentaController, modelos y vistas de cuenta, composición Identity, PortalAccess, servicios M01/M06, auditoría y pruebas. Los cambios de datos se diseñan sobre IdentityDbContext y su historial, en la misma base física. La provisión institucional conserva su política vigente. El alcance deja los vínculos de expedientes heredados, solicitudes, pagos, digitalización, certificación, devolución e IA para sus cambios respectivos. No requiere nuevas dependencias NuGet para aprobar esta propuesta; proveedor de Azure y operación de Mailpit quedan sujetos a preparación autorizada.
