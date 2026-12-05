# 05. Restricciones del sistema — MiPartida Digital

**Proyecto:** PartidasWeb · **Versión:** 2.0 · **Rama:** `main`

**Estado:** alcance objetivo. Se conservan RC-01 a RC-05 y se incorporan RC-06 a RC-13. Las restricciones aprobadas se distinguen de las decisiones técnicas propuestas. No constituyen autorización para modificar el código.

## 1. Catálogo de restricciones

| ID | Tipo | Descripción | Impacto técnico | Requisitos / drivers relacionados |
| --- | --- | --- | --- | --- |
| RC-01 | Tecnológica | ASP.NET Core MVC sobre .NET 9, C#, EF Core 9, Razor Views y Bootstrap 5. | Conservar plantilla y solución; revisar compatibilidad de paquetes y versiones exactas. .NET 9 se mantiene por decisión expresa para demostración; no es plataforma recomendada para producción sin soporte. | RF-01, AC-04, DA-03 |
| RC-02 | Despliegue | Desarrollo local y demostración temporal en Microsoft Azure; una aplicación web. | App Service, Azure SQL y Blob Storage privado como diseño objetivo; configuración por ambiente; comprobar cuotas, runtime y región. | AC-03, AC-10, DA-09 |
| RC-03 | Persistencia | SQL Server local y Azure SQL en nube, datos ficticios. | Catálogo de actas independiente de solicitudes; EF Core; metadatos y auditoría persistentes; archivos privados separados. No imponer el nombre histórico `AuditoriaDB` ni rediseñar migraciones sin revisión. | RF-13, RF-17, AC-06, DA-02, DA-07 |
| RC-04 | Privacidad y firma | Aplicar privacidad y emitir únicamente PDF ficticio con aprobación simulada. Las referencias legales se conservan como contexto. | Minimización, autorización, HTTPS, leyenda visible e integridad SHA-256. La demo carece de valor oficial. | RF-06, RF-07, RF-12, RF-27, AC-01, DA-06, DA-07 |
| RC-05 | Metodológica | Git, SDD con OpenSpec y cambios incrementales trazables; conservar trabajo anterior. | Mantener `main` como única rama permanente y conservar el historial y la etiqueta de respaldo `v2-pre-despliegue`; Conventional Commits como convención; revisar propuestas y pruebas antes de aplicar. | AC-04, AC-09, DA-03, DA-09 |
| RC-06 | Arquitectónica | Monolito modular con MVC en un único proyecto web `PartidasWeb` y un único despliegue; ocho módulos funcionales. | Límites de responsabilidad, contratos e inyección de dependencias; controladores delegan lógica; sin ciclos ni acceso arbitrario a persistencia ajena. `PartidasWeb.Tests` sigue separado. | AC-04, AC-10, DA-03 |
| RC-07 | Integraciones y datos | SAT y RENIEC simulados; no conectarse a base municipal ni operar dinero real. IA Azure sujeta a disponibilidad; Mailpit local, correo autorizado en Azure y aprobación simulada de PDF ficticio. | Adaptadores sustituibles; configuración explícita de ambiente de demostración, incluso en Azure; impedir uso de credenciales o datos municipales reales. | RF-01, RF-04, RF-28, RF-34, AC-08, DA-04 |
| RC-08 | Económica y operativa | Azure for Students, crédito declarado USD 100, demostración prevista de un día. | Minimizar recursos, verificar saldo/cuotas/precios antes de crear recursos; alertas de presupuesto no equivalen a límites de gasto; retirar recursos facturables después de respaldar lo necesario. | AC-02, AC-03, AC-10, DA-09 |
| RC-09 | Seguridad | Identidad simulada con DNI, confirmación de correo, segundo paso ciudadano y recuperación por correo confirmado. | ASP.NET Core Identity; autorización por rol y recurso; tokens temporales, límites, secretos fuera de Git y registros; políticas para personal y persistencia de claves de protección de datos por definir. | RF-01, RF-11, RF-12, RF-18, RF-19, RF-34, AC-01, DA-06 |
| RC-10 | Interfaz | Marca MiPartida Digital; interfaz minimalista morada, responsive, modo claro y oscuro. | Componentes Razor reutilizables; navegación por rol; contraste, foco y mensajes accesibles; no depender del color como único indicador. | RF-30, AC-05, AC-07, DA-08 |
| RC-11 | Negocio | Tarifa única inicial S/ 13.40; una copia y pago independiente por partida; máximo tres solicitudes activas totales por ciudadano; atención máxima de 48 horas consecutivas a partir del pago confirmado. | Tarifa calculada en servidor y conservada históricamente; cupo transaccional; seguimiento de plazo. No implementar tarifas internacionales. | RF-03, RF-04, RF-23, RF-32, AC-06, DA-05 |
| RC-12 | Documental y financiera | Solo solicitar partidas indexadas; digitalizadas verificadas y aptas van a firma; otras se asignan automáticamente; devolución excepcional en caja SAT simulada con código de barras de un solo cobro. | Validar ruta tras pago confirmado; archivo privado y versiones; comprobar aprobación simulada e integridad antes de entrega; consumo de orden atómico y trazable. | RF-02, RF-20, RF-21, RF-22, RF-24, RF-25, RF-26, AC-06, DA-05, DA-07 |
| RC-13 | Alcance | Una municipalidad, tres tipos de acta; datos ficticios; 75 % digitalizado como escenario de prueba; sin tarifas internacionales ni interoperabilidad municipal real. | No exigir OCR, Redis, Azure Functions, microservicios, multitenancy ni firma por lotes. Conservar digitalización manual para pendientes y correcciones. | RF-02, RF-16, RF-20, DA-01, DA-03, DA-09 |

