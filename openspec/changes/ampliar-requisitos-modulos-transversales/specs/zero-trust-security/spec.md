# Zero Trust Security

## ADDED Requirements

### Requirement: Continuous access verification
The documented system SHALL evaluate identity, role, session state, device or network context and requested resource before granting access to protected operations.

#### Scenario: Context changes during a session
- **WHEN** the security context changes or a protected operation is requested
- **THEN** the system SHALL re-evaluate access and SHALL deny or require additional verification when the policy is not satisfied

### Requirement: Least-privilege authorization
The documented system SHALL restrict each user and service to the minimum permissions required for the requested operation.

#### Scenario: User requests an unauthorized operation
- **WHEN** an authenticated user requests an operation outside the assigned role or scope
- **THEN** the system SHALL deny the operation and SHALL record the decision

### Requirement: Security event traceability
The documented system SHALL record authentication, authorization, policy and session events with enough context to investigate security incidents.

#### Scenario: Security event is generated
- **WHEN** an authentication or authorization decision occurs
- **THEN** the system SHALL record the actor or service, resource, decision, timestamp, correlation identifier and relevant context
