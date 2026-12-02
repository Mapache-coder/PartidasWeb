# 08. Casos de Uso - MuniHuamanga

| ID | Nombre | Actor principal | Precondicion | Flujo principal | Resultado | Historias / requisitos |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| CU-01 | Acceder y solicitar copia | ACT-01 | El ciudadano tiene cuenta o inicia autorregistro. | Registrar o recuperar acceso según SEG-12, buscar conforme a SEG-11 y confirmar datos para crear el expediente. | Expediente propio en Pendiente de Pago si se completa la solicitud. | HU-01, HU-02, HU-13, RF-01, RF-02, RF-03 |
| CU-02 | Procesar pago de tasa | ACT-01 / ACT-05 | Expediente propio en Pendiente de Pago y tasa vigente aplicable. | Crear o reutilizar la orden, confirmar el resultado con SAT y conciliar. | El expediente avanza una vez a En Revisión con pago confirmado y asociado. | HU-03, RF-03, RF-04, INT-RC-01 |
| CU-03 | Validar expediente y duplicidad | ACT-02 | La solicitud está pagada y el expediente está En Revisión. | Cotejar el acta, resolver alertas y registrar aprobación, observación subsanable o rechazo motivado. | Decisión trazable con responsable y fecha. | HU-04, HU-14, RF-03, RF-05, RF-14, RF-17 |
| CU-04 | Firmar, entregar y verificar | ACT-03 / ACT-01 / ACT-08 | Para emitir, la versión del expediente fue aprobada. | Preparar PDF/A con QR, firmar el artefacto final, validar firma, habilitar descarga autorizada y permitir verificación pública. | Documento final firmado, trazable y verificable. | HU-05, HU-06, RF-03, RF-06, RF-07, SEG-11 |
| CU-05 | Consultar reportes | ACT-02 / ACT-04 | El usuario tiene acceso a la operación y al ámbito del reporte. | Seleccionar período, estado y tipo de acta, calcular y exportar solo si está autorizado. | Consulta y exportación trazables con filtros y corte. | HU-07, RF-08, RF-09, RF-10, SEG-04 |
| CU-06 | Administrar acceso y auditoría | ACT-04 | El administrador está habilitado para la acción. | Gestionar cuenta, roles o baja lógica según SEG-12, o consultar eventos autorizados. Las operaciones protegidas aplican SEG-11. | Decisión registrada con actor, recurso, fecha y resultado. | HU-08, RF-01, RF-11, RF-12, RF-13 |
| CU-07 | Gestionar subsanación y alertas | ACT-01 / ACT-02 | Existe una observación subsanable. | Comunicar el motivo, evidencias y plazo, recibir la respuesta autorizada dentro del plazo y devolver el expediente a revisión. | Respuesta versionada o vencimiento identificado para tratamiento según AUD-14. | HU-09, HU-10, HU-11, RF-03, RF-14, RF-15 |
| CU-08 | Digitalizar y validar OCR | ACT-02 | Existe un original físico autorizado para escaneo o un archivo fuente autorizado. | Escanear si corresponde, validar la carga, procesar con Azure Functions, revisar resultados y aplicar RF-17 antes de confirmar. | Versión revisada con procedencia, integridad y decisión trazable. | HU-12, HU-14, RF-16, RF-17, REQ-RC-03 |

## Transiciones y decisiones del expediente

Los estados corresponden al catálogo de RF-03 y al [mapeo de persistencia](../arquitectura/mapeo-ef-core.md). Cada cambio aceptado conserva origen, destino, actor o sistema, fecha UTC y correlación. Los rechazos conservan el estado confirmado y registran el motivo.

