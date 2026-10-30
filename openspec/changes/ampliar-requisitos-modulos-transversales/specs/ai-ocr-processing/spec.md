# AI OCR Processing

## ADDED Requirements

### Requirement: Assisted document extraction
The documented system SHALL support OCR-assisted extraction of configured fields from digitized civil-status records and SHALL associate the extracted values with the source document.

#### Scenario: OCR processes a digitized record
- **WHEN** an authorized operator submits a legible digitized record for OCR
- **THEN** the system SHALL return extracted fields, confidence values and a reference to the source image

### Requirement: Human validation of extraction
The documented system SHALL require human review before OCR data can be used as verified expediente data.

#### Scenario: Operator reviews low-confidence fields
- **WHEN** one or more extracted fields fall below the configured confidence threshold
- **THEN** the system SHALL highlight those fields and SHALL prevent confirmation until the operator accepts or corrects them

### Requirement: OCR auditability
The documented system SHALL preserve the OCR model or service version, processing time, confidence values, corrections and final reviewer identity.

#### Scenario: OCR result is corrected
- **WHEN** an operator changes an extracted value
- **THEN** the system SHALL retain the original value, corrected value, reason or review outcome and responsible operator
