# Tasks

## 1. Requisitos e historias

- [x] 1.1 Agregar RF-08 a RF-10 para reportes, indicadores y exportacion controlada en `analisis-de-sistema/03-requisitos-funcionales.md`, verificando identificadores unicos y referencias completas.
- [x] 1.2 Agregar RF-11 a RF-13 para verificacion continua, minimo privilegio y auditoria Zero Trust en `analisis-de-sistema/03-requisitos-funcionales.md`, verificando su trazabilidad hacia seguridad y actores.
- [x] 1.3 Agregar RF-14 a RF-16 para subsanacion, notificaciones y OCR con IA en `analisis-de-sistema/03-requisitos-funcionales.md`, verificando que se documente la revision humana de resultados OCR.
- [x] 1.4 Incorporar HU-07 a HU-12 y mejorar criterios de aceptacion y referencias en `analisis-de-sistema/02-historias-de-usuario.md`, verificando que cada RF-08 a RF-16 tenga al menos una historia relacionada.

## 2. Trazabilidad y calidad

- [x] 2.1 Actualizar `analisis-de-sistema/08-casos-de-uso.md` con CU-05 a CU-08 para cubrir reportes, seguridad adaptativa, subsanacion/notificaciones y OCR, verificando actores, precondiciones, resultados y referencias.
- [x] 2.2 Actualizar `analisis-de-sistema/07-requisitos-no-funcionales.md` y su matriz de cobertura con las nuevas historias, requisitos, atributos, restricciones, drivers y casos de uso, verificando cobertura de HU-01 a HU-12.
- [x] 2.3 Ajustar `scripts/validate-analisis-sistema.ps1` solo si es necesario para reconocer RF-08 a RF-16 y las nuevas referencias, verificando que valide la documentacion correcta y rechace identificadores duplicados o tablas incompletas.

## 3. Verificacion documental

- [x] 3.1 Ejecutar `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1` y corregir cualquier incumplimiento, verificando salida exitosa.
- [x] 3.2 Ejecutar validacion estricta de OpenSpec para `ampliar-requisitos-modulos-transversales` y comprobar que todos los artefactos y tareas sean validos.
- [x] 3.3 Comprobar con `git diff --name-only` que el cambio solo incluya Markdown y, si corresponde, el validador documental; verificar que no existan cambios en `.cs`, `.csproj` ni `.sln`.
