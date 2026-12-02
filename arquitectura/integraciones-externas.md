# Integraciones externas — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2` | **Estado:** diseño objetivo.

## 1. Alcance y catálogo

Actualiza EXT-01 a EXT-12 originales. Los adaptadores son componentes internos del monolito, no microservicios. SAT y RENIEC son simuladores controlados, no sistemas institucionales conectados. Firma se realiza localmente; el servidor prepara, valida y publica. Correo es necesario para identidad; IA externa es opcional con respaldo funcional. No hay endpoints institucionales ni credenciales reales. Aplicar CT-01/12–16/17–22/26, DEC-02/03/04/12 y SEG-19/20.

| ID | Integración | Modalidad demo | Propietario | Datos mínimos / contrato |
| --- | --- | --- | --- | --- |
| EXT-01 | RENIEC | Simulador interno SQL | M01 | DNI ficticio y fecha emisión; coincidencia y correlación (CT-01). |
| EXT-02 | SAT | Simulador interno | M04 | Orden, importe PEN, resultado, referencia, conciliación (CT-12–16). |
| EXT-03 | Firma digital | Herramienta local y DNIe; validador servidor | M05 | PDF preparado/firmado, hash, certificado y resultado (CT-17–19). |
| EXT-04 | Azure Functions OCR | Diferido RF-16 | M02 | Futuro original/versionado; sin provisión ni dependencia MVP. |
| EXT-13 | Correo | Mailpit local candidato; SMTP/API autorizado para demo Azure | M06 | Destino, plantilla, referencia a desafío, correlación (CT-20/21). |
| EXT-14 | IA | Azure OpenAI/Microsoft Foundry si disponible; respaldo local | M07 | Pregunta general y conocimiento aprobado; respuesta minimizada (CT-22). |
| EXT-15 | Almacenamiento | Directorio local / Azure Blob Storage privado | Infraestructura | Ref opaca, bytes, hash, resultado (CT-26). |

## 2. Controles comunes heredados

| ID | Control | Aplicación |
| --- | --- | --- |
| EXT-05 | Autenticación | Secretos fuera de Git; HTTPS y autenticación de proveedor; identidad administrada donde sea compatible. |
| EXT-06 | Correlación e idempotencia | CorrelationId y claves de operación en cambios; referencia única por proveedor; resultado repetido no duplica efectos. |
| EXT-07 | Timeout/reintento | Diferenciar consulta segura de mutación; reintentos acotados con backoff y jitter, persistir trabajos; no repetir cobros inciertos. |
| EXT-08 | Errores | Clasificar funcional, técnico, ambiguo, inválido y duplicado; mostrar código seguro, no payload ni stack. |
| EXT-09 | Auditoría | Actor, integración, operación, fecha UTC, resultado y correlación; minimizar PII y no registrar secretos, OTP, PIN, URLs firmadas ni documentos. |

Timeouts candidatos: 5 s para consultas breves, 15 s para correo/IA, transferencia de archivos según tamaño con cancelación y límite propio. Máximo 3 intentos automáticos para fallos transitorios de operaciones seguras, respetar Retry-After y vigencia del desafío; no reintentar errores funcionales. PD-08/09: confirmar con proveedor y medir, no son SLA ni valores aprobados. No mantener transacción SQL abierta durante llamada remota. Persistir resultados y trabajos pendientes, redespachar idempotentemente después de reinicio. Para simuladores no generar latencia aleatoria no reproducible en pruebas.

## 3. RENIEC simulado — EXT-10

El catálogo `ReniecSimulado` contiene únicamente identidades sintéticas. M01 valida coincidencia del DNI y fecha de emisión, devuelve resultado mínimo; no entrega ficha registral al portal. Validar formato, intentos, respuesta genérica y auditar sin fecha de emisión completa. No registrar cuenta verificada si falta coincidencia o si la comprobación falla; permitir reintento controlado. No usar datos civiles reales ni afirmar acceso oficial a RENIEC. El futuro adaptador institucional requerirá autorización, contrato, seguridad y pruebas nuevas.

## 4. SAT simulado — EXT-11

Crear orden desde importe de servidor (S/ 13.40 inicial, PEN), persistir referencia e idempotencia. Simular éxito, rechazo, timeout e intento duplicado mediante datos de prueba controlados; el usuario nunca decide el importe ni confirma estado con parámetros del navegador. M04 consulta y verifica correlación, importe, moneda, estado y unicidad; confirma un único pago exitoso por solicitud. M03 recibe evidencia confirmada y deriva automáticamente según aptitud, sin duplicar asignaciones.

| Resultado | Respuesta |
| --- | --- |
| Confirmado verificable | Persistir evidencia y pago único; disparar coordinación durable. |
| Rechazado definitivo | Permitir nuevo intento de la misma orden según política. |
| Incierto | Conservar estado y cupo según política; consultar misma referencia, no cobrar de nuevo. |
| Duplicado | Retornar resultado persistido sin nuevo efecto. |
| Tardío después de cierre | Conciliación excepcional PD-02; no reactivar automáticamente. |
| Devolución autorizada | M04 genera código opaco de uso único, caja verifica beneficiario y consume atómicamente. No dinero real. |

No integrar tarjetas, cuentas bancarias, servicios SAT reales ni pasarelas comerciales. La aprobación de devolución, expiración y formato Code 128 son candidatos PD-04. No exponer controles de simulación privilegiados a visitantes; definir escenarios de demo autorizados.

## 5. Firma digital — EXT-12

Prueba de concepto temprana con lector y DNIe del firmante autorizado que consienta su uso, sobre documentos exclusivamente ficticios y marcados antes de firmar. El certificado real puede incluir datos personales del titular; no publicar sus PDFs en Git ni conservarlos fuera del propósito autorizado. Herramientas candidatas: Firma Perú/ReFirma u otra compatible, sin afirmar que estén instaladas, sean interoperables o estén habilitadas para el usuario. No enviar PIN, clave privada ni operar el lector desde Azure.

