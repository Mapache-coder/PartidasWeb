# 04. Atributos de calidad — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo. PD-09 aprueba 50 usuarios virtuales, p95 < 2 s, WCAG 2.2 AA, RPO 1 h y RTO 2 h. Medición pendiente. Disponibilidad, tasa de fallos, duración y mezcla siguen como propuestas.

## 1. Propósito y criterios

Se conservan AC-01 a AC-05 del documento original y se incorporan AC-06 a AC-10. Se toma como referencia conceptual ISO/IEC 25010; los nombres de atributos son agrupaciones operativas del proyecto, no una reproducción literal ni una certificación de la norma. Las decisiones de arquitectura corresponden a un monolito modular con ASP.NET Core MVC en un único proyecto web. Los requisitos medibles se desarrollarán en `07-requisitos-no-funcionales.md`.

## 2. Catálogo de atributos

| ID | Atributo | Prioridad | Descripción | Métrica / objetivo | Drivers / restricciones |
| --- | --- | --- | --- | --- | --- |
| AC-01 | Seguridad y privacidad | Alta | Proteger cuentas, datos civiles, pagos, documentos y acciones por rol y recurso. | HTTPS en nube; confirmación de correo y segundo paso ciudadano; ninguna prueba crítica de acceso indebido exitosa; auditoría sin secretos. | DA-02, DA-06; RC-04, RC-09 |
| AC-02 | Rendimiento | Alta | Mantener ágiles búsqueda, bandejas, seguimiento e indicadores. | p95 inferior a 2 s bajo carga acordada, como meta preliminar; medir aparte servicios externos y archivos. | DA-01, DA-05; RC-02, RC-08 |
| AC-03 | Disponibilidad y fiabilidad | Alta | Preservar estados y documentos ante fallos y permitir recuperar el servicio. | Meta preliminar de 99,5 % en ventana acordada; recuperación e idempotencia demostrables. | DA-04, DA-05; RC-02, RC-03, RC-08 |
| AC-04 | Mantenibilidad | Alta | Evolucionar módulos con contratos claros y dependencias controladas. | Compilación y pruebas satisfactorias; ausencia de ciclos entre módulos; cambios trazables en OpenSpec. | DA-03, DA-09; RC-01, RC-05, RC-06 |
| AC-05 | Accesibilidad | Alta | Facilitar recorridos por teclado, lectura y uso en distintos dispositivos. | Objetivo WCAG 2.2 AA en recorridos seleccionados, sujeto a evaluación; foco, contraste y etiquetas en ambos temas. | DA-04, DA-08; RC-10 |
| AC-06 | Integridad y consistencia | Alta | Proteger invariantes de negocio, pagos, asignaciones, devoluciones y emisiones de prueba. | Cero violaciones de invariantes en pruebas críticas; un solo resultado válido ante carreras por el último cupo o cobro. | DA-02, DA-05, DA-07; RC-03, RC-11, RC-12 |
| AC-07 | Usabilidad | Alta | Permitir solicitar partidas sin redactar escritos y comprender estados y errores. | Recorridos principales completables; confirmación de datos y precio antes del pago; tema claro/oscuro sin pérdida de navegación. | DA-01, DA-08; RC-10, RC-11 |
| AC-08 | Interoperabilidad | Media | Aislar servicios de identidad, pagos, correo, almacenamiento, firma e IA mediante contratos sustituibles. | Pruebas de contratos y de fallos; proveedores simulados sin dependencia de credenciales oficiales. | DA-04, DA-09; RC-07, RC-12 |
| AC-09 | Testeabilidad y observabilidad | Alta | Permitir verificar reglas y diagnosticar fallos sin exponer información privada. | Casos críticos automatizados con resultado y correlación; logs sin credenciales; trazabilidad RF/HU/pruebas. | DA-02, DA-09; RC-05, RC-09 |
| AC-10 | Desplegabilidad y portabilidad | Alta | Ejecutar la misma aplicación en local y Azure con configuración por ambiente. | Compilar, desplegar y ejecutar recorrido integral con datos ficticios; inventario de recursos y retirada tras demo. | DA-03, DA-09; RC-02, RC-06, RC-08 |

## 3. Escenarios de calidad

Formato: fuente del estímulo, estímulo, entorno, artefacto, respuesta y medida de respuesta. Los escenarios negativos son parte de la aceptación; no se presume que el código heredado los cumpla.

