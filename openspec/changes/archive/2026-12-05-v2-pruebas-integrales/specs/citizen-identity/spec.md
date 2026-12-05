## ADDED Requirements

### Requirement: Destacar la política de contraseña en el formulario

El portal SHALL mostrar los requisitos de Identity antes de introducir una contraseña nueva en registro, recuperación, perfil y activación municipal, con contraste en ambos temas y movimiento decorativo breve que se desactive para quien prefiera movimiento reducido.

#### Scenario: Orientación visible en ambos temas

- **WHEN** el ciudadano o personal municipal abre un formulario de contraseña nueva
- **THEN** los requisitos MUST aparecer en un recuadro destacado y asociado al control
- **AND** la interfaz MUST conservar la política vigente y permitir leer los requisitos sin animación

### Requirement: Orientar la gestión de contraseñas y del OTP

El sistema SHALL aplicar esta corrección registrada en la ronda integral (HAL-003, HAL-004, HAL-010, HAL-011).

#### Scenario: Política vigente visible antes de ingresar credenciales

- **WHEN** el usuario establece, cambia o recupera una contraseña o completa el desafío OTP
- **THEN** la interfaz MUST mostrar la política aplicable, comunicar el establecimiento efectivo cuando corresponda y explicar vigencia, reenvío y límites del OTP sin debilitar la privacidad
