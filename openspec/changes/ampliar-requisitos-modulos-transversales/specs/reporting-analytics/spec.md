# Reporting and Analytics

## ADDED Requirements

### Requirement: Operational reports
The documented system SHALL define reports for request volume, processing states, payment reconciliation, turnaround time and delivery outcomes.

#### Scenario: Authorized operator opens an operational report
- **WHEN** an authorized operator selects a reporting period and report type
- **THEN** the system SHALL present the requested indicators with their period, filters and calculation scope

### Requirement: Controlled export
The documented system SHALL allow authorized users to export report results while preserving the selected filters and recording the export event.

#### Scenario: Operator exports filtered results
- **WHEN** an operator exports a report
- **THEN** the system SHALL generate a file containing the same filtered result set and SHALL record user, time, report type and filter scope in the audit trail
