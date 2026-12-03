## ADDED Requirements

### Requirement: Comunicar la imposibilidad definitiva de emisión al propietario

M06 SHALL persistir una notificación interna privada y un trabajo de correo por decisión administrativa definitiva confirmada. SHALL deduplicar por hecho, destinatario y canal y reutilizar recuperación, minimización y auditoría existentes (RF-13/15/34, RN-41).

#### Scenario: Aviso con motivo comprensible

- **WHEN** M03 confirma una imposibilidad definitiva de emisión
- **THEN** el propietario recibe un aviso privado y un correo con un motivo comprensible y el estado que corresponda. Ambos omiten evidencia privada, documentos, DNI y secretos
- **AND** la comunicación se vincula al hecho definitivo y es independiente del resultado posterior de una eventual devolución

#### Scenario: Reintento SMTP y ausencia de decisión

- **WHEN** un envío falla, se reanuda el despacho o se repite la misma decisión
- **THEN** se conserva un único aviso interno y un trabajo de correo recuperable. El resultado de SMTP no altera la decisión, el plazo ni el cupo
- **AND** una subsanación, transacción revertida o evaluación pendiente no produce aviso definitivo
