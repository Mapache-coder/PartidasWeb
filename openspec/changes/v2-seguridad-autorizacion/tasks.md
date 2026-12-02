# Tareas — Seguridad y autorización V2

## 1. Políticas y catálogo

- [ ] 1.1 Separar las políticas de ciudadano, trabajador, firmante y administrador por capacidad. Verificar que una cuenta con la facultad aplicable puede ejercerla y que los demás perfiles quedan bloqueados en el acceso directo. Conservar acceso anónimo al login y respuesta genérica de credenciales inválidas (RF-12, CP-12).
- [ ] 1.2 Proteger listado y detalle privado, así como GET y POST de alta y edición, con la concesión aplicable y protección antifalsificación en escrituras. Cubrir un alta y una edición autorizadas, roles sin concesión, versión obsoleta, pérdida de permiso y escritura sin antifalsificación. Comprobar que los rechazos conservan los datos (RF-12, PER-21/22, CP-12).
- [ ] 1.3 Impedir que la solicitud ciudadana heredada escriba el catálogo por una ruta alternativa. Comprobar que una operación inseparable queda indisponible sin filas nuevas ni cambios parciales. Si existe un recorrido seguro con acta existente, verificar también su continuidad (RF-12, RN-16).

## 2. Recursos privados

- [ ] 2.1 Aplicar propiedad de sesión a seguimiento y subsanación y, si existe descarga habilitada, a su acceso. Verificar acceso propio y denegación para datos ajenos con respuesta indistinguible de un recurso no disponible para esa persona (RF-12, RN-34, CP-12).
- [ ] 2.2 Aplicar las guardas de capacidad, asignación y etapa a bandeja y decisiones internas existentes. Verificar un recurso asignado mediante datos ficticios y la denegación de recurso ajeno, asignación ausente o expirada, y perfil institucional incompatible (RF-12, SEG-11).

## 3. Consulta pública de emisión

- [ ] 3.1 Separar el contrato de consulta pública de la revisión institucional. Sustituir el resultado heredado por el mensaje neutral mientras falte evidencia de emisión. Verificar respuestas equivalentes ante referencia ausente, inválida, desconocida o heredada y ante acta con OCR validado sin emisión (RF-27, CP-27).
- [ ] 3.2 Actualizar el acceso visible a «Consultar emisión» y minimizar la respuesta pública y la búsqueda de existencia ya expuesta. Verificar tanto la presentación como los datos de respuesta con visitante y usuario autenticado. Comprobar la ausencia de nombres, DNI, datos internos, enlaces privados y acciones institucionales en esos contratos públicos (RF-27, RN-34, PER-01/02).

## 4. Auditoría de resultados

- [ ] 4.1 Correlacionar denegaciones previas a MVC y resultados de catálogo, recursos privados y consulta pública. Verificar éxito confirmado, rechazo antes de la acción, rechazo sin excepción y resultado neutral. Inspeccionar registros por duplicados, secretos y datos personales innecesarios (RF-13, RN-40, CP-13).
- [ ] 4.2 Tratar el fallo del registro de auditoría con diagnóstico minimizado y correlacionado. Verificar que la denegación subsiste y que una escritura de negocio no confirmada carece de evento de éxito (RF-13, RNF-10).

## 5. Verificación integrada

- [ ] 5.1 Revisar la matriz de accesos de extremo a extremo con visitante, dos ciudadanos ficticios y perfiles de trabajador, firmante, administrador y mantenedor con concesión explícita. Verificar rutas MVC, efectos persistidos, equivalencia de respuestas públicas y resultados de auditoría en una instancia aislada con datos ficticios. Registrar evidencia por CP-12, CP-13 y CP-27 para revisión (RF-12/13/27).