| Origen | Evento y rol | Precondición | Destino o efecto | Evidencia de aceptación |
| --- | --- | --- | --- | --- |
| Inicio o Borrador | Confirmar solicitud, ACT-01 | Cuenta habilitada, acta accesible y datos requeridos válidos. | Pendiente de Pago. El alta puede partir de un borrador o crear directamente la solicitud confirmada. | Identificador de expediente propio y transición o alta registrada. |
| Pendiente de Pago | Confirmar pago, ACT-05 y plataforma | Pago SAT confirmado contra la orden y el expediente. | En Revisión. Pago rechazado o incierto conserva el estado. | Referencia de pago, correlación y un único avance. |
| En Revisión | Aprobar, ACT-02 | Expediente pagado, cotejo conforme y observaciones resueltas. | Habilita firma con evidencia de aprobación. El catálogo actual conserva En Revisión hasta la firma. La representación definitiva de la aprobación se valida en AUD-14. | Decisión, revisor, versión revisada y fecha. |
| En Revisión | Observar, ACT-02 | Inconsistencia corregible y requerimiento con plazo. | Subsanación con alerta al titular del expediente. | Motivo, evidencias requeridas, plazo y alerta asociados. |
| En Revisión | Rechazar, ACT-02 | Decisión fundamentada. | Registrar el resultado. El catálogo vigente carece de destino para rechazo definitivo. Su cierre y efectos se deciden en AUD-14. | Motivo, responsable y estado anterior disponibles para reconstruir la decisión. |
| Subsanación | Responder, ACT-01 | Expediente propio, plazo vigente y evidencias requeridas. | En Revisión con nueva versión. | Versión, fecha de recepción y alerta de cambio. |
| Subsanación | Vence el plazo | No existe respuesta válida al cierre del plazo. | La entrega tardía queda fuera del flujo ordinario. Registro Civil decide cierre, ampliación o reapertura en AUD-14. | Fecha de vencimiento, historial intacto y decisión de tratamiento identificada. |
| En Revisión | Firmar, ACT-03 con ACT-07 | Aprobación vigente sobre la versión a firmar y respuesta de firma válida. | Firmado. Un fallo mantiene el estado previo y la evidencia de aprobación. | Firma, documento final, hash, certificado y correlación. |
| Firmado | Registrar entrega | Existe un documento firmado disponible y la entrega cumple el disparador autorizado. | Entregado. La especificación MVC permite descarga autorizada en Firmado y Entregado. El disparador exacto de entrega se decide en AUD-14. | Evento y fecha de entrega, documento y recurso asociado. |

El servicio de persistencia también admite Borrador a En Revisión y Pendiente de Pago a Subsanación. Registro Civil debe confirmar si corresponden a excepciones admitidas y qué evidencia exigiría cada una. El flujo ordinario exige pago confirmado antes de revisión y una decisión de revisión antes de subsanar. Véase [OpenSpec de persistencia](../openspec/specs/registro-civil-persistence/spec.md) y [OpenSpec de flujos MVC](../openspec/specs/registro-civil-mvc-flows/spec.md).

## Pago y conciliación

