# Requerimientos generales del sistema — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión documental:** 2.0 (v0.8 del análisis) · **Rama:** `desarrollo-v2`

**Estado:** especificación objetivo en revisión. No certifica la implementación actual. Este documento actualiza el alcance del anterior módulo de Registro Civil y conserva los identificadores REQ-RC, REQ-NF e INT-RC. Las referencias RF, HU, CU, ACT y SEG existentes son antecedentes de trazabilidad que deberán reconciliarse al actualizar sus respectivos archivos; no implican que sus textos anteriores estén vigentes.

## 1. Alcance

| Elemento | Definición |
| --- | --- |
| Sistema | Plataforma web de búsqueda, solicitud, pago, certificación y entrega digital de actas de la Municipalidad Provincial de Huamanga. |
| Tipos de acta | Nacimiento, matrimonio y defunción. |
| Usuarios | Visitante, ciudadano, trabajador municipal, firmante autorizado, administrador y cajero SAT simulado. |
| Archivo | Catálogo registral independiente de las solicitudes; escenario ficticio con 75 % digitalizado. La cobertura real del índice es desconocida. |
| Operación documental | Localizar, escanear, cargar, verificar y reutilizar documentos de los tres tipos de acta. |
| Integraciones | SAT y RENIEC simulados; correo para autenticación y recuperación; emisión simulada de documentos ficticios; IA de Azure sujeta a disponibilidad. |
| Demostración | Datos ficticios, sin dinero real ni emisión oficial; desarrollo local y despliegue temporal en Azure. |
| Interfaz | Tema claro verde petróleo y blanco, tema oscuro morado, adaptable a computadoras, tabletas y celulares. |

## 2. Módulos funcionales

| Código | Módulo | Responsabilidad | Requisitos generales |
| --- | --- | --- | --- |
| M01 | Identidad y acceso | Registro, identidad simulada, confirmación de correo, acceso en dos pasos, recuperación y roles. | REQ-RC-01, REQ-RC-11 |
| M02 | Registro civil | Índice, búsqueda, digitalización, verificación y control de duplicidad. | REQ-RC-02, REQ-RC-03, REQ-RC-05 |
| M03 | Gestión de trámites | Solicitud directa, cupos, asignación, atención, seguimiento y plazos. | REQ-RC-06, REQ-RC-12, REQ-RC-14, REQ-RC-15 |
| M04 | Gestión financiera | Tarifa única, pagos, comprobantes y devoluciones simuladas. | REQ-RC-13, REQ-RC-16 |
| M05 | Certificación y entrega | Preparación, firma, validación, descarga y verificación pública. | REQ-RC-07, REQ-RC-08 |
| M06 | Comunicaciones | Alertas internas y correo transaccional de identidad. | REQ-RC-09, REQ-RC-01 |
| M07 | Asistencia inteligente | Orientación sobre el servicio y consultas autorizadas. | REQ-RC-17 |
| M08 | Administración y control | Usuarios institucionales, configuración, auditoría, reportes. | REQ-RC-10, REQ-RC-11, REQ-RC-18 |

Los ocho módulos constituyen límites de negocio dentro de un monolito modular con ASP.NET Core MVC en un único proyecto web. Cada módulo encapsula reglas y persistencia, expone contratos internos y evita dependencias circulares y accesos directos a datos internos ajenos. No se requieren bibliotecas independientes ni despliegues separados.

## 3. Requisitos funcionales generales

