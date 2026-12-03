# Diseño

## Context

Los contratos CT-09/12/13/14 y citizen-requests separan la cotización, la asociación de orden y el hecho de pago verificado. M03 conserva el cupo y el plazo. M04 será el origen autorizado de los hechos financieros simulados en esta etapa.

## Goals / Non-Goals

Habilitar orden imprimible, caja simulada, consulta y evidencia financiera. Quedan fuera integraciones bancarias, liquidaciones, asignación, firma y devoluciones operativas.

## Decisions

- **Orden e impresión.** M04 toma de M03 el expediente y la cotización vigente de una copia por 13.40 PEN. Genera una referencia opaca única y la representa como Code 128, sin DNI, datos del titular ni importe codificado. La página privada, imprimible y marcada como simulación muestra la referencia legible y el importe histórico. Su autorización se verifica en servidor tanto al abrirla como al consultar su estado.
- **Caja.** Usar sesión institucional y concesión explícita para registrar pagos del Cajero SAT. Consultar por referencia y mostrar los campos mínimos para confirmar la operación. Toda escritura MVC exige antifalsificación. La caja obtiene el dato financiero y las guardas de SQL. El código impreso solo identifica la orden y el navegador no acredita ningún pago.
- **Persistencia.** En AuditoriaDbContext, conservar orden, importe y moneda históricos, estados, referencias únicas, hechos de pago y correlación. Proteger una orden sin anular por solicitud, un cobro por orden y por expediente y las claves de idempotencia con restricciones SQL. La migración incremental agrega tablas V2 y conserva los pagos heredados. Si una solicitud V2 tiene datos financieros heredados, la emisión se bloquea para revisión.
- **Unidad de trabajo.** Coordinar M03 y M04 en una transacción SQL local compartida en la única base física. Definir una frontera interna donde se comparta la transacción con M03, conservando sus bloqueos por solicitante y suceso, y reevaluar el estado y la revisión antes de confirmar. La creación y asociación de la orden, y luego el pago ordinario y su efecto sobre el plazo, se confirman por parejas. Un fallo revierte ambos efectos del paso correspondiente. Un reintento idéntico recupera el resultado persistido.
- **Hechos y conciliación.** M04 entrega a M03 expediente, orden, referencia de transacción, resultado, importe, moneda, instante UTC y correlación. M03 fija una sola vez el plazo ordinario de 48 horas. Una respuesta incierta mantiene la orden y el cupo y exige consultar la misma referencia. Un cierre por ausencia definitiva exige evidencia suficiente al vencimiento. Una confirmación tardía auténtica se conserva para conciliación excepcional sin reactivar cupo ni trámite automáticamente. Distinguir el momento del hecho y su recepción.
- **Auditoría.** Correlacionar operaciones de ciudadano, cajero y transiciones internas con el resultado efectivo. Registrar solo actor interno, recurso permitido, instante y código seguro. Excluir datos de titular, DNI y el contenido completo de evidencias. Mantener la visibilidad de fallos de auditoría sin cambiar las decisiones de acceso.

## Decisiones adicionales aprobadas

- **Vigencia, reimpresión y reemisión.** Toda orden vence con la reserva original. La reimpresión recupera su referencia. La reemisión requiere una nueva clave tras anulación definitiva con ausencia de pago verificada. Conserva las órdenes anteriores, el expediente, el cupo y el vencimiento. SQL impone una sola orden sin anular por expediente.
- **Anulación y vencimiento.** Caja exige rol CajeroSat y concesión CajaSatPago. El simulador interno es la fuente de evidencia. Para una orden sin intento, se verifica en una transacción que no exista un cobro ni incertidumbre. Al simular una respuesta incierta, se conserva el resultado interno verificable y la reserva permanece ocupada hasta conciliar la misma orden. El proceso de vencimiento revisa periódicamente los casos con ausencia comprobable y omite casos inciertos.
- **Conciliación tardía.** Los cobros con respuesta incierta conservan referencia única, instante UTC e importe histórico de su orden. Si se acreditan después de vencer, se registran como excepcionales y quedan disponibles para el futuro módulo de devoluciones. No se inicia el plazo ni se reabre la solicitud.
- **Evidencia histórica recibida.** Caja recibe comprobantes sellados por el proveedor interno mediante Data Protection del portal para el propósito exclusivo de recibos SAT simulados. La entrada no emite comprobantes ni registra cobros. M04 comprueba la orden histórica y los datos del recibo bajo el bloqueo de la solicitud. El contrato M03 registra el hecho con la referencia única existente y marca la conciliación excepcional, incluso si hubo reemisión o cierre. El futuro módulo de devoluciones podrá recuperar ese hecho con la referencia de la orden y el importe histórico.

## Risks / Trade-offs

La resolución posterior de cobros tardíos y la devolución son responsabilidad de cambios futuros. La provisión de la concesión de caja es una operación administrativa explícita.

Validar el código de barras con un lector independiente, la autorización con HTTP y las carreras con conexiones SQL separadas en LocalDB desechable. Mantener solo el proveedor interno simulado.
