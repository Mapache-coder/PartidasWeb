# Tareas — Catálogo registral V2

## 1. Persistencia y transición

- [x] 1.1 Inventariar relaciones, claves, visibilidad y referencias de archivo, identificar consumidores que presuponen expediente o archivo y preparar un diagnóstico de solo lectura con respaldo y restauración de SQL y archivos. Revisar colisiones normalizadas y relaciones ambiguas antes del corte (RF-17/20, PD-06/10, CP-17/20).
- [x] 1.2 Preparar migraciones incrementales de expansión y desacoplamiento de AuditoriaDbContext. Verificar en LocalDB desechable la conservación de identificadores, vínculos e historiales, el alta sin expediente ni archivo y el límite de reversibilidad (RF-02/17/20, RN-20, CP-02/17/20).

## 2. Catálogo y originales

- [x] 2.1 Aplicar clave normalizada única de tipo, número y año y revisión de coincidencias parciales. Probar duplicados secuenciales y concurrentes, versión obsoleta, revocación de permiso, antifalsificación y ausencia de escrituras parciales (RF-12/17, CP-12/17).
- [x] 2.2 Incorporar carga, lectura, verificación, observación, clasificación y sustitución de originales privados. Probar acceso directo denegado, verificación de bytes y hash, versiones concurrentes, fallos parciales de SQL y archivo y auditoría minimizada (RF-13/20, CP-13/20).

## 3. Consulta y datos de demostración

- [x] 3.1 Implementar la consulta mínima de las actas visibles de los tres tipos, con controles de criterios y consultas masivas. Probar respuestas de existencia y ausencia, restricción, confidencialidad y separación respecto de la consulta de emisión (RF-02, CP-02).
- [x] 3.2 Generar y cargar en ambiente aislado 134 actas ficticias y 100 PDF, con 93 aptos, 7 no aptos y 34 actas físicas indexadas sin archivo. Verificar recuentos, hashes e idempotencia y conservar la ampliación configurable a 1.000 actas (PD-06, CP-02/17/20).

## 4. Verificación de regresión

- [x] 4.1 Ejecutar y registrar CP-02, CP-17 y CP-20. Separar evidencia HTTP, de almacenamiento y relacional en LocalDB desechable. Verificar políticas de autorización vigentes y ausencia de cambios en sesiones, trámites, pagos, firma u OCR (RF-02/12/13/17/20, PD-10).

## Evidencia

- **CP-02.** HTTP verificó los tres tipos, la respuesta mínima, el tratamiento de filas restringidas, el rechazo de la consulta 31 y la separación respecto de la consulta de emisión.
- **CP-17.** LocalDB verificó la colisión normalizada previa al cambio, el alta concurrente sin expediente artificial, la versión obsoleta y la preservación de asociaciones e historiales. HTTP verificó antifalsificación y revocación de permisos.
- **CP-20.** Se generaron y verificaron 100 PDF con hashes y marca de prueba. La segunda carga conservó 134 actas, 93 aptas digitalizadas, 7 no aptas digitalizadas y 34 físicas. Se verificaron el fallo de archivo, la evaluación con permiso revocable, la concurrencia y la reversión de una publicación que falla en SQL. La prueba unitaria confirma que la configuración de 1.000 conserva las claves y categorías iniciales.
- Compilación con cero errores y advertencias. Aprobaron 22 pruebas de aplicación y seguridad, 9 relacionales en LocalDB desechable y 1 unitaria de ampliación. La revisión de un catálogo real queda sujeta a autorización. [Diseño y diagnóstico previo](design.md)
- **Corrección de cierre CP-17.** Con la evidencia de aplicación limitada a catálogos de prueba desechables, se corrigió `20261202174517_RegistryCatalogV2` antes del despliegue. Aprobaron dos pruebas dirigidas en LocalDB desechable. Verificaron los 25 caracteres de espacio Unicode, los caracteres internos, el rechazo de colisiones antes de migrar, la conservación de texto y vínculos heredados, el rechazo directo en SQL y la unicidad bajo concurrencia. Se reutilizó la evidencia de CP-20 sin regenerar el dataset.
