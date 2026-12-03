# Decisiones aprobadas — MiPartida Digital V2

**Estado:** alcance objetivo aprobado por el responsable en la conversación del 1 de diciembre de 2026 (hora Perú). **Rama:** `desarrollo-v2`. **Evidencia del estado anterior:** auditoría estática de Codex, commit `812f93e`, sin cambios ni ejecución de pruebas. Este registro prevalece sobre propuestas anteriores contradictorias para la demostración; no acredita implementación. Conservar 01–03 como antecedentes y enlazarlos a este registro.

## Línea base

Monolito modular ASP.NET Core MVC, un proyecto web `PartidasWeb`, ocho módulos M01–M08, un despliegue; reutilizar `PartidasWeb.sln` y `PartidasWeb.Tests`. Una BD física por entorno, SQL Server local y Azure SQL en nube; archivos privados separados. Mantener .NET 9 y EF Core 9 para la demostración restringida de un día, con datos exclusivamente ficticios. No autorizar producción ni exposición pública indiscriminada con runtime sin soporte. No migrar a .NET 10 en este cambio. SAT y RENIEC simulados, una copia por solicitud, tarifa nacional inicial S/ 13.40, sin dinero real ni documentos oficiales. RF-10 exportación y RF-16 OCR permanecen diferidos.

## 1. Decisiones ratificadas

