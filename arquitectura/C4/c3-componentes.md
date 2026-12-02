# C4 - Nivel C3: Componentes

**Proyecto:** MiPartida Digital / PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** diseño lógico objetivo del contenedor C4-C2-02. No prescribe clases existentes ni proyectos nuevos. Fuentes: `c1-contexto.md`, `c2-contenedores.md`, `../estilo-arquitectonico.md`, `../enfoque-arquitectonico.md`, `../../analisis-de-sistema/14-modulos-funcionales.md` y los documentos 03, 16, 18, 20 y 21 de análisis.

## 1. Alcance y granularidad

Se amplía solamente la aplicación web PartidasWeb. Los ocho módulos M01–M08 agrupan componentes lógicos que colaboran dentro del mismo proceso, mediante contratos y DI. MVC, almacenamiento y composición son capacidades transversales, no módulos noveno o décimo. SQL, archivos privados y los proveedores externos se conservan fuera del límite del contenedor ampliado. Un componente C3 puede agrupar varias clases y servicios; no equivale a una biblioteca desplegable.

Se incluyen una vista general agrupada por módulo y dos vistas enfocadas en componentes para evitar un diagrama ilegible. Los IDs C4-C3 de V1 se conservan o se registran como históricos; los nuevos se asignan a partir de 29. El catálogo M01–M08 de 14 es canónico para propiedad funcional.

## 2. Catálogo de componentes activos

Todos pertenecen a C4-C2-02. Las interfaces indicadas son candidatas y se contrastarán con el código en PD-10.

| ID | Componente | Propietario | Responsabilidad / contrato candidato | Referencias |
| --- | --- | --- | --- | --- |
| C4-C3-01 | Coordinador de trámites | M03 | Crear solicitud, aplicar cupos, coordinar etapas y observar plazos; IRequestService, IRequestWorkflow. | RF-03, RF-05, RF-14, RF-23, RF-33 |
| C4-C3-02 | Coordinador de pagos | M04 | Calcular tarifa, crear orden, verificar, conciliar y consultar pago; IPaymentService, IPaymentStatusQuery, ITariffQuery. | RF-04, RF-32 |
| C4-C3-03 | Gestor de catálogo y originales | M02 | Buscar, verificar identidad registral de acta, detectar duplicados y versionar original apto; IRegistryQuery, IActRecordService, IOriginalDocumentService. | RF-02, RF-17, RF-20 |
| C4-C3-04 | Coordinador de certificación y entrega | M05 | Preparar PDF con QR antes de firma, verificar resultado, publicar y entregar; ICertificationService, IIssuanceQuery, IDeliveryService. | RF-06, RF-07, RF-27, RF-31 |
| C4-C3-05 | Gestor de avisos | M06 | Persistir y mostrar avisos, estado de envío y reintentos; INotificationService. | RF-15 |
| C4-C3-06 | Servicio de cuentas y autorización | M01 | Registro, confirmación, segundo paso, recuperación, sesiones, roles y autorización; IAccountService, IAccessPolicy. | RF-01, RF-11, RF-12, RF-18, RF-19 |
| C4-C3-07 | Escritor y consulta de auditoría | M08 | Registrar evidencia por puerto mínimo y consultar con autorización; Sin acceso de escritura arbitraria para otros módulos. `IAuditWriter`, `IAuditQuery`. | RF-13, RNF-02 |
| C4-C3-08 | Generador de indicadores | M08 | Consultas limitadas de propietarios, reportes y proyecciones; IReportingService. | RF-08, RF-09 |
| C4-C3-11 | Persistencia de trámites | M03 | Persistir solicitudes, historial, asignaciones y cupos; no escribir actas o pagos de otros módulos. | RF-03, RF-21, RF-23 |
| C4-C3-12 | Persistencia de auditoría | M08 | Conservar eventos y evidencias en SQL, sin almacenar PDF completos. | RF-13 |
| C4-C3-13 | Adaptador RENIEC simulado | M01 | Verificar DNI y fecha de emisión ficticios mediante IIdentityVerification. | RF-01, SEG-01, INT-02 |
| C4-C3-14 | Adaptador SAT simulado | M04 | Simular pago, conciliación y devolución mediante ISatProvider. | RF-04, RF-26, INT-01 |
| C4-C3-15 | Validador de firma | M05 | Verificar firma, certificado, correspondencia de preparado e integridad del PDF; ISignatureValidator. | RF-06, SEG-17, PD-07 |
| C4-C3-16 | Adaptador de archivos privados | Infraestructura | Operaciones de bytes y verificación técnica; reglas, metadatos y permisos pertenecen a M02/M05. | SEG-16, DEC-11 |
| C4-C3-29 | Presentación MVC | Transversal | Areas, Controllers, Razor Views y ViewModels; consumir contratos y validar entrada. | RF-30, EST-07, EST-09 |
| C4-C3-30 | Servicio de correo y adaptador | M06 | Enviar correos transaccionales y controlar reintentos; IEmailService. | RF-34, SEG-13, SEG-14 |
| C4-C3-31 | Servicio de asignación y plazos | M03 | Seleccionar personal autorizado, mantener cola y asignaciones únicas; IAssignmentService. | RF-21, RF-22, RF-23, PD-01/03 |
| C4-C3-32 | Servicio de devoluciones | M04 | Evaluar pago, generar orden autorizada y registrar código de uso único en caja; IRefundService. | RF-24, RF-25, RF-26 |
| C4-C3-33 | Servicio de orientación | M07 | Consultar conocimiento permitido y tarifa pública; fallback sin acceso a datos privados; IAssistantService, IKnowledgeSource. | RF-28, SEG-20 |
| C4-C3-34 | Adaptador IA | M07 | Consultar proveedor candidato con contexto mínimo; IAiProvider. | RF-28, INT-06, PD-08 |
| C4-C3-35 | Servicio de administración | M08 | Coordinar gestión autorizada de cuentas, personal, tarifa y configuración por contratos; IAdministrationService. | RF-29, RF-12, PD-02/04 |
| C4-C3-36 | Persistencia por propietario y composición | Infraestructura | Configurar EF Core y DI; facilitar acceso delimitado y trabajos durables. No actúa como API general de tablas ni impone un contexto por módulo. | DEC-07/08/10, EST-02/08/11 |

