# Tasks

## 1. Vistas C4

- [x] 1.1 Crear `arquitectura/C4/c1-contexto.md` con tabla de actores, sistemas externos, limites, relaciones y un diagrama Mermaid C1; verificar referencias con la arquitectura existente.
- [x] 1.2 Crear `arquitectura/C4/c2-contenedores.md` con contenedores logicos, responsabilidades, tecnologias de referencia, dependencias y un diagrama Mermaid C2; verificar cobertura de los modulos documentados.
- [x] 1.3 Crear `arquitectura/C4/c3-componentes.md` con componentes logicos, responsabilidades, relaciones y un diagrama Mermaid C3; verificar que no prescriba clases ni cambios C#.

## 2. Integracion documental

- [x] 2.1 Actualizar `README.md` para incluir `arquitectura/C4/` y sus tres documentos; verificar que la estructura publicada coincida con los archivos reales.
- [x] 2.2 Ampliar `scripts/validate-analisis-sistema.ps1` para validar exactamente los tres documentos C4, sus tablas, bloques Mermaid e identificadores; verificar rechazo de un conjunto documental invalido.

## 3. Verificacion

- [x] 3.1 Ejecutar `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\validate-analisis-sistema.ps1` y corregir cualquier incumplimiento; verificar salida exitosa.
- [x] 3.2 Ejecutar validacion estricta de OpenSpec para `documentar-niveles-c4`; verificar que el cambio documental sea valido con `skip_specs`.
- [x] 3.3 Comprobar con `git diff --name-only` que el cambio solo incluya Markdown y, si corresponde, el validador documental; verificar que no existan cambios en `.cs`, `.csproj` ni `.sln`.
