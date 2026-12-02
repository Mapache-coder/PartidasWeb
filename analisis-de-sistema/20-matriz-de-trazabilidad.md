# 20. Matriz de trazabilidad — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2`

**Estado:** matriz documental del alcance objetivo. No certifica implementación ni resultados de pruebas. Las relaciones principales provienen de los catálogos v2; las pruebas CP se definen en el documento 19. Cuando no existe una referencia explícita, se indica «—» o una relación derivada de revisión; no se inventa un identificador de vista para una función diferida.

## 1. Fuentes y convención

Los catálogos propietarios definen los IDs. Esta matriz establece los vínculos funcionales principales e inversos HU/RF y los CP; las referencias generales de `02` cubren REQ y pueden incluir RF/CU cuando corresponda. `07` agrega vínculos de calidad y CU por historia. `08` resume RF por caso. Aplican las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md).

| Identificador | Documento fuente |
| --- | --- |
| ACT | 01-actores.md |
| HU | 02-historias-de-usuario.md |
| REQ-RC / REQ-NF / PD | requerimientos.md |
| RF | 03-requisitos-funcionales.md |
| AC / RC / DA | 04, 05, 06 respectivamente |
| RNF / CU / ERR | 07, 08, 09 respectivamente |
| SEG / RCV / AUD / EVT | 10, 11, 12 respectivamente |
| RN / M / PN | 13, 14, 15 respectivamente |
| Estados lógicos / UI / PER | 16, 17, 18 respectivamente |
| CP / CP-NF | 19-datos-de-prueba.md |

## 2. Trazabilidad funcional principal

Cada fila conserva el vínculo RF→REQ-RC/HU del catálogo 03. CU, UI, RN, PN y PER se obtienen de sus tablas fuente cuando mencionan explícitamente el RF. Las relaciones transversales no se infieren como si fueran exhaustivas: las políticas de seguridad y permisos por recurso se aplican a todas las operaciones pertinentes. Los CP por requisito se derivan de sus criterios de aceptación. Un CP puede comprobar varias reglas aunque aquí tenga un RF principal.

