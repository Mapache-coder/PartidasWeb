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
| SEG-07 | Cuenta activa, rol autorizado y permiso sobre el recurso. | Permitir la operación en el estado correspondiente. | Actor, recurso y correlación. |
| SEG-08 | Cuenta inactiva, rol insuficiente o recurso fuera del ámbito autorizado. | Denegar con respuesta genérica que no confirme la existencia de un recurso protegido. | Motivo general y fecha. |
| SEG-09 | Recuperacion validada. | Activar nueva contraseña y cerrar sesiones previas. | Cuenta, resultado y fecha. |
| SEG-10 | Repeticion de fallos o acceso anomalo. | Bloquear temporalmente y alertar al administrador. | Evento, accion y responsable. |
| SEG-11 | Permiso por recurso | Aplicar la matriz de acceso en cada operación. | Escenario autorizado y denegado para el mismo recurso. |
| SEG-12 | Ciclo de cuenta | Verificar el perfil y estado en alta, acceso, recuperación y baja. | Resultado correlacionado sin secretos. |

## Matriz de acceso por recurso

| Operación | Actor | Recurso y condición | Datos o efecto permitido |
| --- | --- | --- | --- |
| Buscar actas | ACT-01, ACT-02 | Coincidencia autorizada para el solicitante o para el ámbito de trabajo del operador. | Referencia y campos mínimos aprobados para elegir la coincidencia. Los nombres completos, identificadores de titulares y otros datos se muestran solo si la matriz institucional los autoriza. La lista de campos y la posible consulta anónima quedan en AUD-13. |
| Consultar, pagar o subsanar | ACT-01 | Expediente propio identificado por la relación con su cuenta y estado apropiado a la acción. | Estado, alertas, datos de pago y evidencias correspondientes al expediente. Un identificador de expediente ajeno recibe la respuesta genérica de SEG-08. |
| Revisar, digitalizar y observar | ACT-02 | Acta o expediente dentro de su ámbito autorizado. | Acta fuente, evidencias de revisión y acciones de CU-03, CU-07 y CU-08. |
| Firmar | ACT-03 | Expediente aprobado y versión identificada. | Acceso al documento a firmar y a la evidencia de aprobación. |
| Descargar | ACT-01 | Expediente propio en Firmado o Entregado. | PDF/A firmado. Una persona autenticada sin autorización recibe la respuesta de SEG-08. |
| Verificar QR | ACT-08, ACT-01 | Referencia pública de verificación. | Solo resultado de autenticidad y estado según CU-04. La referencia pública no concede descarga. |
| Gestionar cuentas o revisar auditoría | ACT-04 | Acción administrativa y recurso expresamente autorizados. | Gestionar roles y cuentas o consultar eventos en su ámbito. El rol administrativo no implica permiso sobre actas o firma. |

## Ciclo de la cuenta

| Operación | Regla | Resultado alternativo o evidencia |
| --- | --- | --- |
| Alta ciudadana | Validar datos mínimos y unicidad del identificador. Si la política aprobada requiere RENIEC, aplicar INT-RC-02 antes de dar por verificada la identidad. | Si la consulta falla o es no concluyente, mantener la verificación pendiente, registrar resultado y correlación y usar el reintento o canal de contingencia aprobado. |
| Alta y acceso institucional | El alta y la asignación de roles requieren autorización administrativa. En acceso se valida usuario institucional, contraseña, cuenta y rol. | Perfil incompatible o cuenta inactiva recibe respuesta genérica. |
| Acceso ciudadano | Usar un identificador ciudadano admitido y contraseña. | RF-01 parte de DNI/CE. El controlador actual registra DNI y admite búsqueda de usuario por correo para acceso. AUD-16 registra la decisión sobre documentos y credenciales admitidos. |
| Recuperación | Verificar control del canal aprobado antes de cambiar la contraseña y cerrar sesiones previas al completar el cambio. | Respuesta pública uniforme para cuentas existentes y desconocidas. El controlador actual recibe correo y registra la solicitud. La revisión de código no encontró envío ni restablecimiento en esa acción. Canal y verificación pendientes en AUD-16. |
| Baja lógica | Registrar solicitud del titular o motivo administrativo, verificar autorización, deshabilitar acceso y cerrar sesiones según SEG-02. Conservar el vínculo histórico con expedientes y auditoría. | El responsable autorizado, las condiciones de rehabilitación y la retención aplicable se validan en AUD-16 y AUD-22. |

El canal de recuperación de cuenta se decide en AUD-16. Las alertas de trámite de RF-15 se muestran en pantalla.

## Evidencia y consulta de auditoría

ACT-04 consulta eventos solo dentro del ámbito autorizado en SEG-11. El registro conserva fecha UTC, actor o servicio, operación, referencia de recurso, resultado y correlación. Se usan referencias y códigos de motivo. Se omiten contraseñas, tokens, documentos completos, identificadores personales completos y valores de filtros que revelen esos datos.

| Operación | Resultado esperado en auditoría |
| --- | --- |
| Consultar reporte autorizado | Registrar reporte, versión de regla, período y filtros operativos permitidos, más resultado de la consulta. |
| Exportar reporte autorizado | Registrar evento de exportación, reporte, filtros, corte y referencia de salida, con actor y resultado. |
| Denegar consulta o exportación | Registrar operación intentada, resultado denegado y motivo general. Omitir contenido del recurso en la respuesta. |
| Cambio de estado o subsanación | Registrar origen, destino, versión y referencia a la decisión o evidencia. El documento completo se conserva en su repositorio autorizado. |
| Autenticación e integración | Registrar resultado, sistema, código cuando corresponda y correlación. La retención se aprueba en AUD-20 y AUD-22. |

```mermaid
flowchart TD
    solicitud[Solicitud protegida] --> cuenta[Validar cuenta y sesion]
    cuenta --> rol{Cuenta rol y recurso autorizados?}
    rol -- No --> denegar[Denegar y auditar]
    rol -- Si --> permitir[Permitir operacion]
    permitir --> evento[Registrar evento basico]
    recuperacion[Solicitud de recuperacion] --> validar{Verificacion concluida?}
    validar -- Si --> renovar[Cambiar contraseña y cerrar sesiones previas]
    validar -- No --> pendiente[Conservar acceso sin cambios y registrar resultado]
```
