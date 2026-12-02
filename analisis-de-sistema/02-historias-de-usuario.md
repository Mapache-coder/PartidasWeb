# 02. Historias de usuario — MiPartida Digital

Versión 2.0. Alcance objetivo de `desarrollo-v2`. No acredita implementación. Referencias principales: `requerimientos.md` y `01-actores.md`. Se conservan HU-01 a HU-14; HU-12 queda diferida. Las referencias RF, CU, RNF y SEG heredadas deberán reconciliarse al actualizar sus documentos; los REQ-RC corresponden al catálogo vigente.

## 1. Historias de usuario

| ID | Actor | Quiero | Para | Criterio de aceptación principal | Referencias |
| --- | --- | --- | --- | --- | --- |
| HU-01 | ACT-01, ACT-09 | Buscar actas mediante criterios autorizados. | Confirmar existencia antes de pagar. | Se muestran coincidencias mínimas permitidas; no se expone el PDF ni actas restringidas. Sin coincidencia indexada no se habilita solicitud ni pago. | REQ-RC-02; RF-02, CU-01, SEG-11 |
| HU-02 | ACT-01 | Seleccionar una partida y confirmar sus datos sin redactar solicitud. | Iniciar el trámite directamente. | Se registra solicitante, acta, una copia y tarifa S/ 13.40; se crea una solicitud pendiente de pago y se valida máximo tres activas en total, incluso concurrentemente. | REQ-RC-12, REQ-RC-13; RF-03, CU-01 |
| HU-03 | ACT-01 | Pagar cada partida mediante SAT simulado. | Habilitar atención. | El servidor valida importe y confirmación; una transacción no se procesa dos veces. Sin pago confirmado no se deriva a atención. | REQ-RC-13, REQ-RC-14; RF-04, CU-02 |
| HU-04 | ACT-02 | Revisar las solicitudes pagadas que me asignaron. | Verificar que puedan emitirse. | Se registra aprobación, observación o imposibilidad motivada; si no existe solución se evalúa devolución. Las actas aptas derivadas directamente a firma no requieren esta revisión. | REQ-RC-06, REQ-RC-14, REQ-RC-16; RF-05, CU-03 |
| HU-05 | ACT-03 | Revisar y firmar un PDF de prueba con DNIe y lector. | Demostrar certificación digital. | Solo firmante autorizado; se comprueba firma, certificado, integridad y correspondencia con el PDF preparado. No se almacena PIN ni clave privada. | REQ-RC-07; RF-06, CU-04 |
| HU-06 | ACT-01 | Descargar y volver a descargar mi PDF emitido. | Obtener la copia solicitada. | Solo el solicitante autorizado accede al archivo firmado e íntegro; QR incorporado antes de firmar; no se cobra por redescarga. | REQ-RC-08; RF-07, CU-04 |
| HU-07 | ACT-02, ACT-04 | Consultar indicadores operativos según mis permisos. | Supervisar el servicio. | Filtros, periodo y cálculo identificables; reportes de volumen, estados y plazos; acceso auditado. Exportación sujeta a definición posterior. | REQ-RC-18, REQ-RC-10; RF-08, RF-09, RF-10, CU-05 |
| HU-08 | ACT-04 | Gestionar cuentas institucionales, roles y revisar auditoría. | Mantener permisos adecuados. | Operaciones protegidas y auditadas; no se aceptan roles desde registro público; administrar no concede firma ni caja automáticamente. | REQ-RC-10, REQ-RC-11; RF-11, RF-12, RF-13, CU-06 |
| HU-09 | ACT-02 | Registrar observaciones subsanables. | Corregir inconsistencias sin reiniciar. | Motivo y acción requerida registrados; ciudadano recibe alerta; política de plazo de subsanación pendiente sin extender automáticamente el plazo general. | REQ-RC-06, REQ-RC-09, REQ-RC-15; RF-14, RF-15, CU-07 |
| HU-10 | ACT-01 | Presentar correcciones solicitadas. | Continuar mi trámite. | Solo el solicitante autorizado responde; evidencia versionada, retorna a revisión sin nuevo pago. | REQ-RC-06, REQ-RC-09; RF-14, CU-07 |
| HU-11 | ACT-01 | Ver alertas y acciones requeridas. | Conocer el siguiente paso. | Las notificaciones internas permanecen disponibles aunque no se consulten, sin depender de correo para los estados del trámite. | REQ-RC-09; RF-15, CU-07 |
| HU-12 | ACT-02 | Revisar campos extraídos por OCR. | Acelerar captura. | Diferida: si se incorpora OCR, mostrar fuente y confianza y exigir revisión humana. El MVP funciona sin OCR. | REQ-RC-04; RF-16, CU-08 |
| HU-13 | ACT-01 | Registrarme y recuperar contraseña mediante correo. | Crear y recuperar acceso sin acudir a la oficina. | Identidad contrastada con RENIEC simulado; correo confirmado; recuperación mediante enlace temporal de un solo uso, respuesta genérica y nueva contraseña gestionada por Identity. | REQ-RC-01; RF-01, CU-01, SEG-12 |
| HU-14 | ACT-02 | Distinguir duplicados exactos de coincidencias de titulares. | Evitar duplicar actas. | Clave registral única impide confirmar duplicado exacto; coincidencia no exacta exige revisión sin fusión automática. | REQ-RC-05; RF-17, CU-03, CU-08 |
| HU-15 | ACT-01 | Confirmar mi correo electrónico. | Activar mi cuenta. | Sin correo confirmado no se permite solicitar; token válido activa una sola cuenta; token inválido no activa. | REQ-RC-01 |
| HU-16 | ACT-01 | Verificar mi acceso con un código enviado al correo. | Proteger mi cuenta. | Contraseña válida no crea sesión completa antes del código correcto; código expirado o reutilizado no concede acceso; intentos limitados. | REQ-RC-01 |
| HU-17 | ACT-01 | Solicitar partidas propias o de terceros permitidos. | Obtener documentos que necesito. | Se diferencia titular de solicitante y registra quién solicita; no se habilita una partida restringida. | REQ-RC-12 |
| HU-18 | ACT-02 | Recibir solicitudes automáticamente. | Evitar distribución manual. | Solo personal habilitado recibe asignación; queda trazabilidad y si nadie está disponible permanece en cola. | REQ-RC-14 |
| HU-19 | ACT-03 | Recibir directamente documentos digitalizados, verificados y aptos. | Reducir tiempos. | Pago confirmado y documento apto permiten preparación y derivación automática; documento no apto requiere trabajador. | REQ-RC-14, REQ-RC-07 |
| HU-20 | ACT-02 | Localizar, escanear y cargar actas físicas de cualquier tipo. | Atender solicitudes y reutilizar el archivo. | Se conserva original privado, metadatos, hash y versión; solo tras verificación queda apto. | REQ-RC-03 |
| HU-21 | ACT-01 | Consultar estado, historial y plazo de mis solicitudes. | Saber cuándo recibiré la partida. | Solo ve sus trámites; fecha límite de dos días calendario desde pago confirmado; disponibilidad del PDF se refleja en el estado. | REQ-RC-15, REQ-RC-08 |
| HU-22 | ACT-02, ACT-03, ACT-04 | Identificar trámites próximos a vencer. | Priorizar atención. | Se calcula plazo desde pago; vencimiento genera alerta y no elimina ni cancela automáticamente el trámite. | REQ-RC-15 |
| HU-23 | ACT-02 | Registrar imposibilidad de emitir una partida pagada. | Iniciar devolución excepcional. | Se registra motivo y evidencia, se vincula al pago y se somete a autorización; no se genera devolución de un pago inexistente. | REQ-RC-06, REQ-RC-16 |
| HU-24 | ACT-04 | Autorizar una devolución justificada. | Separar aprobación y cobro. | Propuesta: únicamente responsable autorizado aprueba; importe coincide con pago y se genera una orden única con código de barras. | REQ-RC-16 |
| HU-25 | ACT-01 | Descargar mi orden de devolución. | Presentarla en caja SAT simulada. | Orden autorizada identifica beneficiario, importe y código; documento marcado como prueba sin valor monetario. | REQ-RC-16 |
| HU-26 | ACT-10 | Verificar y registrar una devolución simulada. | Impedir doble cobro. | Se valida beneficiario, importe y estado en servidor; dos intentos concurrentes solo permiten un registro exitoso. | REQ-RC-16 |
| HU-27 | ACT-08 | Verificar una emisión mediante QR o código. | Consultar autenticidad y estado. | Se muestra información mínima, sin acceso al acta completa; código desconocido o emisión anulada no se presenta como válida. | REQ-RC-08 |
| HU-28 | ACT-09, ACT-01 | Consultar al chatbot sobre requisitos, tarifa y plazos. | Recibir orientación. | Respuestas basadas en contenido autorizado; no aprueba, paga ni firma; si falla IA existe orientación de respaldo. | REQ-RC-17 |
| HU-29 | ACT-04 | Configurar tarifa y disponibilidad del personal. | Adaptar la operación. | Tarifa inicial única S/ 13.40; cambios autorizados y auditados no alteran pagos históricos; disponibilidad afecta asignaciones nuevas. | REQ-RC-18, REQ-RC-11 |
| HU-30 | ACT-09, ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | Usar una interfaz morada, clara u oscura. | Navegar cómodamente desde diferentes dispositivos. | Vistas adaptables y legibles en ambos temas; cambiar tema no modifica permisos ni datos de negocio. | REQ-RC-19 |
| HU-31 | ACT-03 | Devolver un PDF observado para corrección. | Evitar emitir documentos incorrectos. | Se registra motivo y se devuelve a preparación; no se habilita descarga hasta nueva revisión y firma válida. | REQ-RC-06, REQ-RC-07 |
| HU-32 | ACT-01 | Consultar el resultado y comprobante de mi pago. | Confirmar que se registró correctamente. | Solo consulta sus pagos; muestra importe histórico y estado confirmado por proveedor simulado; fallo o incertidumbre no se presenta como éxito. | REQ-RC-13 |