| RF | Módulo | REQ-RC | HU | CU | RN | PN | UI | PER | Prueba | Prioridad |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| RF-01 | M01 | REQ-RC-01 | HU-13 | CU-09 | RN-12, RN-15, RN-18 | PN-01, PN-02 | UI-04, UI-08 | PER-04, PER-07 | CP-01 | Alta |
| RF-02 | M02 | REQ-RC-02 | HU-01 | CU-01 | RN-01, RN-19, RN-20, RN-21 | PN-03 | UI-01, UI-02, UI-18 | PER-01, PER-21 | CP-02 | Alta |
| RF-03 | M03 | REQ-RC-12 | HU-02, HU-17 | CU-01 | RN-01, RN-03, RN-04, RN-06, RN-13, RN-14, RN-21, RN-27 | PN-03 | UI-09, UI-10 | PER-11 | CP-03 | Alta |
| RF-04 | M04 | REQ-RC-13 | HU-03, HU-32 | CU-02, CU-18 | RN-03, RN-05, RN-06, RN-14, RN-24, RN-25, RN-26, RN-39 | PN-04 | UI-10, UI-11 | PER-03, PER-12 | CP-04 | Alta |
| RF-05 | M03 | REQ-RC-06, REQ-RC-16 | HU-04, HU-23 | CU-03, CU-10, CU-12 | RN-30 | PN-06 | UI-16, UI-17 | PER-13, PER-19, PER-20, PER-26, PER-28 | CP-05 | Alta |
| RF-06 | M05 | REQ-RC-07 | HU-05, HU-31 | CU-04 | RN-11, RN-32, RN-33, RN-39 | PN-08 | UI-21 | PER-13, PER-20, PER-23, PER-30, PER-32, PER-33 | CP-06 | Alta |
| RF-07 | M05 | REQ-RC-08 | HU-06 | CU-04 | RN-11, RN-13, RN-32, RN-34, RN-35 | PN-08, PN-09 | UI-14, UI-21 | PER-16, PER-33 | CP-07 | Alta |
| RF-08 | M08 | REQ-RC-18 | HU-07 | CU-05 | RN-44 | PN-11 | UI-23 | PER-13, PER-37 | CP-08 | Media |
| RF-09 | M08 | REQ-RC-18 | HU-07, HU-22 | CU-05, CU-11 | RN-44 | PN-11 | UI-23 | PER-37 | CP-09 | Media |
| RF-10 | M08 | REQ-RC-18, REQ-RC-10 | HU-07 | CU-05 | — | — | — | — | CP-10 | Diferida |
| RF-11 | M01 | REQ-RC-01, REQ-RC-11 | HU-08, HU-13, HU-16 | CU-06, CU-09 | RN-17 | PN-02 | UI-06, UI-30 | PER-06, PER-08 | CP-11 | Alta |
| RF-12 | M01 | REQ-RC-11 | HU-08, HU-17 | CU-01, CU-06, CU-09 | RN-02, RN-16, RN-19, RN-34, RN-43 | PN-03, PN-09 | UI-24 | PER-40 | CP-12 | Alta |
| RF-13 | M08 | REQ-RC-10 | HU-08 | CU-06 | RN-40 | PN-11 | UI-27 | PER-43 | CP-13 | Alta |
| RF-14 | M03 | REQ-RC-06, REQ-RC-09, REQ-RC-15 | HU-09, HU-10 | CU-03, CU-07 | RN-30 | PN-07 | UI-13, UI-17 | PER-15, PER-27 | CP-14 | Alta |
| RF-15 | M06 | REQ-RC-09, REQ-RC-15 | HU-11, HU-22 | CU-07, CU-11 | RN-31, RN-41 | PN-07, PN-09, PN-11 | UI-12, UI-28 | PER-18 | CP-15 | Alta |
| RF-16 | M02 | REQ-RC-04 | HU-12 | CU-08 | — | — | — | — | CP-16 | Diferida |
| RF-17 | M02 | REQ-RC-05 | HU-14 | CU-03, CU-08 | RN-20, RN-23 | PN-06 | UI-18 | PER-22 | CP-17 | Alta |
| RF-18 | M01 | REQ-RC-01 | HU-15 | CU-09 | RN-12 | PN-01 | UI-05 | PER-05 | CP-18 | Alta |
| RF-19 | M01 | REQ-RC-01 | HU-16 | CU-09 | RN-12, RN-17 | PN-02 | UI-07 | PER-06 | CP-19 | Alta |
| RF-20 | M02 | REQ-RC-03 | HU-20 | CU-08 | RN-09, RN-22 | PN-06 | UI-18, UI-19 | PER-21, PER-23, PER-24, PER-25 | CP-20 | Alta |
| RF-21 | M03 | REQ-RC-14 | HU-18, HU-19 | CU-10 | RN-07, RN-28, RN-29 | PN-05 | UI-16, UI-20 | PER-19, PER-29, PER-39 | CP-21 | Alta |
| RF-22 | M03 | REQ-RC-14, REQ-RC-07 | HU-19, HU-04 | CU-10 | RN-07, RN-22 | PN-05 | UI-20 | PER-26, PER-29 | CP-22 | Alta |
| RF-23 | M03 | REQ-RC-15, REQ-RC-08 | HU-21, HU-22 | CU-07, CU-11 | RN-08, RN-31, RN-35 | PN-11 | UI-09, UI-12, UI-16, UI-20 | PER-14, PER-20, PER-38 | CP-23 | Alta |
| RF-24 | M04 | REQ-RC-16 | HU-23, HU-24 | CU-12 | RN-10, RN-36, RN-37 | PN-10 | UI-17, UI-26 | PER-28, PER-34 | CP-24 | Alta |
| RF-25 | M04 | REQ-RC-16 | HU-25 | CU-12 | RN-10, RN-36, RN-37, RN-39 | PN-10 | UI-15, UI-26 | PER-17 | CP-25 | Alta |
| RF-26 | M04 | REQ-RC-16 | HU-26 | CU-13 | RN-10, RN-37, RN-38 | PN-10 | UI-15, UI-22 | PER-35, PER-36 | CP-26 | Alta |
| RF-27 | M05 | REQ-RC-08 | HU-27 | CU-14 | RN-34 | PN-09 | UI-03 | PER-02 | CP-27 | Alta |
| RF-28 | M07 | REQ-RC-17 | HU-28 | CU-15 | RN-42 | PN-12 | UI-01, UI-29 | PER-10 | CP-28 | Media |
| RF-29 | M08 | REQ-RC-11, REQ-RC-18 | HU-08, HU-29 | CU-06, CU-16 | RN-05, RN-29, RN-43 | PN-11 | UI-24, UI-25 | PER-39, PER-40, PER-41, PER-42, PER-44 | CP-29 | Alta |
| RF-30 | Transversal | REQ-RC-19 | HU-30 | CU-17 | — | — | UI-01, UI-30 | PER-09 | CP-30 | Media |
| RF-31 | M05 | REQ-RC-06, REQ-RC-07 | HU-31 | CU-04 | RN-30, RN-33 | PN-07, PN-08 | UI-21 | PER-31 | CP-31 | Alta |
| RF-32 | M04 | REQ-RC-13 | HU-32 | CU-02, CU-18 | RN-05, RN-24, RN-26 | PN-04 | UI-11 | PER-13 | CP-32 | Alta |
| RF-33 | M03 | REQ-RC-12 | HU-17 | CU-01 | RN-02, RN-16, RN-20 | PN-03 | UI-02, UI-10 | PER-11 | CP-33 | Alta |
| RF-34 | M06 | REQ-RC-01 | HU-13, HU-15, HU-16 | CU-09 | RN-12, RN-18, RN-41 | PN-01, PN-02 | UI-05, UI-07, UI-08 | PER-05 | CP-34 | Alta |