C4-C3-11 y C4-C3-12 son ejemplos explícitos de persistencia por propietario, no almacenes separados. La configuración común C4-C3-36 no sustituye sus reglas. El componente 07 de auditoría debe separar el puerto de escritura de las consultas administrativas para evitar ciclos.

## 3. Relaciones y límites de dependencia

| ID | Consumidor | Proveedor | Intercambio / límite |
| --- | --- | --- | --- |
| C4-C3-18 | C4-C3-01 | C4-C3-03 | Consulta elegibilidad y versión apta; revisión humana por flujo autorizado. |
| C4-C3-19 | C4-C3-01 | C4-C3-02 | Orden y confirmación de pago por contrato; M04 decide resultado financiero. |
| C4-C3-21 | C4-C3-01 | C4-C3-05 | Solicita aviso sin acoplar transacción a proveedor de correo. |
| C4-C3-22 | C4-C3-29 / 01 | C4-C3-06 | Contexto de actor y autorización; también aplicable en servicios protegidos. |
| C4-C3-23 | C4-C3-06 | C4-C3-07 | Audita resultado sin credenciales o tokens. |
| C4-C3-24 | C4-C3-04 | C4-C3-15 | Valida archivo recibido, no firma por el usuario. |
| C4-C3-25 | C4-C3-02 / 32 | C4-C3-14 | Simula y concilia operación identificada. |
| C4-C3-26 | C4-C3-06 | C4-C3-13 | Verifica identidad de cuenta (antes lo solicitaba expediente). |
| C4-C3-27 | C4-C3-03 | C4-C3-16 | Almacena y lee versión original autorizada. |
| C4-C3-28 | C4-C3-16 | C4-C2-06 | Opera bytes privados; metadatos se persisten por propietario en SQL. |
| C4-C3-37 | C4-C3-01 | C4-C3-31 | Selecciona ruta, asignación y seguimiento; una asignación por etapa. |
| C4-C3-38 | C4-C3-01 | C4-C3-04 | Solicita preparación y consulta resultado de emisión. |
| C4-C3-39 | C4-C3-04 | C4-C3-03 | Lee versión original verificada, sin modificarla. |
| C4-C3-40 | C4-C3-04 | C4-C3-16 | Almacena preparado/firmado y recupera para descarga autorizada. |
| C4-C3-41 | C4-C3-01 | C4-C3-32 | Solicita evaluación de devolución motivada; M04 posee decisión y orden. |
| C4-C3-42 | C4-C3-06 / 05 | C4-C3-30 | Solicita correo con información mínima; M01 conserva control de tokens. |
| C4-C3-43 | C4-C3-30 | C4-C1-20 | Entrega por proveedor candidato. |
| C4-C3-44 | C4-C3-33 | C4-C3-34 | Solicita orientación; fallback si falla. |
| C4-C3-45 | C4-C3-34 | C4-C1-21 | Consulta externa opcional y minimizada. |
| C4-C3-46 | C4-C3-33 | C4-C3-02 | Consulta tarifa por contrato de solo lectura; no solicita pago. |
| C4-C3-47 | C4-C3-35 / 08 | Contratos de M01/M02/M03/M04/M05 | Comandos administrativos y consultas permitidas, sin escrituras ajenas. |
| C4-C3-48 | M01–M08 | Puerto de C4-C3-07 | Registra evento mínimo correlacionado; auditoría crítica durable. |
| C4-C3-49 | Persistencia de cada propietario | C4-C2-05 | EF Core/SQL, transacciones y consultas acotadas; configuración C4-C3-36. |
| C4-C3-50 | C4-C3-29 | Contratos M01–M08 | Entrada de casos de uso, respuesta DTO y presentación; sin lógica de dominio en controlador. |
| C4-C3-51 | C4-C3-01 | C4-C3-11 | Guarda estado e historial propios con guardas atómicas. |
| C4-C3-52 | C4-C3-07 | C4-C3-12 | Persiste y consulta evidencia sin exponer modificación desde interfaz. |

