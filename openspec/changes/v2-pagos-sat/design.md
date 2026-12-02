# Diseño

## Context

Los contratos CT-09/12/13/14 y citizen-requests separan la cotización, la asociación de orden y el hecho de pago verificado. M03 conserva el cupo y el plazo. M04 será el origen autorizado de los hechos financieros simulados en esta etapa.

## Goals / Non-Goals

Habilitar orden imprimible, caja simulada, consulta y evidencia financiera. Quedan fuera integraciones bancarias, liquidaciones, asignación, firma y devoluciones operativas.

## Decisions

- **Orden e impresión.** M04 toma de M03 el expediente y la cotización vigente de una copia por 13.40 PEN. Genera una referencia opaca única y la representa como Code 128, sin DNI, datos del titular ni importe codificado. La página privada, imprimible y marcada como simulación muestra la referencia legible y el importe histórico. Su autorización se verifica en servidor tanto al abrirla como al consultar su estado.
- **Caja.** Usar sesión institucional y concesión explícita para registrar pagos del Cajero SAT. Consultar por referencia y mostrar los campos mínimos para confirmar la operación. Toda escritura MVC exige antifalsificación. La caja obtiene el dato financiero y las guardas de SQL. El código impreso solo identifica la orden y el navegador no acredita ningún pago.
- **Persistencia.** En AuditoriaDbContext, conservar orden, importe y moneda históricos, estados, referencias únicas, hechos de pago y correlación. Proteger una orden por solicitud, un pago confirmado por orden y por expediente y las claves de idempotencia con restricciones SQL. Conservar los datos históricos y consultar la misma orden ante incertidumbre. Preparar una migración incremental con diagnóstico de colisiones y compatibilidad, sin convertir registros ambiguos ni inferir pagos.
- **Unidad de trabajo.** Coordinar M03 y M04 en una transacción SQL local compartida en la única base física. Definir una frontera interna donde se comparta la transacción con M03, conservando sus bloqueos por solicitante y suceso, y reevaluar el estado y la revisión antes de confirmar. La creación y asociación de la orden, y luego el pago ordinario y su efecto sobre el plazo, se confirman por parejas. Un fallo revierte ambos efectos del paso correspondiente. Un reintento idéntico recupera el resultado persistido.
- **Hechos y conciliación.** M04 entrega a M03 expediente, orden, referencia de transacción, resultado, importe, moneda, instante UTC y correlación. M03 fija una sola vez el plazo ordinario de 48 horas. Una respuesta incierta mantiene la orden y el cupo y exige consultar la misma referencia. Un cierre por ausencia definitiva exige evidencia suficiente al vencimiento. Una confirmación tardía auténtica se conserva para conciliación excepcional sin reactivar cupo ni trámite automáticamente. Distinguir el momento del hecho y su recepción.
- **Auditoría.** Correlacionar operaciones de ciudadano, cajero y transiciones internas con el resultado efectivo. Registrar solo actor interno, recurso permitido, instante y código seguro. Excluir datos de titular, DNI y el contenido completo de evidencias. Mantener la visibilidad de fallos de auditoría sin cambiar las decisiones de acceso.

## Risks / Trade-offs

| Decisión pendiente | Límite de esta propuesta |
| --- | --- |
| Vigencia de la orden y tratamiento al vencer | El cupo dura 15 minutos. Falta ratificar una vigencia propia de la orden, su relación operativa con la reserva y el disparador de revisión. El reloj por sí solo no acredita ausencia de pago. |
| Reemisión | Falta aprobar condiciones y autorización para emitir otra orden o referencia. Reimprimir conserva la misma referencia. |
| Anulación | Falta aprobar quién puede anular, causales, evidencia, efecto sobre cupo y tratamiento de la evidencia posterior. |
| Conciliación excepcional | Falta aprobar evidencia operativa suficiente, responsables y resolución final de los tardíos. Se mantienen las guardas vigentes sobre cupo, duplicidad y derivación. |

Validar el código de barras con un lector independiente, la autorización con HTTP y las carreras con conexiones SQL separadas en LocalDB desechable. Mantener solo el proveedor interno simulado.