Notas: RF-10 y RF-16 se conservan como diferidos. RF-13 no necesita una regla exclusiva de interfaz; UI-27 cubre consulta y los eventos se generan transversalmente. RF-30 es presentación transversal y PN no lo enumera en cada flujo. El control de autorización no se limita a la columna PER: el documento 18 aplica condiciones de rol/recurso/estado. Una celda «—» significa que no se localizó referencia explícita en la tabla respectiva, no que se deba implementar un requisito nuevo.

## 3. Trazabilidad inversa por historia de usuario

Actor según catálogo HU; relación con RF según tabla de trazabilidad de 03. La prueba listada es la del RF principal asociado y debe ampliarse para cubrir el criterio de aceptación completo de la historia.

| HU | ACT | Necesidad (catálogo 02) | RF | CP |
| --- | --- | --- | --- | --- |
| HU-01 | ACT-01, ACT-09 | Buscar actas mediante criterios autorizados. | RF-02 | CP-02 |
| HU-02 | ACT-01 | Seleccionar una partida y confirmar sus datos sin redactar solicitud. | RF-03 | CP-03 |
| HU-03 | ACT-01 | Pagar cada partida mediante SAT simulado. | RF-04 | CP-04 |
| HU-04 | ACT-02 | Revisar las solicitudes pagadas que me asignaron. | RF-05, RF-22 | CP-05, CP-22 |
| HU-05 | ACT-03 | Revisar y aprobar PDF ficticio con «Firmar documento». | RF-06 | CP-06 |
| HU-06 | ACT-01 | Descargar y volver a descargar mi PDF emitido. | RF-07 | CP-07 |
| HU-07 | ACT-02, ACT-04 | Consultar indicadores operativos según mis permisos. | RF-08, RF-09, RF-10 | CP-08, CP-09, CP-10 |
| HU-08 | ACT-04 | Gestionar cuentas institucionales, roles y revisar auditoría. | RF-11, RF-12, RF-13, RF-29 | CP-11, CP-12, CP-13, CP-29 |
| HU-09 | ACT-02 | Registrar observaciones subsanables. | RF-14 | CP-14 |
| HU-10 | ACT-01 | Presentar correcciones solicitadas. | RF-14 | CP-14 |
| HU-11 | ACT-01 | Ver alertas y acciones requeridas. | RF-15 | CP-15 |
| HU-12 | ACT-02 | Revisar campos extraídos por OCR. | RF-16 | CP-16 |
| HU-13 | ACT-01 | Registrarme y recuperar contraseña mediante correo. | RF-01, RF-11, RF-34 | CP-01, CP-11, CP-34 |
| HU-14 | ACT-02 | Distinguir duplicados exactos de coincidencias de titulares. | RF-17 | CP-17 |
| HU-15 | ACT-01 | Confirmar mi correo electrónico. | RF-18, RF-34 | CP-18, CP-34 |
| HU-16 | ACT-01 | Verificar mi acceso con un código enviado al correo. | RF-11, RF-19, RF-34 | CP-11, CP-19, CP-34 |
| HU-17 | ACT-01 | Solicitar partidas propias o de terceros permitidos. | RF-03, RF-12, RF-33 | CP-03, CP-12, CP-33 |
| HU-18 | ACT-02 | Recibir solicitudes automáticamente. | RF-21 | CP-21 |
| HU-19 | ACT-03 | Recibir directamente documentos digitalizados, verificados y aptos. | RF-21, RF-22 | CP-21, CP-22 |
| HU-20 | ACT-02 | Localizar, escanear y cargar actas físicas de cualquier tipo. | RF-20 | CP-20 |
| HU-21 | ACT-01 | Consultar estado, historial y plazo de mis solicitudes. | RF-23 | CP-23 |
| HU-22 | ACT-02, ACT-03, ACT-04 | Identificar trámites próximos a vencer. | RF-09, RF-15, RF-23 | CP-09, CP-15, CP-23 |
| HU-23 | ACT-02 | Registrar imposibilidad de emitir una partida pagada. | RF-05, RF-24 | CP-05, CP-24 |
| HU-24 | ACT-04 | Autorizar una devolución justificada. | RF-24 | CP-24 |
| HU-25 | ACT-01 | Descargar mi orden de devolución. | RF-25 | CP-25 |
| HU-26 | ACT-10 | Verificar y registrar una devolución simulada. | RF-26 | CP-26 |
| HU-27 | ACT-08 | Verificar una emisión mediante QR o código. | RF-27 | CP-27 |
| HU-28 | ACT-09, ACT-01 | Consultar al chatbot sobre requisitos, tarifa y plazos. | RF-28 | CP-28 |
| HU-29 | ACT-04 | Configurar tarifa y disponibilidad del personal. | RF-29 | CP-29 |
| HU-30 | ACT-09, ACT-01, ACT-02, ACT-03, ACT-04, ACT-10 | Usar una interfaz morada, clara u oscura. | RF-30 | CP-30 |
| HU-31 | ACT-03 | Devolver un PDF observado para corrección. | RF-06, RF-31 | CP-06, CP-31 |
| HU-32 | ACT-01 | Consultar el resultado y comprobante de mi pago. | RF-04, RF-32 | CP-04, CP-32 |