Las relaciones expresan colaboraciones funcionales, no referencias entre ensamblados. Los resultados vuelven al consumidor o se recuperan de trabajos persistentes; no se requiere llamada inversa entre implementaciones. El host compone interfaces y adaptadores; no hay HTTP entre módulos. Cuando una transición involucra más de un propietario, se requiere transacción local o coordinación durable con guardas de concurrencia (DEC-10). No asumir acceso cruzado al contexto EF.

## 4. Vista general C3: agrupación por módulo

```mermaid
flowchart TB
    U["Personas de C1 / navegador"] -->|"HTTPS"| MVC
    subgraph APP["C4-C2-02 PartidasWeb - único contenedor de aplicación"]
        MVC["29 Presentación MVC<br/>Areas, Controllers, Razor"]
        ID["M01 Identidad<br/>06, 13"]
        REG["M02 Registro civil<br/>03"]
        REQ["M03 Trámites<br/>01, 11, 31"]
        PAY["M04 Finanzas<br/>02, 14, 32"]
        CERT["M05 Certificación<br/>04, 15"]
        NOT["M06 Comunicaciones<br/>05, 30"]
        AI["M07 Asistencia<br/>33, 34"]
        ADM["M08 Administración<br/>07, 08, 12, 35"]
        STORE["16 Adaptador archivos"]
        PERS["36 Configuración de persistencia<br/>y composición"]
        MVC --> ID & REG & REQ & PAY & CERT & NOT & AI & ADM
        REQ -->|"Elegibilidad"| REG
        REQ -->|"Pago / devolución"| PAY
        REQ -->|"Emisión"| CERT
        CERT -->|"Original verificado"| REG
        ID -->|"Correo"| NOT
        REQ -->|"Avisos"| NOT
        AI -->|"Tarifa pública"| PAY
        REG --> STORE
        CERT --> STORE
    end
    PERS -->|"EF Core / SQL"| DB[("C4-C2-05 SQL")]
    STORE --> DOC[("C4-C2-06 Archivos privados")]
    NOT --> MAIL["Correo externo"]
    AI -.-> PROVIDER["IA externa candidata"]
    classDef mod fill:#ede9fe,color:#4c1d95,stroke:#7c3aed
    class ID,REG,REQ,PAY,CERT,NOT,AI,ADM mod
```

Los números abreviados corresponden a C4-C3-xx. Las cajas M agrupan componentes, no son ocho contenedores. Para legibilidad, se omiten las llamadas a autorización/auditoría, consultas administrativas y las conexiones individuales de persistencia; las relaciones 22, 47, 48 y 49 las especifican. La siguiente vista amplía el recorrido central y la tercera el de identidad/servicios transversales.

## 5. Vista C3 enfocada: atención, pago, firma y devolución

```mermaid
flowchart LR
    USER["Ciudadano, trabajador, firmante y cajero"] --> UI
    subgraph APP["PartidasWeb - componentes del proceso principal"]
        UI["29 MVC"] --> REQ["01 Coordinador de trámites"]
        REQ --> ASS["31 Asignación y plazos"]
        REQ --> REG["03 Catálogo y originales"]
        REQ --> PAY["02 Pagos"]
        REQ --> REF["32 Devoluciones"]
        REQ --> CERT["04 Certificación y entrega"]
        REQ --> RP["11 Persistencia de trámites"]
        PAY --> SAT["14 SAT simulado interno"]
        REF --> SAT
        CERT --> REG
        CERT --> VAL["15 Validador de firma"]
        REG --> DOC["16 Adaptador de archivos"]
        CERT --> DOC
        UI --> PAY & REF & CERT & REG
    end
    RP --> DB[("SQL - datos de M03")]
    DOC --> FS[("Archivos privados")]
    F["Firmante autorizado"] -->|"Descarga y carga"| UI
    F -->|"Firma local con DNIe"| SIGN["Herramienta externa de firma"]
```