La plataforma obtiene el importe y moneda de la tarifa municipal aplicable al concepto y a la fecha de creación de la orden. Registra el concepto, la regla tarifaria aplicada y el importe junto con la referencia de orden. La tarifa oficial, su vigencia y el tratamiento de excepciones requieren la aprobación de AUD-17. Los estados y datos intercambiados están en el [contrato SAT](../arquitectura/contratos-integracion-datos.md#contrato-sat).

| Resultado SAT | Efecto en el expediente | Criterio verificable |
| --- | --- | --- |
| Confirmado y coincidente | Avanzar una vez a En Revisión cuando referencia, expediente, importe y moneda coinciden. | Repetir la confirmación de la misma orden conserva un pago y un avance. |
| Rechazado | Mantener Pendiente de Pago y mostrar el estado de la orden. | El historial conserva referencia, resultado y motivo comunicado sin datos sensibles. |
| Pendiente, desconocido o sin respuesta | Mantener Pendiente de Pago y consultar la misma orden antes de repetir una operación de cobro. | El reintento reutiliza la clave de idempotencia cuando corresponde. La ausencia de confirmación nunca adelanta el expediente. |
| Diferencia entre orden y confirmación | Mantener el estado previo hasta validar la diferencia con Tesorería. | La discrepancia queda correlacionada para revisión y el expediente no avanza por ese resultado. |
| Expiración o cancelación reportada | Mantener el expediente sin avance automático. | Conservar el resultado y tratar reemisión o cierre según la política que se apruebe en AUD-17. |
| Conciliado | Cerrar el control financiero con evidencia SAT. | La conciliación contrasta orden, resultado e importe y registra diferencias. El cierre financiero no repite el avance del expediente. |

## Firma, descarga y verificación pública

| Paso | Acción y precondición | Evidencia y tratamiento alternativo |
| --- | --- | --- |
| Preparar | Con la aprobación vigente, asignar la referencia pública de verificación y generar el PDF/A con el QR incorporado. | Identificar versión y vincular la referencia al expediente y al artefacto preparado. |
| Firmar y validar | El registrador solicita firma PKI sobre el PDF/A que contiene el QR. Validar la respuesta, integridad del artefacto firmado y certificado según EXT-12 y la política que confirme AUD-18. | Conservar el documento final, hash, referencia de certificado, resultado y correlación. Si falla o vence el tiempo de espera, conservar la aprobación, registrar el incidente y consultar la operación antes de un reintento autorizado. |
| Habilitar descarga | Publicar la descarga protegida cuando la firma es válida y el estado es Firmado o Entregado. | Una descarga autorizada devuelve el artefacto final sin regenerarlo. Un expediente ajeno o sin firma válida no permite descarga. AUD-14 fija el evento de entrega. |
| Verificar | Usar el QR para consultar autenticidad y estado del documento asociado. | Una referencia válida devuelve autenticidad y estado. Una referencia desconocida, inválida o no habilitada recibe un resultado genérico de verificación no satisfactoria. La respuesta pública omite DNI, nombres, expediente y acceso al archivo. AUD-18 confirma el contrato de verificación. |

## Origen de actas, carga y revisión OCR

| Tipo | Origen y alcance | Campos candidatos para validar con Registro Civil |
| --- | --- | --- |
| Matrimonio | Digitalización física prevista en REQ-RC-03. | Clave, titulares, fecha de matrimonio e identificadores que figuren en el original. |
| Defunción | Digitalización física prevista en REQ-RC-03. | Clave, titular, fecha de defunción e identificador que figure en el original. |
| Nacimiento | Está incluido en la búsqueda y el trámite. El contrato técnico admite el tipo. La fuente registral y el alcance de digitalización u OCR se deciden en AUD-19. | Clave, titular, fecha de nacimiento e identificador que figure en el original, sujetos a catálogo aprobado. |

La ficha de carga por tipo debe indicar origen permitido, formatos, tamaño máximo, número de páginas y criterios de legibilidad e integridad. AUD-19 registra los valores y campos pendientes de aprobación. El [contrato OCR](../arquitectura/contratos-integracion-datos.md#contrato-ocr---azure-functions) define `expectedFields`, confianza, versión y resultado.

| Escenario | Resultado verificable |
| --- | --- |
| Original disponible | Escanear cuando corresponda. Asociar el archivo aceptado al acta con origen, hash, fecha y operador según ALM-01. |
| Formato, integridad o límite de carga incumplido | Aplicar ERR-05 antes de enviar a OCR. Informar cuál condición debe corregirse y conservar el expediente sin confirmar datos nuevos. |
| Campo ilegible, ausente o de confianza insuficiente | Conservar fuente, resultado y versión técnica. Solicitar nueva digitalización o transcripción revisada. Un campo obligatorio sin validar impide confirmar el acta. |
| Revisión por campo | Comparar valor propuesto con el original. Registrar aceptación, corrección o ausencia permitida según catálogo, con revisor, fecha y versión. La confianza del OCR no sustituye la revisión. |

## Reportes y alertas

Las reglas siguientes sirven como criterios de revisión. AUD-20 registra su aprobación, la zona institucional de corte y el formato de exportación. El informe identifica filtros, zona, inicio inclusivo, fin exclusivo, fecha de corte y versión del cálculo. Se excluyen datos de prueba, registros fuera del ámbito autorizado y efectos duplicados de reintentos.

| Indicador | Cálculo propuesto | Ejemplo para revisión |
| --- | --- | --- |
| Volumen | Contar expedientes únicos confirmados en el intervalo según tipo de acta. Excluir borradores. | Para un día en America/Lima, una confirmación a las 00:00 del día cuenta y una a las 00:00 del siguiente queda fuera. |
| Estado | Agrupar los expedientes seleccionados por su último estado confirmado al corte. | Si una solicitud queda En Revisión antes del corte y se firma después, cuenta en En Revisión para ese corte. |
| Pagos | Contar órdenes confirmadas únicas y sumar importes confirmados por moneda. Identificar las conciliadas por separado como subconjunto. | Una orden de 20 confirmada dos veces por reintento suma 20 una sola vez. Si se concilia, sigue siendo un único pago. |
| Tiempo de trámite | Medir desde la confirmación del pago hasta la firma para expedientes con ambos eventos. Informar tamaño de muestra y media en el período de firma. | Dos intervalos de 2 y 4 horas producen una media de 3 horas, con muestra de 2. Una solicitud aún sin firma queda fuera de esa media. |

La exportación exige permiso específico y conserva el ámbito, filtros y corte de la consulta, con columnas permitidas por perfil. El esquema y el formato final se aprueban en AUD-20. La auditoría distingue consulta, exportación y denegación según SEG-04.

CU-07 asocia la alerta al expediente propio y muestra motivo, acción requerida y plazo al ingresar a la plataforma. La respuesta versionada y los cambios de estado conservan el historial según RF-14 y RF-15. Ver o no ver la alerta no modifica el estado ni el plazo. AUD-20 registra la decisión sobre eventos que generan alertas y su ciclo de lectura.
