# Tasks

## 1. Documento modular de requisitos

- [x] 1.1 Crear `analisis-de-sistema/requerimientos.md` con tablas Markdown para alcance, módulos, requisitos funcionales core, atributos de calidad e integraciones; verificar que cubra Licencias, Zonificación ITSE, SAT, Registro Civil, RENIEC, SUNAT, Pasarela de Pagos y PKI/ReFirmA.
- [x] 1.2 Añadir identificadores modulares sin duplicar RF-01 a RF-16 ni otros identificadores existentes, y enlazar cada requisito con actores, RNF, AC, RC, DA, CU o documentos arquitectónicos aplicables; verificar referencias cruzadas válidas.
- [x] 1.3 Incorporar la sección de Control de Cambios y Futuras Extensiones con reglas SDD para versionado, trazabilidad, revisión, aceptación y adición de módulos; verificar que permita futuras extensiones sin renumerar requisitos existentes.

## 2. Integración con la documentación existente

- [x] 2.1 Actualizar `scripts/validate-analisis-sistema.ps1` para incluir exactamente `requerimientos.md`, sus prefijos y reglas de tablas, duplicados y referencias; verificar que el conjunto documental esperado sea coherente.
- [x] 2.2 Actualizar `README.md` con el nuevo archivo y su propósito dentro de la estructura oficial; verificar que las instrucciones de validación sigan siendo ejecutables.

## 3. Validación y alcance

- [x] 3.1 Ejecutar el validador documental en un caso válido y en casos defectuosos controlados de archivo faltante y referencia inválida; verificar código cero para el caso válido y código distinto de cero para cada defecto.
- [x] 3.2 Ejecutar `openspec validate "documentar-requerimientos-licencias-actas" --type change --strict` y comprobar que los artefactos y tareas sean válidos.
- [x] 3.3 Comprobar con `git diff --name-only` que el cambio solo incluya Markdown, el validador y artefactos OpenSpec, sin modificaciones en `.cs`, `.csproj` ni `.sln`.

## Workflow follow-up

- Revisar el documento generado y archivar el cambio cuando la documentación haya sido aceptada.
