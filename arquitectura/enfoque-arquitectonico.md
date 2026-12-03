# Enfoque arquitectónico — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** registro de decisiones arquitectónicas (ADR resumidos). No autoriza implementar ni migrar datos. A = aprobada por el responsable, D = derivada del análisis, P = propuesta pendiente, H = antecedente diferido. Una decisión puede tener componentes A y P diferenciados.

## 1. Estrategia

Mantener la solución y plantilla ASP.NET Core MVC existentes y evolucionar incrementalmente hacia un monolito modular con ocho capacidades de negocio. Se elige una única aplicación web desplegable para reducir complejidad y mantener el desarrollo y demostración dentro del alcance académico. MVC organiza presentación y entrada de peticiones; el monolito modular delimita responsabilidades y datos. No son alternativas excluyentes.

El documento conserva DEC-01 a DEC-06 de la versión original, revisando explícitamente las que cambiaron. Las decisiones se vinculan con `../analisis-de-sistema/06-drivers-arquitectonicos.md`, `04-atributos-de-calidad.md`, `05-restricciones.md`, `07-requisitos-no-funcionales.md`, `13-reglas-de-negocio.md` y `21-validacion-del-analisis.md`.

## 2. Drivers arquitectónicos

| ID | Necesidad | Respuesta | Evidencia prevista |
| --- | --- | --- | --- |
| DA-01 | Digitalización y atención directa | Catálogo independiente, reutilización, ruta automática/manual. | RF-02, RF-20, RF-22; pruebas de ambas rutas. |
| DA-02 | Trazabilidad y control | Auditoría correlacionada y mínima, historial inalterable por UI. | RF-13, RNF-02; prueba de auditoría. |
| DA-03 | Emisión y modularidad | MVC + ocho módulos, contratos y un despliegue. | RF-06, RF-07, AC-04; revisión de dependencias. |
| DA-04 | Interoperabilidad | Puertos y adaptadores; accesibilidad en recorridos. | RF-01, RF-04, RF-34, AC-05/08; pruebas de contrato. |
| DA-05 | Consistencia y automatización | Cupos atómicos, confirmación idempotente, cola persistente. | RF-03, RF-21, RF-26; concurrencia. |
| DA-06 | Identidad y seguridad | Identity, confirmación, segundo paso y autorización por recurso. | RF-12, RF-18, RF-19; accesos cruzados. |
| DA-07 | Integridad documental | Versiones, almacenamiento privado, QR previo a firma y validación. | RF-06, RF-27, RNF-07; PDF alterado. |
| DA-08 | Experiencia de usuario | Razor, Bootstrap, modo claro/oscuro y orientación IA limitada. | RF-28, RF-30; pruebas UI y fallback. |
| DA-09 | Coste, simplicidad y evolución | Azure acotado, Git, OpenSpec y pruebas. | RNF-10/11; prueba de humo y presupuesto. |

## 3. Decisiones y alternativas

Las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md) sustituyen las propuestas de demo incompatibles.

