# Propuesta

## Why

Los cobros simulados confirmados de solicitudes sin solución y la evidencia acreditada de cobros tardíos requieren una resolución financiera trazable. La devolución debe conservar el cobro y el expediente originales, incluso cuando el expediente ya está cerrado.

## What Changes

- Registrar solicitudes de devolución con motivo, evidencia privada y vínculo con el cobro acreditado. Usar el importe histórico y verificar al beneficiario en servidor.
- Separar la evaluación por un administrador con concesión explícita de la ejecución por un Cajero SAT autorizado y distinto del aprobador. Permitir autorización o denegación motivada.
- Ofrecer al beneficiario autorizado una orden simulada con Code 128 opaco de uso único, vigente siete días calendario. Permitir recuperar e imprimir el mismo código. Reemitir solo tras invalidarlo y comprobar que la devolución sigue autorizada y sin ejecución confirmada o incierta.
- Conciliar evidencia auténtica de cobros tardíos sin reabrir expedientes, sustituir órdenes vigentes ni reiniciar plazos. Liberar el cupo si sigue ocupado y solo al completar la devolución. Proteger las emisiones y los documentos publicados.
- Ofrecer consulta privada del estado al ciudadano propietario y conservar historial y auditoría. Todas las operaciones financieras siguen siendo simuladas.
- Devolver el importe total acreditado una sola vez por cobro. Reevaluar denegaciones únicamente con nueva evidencia y preservar las decisiones anteriores. El administrador autorizado concilia cobros tardíos acreditados por el SAT simulado.

## Capabilities

### New Capabilities

- `simulated-sat-refunds` regula evaluación, autorización, orden, ejecución y seguimiento privado de devoluciones simuladas.

### Modified Capabilities

- `citizen-requests` precisa el efecto de la devolución completada sobre el expediente y el cupo.
- `simulated-sat-payments` entrega evidencia acreditada de cobro tardío a la conciliación de devoluciones.
- `simulated-certification-delivery` establece la exclusión entre devolución y publicación incompatibles.

## Impact

- M04 posee la devolución, M03 conserva el expediente y el cupo, y M05 protege la emisión. Trazabilidad PD-02/04/07, RF-13/24–26, RN-36–40 y CT-15/16.
- Conservar .NET 9, EF Core 9, ASP.NET Core MVC, una base física y los dos DbContext e historiales. Preservar `MiPartidaDigitalV2_Demo`, sus datos y documentos.
- Las mejoras de las pruebas manuales quedan fuera del incremento y se registran en [el backlog](../../../preparacion-openspec/backlog-pruebas-manuales.md).
