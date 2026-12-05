# integral-verification Specification

## Purpose
Establecer el protocolo y la evidencia mínima para verificar la versión de MiPartida Digital V2 antes del incremento de despliegue.

## Requirements

### Requirement: Aislar el entorno integral y ejecutar la suite vigente

La verificación SHALL proteger las bases, archivos y respaldos de Demo y Ronda2, y SHALL comprobar la versión actual con datos ficticios y dependencias locales o simuladas (RNF-02, RNF-04, PD-06).

#### Scenario: Destino integral comprobado

- **WHEN** se prepara la aplicación o una prueba con escritura o carga
- **THEN** se confirma la base `MiPartidaDigitalV2_Integral` para la aplicación o el aislamiento propio de la fixture, la raíz privada independiente y Mailpit en loopback sin retransmisión
- **AND** una discrepancia de destino bloquea la ejecución antes de efectuar cambios

#### Scenario: Suite completa con condicionantes registrados

- **WHEN** están disponibles las precondiciones para la suite de la versión del candidato
- **THEN** se ejecutan todas las pruebas descubiertas, incluidas las condicionadas por LocalDB, perfil registral y Mailpit
- **AND** el TRX y su conciliación con el inventario distinguen pruebas aprobadas, fallidas, omitidas y no ejecutadas. Una precondición ausente se registra como limitación o bloqueo

### Requirement: Verificar recorridos por perfil y garantías de datos

La verificación SHALL cubrir los seis perfiles, las 14 especificaciones vigentes y los pendientes aplicables del backlog, con evidencia referenciada por escenario (RNF-02, RNF-06, RNF-07, RNF-08).

#### Scenario: Recorrido completo y pendientes manuales

- **WHEN** los perfiles usan cuentas y recursos ficticios con los permisos vigentes
- **THEN** se documentan el recorrido de solicitud, pago simulado, atención, firma simulada y entrega, junto con alta y activación de personal, precarga por DNI, devolución y notificaciones
- **AND** se diferencian las comprobaciones manuales, automatizadas y físicas, y se deja explícito el resultado del aviso de validación pendiente

#### Scenario: Límites de permisos, operaciones concurrentes e integridad

- **WHEN** se comprueban acceso ajeno o revocado, sesiones expiradas, operaciones simultáneas, reintentos o documentos alterados de la fixture
- **THEN** se demuestra la aplicación de las políticas vigentes, la ausencia de exposición o escrituras no autorizadas, la unicidad de los efectos y la conservación de plazos, cupos, auditoría e integridad documental

### Requirement: Medir carga local con resultados de negocio diferenciados

Las pruebas SHALL registrar humo, carga, estrés y concurrencia con k6, con destino aislado, volumen reproducible y métricas por operación (RNF-01, RNF-06, PD-09).

#### Scenario: Medición nominal y clasificación de respuestas

- **WHEN** se mide la meseta de 50 usuarios virtuales simultáneos
- **THEN** la aceptación exige p95 inferior a 2 s y una tasa de errores inesperados inferior al 1 %
- **AND** las respuestas previstas de negocio se clasifican por escenario y efecto observado. Los resultados fuera de contrato cuentan como errores
- **AND** el estrés y la recuperación se informan aparte de la corrida nominal

#### Scenario: Interrupción segura del estrés

- **WHEN** se pierde el aislamiento o la supervisión, falla un servicio crítico, se detecta un efecto incompatible con la integridad o se alcanza un límite operativo de parada acordado
- **THEN** se detienen nuevas iteraciones y se registra la causa, el escalón y los resultados parciales como corrida interrumpida
- **AND** antes de reanudar, se confirman el destino aislado, los efectos de operaciones en curso y la recuperación con una prueba de humo

### Requirement: Comprobar accesibilidad y registrar el criterio de cierre

La verificación SHALL evaluar accesibilidad integral, mantener evidencia manual y automatizada por separado y sustentar el cierre con resultados del candidato final (RNF-04, RNF-05, RNF-08).

#### Scenario: Accesibilidad con métodos complementarios

- **WHEN** se recorren las pantallas representativas en los dos temas y tamaños acordados
- **THEN** el informe incluye axe-core, teclado, foco, contraste, reflujo y un recorrido con lector de pantalla interactivo, con hallazgos y limitaciones por navegador

#### Scenario: Correcciones y decisión de aceptación

- **WHEN** se confirma un hallazgo o se evalúa el candidato final
- **THEN** la corrección se vincula al requisito vigente y se vuelve a ejecutar la evidencia afectada
- **AND** solo se aprueba con la suite y escenarios obligatorios ejecutados, los objetivos de carga alcanzados y ausencia de bloqueantes. Las evidencias previas y las limitaciones se identifican por separado
