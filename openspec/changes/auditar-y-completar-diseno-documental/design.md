# Design

## Context

La documentación existente contiene ocho documentos de análisis, tres vistas arquitectónicas generales y tres vistas C4. La revisión inicial evidencia que el núcleo funcional está trazado hasta RF-16, pero las fronteras externas y las capacidades operativas no están desarrolladas con el mismo nivel de detalle:

- C1 identifica SAT, pero no RENIEC ni un sistema de Firma Digital explícito.
- C2 y C3 describen responsabilidades internas, pero no adaptadores, contratos ni manejo de fallos de integraciones.
- El almacenamiento documental aparece como una responsabilidad genérica, sin clasificación de archivos, metadatos, integridad, retención ni recuperación.
- RNF-02 y RNF-04 mencionan auditoría y respaldos, pero no existe un flujo documental de errores, seguridad operativa o recuperación ante desastre.
- El validador comprueba estructura, identificadores y referencias, pero no valida cobertura de integraciones, almacenamiento o consistencia entre vistas.

## Goals / Non-Goals

**Goals:**

- Emitir una matriz de hallazgos con severidad, evidencia, impacto y corrección documental.
- Normalizar los límites de RENIEC, SAT y Firma Digital en análisis, arquitectura y C4.
- Definir contratos documentales para entradas, salidas, autenticación, idempotencia, errores, reintentos y auditoría.
- Completar el diseño de almacenamiento, seguridad operativa, gestión de errores y respaldo/recuperación.
- Mantener trazabilidad entre nuevos documentos, requisitos, actores, módulos, componentes y diagramas.

**Non-Goals:**

- No implementar integraciones, servicios, colas, almacenamiento ni políticas en código.
- No seleccionar credenciales, endpoints reales, proveedores concretos ni secretos.
- No inventar métricas operativas no sustentadas; las decisiones pendientes deben quedar explícitas.
- No convertir la auditoría documental en una revisión de vulnerabilidades del código fuente.

## Decisions

### Auditoría por capas

La revisión se organizará en cuatro capas: análisis funcional, arquitectura general, C4 y validación automatizada. Cada hallazgo se clasificará como inconsistencia, omisión, ambigüedad o riesgo de diseño, con referencia a archivo y sección.

Se descarta revisar únicamente mediante el validador porque este no detecta brechas semánticas ni ausencia de sistemas externos.

### Documentos complementarios

Se crearán como mínimo, si la auditoría confirma la necesidad:

- `analisis-de-sistema/09-gestion-de-errores.md`: catálogo de errores, estados, reintentos, idempotencia, mensajes y auditoría.
- `analisis-de-sistema/10-flujos-de-seguridad.md`: autenticación, autorización, Zero Trust, MFA o step-up, sesiones, incidentes y trazabilidad.
- `analisis-de-sistema/11-respaldo-y-recuperacion.md`: clasificación de datos, RPO/RTO, respaldos, restauración, pruebas y continuidad.
- `arquitectura/almacenamiento-documental.md`: tipos de archivo, metadatos, integridad, versionado, retención, acceso y recuperación.
- `arquitectura/integraciones-externas.md`: RENIEC, SAT y Firma Digital, con contratos, seguridad, disponibilidad, errores y auditoría.

La creación queda condicionada a la evidencia de la auditoría, pero las tareas deben producir una decisión explícita para cada documento; no se omitirá una brecha confirmada.

### Integraciones externas

RENIEC se modelará como fuente de validación de identidad y datos mínimos; SAT como pasarela de pago y conciliación; Firma Digital como servicio o frontera PKI para firma y validación. Cada integración tendrá actor/sistema, datos intercambiados, autenticación, correlación, idempotencia, timeout, reintentos, error funcional/técnico y evidencia de auditoría.

### Validación y regresión

El validador se ampliará solo después de fijar el conjunto documental final. Además de validar archivos, tablas, Mermaid e identificadores, se agregará una prueba negativa de documento faltante o referencia inválida y una comprobación de ausencia de archivos C#, `.csproj` y `.sln` modificados.

## Risks / Trade-offs

- [Riesgo] Especificar integraciones con demasiados detalles puede fijar proveedores prematuramente → [Mitigación] documentar contratos y capacidades, no endpoints ni productos concretos.
- [Riesgo] Añadir documentos puede duplicar requisitos existentes → [Mitigación] usar documentos complementarios y mantener referencias cruzadas hacia RF, RNF, RC, DA y C4.
- [Riesgo] La auditoría puede revelar decisiones que requieren validación institucional → [Mitigación] registrar decisiones abiertas sin ocultarlas ni resolverlas con supuestos.
- [Riesgo] El conjunto documental esperado puede quedar desactualizado → [Mitigación] actualizar README y validador en la misma entrega.

## Migration Plan

1. Levantar la matriz de hallazgos y acordar el alcance de cada corrección documental.
2. Corregir primero identificadores, referencias y fronteras de integración.
3. Crear los documentos complementarios confirmados y conectar sus referencias.
4. Actualizar diagramas C1-C3 y documentos de estilo/enfoque cuando cambien las fronteras.
5. Ejecutar validación positiva, pruebas negativas y validación estricta OpenSpec.
6. No aplica migración de runtime; el rollback consiste en revertir únicamente Markdown y el validador documental.
