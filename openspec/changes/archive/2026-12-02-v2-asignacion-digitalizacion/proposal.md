# Propuesta

## Why

El flujo SAT ya confirma el pago y fija el plazo del trámite. Falta enrutar los expedientes pagados a preparación directa o a atención por un trabajador, con criterios de prioridad y acceso verificables.

## What Changes

- Clasificar el acta referenciada como física, digitalizada no apta o digitalizada verificada y apta. Enviar las aptas a preparación directa y las restantes a una cola manual persistente.
- Priorizar por proximidad al vencimiento y distribuir a trabajadores activos, disponibles y autorizados por menor carga y mayor tiempo sin asignación. Proteger la asignación concurrente y limitar el acceso a expedientes asignados.
- Recuperar, cargar y revisar PDF privados, conservar originales y versiones y preparar una referencia verificable para la futura firma. Reutilizar las 134 actas y los 100 PDF archivados.
- Conservar el plazo de 48 horas consecutivas y los hitos de 24 y 36 horas calculados desde el pago confirmado. Auditar las operaciones y resultados.
- Dejar fuera de alcance la firma, entrega, devoluciones, OCR y nuevas comunicaciones.

## Capabilities

### New Capabilities

- `paid-request-processing` cubre el enrutamiento, asignación, cola y preparación privada de expedientes pagados.

### Modified Capabilities

- `registro-civil-mvc-flows` precisa las guardas de bandeja y acceso a PDF asignados.
- `registro-civil-persistence` refuerza la unicidad concurrente de asignaciones y la durabilidad de cola e historial.

## Impact

- M03 orquesta CT-09/10/11 usando la confirmación verificable de M04, el directorio M01 y el catálogo y almacenamiento privado existentes de M02. La referencia preparada se destina al futuro flujo de M05.
- Mantener .NET 9, EF Core 9, monolito ASP.NET Core MVC, una base física por entorno y ambos DbContext e historiales. RF-05/12/13/20–23/29, RN-07/08/20/22/28/29/31/40, HU-04/18–22, CU-08/10/11, CP-05/20–23, RNF-06/10 y PD-01/03/06.
- La carga cuenta asignaciones cuya preparación no terminó. La disponibilidad exige habilitación, rol y permiso vigentes. El desempate final usa el identificador de cuenta. La reasignación exige permiso administrativo y motivo. La aptitud requiere verificar legibilidad, integridad y correspondencia con el acta.
