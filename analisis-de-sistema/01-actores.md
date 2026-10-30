# 01. Actores del Sistema - MuniHuamanga

Define los roles y usuarios que interactuarán directa o indirectamente con la plataforma de emisión de partidas.

## Actores Principales
1. **Ciudadano / Solicitante:**
   * **Descripción:** Persona natural mayor de edad que requiere gestionar la emisión de copias certificadas de actas o partidas de Nacimiento, Matrimonio o Defunción.
   * **Acciones principales:** Registro en el sistema, inicio de sesión, búsqueda de actas, solicitud de trámites, pago en línea mediante pasarela y descarga de documentos firmados digitalmente.

2. **Operador de Mesa de Partes / Registro Civil:**
   * **Descripción:** Funcionario municipal encargado de revisar, validar y aprobar las solicitudes ingresadas por los ciudadanos.
   * **Acciones principales:** Validación de datos en el padrón municipal, aprobación o rechazo de solicitudes, y derivación de expedientes.

3. **Registrador Civil (Autoridad Firmante):**
   * **Descripción:** Funcionario con facultades legales para dar fe de los actos civiles.
   * **Acciones principales:** Aplicación de firma digital PKI avanzada sobre las partidas electrónicas generadas.

## Actores de Soporte y Externos
4. **Administrador del Sistema:**
   * **Descripción:** Personal de TI de la municipalidad.
   * **Acciones principales:** Gestión de cuentas de trabajadores, asignación de roles, auditoría de logs y control de respaldos.

5. **Pasarela de Pagos (SAT / Municipalidad):**
   * **Descripción:** Servicio externo o módulo de recaudación municipal que valida las tasas por derechos de trámite.


# Actores del Sistema - MuniHuamanga

| Actor | Descripción | Acciones Principales |
| :--- | :--- | :--- |
| **Ciudadano / Solicitante** | Persona natural que requiere gestionar copias certificadas de actas de Nacimiento, Matrimonio o Defunción. | Registro, inicio de sesión, búsqueda de actas, solicitud, pago en línea y descarga de documentos. |
| **Operador de Mesa de Partes** | Funcionario municipal encargado de revisar y validar las solicitudes ingresadas. | Verificación en el padrón municipal, aprobación o rechazo de expedientes. |
| **Registrador Civil** | Funcionario con facultades legales para dar fe de los actos civiles. | Aplicación de firma digital PKI avanzada sobre las partidas electrónicas generadas. |
| **Administrador del Sistema** | Personal de TI de la municipalidad. | Gestión de cuentas de trabajadores, asignación de roles y auditoría de logs. |
| **Pasarela de Pagos (SAT)** | Módulo de recaudación municipal o servicio externo. | Validación de tasas administrativas por derechos de trámite. |