| ID | Estado | Decisión V2 | Motivación y alternativa | Consecuencia / riesgo | Drivers |
| --- | --- | --- | --- | --- | --- |
| DEC-01 | A | Monolito modular con MVC en un único proyecto web. | Menor complejidad que microservicios o bibliotecas independientes obligatorias. | Menor aislamiento de compilación; revisar límites y dependencias. | DA-03, DA-09 |
| DEC-02 | A/D | Contratos SAT y RENIEC simulados, resultados verificados en servidor. | Evitar dependencia de instituciones reales; no usar estado del navegador como autoridad. | Simulador no demuestra interoperabilidad real; conciliación e idempotencia. | DA-04, DA-05 |
| DEC-03 | A | Aprobación simulada por botón «Firmar documento», con QR y leyenda en PDF ficticio. Sustituye DNIe obligatorio en la demo. | Un firmante asignado revisa u observa; servidor verifica pago, versión, integridad y devolución. | Evidencia SIMULADO, SHA-256 de bytes finales y publicación privada idempotente. Firma oficial y certificado de prueba quedan para una etapa futura. PoC y biblioteca pendientes. | DA-03, DA-07 |
| DEC-04 | H | Azure Functions para OCR queda diferido. | El objetivo actual admite digitalización y verificación manual. | Se conserva RF-16 diferida; no eliminar código existente sin inventario. | DA-01, DA-09 |
| DEC-05 | D/P | Catálogo registral independiente y prevención de duplicados. | No crear actas desde solicitudes ni fusionar por nombre. | Clave de demo tipo, número y año aprobada; acceso y aptitud detallados pendientes PD-06. | DA-01, DA-07 |
| DEC-06 | A/D | Markdown, tablas, Mermaid y SDD con OpenSpec. | Versionar y revisar especificaciones junto al código. | Ejecutar validador real y renderizar diagramas antes de cierre. | DA-02, DA-09 |
| DEC-07 | A/P | .NET 9 y EF Core 9 solo para demo restringida; una BD física por entorno, SQL Server local/Azure SQL, dos contextos y sus historiales existentes. | Conservar tecnología aprobada y evitar migración prematura. | Riesgo de soporte/runtime; revisar antes de despliegue, PD-10. | DA-03, DA-09 |
| DEC-08 | D/P | Propiedad de datos y contratos internos; M03 coordina atención. | Evitar entidades EF compartidas y modificaciones de tablas ajenas. | Conservar IdentityDbContext y AuditoriaDbContext. Confirmar destinos y composición DI, respetar propiedad de tablas. | DA-03, DA-05 |
| DEC-09 | A/D/P | Identity y autorización por rol, recurso y estado; correo para registro y segundo paso. | Impedir acceso cruzado y escalamiento de rol. | Correo no equivale a factor resistente al phishing; política institucional PD-05. | DA-06 |
| DEC-10 | D/P | Estados independientes, transacciones locales y reintentos durables. | Evitar sobrecupos, doble pago y doble devolución. | Reserva 15 min, máximo tres cupos, pago incierto conciliado, plazo 48 h, asignación por carga y devolución de uso único con cupo retenido hasta cobro. | DA-05, DA-02 |
| DEC-11 | D/P | Almacenamiento privado local y Blob; versiones y hash. | Evitar PDF públicos y conservar originales. | SQL y archivos no comparten transacción; reconciliar fallos parciales. | DA-07 |
| DEC-12 | D/P | Comunicaciones e IA por adaptadores, con fallback de orientación. | No bloquear trámites por falla de IA o aviso. | Correo de acceso es crítico; no omitir verificación; proveedor PD-05/08. | DA-04, DA-06, DA-08 |
| DEC-13 | D/P | Auditoría y observabilidad por contratos mínimos. | Evidencia de decisiones sin registrar secretos. | Persistencia y retención pendientes; evitar ciclo con reportes de M08. | DA-02 |
| DEC-14 | A/P | App Service, Azure SQL y Blob para demo; desarrollo local reproducible. | Un despliegue web, presupuesto acotado y retiro tras exposición. | Verificar runtime, costes y cuota PD-08/09. | DA-09 |
| DEC-15 | D/P | Pruebas de negocio, integración, arquitectura y recuperación. | Verificar SDD con evidencias, no solo documentos. | Infraestructura SQL de prueba y metas PD-09/10. | DA-02, DA-05, DA-09 |

## 4. Comparación de alternativas arquitectónicas

| Criterio | Monolito organizado por capas técnicas | Monolito modular en un proyecto MVC (elegido) | Monolito modular con bibliotecas separadas | Microservicios |
| --- | --- | --- | --- | --- |
| Despliegue de aplicación | Uno | Uno | Uno | Varios, normalmente independientes |
| Límites de negocio | Posibles, no necesariamente explícitos | Explícitos por contratos y propiedad | Explícitos, aislamiento de compilación adicional | Límites de proceso y red |
| Complejidad operativa | Baja | Baja a moderada | Baja a moderada | Mayor |
| Transacciones | Locales cuando comparten DB | Locales coordinadas cuando viable | Locales si comparten DB | Frecuentemente consistencia distribuida |
| Adecuación al proyecto | Simple pero riesgo de acoplamiento | Equilibrio elegido | Alternativa futura, no exigida | No requerido para demo |

Evaluación cualitativa de diseño, no medición de rendimiento. MVC puede utilizarse en cualquiera de las alternativas que expongan presentación web; no determina por sí mismo la modularidad. Un proyecto web no garantiza aislamiento: se necesitan controles de dependencia y propiedad de datos.

## 5. Escenarios y tácticas de calidad

