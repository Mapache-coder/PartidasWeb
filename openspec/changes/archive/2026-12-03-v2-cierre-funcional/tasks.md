## 1. Identidad y sesiones

- [x] 1.1 Reutilizar la sesión persistente para personal municipal con límite de 30 minutos y mantener el ciudadano de 60. Verificar límites exactos, peticiones automáticas, revocación, concurrencia, reinicios y compatibilidad de sesiones previas (RF-12/19/29).
- [x] 1.2 Completar la consulta privada de perfil y el cambio autenticado de contraseña donde falten. Verificar propietario, antifalsificación, validadores, protección de datos registrales y revocación de credenciales previas (RF-12/18/19).
- [x] 1.3 Implementar aviso pasivo de dos minutos, continuación voluntaria y cierre. Verificar ausencia de renovación automática (RF-12).

## 2. Cambio seguro de correo

- [x] 2.1 Reutilizar desafíos y límites persistentes. Validar contraseña vigente, correo normalizado y disponibilidad. Generar un enlace de un solo uso por 30 minutos y mantener el buzón anterior hasta confirmar (RF-12/18/34).
- [x] 2.2 Garantizar consumo atómico, exclusión concurrente y unicidad al confirmar. Avisar al buzón anterior, revocar sesiones y credenciales temporales previas y auditar sin secretos. Probar entrega con Mailpit, reenvíos, expiración, reintentos y preservación de relaciones (RF-13/18/19/34).

## 3. Imposibilidad definitiva de emisión

- [x] 3.1 Reutilizar atención y supervisión para proponer y evaluar motivo y evidencia. Distinguir subsanación, denegación y decisión definitiva. Revalidar autorización y concurrencia con la recuperación de certificación y la publicación (RF-05/06/12/23/31).
- [x] 3.2 Emitir avisos internos y correo a partir del hecho definitivo y vincular, cuando proceda, con la devolución vigente. Verificar idempotencia, ausencia de efectos financieros automáticos, privacidad y conservación de archivos, plazos y cupos (RF-13/15/24/34).

## 4. Verificación

- [x] 4.1 Revisar regresiones de identidad, comunicaciones, preparación, firma, entregas y devolución. Si se justifica persistencia incremental, verificar compatibilidad en LocalDB desechable. Ejecutar compilación, OpenSpec estricto, validador documental y comprobación Git.

## Evidencia

- 21 pruebas dirigidas y de regresión aprobadas. Incluyen HTTP en loopback y LocalDB desechable, además de captura efectiva del enlace para el correo nuevo y del aviso al anterior en Mailpit temporal.
- Se verificaron vencimientos exactos por perfil, consultas sin renovación, continuación voluntaria protegida, revocación, perfil y contraseña, cuotas de envío, confirmación concurrente, unicidad y reutilización de enlaces.
- Se verificaron capacidad vigente y revocada, aviso con motivo público controlado, recuperación de intento privado de certificación, compatibilidad con subsanación y evaluación de devolución sin ejecución automática.
- Migraciones incrementales `20261203203115_FunctionalClosureIdentityV2` y `20261203203123_FunctionalClosureAttentionV2`, con historiales separados y modelos EF sin cambios pendientes. Compilación, OpenSpec estricto, validador documental y `git diff --check` correctos.
