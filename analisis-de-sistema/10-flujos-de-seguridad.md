# 10. Flujos de Seguridad - MuniHuamanga

Esta vista complementa RF-01 y RF-11 a RF-13 con controles estandar de cuentas, sesiones, roles y auditoria basica.

| ID | Control | Flujo o decision | Evidencia |
| :--- | :--- | :--- | :--- |
| SEG-01 | Cuenta | Validar registro, credenciales, recuperacion y estado de la cuenta. | Resultado, fecha y correlacion. |
| SEG-02 | Sesion | Crear, renovar, cerrar y expirar sesiones. | Inicio, cierre y causa. |
| SEG-03 | Roles | Evaluar el rol antes de buscar, revisar, firmar, administrar o descargar. | Decision permitida o denegada. |
| SEG-04 | Auditoria | Registrar autenticacion, cambios de estado, acceso a actas y operaciones externas. | Actor, fecha, recurso, resultado y correlacion. |
| SEG-05 | Recuperacion | Invalidar credenciales anteriores al completar recuperacion de contraseña. | Solicitud, resultado y fecha sin guardar secretos. |
| SEG-06 | Incidente | Bloquear temporalmente la cuenta y derivar el caso a soporte autorizado. | Motivo, responsable y cierre. |

| ID | Condicion | Decision | Registro |
| :--- | :--- | :--- | :--- |
| SEG-07 | Cuenta activa y rol asignado. | Permitir la operacion solicitada. | Actor, recurso y correlacion. |
| SEG-08 | Cuenta inactiva o rol insuficiente. | Denegar sin revelar datos protegidos. | Motivo general y fecha. |
| SEG-09 | Recuperacion validada. | Activar nueva contraseña y cerrar sesiones previas. | Cuenta, resultado y fecha. |
| SEG-10 | Repeticion de fallos o acceso anomalo. | Bloquear temporalmente y alertar al administrador. | Evento, accion y responsable. |

```mermaid
flowchart TD
    solicitud[Solicitud protegida] --> cuenta[Validar cuenta y sesion]
    cuenta --> rol{Rol autorizado?}
    rol -- No --> denegar[Denegar y auditar]
    rol -- Si --> permitir[Permitir operacion]
    permitir --> evento[Registrar evento basico]
    cuenta --> recuperacion{Solicitud de recuperacion?}
    recuperacion -- Si --> validar[Validar recuperacion]
    validar --> renovar[Renovar contraseña y sesiones]
    recuperacion -- No --> rol
```