## 4. Cobertura de requisitos generales y de calidad

| REQ-RC | Descripción breve | RF asociados en 03 | Pruebas |
| --- | --- | --- | --- |
| REQ-RC-01 | Identidad | RF-01, RF-11, RF-18, RF-19, RF-34 | CP-01, CP-11, CP-18, CP-19, CP-34 |
| REQ-RC-02 | Registro civil | RF-02 | CP-02 |
| REQ-RC-03 | Registro civil | RF-20 | CP-20 |
| REQ-RC-04 | OCR | RF-16 | CP-16 |
| REQ-RC-05 | Registro civil | RF-17 | CP-17 |
| REQ-RC-06 | Trámites | RF-05, RF-14, RF-31 | CP-05, CP-14, CP-31 |
| REQ-RC-07 | Certificación | RF-06, RF-22, RF-31 | CP-06, CP-22, CP-31 |
| REQ-RC-08 | Entrega | RF-07, RF-23, RF-27 | CP-07, CP-23, CP-27 |
| REQ-RC-09 | Comunicaciones | RF-14, RF-15 | CP-14, CP-15 |
| REQ-RC-10 | Administración | RF-10, RF-13 | CP-10, CP-13 |
| REQ-RC-11 | Identidad | RF-11, RF-12, RF-29 | CP-11, CP-12, CP-29 |
| REQ-RC-12 | Trámites | RF-03, RF-33 | CP-03, CP-33 |
| REQ-RC-13 | Finanzas | RF-04, RF-32 | CP-04, CP-32 |
| REQ-RC-14 | Trámites | RF-21, RF-22 | CP-21, CP-22 |
| REQ-RC-15 | Trámites | RF-14, RF-15, RF-23 | CP-14, CP-15, CP-23 |
| REQ-RC-16 | Finanzas | RF-05, RF-24, RF-25, RF-26 | CP-05, CP-24, CP-25, CP-26 |
| REQ-RC-17 | Asistencia | RF-28 | CP-28 |
| REQ-RC-18 | Administración | RF-08, RF-09, RF-10, RF-29 | CP-08, CP-09, CP-10, CP-29 |
| REQ-RC-19 | Presentación | RF-30 | CP-30 |

