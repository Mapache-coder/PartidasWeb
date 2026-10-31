# C4 - Nivel C3: Componentes

Esta vista muestra componentes logicos dentro de la aplicacion de tramites. Los nombres representan responsabilidades y contratos documentales; no prescriben clases, namespaces ni cambios en codigo C#.

## Componentes logicos

| ID | Componente | Contenedor | Responsabilidad | Referencias |
| :--- | :--- | :--- | :--- | :--- |
| C4-C3-01 | Coordinador de expedientes | Aplicacion de tramites | Coordinar estados, transiciones, solicitudes y subsanaciones. | RF-03, RF-14 |
| C4-C3-02 | Coordinador de pagos | Aplicacion de tramites | Crear ordenes, procesar confirmaciones y conciliar pagos SAT. | RF-04 |
| C4-C3-03 | Validador documental | Aplicacion de tramites | Revisar actas, observaciones, evidencias y resultados OCR. | RF-05, RF-16 |
| C4-C3-04 | Coordinador de firma y entrega | Aplicacion de tramites | Solicitar firma PKI, generar PDF/A, QR y habilitar descarga. | RF-06, RF-07 |
| C4-C3-05 | Gestor de notificaciones | Aplicacion de tramites | Enviar comunicaciones de estado y registrar entregas o fallos. | RF-15 |
| C4-C3-06 | Servicio de autorizacion contextual | Identidad y seguridad | Evaluar identidad, rol, sesion, contexto y alcance de la operacion. | RF-11, RF-12 |
| C4-C3-07 | Registro de eventos de seguridad | Identidad y seguridad | Registrar decisiones de autenticacion, autorizacion y sesiones. | RF-13, RNF-02 |
| C4-C3-08 | Generador de indicadores | Analitica y OCR | Calcular reportes con periodo, filtros y reglas de calculo visibles. | RF-08, RF-09 |
| C4-C3-09 | Exportador controlado | Analitica y OCR | Generar exportaciones filtradas y registrar el alcance exportado. | RF-10 |
| C4-C3-10 | Procesador OCR asistido | Analitica y OCR | Extraer campos, confianza, fuente y version de procesamiento. | RF-16 |
| C4-C3-11 | Repositorio de expedientes | Persistencia transaccional | Persistir expedientes, estados, pagos y versiones de subsanacion. | RF-03, RF-14, RC-03 |
| C4-C3-12 | Repositorio de auditoria y documentos | Auditoria y almacenamiento documental | Conservar eventos, archivos firmados, evidencias y revisiones OCR. | RF-07, RF-13, RF-16, RNF-02 |

## Relaciones entre componentes

| ID | Origen | Destino | Interaccion documentada |
| :--- | :--- | :--- | :--- |
| C4-C3-13 | Coordinador de expedientes | Validador documental | Solicita revision y recibe observaciones o aprobacion. |
| C4-C3-14 | Coordinador de expedientes | Coordinador de pagos | Verifica que el pago habilite la revision. |
| C4-C3-15 | Coordinador de expedientes | Gestor de notificaciones | Comunica cambios de estado y solicitudes de subsanacion. |
| C4-C3-16 | Coordinador de expedientes | Repositorio de expedientes | Persiste estados, datos, evidencias y versiones. |
| C4-C3-17 | Validador documental | Procesador OCR asistido | Solicita extraccion y recibe campos con confianza. |
| C4-C3-18 | Aplicacion de tramites | Servicio de autorizacion contextual | Revalida el acceso antes de operaciones protegidas. |
| C4-C3-19 | Servicio de autorizacion contextual | Registro de eventos de seguridad | Registra la decision y el contexto evaluado. |
| C4-C3-20 | Generador de indicadores | Repositorio de expedientes | Consulta datos agregados con filtros operativos. |
| C4-C3-21 | Exportador controlado | Repositorio de auditoria y documentos | Registra usuario, fecha, filtros y resultado de exportacion. |
| C4-C3-22 | Coordinador de firma y entrega | Repositorio de auditoria y documentos | Conserva documento firmado, QR y evidencia de entrega. |

## Diagrama C3

```mermaid
flowchart LR
    expedientes[ C4-C3-01 Coordinador de expedientes ]
    pagos[ C4-C3-02 Coordinador de pagos ]
    validador[ C4-C3-03 Validador documental ]
    entrega[ C4-C3-04 Firma y entrega ]
    notificaciones[ C4-C3-05 Notificaciones ]
    autorizacion[ C4-C3-06 Autorizacion contextual ]
    seguridad[ C4-C3-07 Eventos de seguridad ]
    indicadores[ C4-C3-08 Indicadores ]
    exportador[ C4-C3-09 Exportador ]
    ocr[ C4-C3-10 Procesador OCR ]
    repositorio[( C4-C3-11 Repositorio de expedientes )]
    evidencias[( C4-C3-12 Auditoria y documentos )]
    expedientes --> pagos
    expedientes --> validador
    expedientes --> notificaciones
    expedientes --> repositorio
    validador --> ocr
    expedientes --> autorizacion
    autorizacion --> seguridad
    indicadores --> repositorio
    exportador --> evidencias
    entrega --> evidencias
```
