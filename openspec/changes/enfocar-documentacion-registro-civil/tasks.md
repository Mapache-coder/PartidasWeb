# Tasks

## 1. Auditoria y depuracion del analisis

- [x] 1.1 Auditar todos los Markdown de `analisis-de-sistema/` y registrar el inventario de referencias a Licencias, ITSE, Zonificación y SUNAT; verificar que cada hallazgo tenga archivo, identificador y corrección documental.
- [x] 1.2 Actualizar `01-actores.md` con las responsabilidades de digitalización, escaneo y OCR de ACT-02 y la tipificación interoperable/tercerizada de ACT-05, ACT-06 y ACT-07; verificar que no existan actores ni acciones de Licencias, ITSE o SUNAT.
- [x] 1.3 Actualizar `02-historias-de-usuario.md` para validar HU-07 bajo ACT-02 y agregar HU-13 de autoregistro y recuperación de contraseña; verificar cobertura en la matriz de requisitos no funcionales.
- [x] 1.4 Actualizar `03-requisitos-funcionales.md` manteniendo RF-16 con Azure Functions, simplificando RF-11 a RF-13, reduciendo RF-15 a alertas en pantalla e incorporando la regla de duplicidad por índice y titulares/DNI; verificar referencias y actores.
- [x] 1.5 Reescribir `requerimientos.md` para eliminar módulos de Licencias/ITSE/SUNAT y conservar únicamente el alcance de Registro Civil, incluyendo nacimiento, matrimonio, defunción, OCR, autenticación estándar, auditoría básica y duplicidad; verificar que no queden identificadores REQ-LIC, REQ-ITSE o INT-SUNAT.

## 2. Sincronización de análisis y arquitectura

- [x] 2.1 Actualizar `04-atributos-de-calidad.md`, `05-restricciones.md`, `06-drivers-arquitectonicos.md`, `07-requisitos-no-funcionales.md` y `08-casos-de-uso.md` para reflejar HU-13, seguridad estándar, alertas en pantalla, Azure Functions y prevención de duplicados; verificar trazabilidad completa.
- [x] 2.2 Depurar `09-gestion-de-errores.md`, `10-flujos-de-seguridad.md`, `11-respaldo-y-recuperacion.md` y `12-matriz-de-auditoria.md` para eliminar Zero Trust avanzado, notificaciones externas y rastros del dominio excluido; verificar que los controles restantes sean básicos y coherentes.
- [x] 2.3 Actualizar todos los archivos de `arquitectura/` y `arquitectura/C4/` para eliminar Licencias, ITSE y SUNAT, conservar SAT/RENIEC/Firma Digital como fronteras tercerizadas y representar exclusivamente Registro Civil y OCR con Azure Functions; verificar diagramas Mermaid y tablas.

## 3. Validación documental y alcance

- [x] 3.1 Actualizar `scripts/validate-analisis-sistema.ps1` y `README.md` con el conjunto, identificadores y reglas del alcance Registro Civil; verificar detección de referencias inválidas, duplicados, HU-13 y términos excluidos.
- [x] 3.2 Ejecutar el validador documental en un caso válido y en casos negativos controlados para documento faltante, referencia inválida y rastro de Licencias/ITSE/SUNAT; verificar código cero solo para el caso válido.
- [x] 3.3 Ejecutar `openspec validate "enfocar-documentacion-registro-civil" --type change --strict` y comprobar que los artefactos sean válidos.
- [x] 3.4 Comprobar con `git diff --name-only` y `git status --porcelain` que solo se modificaron Markdown, el validador, README y artefactos OpenSpec, sin cambios en `.cs`, `.csproj`, `.sln` ni dependencias.

## Workflow follow-up

- Revisar la documentación resultante y archivar el cambio cuando sea aceptada.