| RNF | Categoría | REQ-NF | AC | RC | DA | Prueba |
| --- | --- | --- | --- | --- | --- | --- |
| RNF-01 | Rendimiento | REQ-NF-02 | AC-02 | RC-02, RC-08 | DA-01, DA-05 | CP-NF-01 |
| RNF-02 | Seguridad y auditoría | REQ-NF-01, REQ-NF-08 | AC-01, AC-09 | RC-04, RC-09 | DA-02, DA-06 | CP-NF-02 |
| RNF-03 | Disponibilidad y portabilidad | REQ-NF-03, REQ-NF-07 | AC-03, AC-10 | RC-02, RC-08 | DA-04, DA-05 | CP-NF-03 |
| RNF-04 | Mantenibilidad y recuperabilidad | REQ-NF-03, REQ-NF-04 | AC-03, AC-04 | RC-01, RC-03, RC-05, RC-06 | DA-03, DA-09 | CP-NF-04 |
| RNF-05 | Accesibilidad | REQ-NF-05 | AC-05 | RC-10 | DA-04, DA-08 | CP-NF-05 |
| RNF-06 | Consistencia y concurrencia | REQ-NF-06 | AC-06 | RC-03, RC-11, RC-12 | DA-02, DA-05 | CP-NF-06 |
| RNF-07 | Integridad documental | REQ-NF-01, REQ-NF-06 | AC-01, AC-06 | RC-03, RC-04, RC-12 | DA-07 | CP-NF-07 |
| RNF-08 | Usabilidad | REQ-NF-05 | AC-07, AC-05 | RC-10, RC-11 | DA-01, DA-08 | CP-NF-08 |
| RNF-09 | Interoperabilidad | REQ-NF-04, REQ-NF-07 | AC-08 | RC-07, RC-12 | DA-04, DA-09 | CP-NF-09 |
| RNF-10 | Testeabilidad y observabilidad | REQ-NF-08 | AC-09 | RC-05, RC-09 | DA-02, DA-09 | CP-NF-10 |
| RNF-11 | Despliegue y costes | REQ-NF-07 | AC-10 | RC-02, RC-06, RC-08, RC-13 | DA-03, DA-09 | CP-NF-11 |
| RNF-12 | Protección de identidad y sesiones | REQ-NF-01 | AC-01 | RC-04, RC-09 | DA-06 | CP-NF-12 |

| REQ-NF | RNF asociados | CP-NF |
| --- | --- | --- |
| REQ-NF-01 | RNF-02, RNF-07, RNF-12 | CP-NF-02, CP-NF-07, CP-NF-12 |
| REQ-NF-02 | RNF-01 | CP-NF-01 |
| REQ-NF-03 | RNF-03, RNF-04 | CP-NF-03, CP-NF-04 |
| REQ-NF-04 | RNF-04, RNF-09 | CP-NF-04, CP-NF-09 |
| REQ-NF-05 | RNF-05, RNF-08 | CP-NF-05, CP-NF-08 |
| REQ-NF-06 | RNF-06, RNF-07 | CP-NF-06, CP-NF-07 |
| REQ-NF-07 | RNF-03, RNF-09, RNF-11 | CP-NF-03, CP-NF-09, CP-NF-11 |
| REQ-NF-08 | RNF-02, RNF-10 | CP-NF-02, CP-NF-10 |

## 5. Cobertura inversa de casos de uso y pantallas