| ID | Módulo | Requisito | Criterio de aceptación | Trazabilidad anterior por revisar |
| --- | --- | --- | --- | --- |
| REQ-RC-01 | Identidad | Registrar ciudadanos con DNI y fecha de emisión verificados contra RENIEC simulado, confirmar correo, autenticar con contraseña y segundo paso por correo, recuperar contraseña mediante enlace temporal. | Una cuenta sin correo confirmado no solicita partidas; las credenciales válidas no crean sesión completa hasta validar el segundo paso; el enlace de recuperación válido permite establecer una nueva contraseña y no puede reutilizarse. | RF-01, RF-11, HU-13, CU-01, SEG-12 |
| REQ-RC-02 | Registro civil | Buscar gratuitamente la existencia de actas de los tres tipos, sin divulgar el documento ni información personal innecesaria. | Se distingue coincidencia indexada de ausencia de resultados; esta última bloquea solicitud y pago sin afirmar inexistencia física. | RF-02, RF-03, HU-01, HU-02 |
| REQ-RC-03 | Registro civil | Digitalizar y cargar actas físicas de nacimiento, matrimonio y defunción; verificar calidad y correspondencia. | El documento conserva origen, operador, fecha, versión, formato y hash; un archivo no verificado no pasa directamente a firma. | ACT-02, RF-20, ALM-01, CU-08 |
| REQ-RC-04 | OCR | Diferido: OCR asistido con revisión humana. No es requisito obligatorio del MVP ni dependencia de Azure Functions. | La carga y atención funcionan sin OCR; si existe código heredado, no condiciona el flujo objetivo. | RF-16, HU-12, ALM-04 |
| REQ-RC-05 | Registro civil | Prevenir duplicados exactos de registros y advertir coincidencias de titulares. | El índice único registral se aplica según clave de negocio validada; las coincidencias no exactas requieren revisión, sin fusión automática. | RF-17, RC-03, CU-03, CU-08, ERR-04, ERR-10 |
| REQ-RC-06 | Trámites | Revisar solicitudes asignadas, aceptar, observar, corregir o determinar imposibilidad de emisión. | Cada decisión conserva motivo, actor, fecha y evidencia pertinente; una solicitud pagada sin solución inicia evaluación de devolución. | RF-05, RF-12, RF-14, CU-03 |
| REQ-RC-07 | Certificación | Revisar el PDF ficticio preparado y aprobar su emisión con «Firmar documento» en modo SIMULADO. | Firmante asignado, versión vigente, pago confirmado y ausencia de devolución incompatible. Una emisión privada marcada, con SHA-256 de bytes finales y evidencia de aprobación. | RF-06, RF-22, RF-31, CU-04 |
| REQ-RC-08 | Entrega | Incorporar QR al PDF de prueba y permitir descarga privada y consulta pública mínima de la emisión. | El solicitante autorizado descarga el PDF íntegro. El QR muestra estado y modo de prueba, sin titular ni descarga pública. | RF-07, RF-23, RF-27, CU-04, CU-14, AUD-18 |
| REQ-RC-09 | Comunicaciones | Mostrar notificaciones internas de estado, observaciones, entrega y devolución. | Las alertas quedan disponibles aunque el ciudadano no las consulte; el correo de identidad funciona de manera independiente. | RF-15, HU-11, CU-07 |
| REQ-RC-10 | Administración | Auditar accesos, búsquedas, cambios, asignaciones, pagos, devoluciones, firma y descargas. | Cada evento conserva actor, fecha, recurso, acción, resultado y correlación, sin registrar secretos ni contenido personal innecesario. | RF-13, RNF-02, ALM-05 |
| REQ-RC-11 | Identidad | Aplicar permisos por rol y recurso; permitir al administrador gestionar cuentas institucionales y disponibilidad. | Los roles no se asignan desde formularios ciudadanos; el administrador no adquiere automáticamente permisos de firma o caja. | RF-11, RF-12, CU-06 |
| REQ-RC-12 | Trámites | Generar solicitud directa de una partida indexada, propia o de terceros permitidos, sin redactar solicitud formal. | Se registra solicitante, acta, fecha y confirmación previa al pago; se impide superar tres solicitudes activas totales por ciudadano, incluso ante peticiones concurrentes. | RF-03, HU-02, CU-01 |
| REQ-RC-13 | Finanzas | Gestionar una orden y un pago SAT simulado por solicitud, con tarifa única inicial S/ 13.40. | El servidor calcula el importe, conserva su valor histórico, valida confirmación y evita procesar dos veces la misma transacción. No se permite seleccionar otra tarifa. | RF-04, CU-02, AUD-17 |
| REQ-RC-14 | Trámites | Derivar automáticamente actas verificadas y aptas a preparación y firma; asignar las restantes a un trabajador. | Una partida física o no apta no omite la revisión; cada asignación queda registrada; la ausencia de personal no pierde la solicitud. | RF-21, RF-22, CU-10 |
| REQ-RC-15 | Trámites | Mostrar seguimiento y controlar el plazo máximo de 48 horas consecutivas desde el pago confirmado, con alertas a las 24 y 36 horas. | Se registra fecha límite; el ciudadano consulta el estado; se alerta al personal ante riesgo de vencimiento. El vencimiento no elimina el trámite. | RF-14, RF-15, RF-23, CU-11 |
| REQ-RC-16 | Finanzas | Gestionar devolución simulada autorizada para trámites pagados sin solución, con código de barras de uso único. | El cajero verifica orden, beneficiario, importe y estado; dos intentos concurrentes no pueden registrar dos devoluciones. No se mueve dinero real. | RF-24, RF-25, RF-26, CU-12, CU-13 |
| REQ-RC-17 | Asistencia | Ofrecer chatbot de orientación con información institucional controlada y proveedor Azure si está disponible. | Responde sobre tarifa, requisitos, plazos y navegación; no ejecuta pagos, aprobaciones ni firmas; no accede libremente al archivo registral. Existe respuesta de respaldo si falla la IA. | RF-28, CU-15 |
| REQ-RC-18 | Administración | Consultar indicadores de solicitudes, tiempos, pagos, devoluciones y digitalización; gestionar personal y consultar tarifa inicial; su autoridad de cambio queda pendiente. | Los indicadores identifican periodo y cálculo; cambios de configuración quedan auditados; la tarifa anterior de un pago no cambia. | RF-08, RF-09, RF-10, CU-05 |
| REQ-RC-19 | Presentación | Ofrecer interfaz minimalista morada con modo claro y oscuro y navegación por rol. | Los recorridos principales son legibles y utilizables en ambos temas y en escritorio y móvil; el cambio de tema no altera permisos. | RF-30, CU-17, DA-04, AC-05 |

