# Tasks

## 1. Consolidar análisis del sistema

- [x] 1.1 Revisar y normalizar `01-actores.md`, `02-historias-de-usuario.md`, `03-requisitos-funcionales.md` y `04-atributos-de-calidad.md` en tablas UTF-8 con títulos, identificadores y referencias consistentes; verificar que cada registro conserve su intención y no tenga duplicados.
- [x] 1.2 Revisar y normalizar `05-restricciones.md`, `06-drivers-arquitectonicos.md` y `07-requisitos-no-funcionales.md` con métricas, relaciones y terminología canónica; verificar que cada referencia apunte a un identificador existente.
- [x] 1.3 Revisar y completar `08-casos-de-uso.md` con actor, precondición, flujo, resultado y relaciones a requisitos; verificar que todos los casos de uso sean trazables y estén alineados con los ocho documentos.

## 2. Crear documentación arquitectónica

- [x] 2.1 Crear `arquitectura/arquitectura-inicial.md` con tablas de contexto, actores externos, módulos, integraciones y límites, además de un diagrama Mermaid coherente; verificar que el diagrama use conceptos presentes en las tablas.
- [x] 2.2 Crear `arquitectura/enfoque-arquitectonico.md` con tablas de drivers, decisiones, alternativas, consecuencias y vistas, además de un diagrama Mermaid de flujo o vistas; verificar que cada decisión tenga motivación y consecuencia.
- [x] 2.3 Crear `arquitectura/estilo-arquitectonico.md` con tablas de módulos, responsabilidades, dependencias permitidas, reglas de separación y cualidades, además de un diagrama Mermaid; verificar que documente el monolito modular sin exigir cambios C#.

## 3. Validar y actualizar referencias

- [x] 3.1 Extender `scripts/validate-analisis-sistema.ps1` para validar ocho documentos de análisis, tres documentos arquitectónicos, tablas, identificadores, referencias y bloques Mermaid; verificar mensajes accionables y código de salida distinto de cero ante errores.
- [x] 3.2 Actualizar `README.md` para reflejar `08-casos-de-uso.md`, la carpeta `arquitectura/` y el comando de validación ampliado; verificar que no queden rutas documentadas obsoletas.
- [x] 3.3 Ejecutar el validador sobre la documentación válida y sobre copias temporales con un archivo o referencia inválida; verificar respectivamente código 0, código no cero y diagnóstico con archivo y regla.
- [x] 3.4 Confirmar que no se modificó ningún archivo C# ni configuración de proyecto y ejecutar `openspec validate "consolidar-analisis-y-documentar-arquitectura" --type change --strict`; verificar que el cambio y sus artefactos sean válidos.
