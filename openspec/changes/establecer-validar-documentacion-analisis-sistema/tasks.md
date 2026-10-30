# Tasks

## 1. Normalización documental

- [x] 1.1 Consolidar `01-actores.md` y `02-historias-de-usuario.md` en tablas únicas con identificadores estables, roles, funcionalidades, beneficios y criterios de aceptación; verificar que no queden registros duplicados.
- [x] 1.2 Consolidar `03-requisitos-funcionales.md`, `04-atributos-de-calidad.md` y `05-restricciones.md` en tablas con prioridad, métricas o impacto; verificar que cada fila conserve la intención del análisis actual.
- [x] 1.3 Consolidar `06-drivers-arquitectonicos.md` y `07-requisitos-no-funcionales.md` en tablas con naturaleza, objetivos, categorías y métricas; verificar que los valores cuantitativos incluyan unidades o umbrales.

## 2. Trazabilidad y validación

- [x] 2.1 Añadir la matriz de cobertura y referencias cruzadas entre historias, requisitos funcionales, atributos de calidad, restricciones y drivers; verificar que cada referencia apunte a un identificador existente.
- [x] 2.2 Implementar el validador local determinista para comprobar los siete archivos, tablas Markdown, identificadores, referencias y términos canónicos; verificar que los errores indiquen archivo, regla y corrección esperada.
- [x] 2.3 Integrar la ejecución del validador en el flujo de comprobación del repositorio sin modificar el comportamiento de la aplicación; verificar el código de salida exitoso con la documentación válida y el código de error con una copia temporal defectuosa.

## 3. Verificación final

- [x] 3.1 Ejecutar la validación documental y revisar manualmente la matriz de cobertura; verificar que no existan archivos inesperados, identificadores duplicados, referencias sin destino ni contradicciones pendientes no registradas.
- [x] 3.2 Ejecutar `openspec validate "establecer-validar-documentacion-analisis-sistema" --type change --strict`; verificar que todos los artefactos OpenSpec sean válidos y que la especificación, el diseño y las tareas permanezcan alineados.