## 4. Reglas generales de negocio

| ID | Regla | Estado |
| --- | --- | --- |
| RN-01 | Consulta gratuita; sin acta indexada no hay solicitud ni pago. | Aprobada |
| RN-02 | Ciudadano registrado puede solicitar actas de terceros permitidas; registrar siempre su identidad. | Aprobada |
| RN-03 | Una partida, una copia certificada y un pago por solicitud. | Aprobada |
| RN-04 | Máximo tres solicitudes activas totales por ciudadano, compartidas entre los tres tipos. | Aprobada |
| RN-05 | Tarifa única inicial S/ 13.40; importe histórico por pago. No hay selección de nacionalidad para calcularla. | Aprobada; configuración propuesta |
| RN-06 | Confirmación de datos antes de pagar; solo el pago confirmado habilita atención. | Aprobada |
| RN-07 | Asignación automática y ruta directa al firmante si el acta está digitalizada, verificada y apta. | Aprobada |
| RN-08 | 48 horas consecutivas desde pago confirmado; fecha límite registrada una vez; alertas a las 24 y 36 horas. | Aprobada |
| RN-09 | La digitalización se conserva para casos pendientes y correcciones aunque el archivo alcance el 100 %. | Recomendada |
| RN-10 | Devolución en caja SAT simulada mediante código único no reutilizable cuando el caso pagado no pueda resolverse. | Aprobada |
| RN-11 | Exigir aprobación simulada, integridad SHA-256 y recuperabilidad antes de entregar el PDF de prueba. | Aprobada |
| RN-12 | Confirmación de correo, segunda verificación por correo y recuperación mediante correo. | Aprobada |
| RN-13 | La prohibición de duplicado activo para la misma acta sigue como propuesta; la redescarga autorizada no genera cobro. | Duplicado activo pendiente; redescarga aprobada |
| RN-14 | Reservar por 15 minutos. Liberar al publicar, cerrar sin pago tras conciliación o completar el cobro simulado de devolución. | Aprobada |

## 5. Flujo general de atención