## 2. Escenarios transversales prioritarios

| Escenario | Dado | Cuando | Entonces |
| --- | --- | --- | --- |
| E-01 | Ciudadano con tres solicitudes activas | Intenta iniciar otra | Se rechaza sin crear cobro ni exceder cupo. |
| E-02 | Dos peticiones concurrentes por el último cupo | Se procesan | Solo una reserva válida puede prosperar. |
| E-03 | Pago confirmado y acta apta | Se determina ruta | Se prepara PDF y deriva a firmante sin revisión ordinaria del operador. |
| E-04 | Pago confirmado y acta física | Se determina ruta | Se asigna trabajador o queda en cola. |
| E-05 | PDF con firma inválida o no correspondiente | Se intenta emitir | No se entrega; se registra incidente. |
| E-06 | Orden de devolución utilizada | Se intenta cobrar otra vez | Se deniega sin segundo registro exitoso. |
| E-07 | Usuario sin segundo paso válido | Intenta acceso protegido | No obtiene sesión completa. |
| E-08 | Correo no registrado en recuperación | Se solicita enlace | Respuesta pública genérica, sin revelar existencia de cuenta. |
| E-09 | Acta no indexada | Ciudadano intenta solicitar | Se bloquea pago y se orienta a Registro Civil. |
| E-10 | Usuario sin permiso sobre documento | Intenta descarga | Se deniega y se registra evento relevante. |

## 3. Prioridad y decisiones pendientes

- HU-12 queda fuera del MVP. Las demás historias corresponden al alcance objetivo; el núcleo de identidad, búsqueda, pago, atención, firma, entrega y devolución tiene prioridad sobre reportes y chatbot.
- HU-24 describe la aprobación administrativa propuesta, no una política institucional confirmada. La separación de caja y autorización debe consolidarse en la matriz de permisos.
- No se fijan todavía duración de códigos, expiración de órdenes, algoritmo de menor carga, clave registral definitiva, plazo de subsanación ni proveedor de correo/IA. Consultar PD-01 a PD-10 de `requerimientos.md`.
- Dos días calendario es la decisión aprobada; 48 horas consecutivas es la interpretación operativa propuesta.
- Los identificadores RF, CU, SEG heredados permanecen como referencias de migración. No deben interpretarse como requisitos actualizados hasta reconciliar sus archivos.
- Todas las operaciones relevantes se sujetan a REQ-RC-10, REQ-RC-11 y requisitos de seguridad; pruebas con datos ficticios, SAT y RENIEC simulados. No se incorporan tarifas internacionales.
