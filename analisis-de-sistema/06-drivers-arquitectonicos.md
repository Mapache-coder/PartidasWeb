# 06. Drivers arquitectónicos — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `desarrollo-v2`

**Estado:** análisis arquitectónicamente significativo; respuestas técnicas objetivo, no verificación de implementación. Se conservan DA-01 a DA-04 y se incorporan DA-05 a DA-09.

## 1. Propósito

Los drivers explican qué necesidades del negocio, restricciones y atributos de calidad condicionan el diseño. La arquitectura aprobada es monolito modular con ASP.NET Core MVC en un único proyecto web. Los módulos se delimitan por responsabilidad y se comunican mediante contratos y servicios internos. No se presupone un diseño de proyectos, DbContext o esquemas SQL definitivo.

## 2. Catálogo de drivers

| ID | Naturaleza | Driver | Objetivo | Prioridad | Requisitos relacionados |
| --- | --- | --- | --- | --- | --- |
| DA-01 | Negocio | Digitalización y atención directa | Reducir atención presencial y aprovechar el archivo digital con búsqueda y solicitudes sin escrito. | Alta | RF-02, RF-03, RF-20, RF-22; AC-02, AC-07; RC-13 |
| DA-02 | Operativo | Trazabilidad y control | Registrar solicitante, decisiones, pagos, asignaciones, firmas, accesos y devoluciones. | Alta | RF-13, RF-17, RF-26, RF-33; AC-01, AC-06, AC-09; RC-03, RC-04 |
| DA-03 | Institucional y técnico | Emisión digital y modularidad | Entregar documentos digitales verificables y evolucionar con un solo despliegue y límites internos claros. | Alta | RF-06, RF-07, REQ-NF-04; AC-04, AC-10; RC-01, RC-05, RC-06 |
| DA-04 | Técnico | Interoperabilidad y accesibilidad | Sustituir proveedores y permitir que los recorridos sigan siendo accesibles. | Media | RF-01, RF-04, RF-06, RF-28, RF-30, RF-34; AC-05, AC-08; RC-07, RC-10 |
| DA-05 | Negocio y operación | Automatización y consistencia transaccional | Respetar tres cupos activos, un pago por partida, asignación automática, derivación a firma y plazo máximo. | Alta | RF-03, RF-04, RF-21, RF-22, RF-23, RF-24, RF-25, RF-26; AC-02, AC-03, AC-06; RC-11, RC-12 |
| DA-06 | Seguridad | Identidad, privacidad y separación de funciones | Confirmar correo, verificar acceso y recuperación, limitar operaciones por rol y recurso. | Alta | RF-01, RF-11, RF-12, RF-18, RF-19, RF-33, RF-34; AC-01; RC-04, RC-09 |
| DA-07 | Documental | Integridad, firma y reutilización | Mantener actas independientes, versiones privadas y emisiones verificables sin recargar documentos ya aptos. | Alta | RF-06, RF-07, RF-17, RF-20, RF-22, RF-27, RF-31; AC-06; RC-03, RC-04, RC-12 |
| DA-08 | Experiencia de usuario | Trámite simple y accesible | Reducir pasos, mostrar confirmación y seguimiento, ofrecer modo claro/oscuro y orientación IA. | Alta | RF-02, RF-03, RF-15, RF-23, RF-28, RF-30; AC-05, AC-07; RC-10 |
| DA-09 | Proyecto y operación | Simplicidad de infraestructura, coste y evolución | Demostrar en Azure con recursos acotados, conservar código útil y avanzar mediante SDD verificable. | Alta | REQ-NF-07, REQ-NF-08; AC-04, AC-08, AC-09, AC-10; RC-02, RC-05, RC-07, RC-08, RC-13 |

La prioridad expresa impacto arquitectónico, no el orden de implementación de las funcionalidades.

## 3. Respuestas arquitectónicas y trade-offs

