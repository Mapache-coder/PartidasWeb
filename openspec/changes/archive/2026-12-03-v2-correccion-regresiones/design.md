## Context

La línea base `SuiteCompleta.trx` registró 112 aprobadas de 124 pruebas. Seis fallos compartían una limpieza incompatible con la bitácora de solo inserción. La clave registral, las rutas protegidas y los avisos se contrastan con las capacidades consolidadas antes de ajustar su cobertura.

## Goals / Non-Goals

- Probar comportamiento efectivo en SQL y HTTP con datos ficticios y conservar las garantías de seguridad.
- Evitar cambios funcionales fuera de las regresiones, cambios de esquema, dependencias nuevas y modificaciones a la demostración.

## Decisions

- Cada prueba de persistencia posee un catálogo LocalDB recién migrado de nombre generado. La limpieza descarta ese catálogo y conserva la protección SQL de auditoría durante toda la prueba.
- Comprobar las columnas de la clave única y el cálculo persistido mediante metadatos SQL. Mantener la prueba de altas concurrentes con una misma clave.
- Verificar que la corrección de participantes con versión vigente conserva la revisión previa y persiste la nueva dentro del mismo guardado. Mantener el rechazo de versiones obsoletas.
- Registrar explícitamente personas y revisiones nuevas en EF Core. Si SQL rechaza un alta por duplicidad, liberar primero el seguimiento del participante, su nueva persona, el acta y el éxito provisional. Registrar el rechazo después de que SQL revierta el guardado y conservar la unicidad concurrente.
- Probar las rutas protegidas reales y comparar las respuestas neutrales de recuperación. Validar avisos y trabajos de correo por expediente, tipo y destinatario, con unicidad y exclusión de hitos para expedientes cerrados.

## Risks / Trade-offs

- Una migración completa por prueba incrementa el tiempo de ejecución. El aislamiento evita dependencias de orden y aplica las mismas restricciones que SQL.
- El correo integral requiere Mailpit limitado a loopback con destinatarios ficticios. El TRX nuevo se guarda fuera del repositorio.
