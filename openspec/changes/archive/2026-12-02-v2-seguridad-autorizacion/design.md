# Diseño — Seguridad y autorización V2

## Context

`Program.cs` agrupa trabajador, registrador y administrador en la política de Mesa de Partes. `RegistroCivilController` hereda la política ciudadana para el CRUD y el detalle. `MvcWorkflowServices` mezcla solicitud con alta registral, usa el expediente como referencia de verificación y obtiene la supuesta validez del OCR. El filtro global actual decide éxito por ausencia de excepción y actúa después de invocar la acción. La auditoría estática y VAL-08/16 delimitan la evidencia disponible. [Propuesta](proposal.md)

## Goals / Non-Goals

**Objetivos**

- Aplicar guardas en los puntos de entrada y en el acceso a datos del recurso, con decisiones comprobables y un contrato público de emisión mínimo.
- Usar el monolito, Identity y las tablas e historiales existentes. Concentrar autorización y observabilidad en los módulos responsables sin crear infraestructura adicional.

**Fuera del diseño**

- El alta del catálogo independiente, el origen definitivo de asignaciones, la certificación completa, la entrega de PDF y el QR definitivo corresponden a cambios posteriores.
- El cambio reutiliza la autenticación disponible. La confirmación, el OTP y la administración integral de permisos tienen su propio alcance.

## Decisions

### 1. Políticas por operación y evaluación del recurso

Registrar políticas explícitas en el servidor y separar accesos de trabajador, firmante, administrador y ciudadano. Reutilizar Identity para la identidad de sesión. La política de entrada limita perfiles y facultades; el servicio propietario comprueba propiedad, concesión o asignación, etapa y versión según la operación. Aplicar las guardas a GET y POST, incluida la lectura del formulario de edición. La visibilidad de enlaces refleja el permiso después de resolverlo en servidor.

| Operación | Guarda efectiva |
| --- | --- |
| Seguimiento y subsanación ciudadana | Identidad de sesión y expediente propio. Para columnas heredadas, resolver la correspondencia desde la cuenta autenticada y exigir un vínculo inequívoco. |
| Bandeja y acciones internas existentes | Capacidad de la etapa y asignación comprobable cuando proceda. Si falta una fuente de asignación confiable, mantener la operación restringida. |
| Listado y detalle privados del catálogo | Permiso de consulta y alcance documentado, o necesidad de una asignación autorizada. Ser titular del acta o tener rol ciudadano no concede acceso al detalle interno. |
| Alta y edición de actas | Personal con concesión explícita de mantenimiento y alcance aplicable. Revalidar autorización y antifalsificación al guardar, y comprobar la versión observada en ediciones. |
| Firma, administración y auditoría | Autorizar por capacidad. El rol administrativo no concede firma, caja ni mantenimiento registral por sí mismo. Este cambio protege las operaciones que existan; la provisión definitiva sigue las decisiones pendientes. |

Mantener comprobaciones de recurso en la consulta o el comando del módulo y validar el estado vigente antes de confirmar escrituras. Un conflicto de versión conserva el último cambio confirmado. Denegar de forma uniforme los recursos ajenos o inexistentes que el usuario carece de permiso para conocer. La alternativa de autorizar por controlador o mediante los enlaces visibles deja sin comprobar el recurso y las rutas alternativas.

### 2. Contener la escritura registral indirecta

Revisar las entradas que alcanzan creación o edición de actas. En el recorrido heredado de solicitud, bloquear antes del primer guardado si no puede mantenerse el trámite sin escribir el catálogo. Preservar las lecturas y operaciones ciudadanas que cumplen sus guardas. Rehabilitar el recorrido solo cuando exista un camino autorizado que seleccione un acta existente sin mutarla. Desacoplar la FK o agregar un sistema nuevo de cupos en este cambio mezclaría el cierre de seguridad con la transición de persistencia aprobada para otro incremento.

### 3. Separar consulta pública y revisión interna

Mantener una entrada pública compatible con los enlaces que deban conservarse, renombrada en la navegación como «Consultar emisión». La ruta pública se limita a un resultado de RF-27 y no comparte modelo de respuesta con revisión interna. Por ahora devuelve el resultado neutral para toda referencia sin fuente confiable, incluido el identificador de expediente heredado. Resolver ese resultado sin consultar actas, titulares u OCR para inferir si una referencia existe.

Las decisiones de Mesa de Partes quedan detrás de políticas institucionales y de recurso propias. Si el mismo espacio de rutas MVC se conserva por compatibilidad, separar las acciones y sus autorizaciones. Los modelos públicos llevan solo datos expresamente permitidos y omiten valores sensibles incluso en errores u objetos de presentación. Un futuro adaptador de emisión deberá usar el registro de M05; la evidencia de finalización del OCR o una marca visual no podrá satisfacer ese contrato.

### 4. Auditar la decisión y el resultado confirmado

Combinar un punto de captura para rechazos de autorización antes de MVC con el resultado explícito de operaciones alcanzadas en MVC o en el servicio. Ambos comparten una correlación por solicitud. Registrar el resultado de negocio en el punto que lo conoce: una redirección o un retorno sin excepción no acredita éxito. Evitar eventos duplicados del mismo resultado entre capas.

Reutilizar `AuditoriaDbContext` y los resultados existentes `Exito`, `Rechazo` y `Error`. Registrar «sin emisión verificable» como resultado propio de la consulta, sin atribuir validez documental. Usar un identificador interno seguro que quepa en el campo persistido, o una representación determinista del identificador interno con suficiente entropía y longitud controlada. No usar DNI, nombres, recortes de identificadores ni datos crudos de la consulta. Guardar la operación y una referencia interna autorizada o una etiqueta de recurso redactada. Registrar fallos de auditoría por un canal diagnóstico minimizado, sin convertir una denegación en acceso ni confirmar un éxito que no ocurrió.

## Risks / Trade-offs

- **Interrupción temporal de la solicitud heredada.** Si el flujo acoplado es el único disponible, informar la indisponibilidad y evitar escrituras parciales. Documentar las rutas afectadas en la revisión del cambio.
- **Asignaciones o concesiones inexistentes en el modelo actual.** Aplicar denegación por defecto y comprobar las rutas positivas con datos ficticios y facultades explícitas. No otorgar acceso general al personal para sostener una pantalla.
- **Resultados dispares entre capas o registros sensibles.** Usar clasificación explícita de eventos, límites de campos y comprobación de registros emitidos. Mantener una sola respuesta pública cuando falte evidencia de emisión.
- **Solapamiento con deltas históricos.** Este cambio preserva los escenarios base de sus requisitos modificados. La resolución de los deltas de Razor y de otras capacidades se revisará antes de sincronizar.

## Migration Plan

Implementar primero guardas de servidor y cerrar la ruta alternativa de escritura. Cambiar después la consulta y su presentación, y completar auditoría y verificaciones en una instancia aislada con datos ficticios. El diseño previsto conserva esquema, contextos e historiales. Si se revierte una versión más adelante, mantener las rutas afectadas restringidas hasta contar con una versión que preserve las guardas y el resultado neutral.

## Open Questions

- PD-06 conserva pendiente la autoridad de concesión, el alcance fino del mantenimiento y los campos autorizados de búsqueda. En el incremento los casos sin concesión o política verificable permanecen restringidos.
- El nombre final de las políticas y la representación exacta del identificador interno de auditoría son decisiones de implementación, sujetas a las restricciones del esquema existente. La fuente definitiva de emisión queda en RF-06/07.