Se muestra acceso a SQL explícitamente para M03; los demás componentes con estado durable acceden a sus propios datos mediante persistencia delimitada (relación 49). La herramienta externa no recibe una llamada remota del validador. El PDF se prepara con QR antes de firmar, y el servidor verifica correspondencia, integridad y firma al recibirlo. No se presupone PDF/A obligatorio ni validación de certificados ya implementada.

### Secuencia de colaboración principal (complementaria a C3)

```mermaid
sequenceDiagram
    actor C as Ciudadano
    participant UI as MVC
    participant T as M03 Trámites
    participant R as M02 Registro civil
    participant P as M04 Finanzas
    participant F as M05 Certificación
    participant N as M06 Comunicaciones
    C->>UI: Confirmar acta y solicitar
    UI->>T: Crear solicitud autorizada
    T->>R: Consultar elegibilidad
    R-->>T: Acta elegible y referencia
    T->>P: Crear orden con tarifa vigente
    P-->>T: Referencia de orden
    T-->>UI: Solicitud y orden
    C->>UI: Pagar en simulación
    UI->>P: Procesar pago simulado
    P-->>UI: Resultado persistido
    Note over T,P: Activación por resultado verificado y recuperable, no por el navegador
    T->>P: Verificar confirmación
    P-->>T: Confirmado
    T->>R: Revalidar versión y aptitud
    alt Digitalizada, verificada y apta
        R-->>T: Versión apta
        T->>F: Preparar copia para firma
    else Requiere revisión o digitalización
        R-->>T: Revisión necesaria
        Note over T,R: Asignación persistente y atención humana
        R-->>T: Resultado de revisión consultado
        alt Original apto tras revisión
            T->>F: Preparar copia para firma
        else Imposible emitir
            T->>P: Evaluar devolución motivada
        end
    end
    opt Copia preparada y firmada correctamente
        Note over UI,F: Firmante descarga, firma localmente y carga por MVC
        T->>F: Consultar resultado de emisión validado
        F-->>T: Emisión disponible
        T->>N: Solicitar aviso al ciudadano
    end
```

La secuencia omite autenticación, auditoría y errores de proveedor para legibilidad; los controles son obligatorios según 10 y 18. La consulta de resultados se representa de forma conceptual: no fija polling, outbox ni estrategia de transacción. Un pago incierto no activa atención; las rutas no pueden finalizar simultáneamente en emisión y devolución incompatible. Plazo, cupo y autorización de devolución conservan pendientes PD-01 a PD-04.

## 6. Vista C3 enfocada: identidad, comunicaciones, asistencia y control

```mermaid
flowchart LR
    U["Personas autorizadas / navegador"] --> MVC
    subgraph APP["PartidasWeb - componentes transversales y de soporte"]
        MVC["29 MVC"] --> ID["06 Cuentas y autorización"]
        MVC --> AI["33 Orientación"]
        MVC --> ADM["35 Administración"]
        MVC --> REPORT["08 Indicadores"]
        MVC --> AUD["07 Auditoría"]
        ID --> REN["13 RENIEC simulado interno"]
        ID --> EMAIL["30 Correo y adaptador"]
        NOT["05 Avisos"] --> EMAIL
        ID -->|"Puerto de escritura"| AUD
        AUD --> AP["12 Persistencia auditoría"]
        AI --> AIA["34 Adaptador IA"]
        AI --> TARIFF["02 Consulta de tarifa pública"]
        ADM --> ID
        ADM --> OWN["Contratos administrativos<br/>de M02/M03/M04/M05"]
        REPORT -->|"Consultas acotadas"| OWN
    end
    EMAIL --> MAIL["Proveedor correo"]
    AIA -.-> EXT["Proveedor IA candidato"]
    AP --> DB[("SQL - auditoría")]
```

El bloque de contratos administrativos es una agrupación visual de contratos de componentes existentes, no un componente nuevo. Otros módulos consumen los puertos de aviso y auditoría sin depender de consultas de reportes. La IA queda limitada a orientación; consulta de estado propio es opcional y no se introduce como dependencia obligatoria. En esta vista se omiten otros accesos SQL por legibilidad.