| Calidad | Táctica | Evidencia / condición |
| --- | --- | --- |
| AC-01 Seguridad | Identity, autorización de recurso y estado, antifalsificación, almacenamiento privado, límites de búsqueda y verificación. | Pruebas de accesos cruzados, sesiones y recuperación. |
| AC-02 Rendimiento | Consultas proyectadas, índices tras modelado, paginación y medición por recorrido. | Meta p95 < 2 s, 50 VU, fallos inesperados < 1 % candidatos, no mediciones. |
| AC-03 Disponibilidad y fiabilidad | Cola persistente, conciliación, reintentos controlados, fallos aislados. | Meta 99,5 % en ventana de demo; restauración probada, PD-09. |
| AC-04 Mantenibilidad | Contratos de módulo, DI, controladores delgados, revisión de ciclos. | Pruebas de límites y cambios pequeños por OpenSpec. |
| AC-05 Accesibilidad | Semántica, teclado, contraste, errores legibles y ambos temas. | Objetivo WCAG 2.2 AA en recorridos acordados. |
| AC-06 Consistencia | Guardas atómicas, idempotencia, versiones y restricciones SQL. | Cero violaciones de cupo, doble cobro o entrega inválida en pruebas. |
| AC-07 Usabilidad | Confirmación previa al pago, seguimiento, navegación por perfil. | Pruebas de recorrido y mensajes de error. |
| AC-08 Interoperabilidad | Adaptadores y contratos con DTO, resultados explícitos y timeouts. | Pruebas con simuladores y fallos; no certificar servicios reales. |
| AC-09 Testeabilidad | Servicios comprobables, reloj y proveedores sustituibles, SQL de prueba. | `PartidasWeb.Tests`, pruebas de integración y k6. |
| AC-10 Desplegabilidad | Configuración por ambiente, un artefacto, secretos externos. | Publicación y smoke test en entorno autorizado. |

## 6. Flujo de decisiones de atención

```mermaid
flowchart TD
    A[Consultar acta] --> B{Elegible e indexada}
    B -- No --> C[Orientar sin cobrar]
    B -- Si --> D[Autenticar y confirmar cupo y datos]
    D --> E[Generar orden y confirmar SAT simulado]
    E --> F{Pago confirmado}
    F -- No --> G[Consultar o conciliar orden]
    F -- Si --> H{Original verificado y apto}
    H -- Si --> P[Preparar PDF con QR]
    H -- No --> I[Asignar trabajador o mantener cola]
    I --> J[Localizar digitalizar y evaluar]
    J --> K{Emision posible}
    K -- Si --> P
    K -- Subsanable --> L[Gestionar observacion]
    L --> J
    K -- No subsanable --> R[Evaluar devolucion segun politica]
    R --> S[Registrar uso unico en caja simulada]
    P --> T[Asignar firmante o mantener cola]
    T --> U[Revisar y firmar]
    U --> V{Firma e integridad validas}
    V -- No --> W[Observar y corregir]
    W --> P
    V -- Si --> X[Publicar y habilitar descarga]
```

M03 coordina sin apropiarse de los estados financieros, registrales ni de certificación. El plazo de 48 horas consecutivas se fija tras confirmar pago. Alertas a las 24 y 36 horas; vencimiento sin cancelación.

## 7. Pendientes y evidencia de aprobación

### Caché en el proceso

Adoptar `IMemoryCache` dentro del proceso MVC solo ante una necesidad medida o justificada. Los posibles usos se limitan a contenido público o no sensible, como preguntas frecuentes institucionales y catálogos estáticos. La solución sigue sin Redis ni caché distribuida. Permisos vigentes, búsquedas por DNI, documentos privados, estado financiero, cupos y decisiones de autorización quedan fuera de la caché. OTP, bloqueos, sesiones y operaciones críticas mantienen sus mecanismos persistentes.

La revisión de `Program.cs`, registros de servicios y controladores no encontró uso explícito de `IMemoryCache`, caché distribuida ni caché de salida. El límite de consultas y las respuestas privadas con `no-store` cumplen funciones distintas. No se habilita una caché en esta etapa.

| Pendiente | Decisiones afectadas | Acción antes de implementar |
| --- | --- | --- |
| PD-01 | DEC-08/10 | Definir carga, desempate final, cadencia y reasignación. |
| PD-02/03/04 | DEC-02/10 | Diseñar conciliación tardía, escalamiento, caducidad y reemisión del código. |
| PD-05 | DEC-09/12 | Seleccionar proveedor y diseñar duración de confirmación, sesión y factor institucional. |
| PD-06 | DEC-05/11 | Diseñar restricciones registrales, formatos, mantenimiento e indicadores de aptitud. |
| PD-07 | DEC-03/11 | Probar aprobación simulada, biblioteca y licencia PDF/QR. |
| PD-08/09 | DEC-12/14/15 | Comprobar proveedores, costes y medición de metas aprobadas. |
| PD-10 | DEC-01/07/08/13/15 | Verificar destinos efectivos e historiales en copia aislada y diseñar transición. |

Para decisiones futuras, registrar ID, estado, contexto, alternativas, consecuencias, referencias y evidencia. No sobrescribir un antecedente sin indicar sustitución. `21-validacion-del-analisis.md` conserva los hallazgos del análisis; VAL-01 a VAL-04 están reconciliados documentalmente. La arquitectura objetivo no constituye validación del código actual.
