## MODIFIED Requirements

### Requirement: Conservar participantes y datos históricos por acta

El catálogo SHALL conservar nombres históricos, DNI opcionales y el año del hecho cuando esté acreditado. SHALL representar ambos contrayentes del matrimonio cuando consten y conservar identificadores, relaciones e historial del acta (RF-02/17/33).

#### Scenario: Matrimonio con dos contrayentes

- **WHEN** el acta de matrimonio identifica a dos contrayentes
- **THEN** conserva ambos nombres históricos y cada DNI disponible, manteniendo sus datos asociados al acta

#### Scenario: Registro heredado incompleto

- **WHEN** un acta histórica carece de DNI, año del hecho o datos de un contrayente
- **THEN** conserva los valores disponibles y sus relaciones, sin inventar identidades ni inferir el año del hecho a partir del año registral

#### Scenario: Corregir un participante con historial

- **WHEN** el personal autorizado confirma una corrección válida de participante sobre la versión vigente del acta
- **THEN** se guarda la nueva revisión del participante junto con la corrección del acta y se conserva la revisión anterior
- **AND** una versión obsoleta no crea una revisión ni modifica el acta