## 2. Límites de arquitectura e implementación

- Mantener `PartidasWeb.sln`, `PartidasWeb/` y `PartidasWeb.Tests/`; Visual Studio y VS Code trabajan sobre el mismo repositorio.
- Los ocho módulos son límites de negocio dentro del proyecto web; MVC resuelve la presentación. Las carpetas por sí solas no garantizan modularidad.
- Una BD física por entorno con IdentityDbContext y AuditoriaDbContext e historiales separados. Los nombres físicos y destinos efectivos quedan pendientes PD-10.
- No almacenar partidas, comprobantes ni devoluciones en `wwwroot`. Los archivos se entregan a través de mecanismos autorizados, sin contenedores Blob públicos.
- No asumir compatibilidad entre el modelo ficticio y la base municipal real. La futura integración requerirá evaluación de contratos, permisos y datos.
- No introducir integraciones reales SAT/RENIEC, OCR obligatorio, Redis o PDF/A como dependencia de aceptación de la demostración. Conservar sus antecedentes en Git.
- La aprobación simulada ocurre en el monolito. DNIe, ReFirma y certificados quedan fuera de la demostración obligatoria.
- La interfaz de código de barras nunca autoriza por sí sola un cobro: caja valida estado, identidad y permisos; no hay valor monetario real.

## 3. Ambientes y tratamiento de datos

| Aspecto | Local | Azure — demostración |
| --- | --- | --- |
| Base de datos | SQL Server y datos ficticios | Azure SQL y datos ficticios |
| Archivos | Repositorio privado fuera de la raíz pública | Blob Storage privado |
| SAT / RENIEC | Adaptadores simulados | Adaptadores simulados, identificados como demo |
| Correo | Proveedor de prueba, por seleccionar | Proveedor autorizado o entorno controlado de prueba; no exponer bandejas de captura públicamente |
| Firma | Proveedor interno simulado | Mismo modo de prueba habilitado explícitamente en servidor |
| IA | Adaptador Azure si disponible o respaldo | Modelo de Microsoft Foundry sujeto a cuotas; respaldo sin IA |
| Secretos | User Secrets o variables protegidas | Configuración segura del servicio; identidad administrada cuando proceda |

La configuración de demostración debe estar explícitamente permitida y protegida, aunque el host use una configuración de ejecución tipo producción. No se deben habilitar simulaciones accidentalmente en una futura instalación real. Los datos registrales, usuarios y pagos son ficticios; usar solo correos de prueba controlados cuando se requiera entrega real y evitar registrar datos personales innecesarios.

## 4. Decisiones aún pendientes

Las [decisiones aprobadas](../preparacion-openspec/04-decisiones-aprobadas.md) mantienen .NET 9 y EF Core 9 solo para una demostración restringida de un día. Los pendientes residuales son los siguientes.

| Decisión | Detalle pendiente |
| --- | --- |
| PD-01 | Definición de carga por etapa, último desempate, cadencia y condiciones de reasignación. |
| PD-02 | Pago tardío y reserva incierta, duplicado activo y autoridad tarifaria. |
| PD-03 | Diseño de alertas, escalamiento, calendario de ejecución y tratamiento de casos no emitibles. |
| PD-04 | Caducidad, anulación, reemisión y recuperación del código. |
| PD-05 | Vigencia de confirmación, inactividad, límites acumulados y factor institucional adicional. |
| PD-06 | Distribución por tipo, cantidad de actas aptas, restricciones de terceros, permisos de mantenimiento y criterio de aptitud. |
| PD-07 | Biblioteca PDF/QR, licencia, nombres técnicos y prueba de concepto. |
| PD-08 | Proveedor autorizado de correo, modelo IA, cuotas, región, plan Azure y presupuesto. |
| PD-09 | Mezcla, duración y método de medición; umbrales adicionales de fallos y disponibilidad. |
| PD-10 | Nombres físicos, estrategia de migración y destino efectivo. |
