# Remediation and Notifications

## ADDED Requirements

### Requirement: Remediation workflow
The documented system SHALL allow an operator to request correction of an incomplete or inconsistent expediente, specifying the observations, required evidence and response deadline.

#### Scenario: Operator requests remediation
- **WHEN** an operator identifies a correctable issue
- **THEN** the system SHALL place the expediente in a remediation state, preserve the observations and notify the responsible citizen

### Requirement: Remediation submission
The documented system SHALL allow the citizen to submit the requested corrections and supporting evidence while preserving the prior version and submission history.

#### Scenario: Citizen submits corrections
- **WHEN** the citizen sends the requested information before the deadline
- **THEN** the system SHALL attach the submission to the expediente, record its timestamp and return it to the review workflow

### Requirement: Traceable notifications
The documented system SHALL send status and action notifications through configured channels and record delivery attempts and outcomes.

#### Scenario: Notification delivery fails
- **WHEN** a notification channel rejects or cannot deliver a message
- **THEN** the system SHALL record the failure and SHALL make the event visible for operational follow-up without losing the expediente state
