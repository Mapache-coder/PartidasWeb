# Propuesta de cambio PD-07 — Firma mediante botón único

Estado: pendiente de aprobación. No modificar todavía los documentos propietarios ni el código. Se propone reducir el alcance de la integración oficial para una demostración académica sin permisos institucionales.

## Contexto y opciones

La línea base vigente exige prueba con DNIe y lector (RF-06, RN-33, DEC-03). La interfaz UI-21 admite revisión y firma. El uso manual de ReFirma PDF es distinto de la integración automática. La integración web institucional de Firma Perú requiere credenciales de la entidad; no se presupone acceso a ReFirma Invoker ni a su entorno de pruebas.

- Opción A (recomendada para MVP): firma simulada explícita. Un botón ejecuta un acto de aprobación de prueba, genera un PDF marcado y registra evidencia. No crea firma digital criptográfica, no usa DNIe y no declara certificado válido.
- Opción B (ampliación técnica): mismo botón, firma PDF criptográfica con certificado autofirmado exclusivo de prueba y validación bajo confianza de prueba. No equivale a firma acreditada IOFE. Viabilidad, biblioteca/licencia y compatibilidad PDF a inspeccionar. La clave de prueba no se sube a Git ni se confunde con la clave personal del DNIe.
- Opción C (futura): integración oficial mediante proveedor autorizado; el botón invoca el firmador local, que puede exigir selección de certificado, PIN y confirmación. La clave personal permanece bajo control del titular. No se promete un flujo sin interacción.
- Alternativa independiente: prueba manual con DNIe y documento ficticio, fuera del flujo obligatorio de la demo si así se aprueba. No acreditar éxito hasta realizarla.

## Comportamiento candidato de UI-21

1. Mostrar documento preparado, identificador, estado, datos mínimos, etiqueta de entorno académico y acciones Observar / Firmar documento.
2. El firmante asignado revisa y confirma conscientemente mediante el botón. POST autenticado con protección antifalsificación, validación de rol, recurso, asignación, versión y pago confirmado; no confiar en valores del cliente.
3. M05 comprueba que no exista emisión ni devolución incompatible. Ejecutar proveedor de firma de prueba elegido mediante un contrato interno candidato `ISignatureProvider` y clave de idempotencia. No introducir microservicio ni otro proyecto web.
4. En A, producir PDF con leyenda visible «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL», identidad ficticia/identificador del firmante y fecha; registrar hash SHA-256 final, modo y evidencia de aprobación. El hash ayuda a verificar integridad respecto de una referencia confiable; no es una firma digital. En B, incorporar la leyenda antes de firmar, validar firma, correspondencia y confianza de prueba; calcular hash del resultado final.
5. Almacenar privado, comprobar recuperabilidad, publicar una sola emisión de prueba, notificar y actualizar solicitud. Si falla, mantener pendiente o estado de error recuperable; no declarar emisión completa ni habilitar descarga.
6. El QR identifica una emisión de demostración. La página pública debe indicar modo y «sin valor oficial»; nunca afirmar autenticidad legal o que el certificado DNIe fue verificado. Un QR por sí solo no valida los bytes de un PDF presentado.

## Seguridad y estados

- Mantener SOL-PENDIENTE-FIRMA hasta publicación durable; luego SOL-DISPONIBLE de prueba. Los estados de certificación pueden reutilizarse solo si el modo y la semántica de validación son inequívocos. Registrar resultado de simulación o criptografía de prueba por separado de firma oficial; no guardar `FirmaDigitalValida=true` para simulación.
- Configuración explícita de modo demo en servidor, no seleccionable por ciudadano, firmante ni petición HTTP; impedir habilitar proveedor simulado en ambiente institucional real. No sustituir silenciosamente un fallo de firma real por simulación.
- PDF y QR rotulados, auditoría actor/recurso/fecha/versión/modo/resultado/correlación; sin claves, PIN, secretos ni certificados personales innecesarios.
- Doble clic, concurrencia y reintentos no generan dos emisiones. Fallo de correo no revierte emisión válida de prueba. Revisión y observación se mantienen. Sin acceso a actas reales ni fondos reales.

## Aceptación candidata

| Caso | Resultado esperado |
| --- | --- |
| Firmante asignado, pago y versión válidos | Un PDF de prueba disponible y evento auditado. |
| Ciudadano, administrador sin facultad o firmante ajeno | Acceso denegado, sin efecto. |
| Versión obsoleta, pago incierto o devolución incompatible | No firmar ni publicar. |
| Doble clic o dos peticiones simultáneas | Una única emisión, resultado idempotente. |
| Fallo de proveedor, almacenamiento o persistencia | No habilitar descarga; reintento seguro. |
| PDF final alterado respecto al hash registrado | Bloquear entrega del archivo alterado; investigar. |
| QR de emisión simulada | Mostrar demostración sin valor oficial; no informar firma acreditada. |
| Certificado de prueba (si opción B aprobada) | Firma verificable bajo confianza de prueba; alteración rechazada; no confundir con IOFE. |
| Entorno institucional real | Proveedor simulado deshabilitado. |

## Impacto documental a reconciliar tras aprobación

- `README.md`, `requerimientos.md`, actores e historias relacionadas: nuevo alcance y ACT-07 como integración futura si corresponde.
- RF-06/RF-07/RF-27/RF-31; RN-11/RN-32/RN-33; CU-04; PN-08/09; SEG-17; ERR-20; RNF-07; auditoría, pruebas, trazabilidad y PD-07/VAL-10.
- UI-21, permisos de firmante, estados de certificación y emisión; preservar IDs y distinguir modo de firma.
- DEC-03, vistas C4, modelo de datos, contratos, almacenamiento, integraciones y despliegue; no duplicar servicios ni anticipar migraciones.

## Referencias oficiales consultadas

- RENIEC, ReFirma PDF: https://dsp.reniec.gob.pe/refirma_suite/pdf/web/main.jsf
- PCM, acceso institucional al firmador: https://www.gob.pe/institucion/pcm/pages/22273-solicitar-acceso-al-firmador-firma-peru-para-entidades-publicas
- PCM, definición y validez de firma digital: https://www.gob.pe/firmadigital
- PCM, acceso público al firmador manual: https://www.gob.pe/22272-generar-firma-digital

No se ha verificado acceso institucional, instalado software ni probado certificado. Esta propuesta no autoriza ejecutar firma real ni publicar documentos oficiales.