| ID | Decisión aprobada | Criterio objetivo de aceptación |
| --- | --- | --- |
| PD-01 | Menor carga activa, desempate por mayor tiempo sin asignación y atención por vencimiento. | Personal elegible y disponible; una asignación activa por etapa; cola durable si no hay personal; comprobar empate y concurrencia. |
| PD-02 | Reserva de 15 minutos; máximo tres solicitudes activas; liberar al emitir, cancelar sin pago o completar devolución. | Contar reservas vigentes y trámites activos; no liberar por mera autorización de devolución; no exceder tres por concurrencia; conciliar antes de cerrar una orden incierta. |
| PD-03 | 48 horas consecutivas desde el pago confirmado; alertas a las 24 y 36 horas. | Guardar instante inicial y fecha límite una vez; no reiniciar plazo por subsanación; vencimiento alerta, no cancela. |
| PD-04 | Administrador autoriza, cajero SAT registra una sola vez, código Code 128. | Autorización motivada, beneficiario verificado, importe histórico, consumo único y exclusión con emisión incompatible; simulación sin dinero. |
| PD-05 | OTP de 6 dígitos, 5 minutos, 5 intentos, reenvío 60 segundos; recuperación 30 minutos; contraseña mínima 12 caracteres. | Correo confirmado y segundo paso para sesión ciudadana completa; token de recuperación de un solo uso; revocar sesiones anteriores; no revelar cuentas ni secretos. |
| PD-06 | Demo de 100 a 200 actas ficticias y aproximadamente 75 % digitalizadas. Perfil separado de 1.000 para capacidad. Clave tipo/número/año y búsqueda pública mínima. | Conservar 134 actas y 100 PDF privados. Acta independiente, restricción única de clave, consulta pública con datos mínimos y aptitud comprobada por separado. Ver [perfiles y cobertura](../analisis-de-sistema/19-datos-de-prueba.md#2-perfiles-de-datos-de-prueba). |
| PD-07 | Firma simulada mediante un botón; sin DNIe ni ReFirma obligatorios. | Un firmante asignado puede aprobar y producir una sola emisión privada marcada de prueba; sin afirmación de firma criptográfica ni oficial. |
| PD-08 | Mailpit local, correo real autorizado en Azure, IA con FAQ de respaldo. | Correo de autenticación obligatorio y sin bypass; fallo IA no bloquea trámites; proveedor y recursos reales pendientes de verificación. |
| PD-09 | 50 usuarios virtuales; p95 menor a 2 s; WCAG 2.2 AA como objetivo; RPO 1 h y RTO 2 h. | Medir carga seleccionada, accesibilidad y recuperación en ambiente aislado; registrar evidencia, no garantizar cumplimiento sin pruebas. |
| PD-10 | Una base de datos y conservar los dos DbContext e historiales existentes. | `IdentityDbContext` y `AuditoriaDbContext` usan una BD física por entorno; preservar migraciones, snapshots e historiales; comprobar destinos reales de ejecución y diseño antes de migrar. |

## 2. Semántica de firma de demostración (PD-07)

Sustituye el requisito de firma DNIe obligatoria del MVP en RF-06, RN-11, RN-33 y DEC-03. El firmante sigue siendo un perfil autorizado y asignado; el nombre del botón es «Firmar documento». El servidor realiza aprobación simulada, no firma digital. La revisión y observación motivada permanecen. No se requiere lector, PIN, certificado, ReFirma ni integración oficial. Certificado de prueba y prueba manual DNIe no son entregables obligatorios; se difieren, sin acreditar éxito.

- POST autenticado, antifalsificación, autorización por rol/recurso/asignación, versión vigente, pago confirmado y ausencia de devolución incompatible. M05 es dueño de certificación; coordinar con M03 y M04.
- PDF ficticio preparado con QR de emisión y leyenda visible «FIRMA SIMULADA — DEMOSTRACIÓN ACADÉMICA — SIN VALOR OFICIAL». Registrar evidencia de aprobación, modo SIMULADO, identificador interno del firmante, fecha, versión y correlación; no imitar sellos ni certificados reales.
- Hash SHA-256 de bytes finales, no del nombre o referencia del archivo. Almacenar privado, comprobar recuperabilidad e integridad y publicar una única emisión. Hash no equivale a firma digital. No fijar indicadores de firma criptográfica válida para este modo.
- Doble clic/reintento idempotente; fallo de almacenamiento o persistencia no publica. Una vez publicado, M03 libera cupo y M06 notifica; fallo de aviso no revierte emisión. QR público muestra estado y modo de demostración con datos mínimos, sin titular ni descarga pública. Verificar un archivo arbitrario es otra operación, no implícita al QR.
- El proveedor se selecciona en servidor, nunca por un parámetro de usuario; solo habilitado para demo controlada. Proveedor oficial futuro condicionado a autorización y nueva especificación. No usar simulación como sustituto silencioso de un fallo real.

## 3. Límites y pendientes residuales

La aprobación de PD-01..10 no aprueba automáticamente cada parámetro propuesto anteriormente. Conservarlos como pendientes explícitos, no inventar valores ni bloquear la reconciliación documental por ellos.

| Referencia | Detalle pendiente / propuesta no ratificada |
| --- | --- |
| PD-01 | Definición exacta de carga por etapa, desempate final determinista, cadencia de despacho, condiciones de reasignación. |
| PD-02 | Política de pago tardío y reserva incierta; prohibición de duplicado activo de la misma acta y autoridad de cambiar tarifa no ratificadas expresamente. Mantener S/ 13.40 y no otorgar permiso PER-42 definitivo. |
| PD-03 | Diseño de alertas y escalamiento, calendario de ejecución y tratamiento de casos no emitibles; no extender automáticamente plazo. |
| PD-04 | Caducidad, anulación/reemisión de código y recuperación; mantener cupo hasta devolución completada. Si se anula una devolución no cobrada, el cupo sigue ocupado. |
| PD-05 | Confirmación 24 h, inactividad 60/30 min, límites acumulados de reenvío/abuso y factor institucional adicional no ratificados. No desactivar protecciones existentes. |
| PD-06 | La distribución de 700 aptas corresponde a la planificación del perfil de capacidad. Su generación queda pendiente. |
| PD-07 | Biblioteca PDF, QR, licencia, nombres de estados/contratos y PoC del modo simulado. |
| PD-08 | Proveedor real de correo, modelo IA, cuotas, región, plan Azure y presupuesto USD 10 no ratificados; comprobar disponibilidad. |
| PD-09 | Umbrales adicionales de fallos <1 % y disponibilidad 99.5 %, duración y mezcla de carga, método de medición no ratificados. |
| PD-10 | Nombres de esquemas/tablas, estrategia concreta de migración y destino efectivo; conservar modelo objetivo y no ejecutar migraciones. |

La reconciliación podrá adoptar decisiones de redacción y trazabilidad que no cambien reglas; reportar los demás detalles como pendientes. Los parámetros de seguridad no aprobados requieren diseño seguro en la propuesta de implementación, no omisión del control.

## 4. Control de cambios

Aprobación documental no equivale a implementación. Preservar identificadores y antecedentes. Actualizar los documentos propietarios según 05, mediante las instrucciones 06. No modificar C#, Razor, dependencias, migraciones ni base de datos en esta etapa. OpenSpec heredado se inspecciona y se prepara un plan de cambios; las especificaciones vigentes no se presentan como ya implementadas en V2. No archivar automáticamente ni eliminar historial.