```mermaid
flowchart TD
    A[Consultar acta] --> B{Acta indexada}
    B -->|No| C[Informar y orientar sin cobro]
    B -->|Sí| D[Autenticar y comprobar cupo]
    D --> E[Confirmar datos y tarifa]
    E --> F[Procesar pago simulado]
    F --> G{Pago confirmado}
    G -->|No| H[Gestionar pendiente o fallo]
    G -->|Sí| I{Acta verificada y apta}
    I -->|Sí| J[Preparar PDF con QR]
    I -->|No| K[Asignar trabajador]
    K --> L[Localizar y verificar o digitalizar]
    L --> M{Emisión posible}
    M -->|Sí| J
    M -->|No| N[Evaluar devolución]
    N --> O[Emitir orden autorizada]
    O --> P[Registrar uso único en caja simulada]
    J --> Q[Asignar firmante y revisar]
    Q --> R[Aprobar emisión simulada]
    R --> S{Firma e integridad válidas}
    S -->|No| T[Corregir o reintentar sin entregar]
    S -->|Sí| U[Notificar y habilitar descarga]
```

Los estados definitivos y transiciones autorizadas de solicitud, pago, documento y devolución se definirán por separado. No se debe utilizar un único estado para las cuatro entidades.

## 6. Requisitos no funcionales y calidad

| ID | Categoría | Requisito | Evidencia prevista | Referencias anteriores por revisar |
| --- | --- | --- | --- | --- |
| REQ-NF-01 | Seguridad y privacidad | HTTPS, Identity, autorización por rol y recurso, almacenamiento privado, límites de intentos, protección contra consultas masivas y archivos maliciosos; secretos fuera del repositorio. | Pruebas de accesos cruzados, credenciales, archivos, descargas y auditoría. | AC-01, RF-11, RF-12, RC-04 |
| REQ-NF-02 | Rendimiento | Conservar como objetivo preliminar p95 inferior a 2 s en consultas y operaciones web internas bajo carga acordada; medir por separado firma, correo, IA y cargas. | Informe con volumen, concurrencia, ambiente y resultados; umbrales de carga pendientes. | AC-02, RNF-01, AUD-21 |
| REQ-NF-03 | Disponibilidad y recuperación | Preservar estados y documentos ante fallos transitorios; recuperar datos de prueba sin duplicar operaciones. | Prueba de restauración e integridad y reintentos idempotentes. | AC-03, RNF-03, RCV-01 |
| REQ-NF-04 | Mantenibilidad | Monolito modular con ASP.NET Core MVC en un único proyecto web, con servicios, contratos internos, adaptadores y documentación trazable. | Revisión de código, compilación, pruebas y diagramas actualizados. | AC-04, RNF-04, DA-03 |
| REQ-NF-05 | Usabilidad y accesibilidad | Navegación clara, teclado, etiquetas, foco visible, contraste y diseño adaptable en ambos temas; objetivo WCAG 2.2 AA sujeto a comprobación. | Pruebas de recorridos por rol y dispositivo. | AC-05, RNF-05, DA-04, AUD-21 |
| REQ-NF-06 | Integridad y concurrencia | Evitar exceder cupos, duplicar pagos, asignaciones o devoluciones; conservar versiones y hash documental. | Pruebas de concurrencia y manipulación de PDF. | RNF-06, RNF-07 |
| REQ-NF-07 | Despliegue y costes | Ejecutar localmente y en Azure con datos ficticios, proveedores simulados habilitados solo en ambiente de demostración y control de consumo. | Prueba integral en nube, inventario de recursos y retirada posterior. | RNF-03, RNF-09, RNF-11 |
| REQ-NF-08 | Pruebas y observabilidad | Registrar fallos y correlación sin secretos; automatizar casos críticos con el proyecto de pruebas existente. | Resultados de pruebas unitarias, integración y recorridos completos. | RNF-02, RNF-10 |

## 7. Integraciones externas