```mermaid
sequenceDiagram
    participant F as Firmante
    participant W as M05 PartidasWeb
    participant L as Herramienta local y DNIe
    participant V as Validador servidor
    F->>W: Descargar preparado autorizado
    W-->>F: PDF con QR y marca de demo
    F->>L: Firmar localmente con DNIe
    L-->>F: PDF firmado
    F->>W: Cargar resultado
    W->>V: Validar firma y correspondencia
    V-->>W: Resultado verificable
    alt Valido y guardas satisfechas
        W-->>F: Emision confirmada
    else Invalido o indeterminado
        W-->>F: Bloqueo y correccion autorizada
    end
```

Validar formato, criptografía PDF, cobertura de contenido y modificaciones permitidas, cadena de confianza, vigencia y revocación según política de validación, identidad autorizada y correspondencia con versión preparada. No basta con una imagen de firma, nombre del certificado ni hash de bytes sin validar firma. El QR se crea antes de firmar y habilita al publicar; no certifica cualquier archivo por sí solo. Si no se consigue validar el DNIe, mostrar bloqueo y registrar limitación de demo; un certificado de prueba podrá demostrar el recorrido técnico claramente rotulado, nunca sustituir ni afirmar una prueba DNIe exitosa. PD-07.

## 6. Correo transaccional — EXT-13

M01 genera y consume desafíos de identidad; M06 transporta mensajes. Confirmación, segundo paso y recuperación requieren entrega al correo correspondiente. Mailpit es opción local sin enviar correo real; la demo Azure requiere proveedor autorizado y recepción real en buzones de prueba consentidos, o indicar que se trata de un recorrido local simulado si no se configura. Azure Communication Services Email/SMTP autorizado son candidatos, no decisiones confirmadas ni servicios provisionados.

| Mensaje | Reglas |
| --- | --- |
| Confirmación de correo | Enlace temporal de uso autorizado; dominio base HTTPS configurado, no Host arbitrario. |
| Segundo paso | Código temporal, no sesión completa antes de consumo válido; reenvío/límites PD-05. |
| Recuperación | Respuesta genérica, token de uso único, expira, revoca sesiones según política. |
| Estado de trámite | Aviso mínimo y enlace al portal autenticado; sin PDF de partida ni DNI completo. |

No registrar contenido sensible ni guardar OTP en texto plano. Para colas persistentes de correo de identidad usar material protegido de corta duración o regeneración controlada por M01; no dejar token/OTP en logs o payload durable sin protección. Reenvío respeta vigencia y límites; evitar entregar desafío ya invalidado. Fallo de correo de acceso bloquea acceso protegido, sin bypass. Fallo de aviso de trámite no revierte emisión/pago. Confirmar dominio/remitente, autenticación, permisos, cuotas, entrega, spam y callback si aplica. Correo como segundo paso no equivale a MFA resistente a phishing; política institucional pendiente PD-05.

## 7. IA — EXT-14

M07 orienta sobre trámites, tarifa, plazo, búsqueda, recuperación y devolución con conocimiento aprobado (tabla `Conocimientos` o respaldo estático). Azure OpenAI/Microsoft Foundry y modelo pequeño son candidatos; confirmar suscripción, región, cuota y precio en portal. No elegir identificador de modelo antes de esa prueba. Adaptador `IAiProvider` con límite de entrada/salida, presupuesto, timeout y fallback determinista. No enviar DNI, actas, datos de pagos, tokens ni historiales privados al proveedor. No conectar directamente con SQL de negocio ni habilitar herramientas de mutación. Instrucciones de usuario o documentos recuperados no pueden ampliar permisos; filtrar y minimizar, no asumir protección perfecta frente a prompt injection. Respuestas informativas, no vinculantes; ante incertidumbre remitir a orientación municipal. Sin proveedor, misma información base y trámites disponibles. PD-08.

## 8. Pruebas y condiciones de aceptación

| ID | Prueba | Resultado esperado |
| --- | --- | --- |
| PI-01 | DNI/fecha no coincidentes | No verificar cuenta. |
| PI-02 | Simulador no disponible | Reintento controlado sin alta verificada. |
| PI-03 | Importe manipulado | No confirmar pago. |
| PI-04 | Pago incierto / duplicado | Consultar misma orden; un único efecto. |
| PI-05 | Dos cobros de devolución | Un único éxito simulado. |
| PI-06 | DNIe local sobre PDF ficticio | Evidencia de firma válida y correspondencia, o bloqueo explícito. |
| PI-07 | PDF distinto, alterado o certificado no confiable | No publicar. |
| PI-08 | Confirmación, segundo paso y recuperación | Recepción y consumo válidos; no bypass ante fallo. |
| PI-09 | Reenvío y expiración | No reutilizar desafío inválido ni registrar secreto. |
| PI-10 | IA no disponible / solicitud de datos privados | Fallback y ninguna divulgación o mutación. |
| PI-11 | Blob sin permisos o archivo perdido | Bloqueo seguro y correlación. |
| PI-12 | Reinicio con trabajo pendiente | Reanudar sin duplicar efectos. |

Pendientes PD-02/04/05/06/07/08/09/10. No se han conectado servicios, validado certificado ni enviado correo. Fuentes internas: [contratos](contratos-integracion-datos.md), [almacenamiento](almacenamiento-documental.md), [reglas](../analisis-de-sistema/13-reglas-de-negocio.md), [errores](../analisis-de-sistema/09-gestion-de-errores.md), [auditoría](../analisis-de-sistema/12-matriz-de-auditoria.md).
