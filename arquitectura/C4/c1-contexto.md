# C4 - Nivel C1: Contexto del sistema

**Proyecto:** MiPartida Digital / PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** arquitectura objetivo, no inventario del código. Fuentes internas: `../../analisis-de-sistema/01-actores.md`, `14-modulos-funcionales.md`, `15-procesos-de-negocio.md`, `21-validacion-del-analisis.md` (en la misma carpeta de análisis), `../arquitectura-inicial.md` y `../enfoque-arquitectonico.md`.

## 1. Alcance de la vista

El sistema bajo diseño es MiPartida Digital, demostrador de solicitud y emisión de copias de actas de nacimiento, matrimonio y defunción para una municipalidad. Gestiona identidad, índice registral, trámites, pagos y devoluciones simulados, digitalización, firma, entrega, comunicaciones, orientación y auditoría. No opera registros institucionales reales ni dinero real. Los documentos de prueba se identifican como carentes de valor oficial.

C1 muestra personas y sistemas de software externos, no carpetas, bases de datos, tecnologías de presentación ni componentes internos. Los servicios SAT y RENIEC se representan como simulaciones internas en C3; no como conexiones externas activas. El DNIe es un dispositivo/credencial del firmante, no un sistema de software autónomo.

## 2. Catálogo de elementos

| ID | Elemento | Tipo | Responsabilidad / relación | Límite / referencia |
| --- | --- | --- | --- | --- |
| C4-C1-01 | MiPartida Digital | Sistema bajo diseño | Gestionar el ciclo de atención y emitir documentos de prueba. | Dentro; M01–M08 |
| C4-C1-02 | Ciudadano / solicitante | Persona | Registrarse, confirmar correo, acceder, solicitar actas permitidas, pagar, seguir y descargar. | Fuera; ACT-01 |
| C4-C1-03 | Trabajador municipal | Persona | Atender asignaciones, localizar, digitalizar, verificar y observar; proponer devolución motivada. | Fuera; ACT-02 |
| C4-C1-04 | Firmante autorizado | Persona | Revisar, firmar con DNIe, cargar documento firmado u observar. | Fuera; ACT-03 |
| C4-C1-05 | Administrador | Persona | Gestionar usuarios, personal, indicadores y auditoría. Configuración financiera sujeta a políticas pendientes. | Fuera; ACT-04 |
| C4-C1-08 | Herramienta local de firma | Sistema de software externo | Firmar PDF de prueba en equipo autorizado; intercambio mediado por persona. | Fuera; ACT-07, PD-07 |
| C4-C1-18 | Visitante / verificador público | Persona | Consultar existencia, verificar QR y obtener orientación mínima. | Fuera; ACT-09, ACT-08 |
| C4-C1-19 | Cajero SAT simulado | Persona | Verificar beneficiario y registrar devolución autorizada de uso único. | Fuera; ACT-10 |
| C4-C1-20 | Proveedor de correo | Sistema externo | Entregar mensajes de confirmación, segundo paso, recuperación y avisos. | Fuera; ACT-11, PD-05/08 |
| C4-C1-21 | Proveedor de IA | Sistema externo candidato | Generar orientación desde contenido permitido; alternativa local si falla. | Fuera; ACT-12, PD-08 |

Visitante y verificador son capacidades públicas del mismo perfil; no se añade un rol autenticado. Cajero simulado es un perfil humano de la aplicación, no conexión a caja institucional.

## 3. Relaciones de contexto

Las flechas indican quién inicia o usa una interacción, no un flujo de datos exhaustivo. Las respuestas son implícitas. Las relaciones candidatas no implican contratos ya implementados.

| ID | Origen | Destino | Interacción | Referencias |
| --- | --- | --- | --- | --- |
| C4-C1-10 | C4-C1-02 | C4-C1-01 | Solicita, se autentica, paga, consulta y descarga sus emisiones. | RF-01, RF-03, RF-04, RF-07, RF-19, RF-23, RF-33 |
| C4-C1-11 | C4-C1-03 | C4-C1-01 | Atiende, digitaliza, verifica y subsana asignaciones. | RF-05, RF-14, RF-20, RF-21 |
| C4-C1-12 | C4-C1-04 | C4-C1-01 | Obtiene preparado y devuelve firmado u observado. | RF-06, RF-31 |
| C4-C1-13 | C4-C1-05 | C4-C1-01 | Administra acceso y supervisa resultados. | RF-08, RF-09, RF-12, RF-13, RF-29 |
| C4-C1-16 | C4-C1-04 | C4-C1-08 | Firma localmente con DNIe; retorna por el portal (candidato). | RF-06, CU-04, PD-07 |
| C4-C1-22 | C4-C1-18 | C4-C1-01 | Busca existencia, verifica QR y consulta orientación. | RF-02, RF-27, RF-28 |
| C4-C1-23 | C4-C1-19 | C4-C1-01 | Comprueba beneficiario y registra devolución simulada. | RF-26, CU-13 |
| C4-C1-24 | C4-C1-01 | C4-C1-20 | Solicita entrega de correos transaccionales. | RF-18, RF-19, RF-34 |
| C4-C1-25 | C4-C1-01 | C4-C1-21 | Solicita orientación con contexto minimizado (candidato). | RF-28 |

