# Tasks

## 1. Auditoría y matriz de hallazgos

- [x] 1.1 Auditar los ocho documentos de `analisis-de-sistema/` y registrar inconsistencias, omisiones, ambigüedades y riesgos con archivo, sección, severidad y corrección propuesta; verificar que cada hallazgo sea reproducible.
- [x] 1.2 Auditar `arquitectura/`, C1, C2 y C3 contra actores, RF-01 a RF-16, RNF, AC, RC y DA; verificar cobertura y consistencia entre vistas.
- [x] 1.3 Auditar explícitamente almacenamiento de archivos y las integraciones RENIEC, SAT y Firma Digital; decidir qué documentos complementarios son obligatorios y verificar que no queden brechas confirmadas sin tarea.

## 2. Correcciones de análisis y arquitectura

- [x] 2.1 Corregir identificadores, referencias, estados, actores, matrices y casos de uso detectados en `analisis-de-sistema/`; verificar que la trazabilidad sea bidireccional y consistente.
- [x] 2.2 Actualizar `arquitectura/arquitectura-inicial.md`, `enfoque-arquitectonico.md`, `estilo-arquitectonico.md` y las vistas C4 para reflejar las fronteras de RENIEC, SAT, Firma Digital, almacenamiento y controles operativos; verificar diagramas Mermaid y tablas.
- [x] 2.3 Crear los documentos complementarios confirmados por la auditoría para gestión de errores, flujos de seguridad, respaldo/recuperación, almacenamiento documental e integraciones externas; verificar que cada uno tenga alcance, tablas, referencias y Mermaid cuando corresponda.

## 3. Validación SDD y calidad documental

- [x] 3.1 Actualizar `scripts/validate-analisis-sistema.ps1` y `README.md` para incluir el conjunto documental final y sus reglas; verificar rechazo de documentos faltantes, identificadores duplicados y referencias inválidas.
- [x] 3.2 Ejecutar el validador documental con un caso válido y casos defectuosos controlados; verificar salida exitosa para el primero y código distinto de cero para los segundos.
- [x] 3.3 Ejecutar validación estricta de OpenSpec para `auditar-y-completar-diseno-documental`; verificar que todos los artefactos y tareas sean válidos.
- [x] 3.4 Comprobar con `git diff --name-only` que solo se modificaron Markdown, el validador y artefactos OpenSpec; verificar que no existan cambios en `.cs`, `.csproj` ni `.sln`.
