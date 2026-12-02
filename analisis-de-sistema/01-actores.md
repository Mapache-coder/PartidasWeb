# 01. Actores del sistema — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** desarrollo-v2

**Estado:** especificación objetivo; no certifica funcionalidades implementadas. Referencia: `requerimientos.md`. Se conservan ACT-01 a ACT-08 del análisis anterior y se agregan nuevos actores sin renumerarlos. Las referencias RF, CU y SEG se reconciliarán al actualizar sus documentos.

## 1. Catálogo de actores

| ID | Actor | Tipo | Descripción | Acciones principales |
| --- | --- | --- | --- | --- |
| ACT-01 | Ciudadano / Solicitante | Principal | Persona registrada con identidad simulada y correo confirmado. | Registro, acceso en dos pasos, recuperación de contraseña, búsqueda, confirmación, pago, seguimiento, subsanación, descarga y consulta de devolución. |
| ACT-02 | Operador de Mesa de Partes / Registro Civil | Principal | Trabajador municipal autorizado para atender trámites asignados. | Localizar, digitalizar y verificar actas de los tres tipos, observar, preparar documentos, derivar a firma y solicitar devolución justificada. |
| ACT-03 | Registrador Civil / Firmante | Principal | Responsable autorizado para revisar y certificar documentos. | Revisar PDF, devolver por observación, firmar con DNIe y lector, verificar resultado y autorizar emisión según permisos. |
| ACT-04 | Administrador del sistema | Soporte | Responsable de configuración y supervisión. | Gestionar cuentas institucionales, roles, disponibilidad, tarifa, auditoría, indicadores y autorización de devoluciones. |
| ACT-05 | Pasarela SAT | Sistema externo simulado | Adaptador de recaudación sin dinero real. | Generar órdenes, simular confirmaciones y consultar transacciones. |
| ACT-06 | RENIEC | Sistema externo simulado | Adaptador de identidad con datos ficticios. | Validar DNI y fecha de emisión contra registros de prueba. |
| ACT-07 | Componente de firma digital | Sistema externo | Herramienta local de firma o integración autorizada, según disponibilidad. | Firmar PDF de prueba mediante DNIe y facilitar validación del resultado. |
| ACT-08 | Verificador público | Externo humano | Persona que dispone del código de verificación o QR de una emisión. | Consultar información mínima de autenticidad y estado, sin acceder al archivo registral completo. |
| ACT-09 | Visitante | Principal | Persona sin cuenta o sin sesión iniciada. | Consultar existencia de actas, tarifa, requisitos, chatbot y opciones de registro. |
| ACT-10 | Cajero SAT simulado | Soporte | Usuario institucional autorizado para registrar devoluciones ficticias. | Consultar código de barras, verificar beneficiario, importe y estado; registrar cobro único simulado. |
| ACT-11 | Proveedor de correo | Sistema externo | Servicio de entrega de correo transaccional. | Enviar confirmación de cuenta, código de acceso y enlace de recuperación. |
| ACT-12 | Proveedor de IA | Sistema externo | Modelo de Azure sujeto a acceso y cuotas; con mecanismo de respaldo. | Generar orientación basada en información autorizada; sin facultades administrativas. |

ACT-08 y ACT-09 son capacidades públicas que puede ejercer una misma persona; no requieren roles persistidos. El chatbot, la asignación automática y el almacenamiento son componentes internos, no usuarios humanos. SAT y RENIEC son fronteras lógicas simuladas en el MVP.

## 2. Responsabilidades y límites

- **ACT-01:** puede solicitar actas propias o de terceros permitidos; siempre se registra su identidad. Una copia y un pago independiente por solicitud, máximo tres solicitudes activas, tarifa única inicial S/ 13.40. No puede solicitar actas no indexadas ni acceder a documentos de otros solicitantes. Puede volver a descargar sus emisiones autorizadas.
- **ACT-02:** atiende solicitudes asignadas automáticamente; no modifica pagos ni firma por defecto. Digitaliza originales de nacimiento, matrimonio y defunción cuando corresponda. El OCR no es obligatorio. Registra motivos de observación o imposibilidad de emisión.
- **ACT-03:** revisa documentos preparados, incluidos los derivados automáticamente por estar verificados y aptos. No puede emitir sin firma válida ni entregar un documento distinto al preparado. PIN y clave privada permanecen fuera de la aplicación. La prueba con DNIe no equivale a una certificación municipal oficial.
- **ACT-04:** supervisa los plazos de dos días calendario y puede gestionar disponibilidad y configuración. No obtiene automáticamente facultades de firma o caja. La autorización administrativa de devolución y la reasignación justificada son propuestas de control.
- **ACT-10:** solo registra devoluciones previamente autorizadas; debe impedir doble uso del código, incluso ante concurrencia. No modifica importes ni genera pagos reales.
- **ACT-09 / ACT-08:** consulta limitada, sin exposición de PDFs, datos personales innecesarios ni búsquedas masivas.

## 3. Roles de autorización propuestos

| Actor | Rol lógico | Correspondencia anterior |
| --- | --- | --- |
| ACT-01 | Ciudadano | Cuenta ciudadana |
| ACT-02 | OperadorMesaPartes | OperadorMesaPartes |
| ACT-03 | Registrador | Registrador |
| ACT-04 | Administrador | Administrador |
| ACT-10 | CajeroSat | Nuevo |
| ACT-08, ACT-09 | Acceso anónimo limitado | Sin rol persistido |

Los nombres físicos deben verificarse contra el código Identity existente antes de modificarlo. Los proveedores externos no reciben roles ciudadanos. La autorización se comprueba en servidor por rol y recurso, no solo mediante visibilidad de botones. Las cuentas institucionales se aprovisionan mediante un mecanismo administrativo seguro.

## 4. Trazabilidad general

| Actor | Requisitos generales |
| --- | --- |
| ACT-01 | REQ-RC-01, REQ-RC-02, REQ-RC-08, REQ-RC-09, REQ-RC-12, REQ-RC-13, REQ-RC-15, REQ-RC-16, REQ-RC-17 |
| ACT-02 | REQ-RC-03, REQ-RC-05, REQ-RC-06, REQ-RC-14, REQ-RC-15 |
| ACT-03 | REQ-RC-07, REQ-RC-08, REQ-RC-14 |
| ACT-04 | REQ-RC-10, REQ-RC-11, REQ-RC-15, REQ-RC-18 |
| ACT-05 | REQ-RC-13 |
| ACT-06 | REQ-RC-01 |
| ACT-07 | REQ-RC-07 |
| ACT-08 | REQ-RC-08 |
| ACT-09 | REQ-RC-02, REQ-RC-17, REQ-RC-19 |
| ACT-10 | REQ-RC-16 |
| ACT-11 | REQ-RC-01 |
| ACT-12 | REQ-RC-17 |

Todos los actores autenticados y las operaciones de integración relevantes están sujetos a REQ-RC-10 (auditoría) y a las restricciones de seguridad correspondientes.

## 5. Decisiones pendientes

- Confirmar política de acceso a actas de terceros para un eventual entorno institucional real.
- Confirmar nombres físicos de roles, proveedor de correo y mecanismo definitivo de firma.
- Precisar permisos de reasignación y autorización de devoluciones en la futura matriz de permisos.
- Arquitectura confirmada: monolito modular con MVC en un único proyecto web. No cambia las responsabilidades de estos actores. La estructura técnica se detallará en la carpeta arquitectura.
