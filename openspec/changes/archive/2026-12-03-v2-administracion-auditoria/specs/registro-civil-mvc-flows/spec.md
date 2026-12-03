# Presentar navegación institucional responsive

## MODIFIED Requirements

### Requirement: Presentar navegación institucional responsive

La aplicación SHALL presentar una navegación común en español, adaptable y accesible, con enlaces condicionados por autenticación, capacidades y permisos (RF-12, RF-30). El acceso público de RF-27 SHALL identificarse como «Consultar emisión» y usar un lenguaje neutral sobre su resultado. La evolución visual de MiPartida Digital se rige por RF-30 y queda para su propio incremento.

#### Scenario: Visitante del portal

- **WHEN** una persona no autenticada abre el portal
- **THEN** ve Inicio, Buscar Acta y Consultar emisión, además de los accesos diferenciados para Ciudadano y Personal Municipal

#### Scenario: Ciudadano autenticado

- **WHEN** el ciudadano abre una vista protegida para la que tiene autorización
- **THEN** ve navegación hacia búsqueda, solicitudes, seguimiento, alertas y cierre de sesión en una pantalla responsive, junto con su nombre y rol

#### Scenario: Operador autenticado

- **WHEN** un trabajador, firmante o administrador abre el portal
- **THEN** ve solo enlaces institucionales de su competencia que correspondan a funciones habilitadas, junto con su nombre y rol

#### Scenario: Pantalla pequeña

- **WHEN** la ventana tiene ancho reducido
- **THEN** la navegación se agrupa en un menú accesible sin ocultar los accesos de autenticación

#### Scenario: Acceso administrativo desde navegación o ruta directa

- **WHEN** se abre un panel, informe, consulta de personal, supervisión, finanzas, comunicaciones o bitácora administrativa
- **THEN** cada acción verifica sesión institucional y su capacidad explícita, tanto para navegación como para acceso directo
- **AND** las consultas de trabajador conservan el ámbito autorizado y el panel no concede facultades de preparación, firma, cobro o ejecución de devolución

#### Scenario: Revocación del acceso a reportes administrativos

- **WHEN** se abre directamente `/MesaPartes/Reportes` o el panel tras revocar `ConsultarPanelAdministrativo` o deshabilitar la cuenta
- **THEN** ambas rutas deniegan el acceso y la navegación oculta el enlace administrativo
- **AND** cualquier reporte de trabajador queda en su ruta de asignaciones vigentes y solo agrega expedientes asignados

#### Scenario: Ciclo de vida municipal desde administración

- **WHEN** se crean, editan, deshabilitan o reactivan cuentas municipales o se solicitan enlaces de acceso
- **THEN** el servidor exige capacidad vigente, motivo y antifalsificación y los cambios de rol o permiso se comprueban en la siguiente operación protegida
- **AND** la activación y recuperación requieren un enlace de un solo uso y el portal público no puede crear cuentas municipales