| Driver | Respuesta propuesta | Beneficio | Coste / riesgo / compensación | Evidencia prevista |
| --- | --- | --- | --- | --- |
| DA-01 | Catálogo registral independiente, búsqueda indexada y ruta manual/automática según aptitud del documento. | Reutilización y reducción de pasos. | Índice incompleto no equivale a inexistencia física; no cobrar sin coincidencia; mantener digitalización manual. | RF-02, RF-20, RF-22; pruebas de rutas. |
| DA-02 | Auditoría de acciones y correlación de operaciones. | Reconstruir decisiones y detectar anomalías. | Aumenta volumen de registros; minimizar datos, controlar acceso y evitar secretos. | RF-13; matriz de auditoría y pruebas. |
| DA-03 | Monolito modular, MVC Areas para presentación cuando corresponda, servicios y contratos internos; un proyecto web. | Menor complejidad de despliegue y evolución por negocio. | Menor aislamiento físico que proyectos independientes; imponer límites y revisar dependencias, no solo carpetas. | Revisión de código, pruebas de arquitectura y diagrama de módulos. |
| DA-04 | Adaptadores de RENIEC, SAT, firma, correo, almacenamiento e IA. | Sustituibilidad y pruebas sin servicios institucionales reales. | Simuladores no demuestran compatibilidad real; contratos futuros requieren validación; errores externos explícitos. | Pruebas de contrato y fallos. |
| DA-05 | Estados separados y reglas transaccionales; asignación persistente y cola lógica dentro del monolito. | Evitar dobles cobros, sobrecupos y asignaciones duplicadas. | Coordinación de concurrencia y reintentos; no depender de estado en memoria del proceso; aplicar menor carga activa, plazo de 48 h y alertas a 24 y 36 h. | Pruebas concurrentes, reintentos y recuperación. |
| DA-06 | Identity, políticas por rol/recurso, confirmación y segundo paso por correo, recuperación segura. | Protección del acceso y trazabilidad. | Correo no es prueba fuerte de identidad; indisponibilidad bloquea verificación; evaluar factor más fuerte para personal antes de producción. | Pruebas de acceso cruzado y tokens. |
| DA-07 | Repositorio privado, versiones, QR y leyenda antes de publicar; aprobación simulada por asignación y SHA-256 de bytes finales. | Integridad y reutilización de originales. | Conciliar SQL y archivos; el QR consulta el registro de emisión. | Prueba de aprobación, adulteración, simultaneidad y restauración. |
| DA-08 | Razor, Bootstrap, tema claro verde petróleo y blanco, oscuro morado, navegación simple y asistente de preguntas frecuentes. | Menor esfuerzo de aprendizaje. | Mantener accesibilidad en ambos temas y limitar el asistente a orientación institucional. | Evaluación de interfaz y pruebas de orientación. |
| DA-09 | App Service, Azure SQL y Blob privado; configuración por ambiente, pruebas y OpenSpec. | Demostración económica y reproducible. | Cuotas y runtime por verificar, riesgo de consumo y servicios no disponibles; mantener alternativa local y retirar recursos. | Prueba de humo, presupuesto e inventario de despliegue. |

## 4. Relaciones entre drivers, módulos y requisitos de calidad

| Módulo | Drivers principales | Calidad principal |
| --- | --- | --- |
| M01 Identidad y acceso | DA-04, DA-06 | AC-01, AC-08 |
| M02 Registro civil | DA-01, DA-07 | AC-02, AC-06 |
| M03 Gestión de trámites | DA-01, DA-02, DA-05, DA-08 | AC-02, AC-03, AC-06, AC-07 |
| M04 Gestión financiera | DA-02, DA-04, DA-05 | AC-01, AC-03, AC-06, AC-08 |
| M05 Certificación y entrega | DA-03, DA-06, DA-07 | AC-01, AC-06, AC-08 |
| M06 Comunicaciones | DA-04, DA-06, DA-08 | AC-03, AC-07, AC-08 |
| M07 Asistencia inteligente | DA-04, DA-08 | AC-01, AC-03, AC-07, AC-08 |
| M08 Administración y control | DA-02, DA-05, DA-09 | AC-01, AC-06, AC-09 |

AC-04 y AC-10 son transversales. Las responsabilidades concretas de cada módulo se detallarán en `14-modulos-funcionales.md`.

## 5. Flujo conceptual de decisión

```mermaid
flowchart TD
    A[DA-01: Buscar acta indexada] --> B{Coincidencia apta para solicitud}
    B -- No --> C[Informar sin habilitar pago]
    B -- Si --> D[DA-06: Identidad y acceso]
    D --> E[DA-05: Validar cupo y confirmar tarifa]
    E --> F[Confirmar pago SAT simulado]
    F --> G{DA-07: Documento verificado y apto}
    G -- Si --> H[Preparar y asignar a firmante]
    G -- No --> I[Asignar a trabajador]
    I --> J{Se puede preparar y verificar}
    J -- Si --> H
    J -- No subsanable --> K[Evaluar devolucion simulada]
    J -- Subsanable --> L[Corregir u observar]
    L --> I
    H --> M[Revisar y aprobar emisión simulada]
    M --> N{Firma e integridad validas}
    N -- Si --> O[Entregar documento autorizado]
    N -- No --> P[Observar y corregir]
    P --> H
    Q[DA-02: Auditoria transversal] -.-> F
    Q -.-> I
    Q -.-> K
    Q -.-> M
    Q -.-> O
```

Esquema ilustrativo de drivers y no máquina de estados. La vigencia del pago, subsanación, devoluciones y estados terminales se definirán en los documentos específicos.

## 6. Decisiones y alternativas a reconciliar

| Antecedente en `arquitectura/enfoque-arquitectonico.md` | Tratamiento para V2 |
| --- | --- |
| DEC-01 Monolito modular | Conservar y precisar MVC en un solo proyecto web; no microservicios. |
| DEC-02 Contratos SAT | Conservar contratos, pero usar SAT simulado y separar pago de solicitud. |
| DEC-03 Firma simulada y QR | Sustituye la prueba obligatoria con DNIe. Aprobar con «Firmar documento», conservar evidencia y validar integridad para emisión privada de prueba. |
| DEC-04 Azure Functions para OCR | Retirar como obligación del MVP; mantener antecedente y posibilidad futura, RF-16 diferida. |
| DEC-05 Índice y coincidencia de titulares | Conservar prevención de duplicados; definir clave y catálogo independiente en modelo de datos. |
| DEC-06 Tablas y Mermaid | Conservar documentación versionable, revisar validación y trazabilidad. |

No se modifican todavía los ADR ni los diagramas C4 originales. El contenido de `07-requisitos-no-funcionales.md`, los casos de uso y la matriz de auditoría conservan referencias históricas y se reconciliarán en los siguientes bloques. El validador del repositorio no se ha ejecutado.
