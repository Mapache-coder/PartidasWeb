# Propuesta — Catálogo registral V2

## Why

La especificación vigente de persistencia exige vincular un acta a un expediente. RF-02, RF-17 y RF-20 necesitan un catálogo independiente que permita localizar actas indexadas y conservar sus originales privados aunque todavía no exista un trámite.

## What Changes

- Consultar gratuitamente la existencia de actas indexadas exclusivamente por tipo, número y año. Proyectar solo la existencia indexada autorizada y conservar la consulta de emisión de RF-27. Limitar inicialmente a 30 consultas por minuto por IP, con configuración.
- **BREAKING para consumidores que presuponen expediente o archivo.** Quitar la dependencia obligatoria de `ActaRegistral` respecto de `Expediente` y permitir actas físicas indexadas sin archivo digital. Preservar identificadores y relaciones históricas verificadas mediante una transición incremental.
- Conservar la unicidad tipo, número y año. Rechazar el duplicado exacto incluso bajo concurrencia y mantener la revisión de coincidencias parciales sin fusiones automáticas.
- Incorporar originales privados versionados con procedencia, integridad y verificación manual. Diferenciar presencia de archivo, verificación y aptitud. Mantener la concesión explícita de mantenimiento y las garantías vigentes de autorización y auditoría.
- Preparar una carga determinista e idempotente de 134 actas ficticias en un ambiente aislado. Contiene exactamente 100 PDF privados marcados sin valor oficial, con 93 aptos y 7 no aptos. Las 34 actas restantes son físicas indexadas. Conservar un perfil configurable de ampliación a 1.000 actas.

| Alcance | Trazabilidad |
| --- | --- |
| RF-02 | HU-01, CU-01, RN-01/19/20/21, PER-01/21, CP-02 |
| RF-17 | HU-14, CU-03/08, RN-20/23, PER-22, CP-17 |
| RF-20 | HU-20, CU-08, RN-09/22, PER-21/23/24/25, CP-20 |

Aplican PD-06 y PD-10, RNF-02/06/07/10 y DEC-05/07/09/11/13. Las referencias a casos de uso compartidos delimitan la trazabilidad del catálogo.

## Capabilities

### New Capabilities

El catálogo evoluciona dentro de las capacidades vigentes.

### Modified Capabilities

- `registro-civil-persistence` — Acta independiente, clave registral única, originales privados versionados y datos de demostración reproducibles.
- `registro-civil-mvc-flows` — Consulta pública de existencia y controles de mantenimiento y de originales.

## Impact

El cambio futuro afecta M02, sus puntos de entrada MVC, almacenamiento privado y persistencia en `AuditoriaDbContext`. Mantiene .NET 9, EF Core 9, ASP.NET Core MVC en monolito modular, una base física por entorno y los dos contextos con sus historiales. La transición preservará la integridad de expedientes y auditoría. Quedan fuera solicitudes, pagos, firma, OCR y cambios a identidad, correo, recuperación u otros módulos.

Quedan pendientes el alcance histórico de la clave fuera de la demo, la revisión de la visibilidad y de las referencias heredadas de un catálogo existente y la política institucional definitiva de archivos.