| CU | Nombre | RF explícitos | UI (tabla 17) | CP |
| --- | --- | --- | --- | --- |
| CU-01 | Consultar y solicitar copia | RF-02, RF-03, RF-12, RF-33 | UI-01, UI-02, UI-10 | CP-02, CP-03, CP-12, CP-33 |
| CU-02 | Procesar pago de tasa | RF-04, RF-32 | UI-11 | CP-04, CP-32 |
| CU-03 | Evaluar solicitud y duplicidad | RF-05, RF-14, RF-17 | UI-16, UI-17 | CP-05, CP-14, CP-17 |
| CU-04 | Aprobar y entregar copia simulada | RF-06, RF-07, RF-31 | UI-14, UI-20, UI-21 | CP-06, CP-07, CP-31 |
| CU-05 | Consultar reportes e indicadores | RF-08, RF-09, RF-10 | UI-23 | CP-08, CP-09, CP-10 |
| CU-06 | Administrar acceso y auditoría | RF-11, RF-12, RF-13, RF-29 | UI-24, UI-27 | CP-11, CP-12, CP-13, CP-29 |
| CU-07 | Gestionar subsanaciones y alertas | RF-14, RF-15, RF-23 | UI-13, UI-17, UI-28 | CP-14, CP-15, CP-23 |
| CU-08 | Digitalizar y verificar acta (OCR diferido) | RF-16, RF-17, RF-20 | UI-18, UI-19 | CP-16, CP-17, CP-20 |
| CU-09 | Registrar, confirmar correo, acceder y recuperar contraseña | RF-01, RF-11, RF-12, RF-18, RF-19, RF-34 | UI-04, UI-05, UI-06, UI-07, UI-08, UI-30 | CP-01, CP-11, CP-12, CP-18, CP-19, CP-34 |
| CU-10 | Derivar y asignar automáticamente | RF-21, RF-22, RF-05 | UI-16, UI-20 | CP-05, CP-21, CP-22 |
| CU-11 | Consultar seguimiento y controlar plazos | RF-23, RF-15, RF-09 | UI-09, UI-12, UI-28 | CP-09, CP-15, CP-23 |
| CU-12 | Evaluar devolución y emitir orden | RF-24, RF-25, RF-05 | UI-15, UI-17, UI-26 | CP-05, CP-24, CP-25 |
| CU-13 | Registrar devolución en caja SAT simulada | RF-26 | UI-15, UI-22 | CP-26 |
| CU-14 | Verificar emisión pública | RF-27 | UI-03 | CP-27 |
| CU-15 | Consultar al asistente inteligente | RF-28 | UI-29 | CP-28 |
| CU-16 | Configurar tarifa y disponibilidad | RF-29 | UI-24, UI-25 | CP-29 |
| CU-17 | Utilizar tema y navegación | RF-30 | UI-30 | CP-30 |
| CU-18 | Consultar comprobante y estado de pago | RF-32, RF-04 | UI-11 | CP-04, CP-32 |

## 6. Cobertura de reglas y decisiones