| Escenario | AC | Fuente / estímulo | Entorno y artefacto | Respuesta esperada | Medida / evidencia |
| --- | --- | --- | --- | --- | --- |
| ESC-AC-01 | AC-01 | Ciudadano intenta descargar un PDF de otro solicitante cambiando su ID. | Local o Azure; endpoint de descarga. | Denegar sin revelar documento ni datos del titular; registrar intento. | Ningún acceso ajeno exitoso; prueba de autorización y log. RF-12, RF-07. |
| ESC-AC-02 | AC-01, AC-09 | Usuario introduce contraseña válida y código de correo erróneo, expirado o reutilizado. | Identity y proveedor de correo de prueba. | No crear sesión completa; limitar intentos y reenvíos; no guardar el código en logs. | Todos los casos negativos bloqueados; usar parámetros aprobados PD-05. RF-19, RF-34. |
| ESC-AC-03 | AC-02 | Usuarios consultan actas y bandejas concurrentemente. | Entorno documentado, catálogo ficticio y consultas seleccionadas. | Responder sin saturación ni errores inesperados. | p95 menor a 2 s como meta; informe de latencias y tasa de errores. RF-02, RF-08, RF-09, RF-23. |
| ESC-AC-04 | AC-03, AC-06 | Confirmación de pago se repite después de una interrupción. | SAT simulado, persistencia y trámite. | Conciliar estado y avanzar como máximo una vez; no duplicar cobro ni solicitud. | Una operación confirmada y un avance efectivo; prueba de reintento. RF-04. |
| ESC-AC-05 | AC-04 | Desarrollador sustituye proveedor SAT simulado por otro doble de prueba compatible. | Código y contratos de módulo. | Modificar adaptador y registro de dependencias sin reescribir los otros módulos. | Compilación, pruebas de contrato y revisión de dependencias. RF-04, RF-32. |
| ESC-AC-06 | AC-05, AC-07 | Ciudadano usa teclado y pantalla móvil en ambos temas. | Registro, búsqueda, confirmación, pago, seguimiento y descarga. | Acceder a controles, comprender errores y completar recorridos sin bloqueos de interfaz. | Lista de comprobación de foco, contraste, etiquetas y adaptación; revisión manual y automatizada cuando aplique. RF-30. |
| ESC-AC-07 | AC-06 | Dos peticiones simultáneas intentan reservar el último cupo disponible. | Solicitudes y SQL Server. | Serializar o controlar concurrencia para respetar el máximo. | Nunca más de tres activas por ciudadano; una sola petición aceptada en la carrera. RF-03. |
| ESC-AC-08 | AC-06 | Dos cajeros intentan registrar simultáneamente la misma devolución. | Caja SAT simulada y base transaccional. | Consumir la orden una sola vez. | Un registro exitoso y otro rechazado; importe histórico intacto. RF-26. |
| ESC-AC-09 | AC-01, AC-06 | PDF alterado, preparación obsoleta o recurso no asignado. | Aprobación simulada y repositorio privado. | Bloquear emisión o entrega y conservar evidencia mínima. | Versión, permisos, hash de bytes y recuperabilidad comprobados. RF-06, RF-07. |
| ESC-AC-10 | AC-08, AC-03 | Falla el proveedor de IA o correo. | Adaptadores externos. | IA: orientación de respaldo; correo: informar fallo y permitir reintento controlado sin conceder sesión ni confirmar cuenta. | Núcleo de trámites no dependiente de IA; no hay acceso sin verificación. RF-28, RF-34. |
| ESC-AC-11 | AC-10 | Se despliega una compilación en Azure con configuración de demostración. | App Service, Azure SQL y Blob privado. | Iniciar y ejecutar recorridos con datos ficticios; preservar límites y permisos. | Prueba de humo, configuración sin secretos en Git, evidencia de despliegue y retiro. |
| ESC-AC-12 | AC-03, AC-09 | Se restaura un respaldo de prueba. | SQL y archivos privados en entorno aislado. | Restaurar referencias, documentos y estados coherentes; comprobar hashes y órdenes consumidas. | Acta de restauración y pruebas; medir contra RPO 1 h y RTO 2 h. |

## 4. Perfil de medición inicial (propuesto)

| Parámetro | Valor o tratamiento |
| --- | --- |
| Datos | Demostración reproducible con 134 actas y 100 PDF ficticios. Perfil de 1.000 actas reservado para pruebas de capacidad. |
| Carga web | 50 usuarios virtuales concurrentes aprobados; calentamiento de 2 min y carga estable de 10 min son candidatos. Registrar mezcla, muestras y entorno. |
| Herramienta | k6 para HTTP; pruebas de integración y revisión de interfaz para comportamiento no cubierto por HTTP. |
| Latencia | p95 menor a 2 s por operación interna seleccionada; registrar errores aparte. No equivale a tiempo de renderizado del navegador. |
| Errores | Meta preliminar menor a 1 % de fallos inesperados durante carga; cero violaciones de seguridad e invariantes en pruebas específicas. Respuestas 4xx esperadas en pruebas negativas se clasifican aparte. |
| Dependencias | Medir correo, IA, aprobación simulada, subida/descarga de PDF y arranque en frío separadamente; no imponerles el umbral de consulta interna. |
| Disponibilidad | Sondas de recorridos críticos durante la ventana de demostración acordada; propuesta 99,5 %. Registrar intervalo y fallos; no extrapolar a SLA anual. |
| Plazo de trámite | 48 horas consecutivas desde pago confirmado, con alertas a 24 y 36 horas; distinto de latencia técnica. |
| Recuperación | Realizar restauración aislada; medir RPO 1 h y RTO 2 h; retención pendiente. |

Los parámetros se ajustarán a los recursos reales de Azure y se aprobarán antes de utilizarlos como criterios de aceptación definitivos. Una tasa de fallos baja no compensa una violación de autorización o de integridad.

## 5. Trazabilidad

| AC | Requisitos generales | RNF de referencia (catálogo anterior) |
| --- | --- | --- |
| AC-01 | REQ-NF-01, REQ-NF-08 | RNF-02 |
| AC-02 | REQ-NF-02 | RNF-01 |
| AC-03 | REQ-NF-03 | RNF-03, RNF-04 |
| AC-04 | REQ-NF-04 | RNF-04 |
| AC-05 | REQ-NF-05 | RNF-05 |
| AC-06 | REQ-NF-06 | RNF-02, RNF-04 |
| AC-07 | REQ-NF-05 | RNF-05 |
| AC-08 | REQ-NF-04, REQ-NF-07 | RNF-03, RNF-04 |
| AC-09 | REQ-NF-08 | RNF-02, RNF-04 |
| AC-10 | REQ-NF-07 | RNF-03, RNF-04 |

La numeración RNF se ampliará en el siguiente bloque. Los controles de auditoría, recuperación y seguridad se reconciliarán en los documentos 09 a 12. No se exige OCR ni Redis para acreditar calidad del MVP.