| ID | Frontera | Alcance objetivo | Control |
| --- | --- | --- | --- |
| INT-RC-01 | SAT | Adaptador simulado de órdenes, confirmaciones y devoluciones. | Idempotencia, importes del servidor, correlación y auditoría. |
| INT-RC-02 | RENIEC | Verificar DNI y fecha de emisión mediante datos ficticios. | Resultado no concluyente no verifica identidad; no consultar servicios reales. |
| INT-RC-03 | Aprobación simulada interna | Proveedor M05 habilitado en servidor para demo. | Comprobar versión, asignación, pago, devolución e integridad. ACT-07 queda fuera del recorrido obligatorio. |
| INT-RC-04 | Correo | Confirmación, segundo paso y recuperación; proveedor de prueba local y proveedor autorizado para Azure. | Tokens temporales, uso único, límites de intentos y respuesta genérica para evitar enumeración de cuentas. |
| INT-RC-05 | Almacenamiento | Archivos privados locales y Azure Blob Storage. | Autorización, hash, versiones y referencias en SQL. |
| INT-RC-06 | IA | Microsoft Foundry, modelo por seleccionar; respaldo sin IA. | Base de conocimiento controlada, permisos del usuario y minimización de datos. |
| INT-RC-07 | Base municipal | Fuera del alcance de integración actual; contrato sustituible para futura evaluación. | No conectar datos reales en la demostración. |

## 8. Restricciones técnicas

Monolito modular con ASP.NET Core MVC en un único proyecto web, .NET 9, C#, Razor Views, Bootstrap 5, EF Core 9, SQL Server local y Azure SQL Database. ASP.NET Core Identity gestiona cuentas y credenciales. Se conserva `PartidasWeb.sln` y `PartidasWeb.Tests`. Visual Studio y VS Code operan sobre el mismo repositorio. OpenSpec gestiona cambios incrementales. .NET 9 se mantiene por decisión del proyecto para la demostración; reevaluar soporte antes de producción. Redis y OCR no son requisitos obligatorios.

## 9. Decisiones pendientes y recomendaciones

La [aprobación del alcance](../preparacion-openspec/04-decisiones-aprobadas.md) fija los parámetros objetivo. Los siguientes detalles requieren diseño antes de implementar.

| Decisión | Pendiente residual |
| --- | --- |
| PD-01 | Definición de carga por etapa, último desempate, cadencia y condiciones de reasignación. |
| PD-02 | Pago tardío y reserva incierta, duplicado activo y autoridad tarifaria. |
| PD-03 | Diseño de alertas, escalamiento, calendario de ejecución y tratamiento de casos no emitibles. |
| PD-04 | Caducidad, anulación, reemisión y recuperación del código. |
| PD-05 | Vigencia de confirmación, inactividad, límites acumulados y factor institucional adicional. |
| PD-06 | Distribución por tipo, cantidad de actas aptas, restricciones de terceros, permisos de mantenimiento y criterio de aptitud. |
| PD-07 | Biblioteca PDF/QR, licencia, nombres técnicos y prueba de concepto. |
| PD-08 | Proveedor autorizado de correo, modelo IA, cuotas, región, plan Azure y presupuesto. |
| PD-09 | Mezcla, duración y método de medición; umbrales adicionales de fallos y disponibilidad. |
| PD-10 | Nombres físicos, estrategia de migración y destino efectivo. |

## 10. Fuera del alcance actual

Tarifas internacionales (sin pantallas, lógica ni opciones de tarifa), integraciones oficiales con SAT y RENIEC, acceso a la base municipal real, integración departamental, OCR obligatorio, firma por lotes, microservicios y emisión oficial de partidas. La demostración no procesa dinero real.

## 11. Control SDD y trazabilidad

| Paso | Regla | Criterio de aceptación |
| --- | --- | --- |
| Proponer | Identificar problema, alcance, requisitos afectados y exclusiones. | Cambio OpenSpec delimitado. |
| Identificar | Conservar identificadores existentes; asignar nuevos sin reutilizar IDs retirados. | Sin duplicados ni renumeraciones arbitrarias. |
| Trazar | Reconciliar actores, historias, RF, CU, RNF, seguridad, auditoría y arquitectura. | Matriz de trazabilidad consistente después de actualizar todos los documentos. |
| Revisar | Comprobar coherencia con README y decisiones aprobadas, sin inventar reglas. | Conflictos identificados y resueltos o marcados pendientes. |
| Aceptar | Revisar diff, ejecutar validador documental compatible y, en fase de código, compilación y pruebas. | Evidencia registrada antes de archivar el cambio. |

**Nota de transición:** OpenSpec conserva la línea base heredada. El validador revisa documentación, identificadores y trazabilidad. Las capacidades implementadas requieren evidencia posterior.