## 7. Trazabilidad por módulo

| Propietario | Componentes C4-C3 | RF propios | CU principales |
| --- | --- | --- | --- |
| M01 | 06, 13 | RF-01, RF-11, RF-12, RF-18, RF-19 | CU-06, CU-09 |
| M02 | 03 | RF-02, RF-16 (diferido), RF-17, RF-20 | CU-01, CU-03, CU-08 |
| M03 | 01, 11, 31 | RF-03, RF-05, RF-14, RF-21, RF-22, RF-23, RF-33 | CU-01, CU-03, CU-07, CU-10, CU-11 |
| M04 | 02, 14, 32 | RF-04, RF-24, RF-25, RF-26, RF-32 | CU-02, CU-12, CU-13, CU-18 |
| M05 | 04, 15 | RF-06, RF-07, RF-27, RF-31 | CU-04, CU-14 |
| M06 | 05, 30 | RF-15, RF-34 | CU-07, CU-09, CU-11 |
| M07 | 33, 34 | RF-28 | CU-15 |
| M08 | 07, 08, 12, 35 | RF-08, RF-09, RF-10 (diferido), RF-13, RF-29 | CU-05, CU-06, CU-16 |
| Presentación transversal | 29 | RF-30 | CU-17 |
| Infraestructura transversal | 16, 36 | Soporte de RNF-04/06/07/09/10 | No caso de uso humano nuevo |

La cobertura de RF diferidos es histórica y no exige implementar el componente de OCR o exportación. Las relaciones CU pueden repetirse; el propietario funcional RF es único según 14.

## 8. Equivalencias de C3 original

| ID histórico | Tratamiento V2 |
| --- | --- |
| C4-C3-01 a 08 | Conservados, con nombres, propietarios y límites actualizados. |
| C4-C3-09 | Exportador controlado: diferido, RF-10; sin componente activo. |
| C4-C3-10 | Procesador OCR Azure Functions: diferido, RF-16; sin componente activo. |
| C4-C3-11 | Persistencia exclusiva de trámites; actas y pagos bajo propietarios correspondientes. |
| C4-C3-12 | Persistencia de auditoría SQL; documentos pasan a M02/M05 y adaptador 16. |
| C4-C3-13 a 16 | Conservados y redefinidos: simuladores, validador de firma y archivos privados. |
| C4-C3-17 | Respaldo y recuperación: control operativo de infraestructura según documento 11, no componente obligatorio del host. |
| C4-C3-18 / 19 | Conservados para colaboraciones del coordinador. |
| C4-C3-20 | Relación con OCR diferida. |
| C4-C3-21 a 25 | Conservadas y actualizadas. |
| C4-C3-26 | Origen cambia a M01, propietario de identidad. |
| C4-C3-27 / 28 | Actualizadas: bytes privados y metadatos bajo propietario. |
| C4-C3-29 a 52 | Nuevos IDs de componentes y relaciones (los 37 a 52 son relaciones). |

## 9. Criterios de aceptación arquitectónica y próximos pasos

| Control | Evidencia esperada (no ejecutada) |
| --- | --- |
| Frontera C2/C3 | Los componentes están en un único proyecto web y no se publican por separado. |
| Propiedad de datos | M03 no escribe pago, M04 no modifica solicitud, M05 no reemplaza original; revisión de EF/SQL. |
| Dependencias | Contratos explícitos, ausencia de ciclos de implementación, composición DI; puerto de auditoría aislado de reportes. |
| Autorización | Rol, recurso y estado comprobados aun si se llama una URL directa; permisos según 18. |
| Concurrencia | Pruebas SQL para cupos, pago repetido, asignación y devolución de uso único; guardas emisión/devolución. |
| Integridad | Prueba de concepto DNIe y validación de PDF; fallo de archivo no habilita descarga. |
| Integraciones | Simuladores locales, correo verificable y alternativa de orientación; no registrar secretos. |
| Trazabilidad | Revisar RF/HU/CU y EST con matriz 20, reconciliar históricos y ejecutar validador real. |

Pendientes: PD-01 a PD-09 conservan decisiones operativas/proveedores y PD-10 la revisión del código. El siguiente bloque definirá modelo de datos, mapeo EF Core y contratos de integración. No se fija número de DbContext, nombres de tablas, clases, librerías ni migraciones; no se ordena refactorizar desde estos diagramas. Renderizar Mermaid y revisar los límites con los diagramas originales y el repositorio antes del cierre.
