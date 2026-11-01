# Design

## Context

La arquitectura vigente identifica persistencia de expedientes, documentos, pagos y auditoría, además de adaptadores para SAT y Azure Functions, pero no define un modelo relacional ni contratos técnicos con suficiente precisión. La documentación debe ampliar ese diseño sin convertirlo en implementación: no hay migraciones, `DbContext`, clases C# ni conexiones reales en el alcance de este cambio.

## Goals / Non-Goals

**Goals:**

- Crear una fuente documental única para las tablas principales de `AuditoriaDB`.
- Hacer explícitas las relaciones entre expediente, acta, pago y evento de auditoría.
- Definir reglas de integridad, nulabilidad, estados, índices e idempotencia.
- Describir el mapeo EF Core esperado mediante entidades, `IEntityTypeConfiguration<T>` y registro por Options.
- Definir mensajes lógicos de entrada, salida y error para OCR y SAT, con correlación y trazabilidad.
- Mantener trazabilidad hacia RF-04, RF-13, RF-16, RF-17, ALM y EXT existentes.

**Non-Goals:**

- Crear o modificar código C#, migraciones, scripts SQL ejecutables o infraestructura.
- Elegir credenciales, URLs, proveedores alternativos o secretos de integración.
- Definir campos no requeridos por el alcance del Registro Civil.
- Cambiar reglas funcionales ya aprobadas de autenticación, OCR humano o prevención de duplicidad.

## Decisions

### 1. Tres documentos técnicos cohesivos

Se crearán:

- `arquitectura/modelado-base-datos.md`: modelo relacional de `AuditoriaDB`, tablas, columnas, claves, restricciones, índices, cardinalidades y ciclo de persistencia.
- `arquitectura/mapeo-ef-core.md`: convenciones de entidades, tipos CLR/SQL conceptuales, configuraciones por entidad, relaciones, índices, concurrencia, conversiones y patrón Options para registrar configuraciones.
- `arquitectura/contratos-integracion-datos.md`: contratos lógicos de Azure Functions OCR y SAT, payloads tabulares, estados, correlación, idempotencia, timeouts, errores y auditoría.

Esta separación evita mezclar persistencia con transporte y permite evolucionar cada contrato sin duplicar la arquitectura existente.

### 2. Modelo relacional centrado en cuatro tablas

`Expedientes` será la raíz del trámite y tendrá relación uno-a-muchos con `ActasRegistrales`, `PagosSat` y `AuditoriaLogs`. `ActasRegistrales` conservará los datos registrales, el origen digitalizado y el resultado OCR validado. `PagosSat` conservará referencias de orden, estado y conciliación sin almacenar secretos. `AuditoriaLogs` registrará actor, operación, recurso, resultado, correlación y fecha.

El diseño documentará la clave primaria de cada tabla, las claves foráneas hacia `Expedientes` cuando corresponda y restricciones de dominio para identificadores, estados, importes, fechas y hashes. El índice único de `ActasRegistrales` será `(TipoActa, NumeroActa, Anio)`; la coincidencia de titulares/DNI se documentará como control de detección antes de confirmar, no como sustituto del índice.

### 3. Mapeo EF Core explícito y desacoplado

Cada entidad tendrá una configuración separada siguiendo `IEntityTypeConfiguration<T>`. La documentación mostrará el registro centralizado mediante `ApplyConfigurationsFromAssembly` o un registro equivalente dentro de opciones de persistencia, dejando la elección final de proveedor para implementación.

Las decisiones de mapeo incluirán nombres de tabla/columna, longitudes, precisión decimal, enumeraciones como valores controlados, índices compuestos, claves foráneas, comportamiento de borrado y tokens de concurrencia. No se prescribirá una clase concreta inexistente en el código actual; se documentará el patrón esperado y sus puntos de extensión.

### 4. Contratos de integración agnósticos de transporte

OCR y SAT se describirán como contratos lógicos independientes de HTTP, mensajería o SDK. Cada operación tendrá identificador de correlación, versión de contrato, datos mínimos, estado y resultado auditable.

- OCR: solicitud de archivo o referencia, tipo de acta, campos esperados y correlación; respuesta con campos extraídos, confianza, versión del modelo, advertencias y estado que siempre requiere validación humana.
- SAT: creación o consulta de orden, importe, referencia del expediente, confirmación y conciliación; respuestas idempotentes y estados que no permiten avanzar ante timeout o resultado ambiguo.

Los errores se clasificarán como funcionales, técnicos, timeout, respuesta inválida, duplicado o autenticación, vinculándolos con la gestión documental de errores existente.

### 5. Trazabilidad y formato

Los tres documentos usarán tablas Markdown como estructura principal, diagramas Mermaid solo cuando aclaren relaciones o secuencias y referencias a los identificadores existentes. El validador documental se ampliará únicamente si la nueva documentación requiere reconocer archivos, identificadores o reglas adicionales; no se cambiarán sus exclusiones de alcance.

## Risks / Trade-offs

- **[Modelo demasiado prescriptivo]** → Mantener tipos y contratos como diseño lógico, etiquetar decisiones dependientes del proveedor y evitar SQL ejecutable.
- **[Duplicidad por datos incompletos]** → Tratar el índice compuesto como bloqueo de duplicados exactos y la coincidencia de titulares/DNI como alerta de revisión.
- **[Divergencia entre documentación y EF Core futuro]** → Exigir una tabla de trazabilidad entre entidad, configuración, columna, restricción y requisito antes de implementar.
- **[Reintentos que dupliquen pagos u OCR]** → Documentar claves de idempotencia, correlación y consulta de estado antes de repetir operaciones.
- **[Exposición de datos sensibles]** → Minimizar payloads, excluir secretos y registrar solo hashes, referencias y resultados necesarios.

## Migration Plan

No hay migración ejecutable en este cambio. La futura implementación deberá usar esta documentación como contrato previo, revisar el modelo contra la base existente si la hubiera, generar migraciones en un cambio separado y validar primero en un entorno no productivo. El rollback documental consiste en revertir los nuevos archivos sin afectar código ni datos.

## Open Questions

- El proveedor de base de datos y los tipos físicos definitivos se decidirán durante la implementación, manteniendo equivalencias con los tipos lógicos documentados.
- El mecanismo de transporte concreto para OCR y SAT se decidirá al crear los adaptadores, sin cambiar los contratos de datos, estados o errores definidos aquí.
