# Tareas — Seguridad y autorización V2

## 1. Políticas y catálogo

- [x] 1.1 Separar las políticas de ciudadano, trabajador, firmante y administrador por capacidad. Verificar que una cuenta con la facultad aplicable puede ejercerla y que los demás perfiles quedan bloqueados en el acceso directo. Conservar acceso anónimo al login y respuesta genérica de credenciales inválidas (RF-12, CP-12).
- [x] 1.2 Proteger listado y detalle privado, así como GET y POST de alta y edición, con la concesión aplicable y protección antifalsificación en escrituras. Cubrir un alta y una edición autorizadas, roles sin concesión, versión obsoleta, pérdida de permiso y escritura sin antifalsificación. Comprobar que los rechazos conservan los datos (RF-12, PER-21/22, CP-12).
- [x] 1.3 Impedir que la solicitud ciudadana heredada escriba el catálogo por una ruta alternativa. Comprobar que una operación inseparable queda indisponible sin filas nuevas ni cambios parciales. Si existe un recorrido seguro con acta existente, verificar también su continuidad (RF-12, RN-16).

## 2. Recursos privados

- [x] 2.1 Aplicar propiedad de sesión a seguimiento y subsanación y, si existe descarga habilitada, a su acceso. Verificar acceso propio y denegación para datos ajenos con respuesta indistinguible de un recurso no disponible para esa persona (RF-12, RN-34, CP-12).
- [x] 2.2 Aplicar las guardas de capacidad, asignación y etapa a bandeja y decisiones internas existentes. Verificar un recurso asignado mediante datos ficticios y la denegación de recurso ajeno, asignación ausente o expirada, y perfil institucional incompatible (RF-12, SEG-11).

## 3. Consulta pública de emisión

- [x] 3.1 Separar el contrato de consulta pública de la revisión institucional. Sustituir el resultado heredado por el mensaje neutral mientras falte evidencia de emisión. Verificar respuestas equivalentes ante referencia ausente, inválida, desconocida o heredada y ante acta con OCR validado sin emisión (RF-27, CP-27).
- [x] 3.2 Actualizar el acceso visible a «Consultar emisión» y minimizar la respuesta pública y la búsqueda de existencia ya expuesta. Verificar tanto la presentación como los datos de respuesta con visitante y usuario autenticado. Comprobar la ausencia de nombres, DNI, datos internos, enlaces privados y acciones institucionales en esos contratos públicos (RF-27, RN-34, PER-01/02).

## 4. Auditoría de resultados

- [x] 4.1 Correlacionar denegaciones previas a MVC y resultados de catálogo, recursos privados y consulta pública. Verificar éxito confirmado, rechazo antes de la acción, rechazo sin excepción y resultado neutral. Inspeccionar registros por duplicados, secretos y datos personales innecesarios (RF-13, RN-40, CP-13).
- [x] 4.2 Tratar el fallo del registro de auditoría con diagnóstico minimizado y correlacionado. Verificar que la denegación subsiste y que una escritura de negocio no confirmada carece de evento de éxito (RF-13, RNF-10).

## 5. Verificación integrada

- [x] 5.1 Revisar la matriz de accesos de extremo a extremo con visitante, dos ciudadanos ficticios y perfiles de trabajador, firmante, administrador y mantenedor con concesión explícita. Verificar rutas MVC, efectos persistidos, equivalencia de respuestas públicas y resultados de auditoría en una instancia aislada con datos ficticios. Registrar evidencia por CP-12, CP-13 y CP-27 para revisión (RF-12/13/27).

## Evidencia de verificación

Se ejecutaron 12 pruebas filtradas de seguridad MVC, vistas, Identity y opciones. Resultado: 12 aprobadas. Las pruebas MVC levantaron un host local con Identity y EF Core en memoria, claves efímeras y datos ficticios.

| Criterio | Evidencia en SecurityWorkflowTests |
| --- | --- |
| CP-12 | Alta y edición con concesión explícita, rechazo por antifalsificación o versión obsoleta, revocación con cookie vigente, propiedad de recurso y asignaciones ficticias activas, vencidas y ausentes. |
| CP-13 | Éxito confirmado, rechazo previo a MVC, rechazo sin excepción, consulta neutral y fallo de persistencia de auditoría con diagnóstico correlacionado. |
| CP-27 | Respuesta pública equivalente para referencias ausentes, inválidas, desconocidas y heredadas, incluida un acta con OCR validado sin emisión. Se comprobó la minimización para visitantes y cuentas autenticadas. |

La implementación desplegable mantiene la bandeja sin asignaciones hasta que exista una fuente durable. Los expedientes heredados requieren un vínculo de identidad acreditado en servidor. La suite MVC usa una base en memoria; la verificación relacional del catálogo se registra a continuación. El despliegue queda fuera de esta evidencia.

## 6. Correcciones de la verificación

- [x] 6.1 Reconciliar el requisito de navegación con RF-30 y comprobar la incorporación de los deltas sin perder escenarios base.
- [x] 6.2 Distinguir duplicidad de la clave registral de otros errores, conservar el formulario y registrar el rechazo. Verificar la ruta MVC y la colisión real de dos altas en una base LocalDB desechable.

| Tipo de evidencia | Resultado |
| --- | --- |
| Implementación | Comprobación previa excluye el acta editada. Solo los errores SQL de unicidad que identifican la tabla y el índice registral se traducen a duplicado. Las entidades del guardado fallido se separan del contexto; la auditoría persiste en un ámbito independiente. |
| MVC y EF en memoria | 12 aprobadas. Alta exitosa; alta y edición duplicadas con HTTP 409, conservación de datos, edición con clave propia, versión obsoleta, auditoría como rechazo y error ajeno a unicidad clasificado como error. Se conservan las pruebas de seguridad. |
| SQL Server relacional | 1 aprobada en `(localdb)\MSSQLLocalDB`, catálogo nuevo `PartidasWeb_RegistryTest_ea63c8de5235423983e1cacef9e880d1`. Dos altas llegaron a guardar la misma clave: una tuvo éxito y quedó un único expediente asociado. Se verificó el rowversion generado por SQL, el rechazo de la versión antigua y la propagación de la unicidad de otro índice como error. El fixture eliminó únicamente el catálogo que creó. |
| Documental | Validación estricta y documental aprobadas. La incorporación simulada conserva los escenarios base y la navegación de emisión según RF-30, sin exigir el tema heredado. El conflicto histórico de Razor queda registrado aparte. |
