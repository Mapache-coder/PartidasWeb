# 04. Atributos de Calidad - MuniHuamanga

| ID | Atributo ISO/IEC 25010 | Descripcion | Metrica / objetivo | Drivers / restricciones |
| :--- | :--- | :--- | :--- | :--- |
| AC-01 | Seguridad | Proteger datos civiles mediante autenticacion, roles, cifrado y auditoria basica. | HTTPS, control por roles y eventos de acceso registrados. | DA-02, RC-04 |
| AC-02 | Rendimiento | Mantener ágiles las consultas de actas, bandejas, reportes e indicadores. | Percentil 95 inferior a 2 s según RNF-01. | DA-01 |
| AC-03 | Disponibilidad y fiabilidad | Mantener el servicio operativo y tolerar fallos transitorios. | Disponibilidad objetivo de 99,5 % según RNF-03 y estados consistentes. | DA-01, RC-02 |
| AC-04 | Mantenibilidad | Facilitar cambios mediante modulos, tablas y contratos documentados. | Monolito modular con trazabilidad y validacion documental. | DA-03, RC-01 |
| AC-05 | Accesibilidad | Permitir completar las acciones principales de los perfiles previstos. | Criterios de interfaz y evidencias según RNF-05. | DA-04 |