## 4. Diagrama C1

```mermaid
flowchart LR
    V["Visitante / verificador<br/>Persona"] -->|"Consulta y verifica"| SYS
    C["Ciudadano<br/>Persona"] -->|"Solicita, paga y descarga"| SYS
    T["Trabajador municipal<br/>Persona"] -->|"Digitaliza y atiende"| SYS
    F["Firmante autorizado<br/>Persona"] -->|"Revisa y carga PDF firmado"| SYS
    A["Administrador<br/>Persona"] -->|"Gestiona y supervisa"| SYS
    S["Cajero SAT simulado<br/>Persona"] -->|"Registra devolución"| SYS
    SYS["MiPartida Digital<br/>Sistema de software"]
    F -->|"Firma local con DNIe"| SIGN["Herramienta de firma<br/>Software externo candidato"]
    SYS -->|"Solicita envío"| MAIL["Proveedor de correo<br/>Sistema externo"]
    SYS -. "Orientación opcional" .-> AI["Proveedor de IA<br/>Sistema externo candidato"]
    classDef system fill:#6d28d9,color:#ffffff,stroke:#4c1d95
    classDef person fill:#e0f2fe,color:#0c4a6e,stroke:#0369a1
    classDef external fill:#f1f5f9,color:#334155,stroke:#64748b
    class SYS system
    class V,C,T,F,A,S person
    class SIGN,MAIL,AI external
```

Mermaid con notación visual C4, sin dependencia de una biblioteca C4 externa. Flecha discontinua: integración candidata/opcional. La firma local es candidata PD-07: no se presupone API remota ni conexión del servidor al lector.

## 5. Equivalencia y retiro de identificadores históricos

| ID V1 | Elemento o relación anterior | Tratamiento V2 |
| --- | --- | --- |
| C4-C1-01 a C4-C1-05 | Plataforma y cuatro personas | Conservados con responsabilidades actualizadas. |
| C4-C1-06 / C4-C1-14 | SAT externo / interacción | Interno en C3: C4-C3-14, C4-C3-25; no conexión externa. |
| C4-C1-07 / C4-C1-15 | RENIEC externo / interacción | Interno en C3: C4-C3-13, C4-C3-26. |
| C4-C1-08 / C4-C1-16 | Firma externa / interacción | Conservados con cambio explícito a herramienta local y uso por firmante. |
| C4-C1-09 / C4-C1-17 | Azure Functions OCR / interacción | Diferidos; RF-16 permanece trazable; no aparecen en diagrama activo. |
| C4-C1-10 a C4-C1-13 | Relaciones de personas | Conservadas y ampliadas. |

Los nuevos identificadores C4-C1-18 a C4-C1-25 no reutilizan IDs históricos. No eliminar implementaciones antiguas sin inventario PD-10.

## 6. Límites de confianza y criterios de revisión

- Las consultas públicas y QR devuelven información mínima, nunca acceso directo a originales o PDF privados. No inferir que una partida no indexada no existe físicamente.
- El ciudadano requiere cuenta verificada para tramitar, incluso si solicita acta de otra persona; se aplican restricciones pertinentes (PD-06).
- El servidor verifica estados de pago, autorización y firma. Ni respuestas del navegador ni el código de barras constituyen por sí solos autorización.
- La clave privada y PIN del DNIe permanecen en el entorno del firmante; no se transmiten ni registran en el servidor.
- Correo no recibe actas completas; IA no recibe secretos, datos registrales personales ni permisos operativos. No genera o aprueba trámites.
- El proveedor de correo y el modelo IA se seleccionarán según PD-05/08; el flujo de firma se validará mediante prueba de concepto PD-07. Integraciones reales y expansión institucional quedan fuera de alcance.

**Validación prevista:** cotejar actores ACT-01 a ACT-12 (incluidos los simulados internos), renderizar Mermaid y contrastar límites con C2/C3. No se afirma que las conexiones, permisos o herramientas existan en el código actual.
