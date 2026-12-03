# Tareas

- [x] 1.1 Aplicar identidad visible y fuente temporal ratificadas y conservar el formato de intentos ya aprobados y documentos publicados (RF-06/07/27).
- [x] 1.2 Persistir la identidad de constancia con la migración incremental `20261203155923_CertificateDisplayIdentityV2` y reutilizar el instante de aprobación de la emisión (RF-06/13).
- [x] 2.1 Importar originales primero y componer la constancia institucional posterior. Verificar dimensiones, orientación, orden, contenido y caras del PDF de dos páginas (RF-06/07).
- [x] 2.2 Integrar QR, hash y validación previa a publicación con reintentos, concurrencia y recuperación existentes. Comprobar que las emisiones anteriores conservan los mismos bytes y referencias (RF-06/07/27).
- [x] 3.1 Habilitar la vista previa privada en las rutas autorizadas de atención y firma. Verificar auditoría, vigencia y descarga privada ciudadana (RF-07/12/13/31).
- [x] 4.1 Ejecutar compilación, pruebas dirigidas, OpenSpec estricto, validador documental y comprobación de diferencias. Para pruebas relacionales, usar LocalDB desechable.

## Evidencia

- Dos pruebas de PDF verifican contenido y orden, dimensiones y rotaciones mixtas, segunda página para dúplex, leyenda, identidad, aprobación en hora peruana y decodificación del QR.
- Tres pruebas en LocalDB desechable verifican recuperación concurrente con relevo, SHA-256 de la descarga final, conservación de identidad y hora, compatibilidad de bytes y QR históricos tras la migración, identificador alternativo y vista previa con permisos vigentes y auditoría.
- Compilación sin advertencias ni errores, modelo EF sin cambios pendientes, OpenSpec estricto, validador documental y `git diff --check` correctos. La impresión física queda para las pruebas integrales.
- Verificación de escala: tres pruebas de PDF cubren formato convencional, multipágina con rotación y escalas distintas, y una página rotada con constancia del mismo tamaño efectivo. Tres pruebas LocalDB comprueban el rechazo sin publicación, la recuperación concurrente de una copia pendiente sin escala y la conservación de identidad y aprobación tras relevo.
