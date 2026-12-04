# Spec Delta

## ADDED Requirements

### Requirement: Presentar los indicadores administrativos de forma accesible

El panel SHALL presentar en tarjetas y gráficos accesibles los agregados administrativos existentes, con filtros por periodo y tipo de partida, sin alterar sus fuentes, definiciones o cálculos (RF-08, RF-09, RN-44, RF-30).

#### Scenario: Indicadores de periodo y carga actual

- **WHEN** el personal con capacidad vigente abre el panel y aplica filtros válidos
- **THEN** ve solicitudes, entregas publicadas, entregas dentro del plazo, tiempo promedio, recaudación bruta simulada, devoluciones completadas, recaudación neta simulada, expedientes activos y activos vencidos
- **AND** se distinguen los valores del periodo y el estado actual, con valores y unidades accesibles equivalentes a cada gráfico
- **AND** el anillo financiero muestra devoluciones y neto como partes de la recaudación bruta cuando el conjunto admite proporciones. Las tarjetas conservan los importes reales en los demás casos

#### Scenario: Periodo sin movimientos o capacidad revocada

- **WHEN** un periodo carece de movimientos, un cálculo carece de denominador o la cuenta pierde acceso
- **THEN** se distingue el cero válido de la falta de evidencia aplicable y el panel evita valores indefinidos
- **AND** la consulta de una cuenta sin capacidad vigente queda denegada sin devolver agregados

### Requirement: Facilitar el alta municipal con plantillas de selección

El alta SHALL permitir preseleccionar los permisos vigentes del perfil y mostrar un resumen. La delegación SHALL requerir una elección explícita y el servidor SHALL aplicar las políticas y el alcance vigentes (RF-12, RF-29).

#### Scenario: Selección asistida y validación efectiva

- **WHEN** un administrador elige un perfil al crear una cuenta municipal
- **THEN** el formulario preselecciona los permisos del perfil, conserva la personalización en una sección avanzada y deja la delegación sin asignación automática
- **AND** el servidor valida todo lo enviado y las cuentas existentes conservan su configuración hasta el guardado autorizado