| RN | RF explícitos | Pruebas funcionales candidatas | Estado de regla (fuente 13) |
| --- | --- | --- | --- |
| RN-01 | RF-02, RF-03 | CP-02, CP-03 | A |
| RN-02 | RF-12, RF-33 | CP-12, CP-33 | A |
| RN-03 | RF-03, RF-04 | CP-03, CP-04 | A |
| RN-04 | RF-03 | CP-03 | A |
| RN-05 | RF-04, RF-29, RF-32 | CP-04, CP-29, CP-32 | A/P (PD-02) |
| RN-06 | RF-03, RF-04 | CP-03, CP-04 | A |
| RN-07 | RF-21, RF-22 | CP-21, CP-22 | A |
| RN-08 | RF-23 | CP-23 | A (PD-03) |
| RN-09 | RF-20 | CP-20 | P (PD-06) |
| RN-10 | RF-24, RF-25, RF-26 | CP-24, CP-25, CP-26 | A |
| RN-11 | RF-06, RF-07 | CP-06, CP-07 | A |
| RN-12 | RF-01, RF-18, RF-19, RF-34 | CP-01, CP-18, CP-19, CP-34 | A |
| RN-13 | RF-03, RF-07 | CP-03, CP-07 | P/D (PD-02) |
| RN-14 | RF-03, RF-04 | CP-03, CP-04 | A (PD-02) |
| RN-15 | RF-01 | CP-01 | D |
| RN-16 | RF-12, RF-33 | CP-12, CP-33 | D |
| RN-17 | RF-11, RF-19 | CP-11, CP-19 | D |
| RN-18 | RF-01, RF-34 | CP-01, CP-34 | D |
| RN-19 | RF-02, RF-12 | CP-02, CP-12 | D |
| RN-20 | RF-02, RF-17, RF-33 | CP-02, CP-17, CP-33 | A (PD-06) |
| RN-21 | RF-02, RF-03 | CP-02, CP-03 | D |
| RN-22 | RF-20, RF-22 | CP-20, CP-22 | D |
| RN-23 | RF-17 | CP-17 | A (PD-06) |
| RN-24 | RF-04, RF-32 | CP-04, CP-32 | D |
| RN-25 | RF-04 | CP-04 | D |
| RN-26 | RF-04, RF-32 | CP-04, CP-32 | D |
| RN-27 | RF-03 | CP-03 | A (PD-02) |
| RN-28 | RF-21 | CP-21 | D |
| RN-29 | RF-21, RF-29 | CP-21, CP-29 | A (PD-01) |
| RN-30 | RF-05, RF-14, RF-31 | CP-05, CP-14, CP-31 | D |
| RN-31 | RF-15, RF-23 | CP-15, CP-23 | D |
| RN-32 | RF-06, RF-07 | CP-06, CP-07 | A (PD-07) |
| RN-33 | RF-06, RF-31 | CP-06, CP-31 | A (PD-07) |
| RN-34 | RF-07, RF-12, RF-27 | CP-07, CP-12, CP-27 | A (PD-07) |
| RN-35 | RF-07, RF-23 | CP-07, CP-23 | A (PD-07) |
| RN-36 | RF-24, RF-25 | CP-24, CP-25 | D |
| RN-37 | RF-24, RF-25, RF-26 | CP-24, CP-25, CP-26 | A (PD-04) |
| RN-38 | RF-26 | CP-26 | D |
| RN-39 | RF-04, RF-06, RF-25 | CP-04, CP-06, CP-25 | D |
| RN-40 | RF-13 | CP-13 | D |
| RN-41 | RF-15, RF-34 | CP-15, CP-34 | D |
| RN-42 | RF-28 | CP-28 | D |
| RN-43 | RF-12, RF-29 | CP-12, CP-29 | D |
| RN-44 | RF-08, RF-09 | CP-08, CP-09 | D |

## 7. Uso en OpenSpec y seguimiento

- Antes de `/opsx-propose`, seleccionar RF/HU/CU y reglas aplicables; consultar restricciones, drivers y PD. No usar esta matriz como sustituto de los criterios detallados. Cada cambio declarará qué requisitos incorpora, altera o difiere y qué casos CP/RNF cubre.
- En `specs/` describir escenarios verificables (Given/When/Then), incluidos fallos y autorización. En `design.md` indicar módulos y contratos afectados; en `tasks.md` incluir pruebas y actualización documental. No asignar identificadores definitivos de cambio hasta revisar el código y las especificaciones existentes.
- Tras `/opsx-apply`, registrar evidencia de pruebas por commit; actualizar matriz al archivar si cambian relaciones aprobadas. No marcar cumplimiento por mera existencia de una referencia.

| Campo de seguimiento | Valor inicial |
| --- | --- |
| Estado de implementación de cada RF | No verificado en esta revisión |
| Estado de cada CP y CP-NF | No ejecutado (RF-10/RF-16: diferidos) |
| Evidencia de pruebas | Pendiente de ejecución, commit y ambiente |
| Reconciliación de referencias heredadas | Pendiente de revisión en documento 21 |

## 8. Resultado de comprobación documental

| Catálogo | Total | Con referencia de cobertura indicada |
| --- | --- | --- |
| Requisitos generales funcionales | 19 | 19 |
| Historias de usuario | 32 | 32 |
| Requisitos funcionales | 34 | 34 |
| Requisitos funcionales con CP principal | 34 | 34 |
| Requisitos generales no funcionales | 8 | 8 |
| Requisitos no funcionales | 12 | 12 |
| Reglas de negocio con RF explícito | 44 | 44 |
| Casos de uso con RF explícito | 18 | 18 |
| Vistas con RF explícito | 30 | 30 |
| Operaciones de permiso con RF explícito | 44 | 44 |

Los conteos miden presencia de referencias, no cobertura de ejecución, ni ausencia de defectos. Revisar diferencias entre relaciones directas y transversales; las funciones diferidas conservan su trazabilidad.
