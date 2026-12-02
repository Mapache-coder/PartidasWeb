# Prompt para Codex — Reconciliación documental V2

Actúa como arquitecto de software y responsable de trazabilidad SDD/OpenSpec de MiPartida Digital. Ejecuta esta tarea de edición documental real en el repositorio local; no te limites a sugerir cambios en el chat. La auditoría previa fue estática en `desarrollo-v2`, commit `812f93e`. Las decisiones han sido aprobadas posteriormente por el responsable. El objetivo es consolidar documentación y validador, sin implementar todavía funcionalidades.

## 1. Comprobación inicial y límites

1. Ejecuta `git branch --show-current`, `git status --short` y `git rev-parse --short HEAD`. Si la rama no es `desarrollo-v2`, informa y detente sin cambiarla. Si hay modificaciones locales que afectan archivos a editar, informa y detente antes de sobrescribirlas. Cambios ajenos se preservan íntegros; no uses stash, reset, checkout, clean ni rebase. Si el commit cambió desde auditoría, inspecciona diferencias relevantes y no asumas que la evidencia sigue vigente.
2. Lee íntegramente `preparacion-openspec/04-decisiones-aprobadas.md` y `05-plan-reconciliacion-documental.md`. Lee los antecedentes 01–03, README, documentos de análisis y arquitectura; inspecciona las specs y el script real. La aprobación 04 prevalece sobre propuestas anteriores, pero no convierte funcionalidad planeada en implementada. Si falta un archivo indispensable, reporta y no inventes su contenido.
3. **Única autorización de escritura:** `README.md`, archivos Markdown existentes dentro de `analisis-de-sistema/` y `arquitectura/`, y `scripts/validate-analisis-sistema.ps1` si necesita ajustes. Puedes editar solo los afectados. 01–06 de preparación quedan como antecedentes y mandato; no reescribirlos. No modificar `openspec/` (incluido config, specs, changes y archive) en esta etapa: entregar plan de reconciliación en el informe. No crear archivos adicionales sin autorización. No tocar código fuente, proyectos, Razor, JS, CSS, configuraciones de ejecución, tests, migraciones, snapshots, dependencias, datos, secretos ni recursos Azure. No ejecutar build, restore, seed, migraciones, aplicación, despliegue ni pruebas. Especialmente no ejecutar `dotnet test` ni pruebas que puedan eliminar bases de datos. No acceder a servicios externos, bases reales ni mostrar cadenas de conexión/secretos. No commits ni push automáticos.

## 2. Decisiones obligatorias

Aplicar 04 completo. Mantener .NET 9 para demo restringida, monolito modular MVC en un único proyecto web, ocho módulos, SQL Server/Azure SQL con una BD física por entorno, dos DbContext (`IdentityDbContext`, `AuditoriaDbContext`) e historiales existentes. Preservar estructura y alcance, RF-10 y RF-16 diferidos.

Firma simulada de botón único (PD-07) sustituye obligación DNIe/ReFirma en RF-06, RN-11, RN-33, DEC-03 y demás dependencias; distinguir aprobación simulada e integridad SHA-256 de validación criptográfica. PDF marcado, QR de emisión mínima, revisión y observación, acceso por asignación, publicación durable e idempotente. No declarar una firma oficial válida ni usar OCR como fuente de validez. Proveedor oficial o certificado de prueba únicamente futuro/no obligatorio. No autorizar cambios de tarifa por inferencia. Cupo de devolución no se libera hasta que se complete el cobro simulado. No perder pagos inciertos ni permitir cuatro cupos. Conservar propuestas no ratificadas como pendientes residuales según 04.

## 3. Ejecución por etapas dentro de este encargo

A. Inventario: verifica la lista de 35 documentos y los hallazgos VAL-01..16. Localiza ocurrencias de DNIe, ReFirma, firma real/válida, OCR, Flatly, PDF/A, MVC tradicional, PD-01..10, cupos y plazos. Distingue antecedentes válidos de requisitos activos. Contrasta IDs con los catálogos reales. No hacer reemplazos globales indiscriminados.

B. Reconciliación: edita archivos propietarios según la matriz de 05; conserva IDs, significado y trazabilidad. Actualiza actores, historias, requisitos, casos, reglas, estados, permisos, interfaz, pruebas candidatas, diagramas Mermaid y decisiones. Actualiza estado de VAL según evidencia: resuelto documentalmente, abierto en implementación, pendiente de prueba o decisión residual. No declarar una prueba ejecutada o una vulnerabilidad corregida por editar documentos. Conserva versiones históricas y anota cambios de alcance en el lugar pertinente. Revisa links relativos y referencias a 04.

C. Validador: inspecciona `scripts/validate-analisis-sistema.ps1`. Corrige inventario, extracción de definiciones (diferenciar tabla normativa de tabla de referencias) y comparación de enlaces según 05. Mantén controles reales y valida cobertura/IDs; no desactives validaciones, no maquilles salida y no inventes relaciones para pasar. Ejecuta únicamente el validador si es seguro y local; por ejemplo, desde raíz en PowerShell: `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1` (o `pwsh -NoProfile -File ./scripts/validate-analisis-sistema.ps1` si corresponde). Antes comprueba qué hace el script y que no tiene efectos fuera del alcance. Registra comando, salida y código de retorno. Si no puedes ejecutarlo, explica motivo. No ejecutes otros scripts ni pruebas de la aplicación.

D. OpenSpec: inventario solo lectura de config/specs/changes/archives. Entrega matriz de conflictos y tratamiento propuesto por capacidad, con referencia al nuevo requisito y evidencia. No editar ni archivar todavía. No ejecutar `/opsx-propose`, `/opsx-apply`, `/opsx-archive` ni instalar CLI. Propón cambios incrementales para la etapa siguiente, empezando por seguridad/autorización y cierre de verificación pública engañosa; prioriza dependencias y separa baseline heredada de objetivo V2. No convertir checks de tareas históricas en prueba de implementación.

E. Verificación: revisa `git diff --check`, `git diff --stat`, `git status --short` y diff de todos los archivos afectados. Confirma que ningún archivo no autorizado fue modificado; si detectas cambios ajenos, no los reviertas, informa. Identifica cualquier inconsistencia no resuelta. No hagas commit.

## 4. Informe obligatorio al terminar (en el chat de Codex)

- Rama, commit inicial, estado inicial/final; lista de archivos revisados sin cambios y modificados con motivo.
- Tabla PD-01..10 con documento/ID afectado y estado documental; pendientes residuales explícitos.
- Tabla VAL-01..16 con evidencia, resolución documental o brecha técnica todavía abierta.
- Resumen del nuevo RF-06/RN-33/DEC-03, estados, permisos, pruebas candidatas y guardas de cupo, pago y devolución.
- Cambios del validador, controles conservados, ejecución, resultados y código de retorno; errores restantes. Si no se ejecutó, indicar no verificado.
- Inventario OpenSpec y matriz de contradicciones por ruta; propuesta de orden de cambios para V2 (sin aplicar nada).
- Confirmación de ausencia de modificaciones en código, tests, migraciones, BD, configuraciones ejecutables, dependencias y OpenSpec; `git diff --check`, riesgos, supuestos y siguientes pasos.

Detente al finalizar y espera revisión del responsable. No inicies la implementación. El objetivo es obtener una documentación coherente y auditable, no afirmar que MiPartida Digital ya cumple los requisitos.
