# Despliegue en Azure — MiPartida Digital

**Proyecto:** PartidasWeb | **Versión:** 2.0 | **Rama:** `desarrollo-v2` | **Estado:** plan candidato, sin provisión de recursos.

## 1. Objetivo y restricciones

.NET 9 y EF Core 9 se mantienen solo para la demo restringida de un día por la [decisión aprobada](../preparacion-openspec/04-decisiones-aprobadas.md). Verificar runtime, cuotas y presupuesto antes de aprovisionar; USD 10 sigue sin aprobación. Una BD física por entorno y dos contextos con historiales separados. Mantener la demo con acceso controlado y retirar solo recursos autorizados al cierre.

Demostrar un día el sistema académico, con datos ficticios, sobre un único proyecto web ASP.NET Core MVC y ocho módulos. Una sola base SQL por entorno, archivos privados separados. No conectar SAT/RENIEC reales, ni usar dinero real. Crédito declarado USD 100 Azure for Students, saldo efectivo, vigencia, región y cuotas por comprobar. No habilitar pago por uso ni aprovisionar servicios fuera del presupuesto sin autorización. No producción ni garantía de disponibilidad municipal.

**Riesgo de plataforma:** .NET 9 terminó su soporte el 10/11/2026 según Microsoft [F1]. Se mantiene por decisión del responsable, junto con EF Core 9; comprobar SDK/runtime y publicación en entorno aislado. App Service puede retirar stacks fuera de soporte [F2]; una publicación autocontenida no devuelve soporte ni corrige vulnerabilidades. Recomendación: aprobar cambio a .NET 10 LTS y EF Core compatible antes de exposición pública; si se conserva .NET 9, limitar la demo a evaluadores autorizados mediante restricciones de acceso y HTTPS, documentar aceptación de riesgo y verificar compatibilidad. Si no es viable el acceso restringido/hosting, ejecutar demo local controlada en vez de exponer la versión sin soporte. No actualizar framework sin decisión registrada (PD-10).

## 2. Inventario de recursos candidatos

| ID | Recurso | Cantidad | Finalidad / criterio |
| --- | --- | --- | --- |
| AZ-01 | Grupo de recursos | 1 | Aislar recursos propios de la demo, etiquetas de proyecto y responsable. |
| AZ-02 | App Service Plan | 1 | SKU más pequeño que soporte requisitos y pruebas; B1 candidato si disponible; verificar precio y compatibilidad. |
| AZ-03 | App Service Web App | 1 | Una instancia inicialmente, HTTPS, aplicación MVC, trabajos durables internos. |
| AZ-04 | Servidor lógico Azure SQL | 1 | Firewall limitado, autenticación de administración separada. No es otra base de datos de aplicación. |
| AZ-05 | Azure SQL Database | 1 | Única base física para Identity y negocio; oferta gratuita o nivel económico candidato según elegibilidad y carga. |
| AZ-06 | Storage Account / Blob | 1 | Contenedores privados, acceso sin anonimato, versionado/soft delete según coste. |
| AZ-07 | Proveedor correo | 1 lógico | Necesario para demostrar correo real; recurso Azure o externo aprobado. |
| AZ-08 | Proveedor IA | 0–1 | Opcional; Azure OpenAI/Microsoft Foundry si cuota disponible; respaldo local. |
| AZ-09 | Diagnóstico y alertas | Según plan | Logs acotados, presupuesto/consumo y evidencias; evitar ingestión innecesaria de pago. |

No requerir VMs, AKS, Redis, Azure Functions, dominio personalizado ni ocho bases de datos. Key Vault puede incorporarse si disponibilidad/coste lo permiten; preferir identidad administrada y minimizar secretos. No afirmar que los servicios anteriores sean gratuitos o estén disponibles en la suscripción particular.

```mermaid
flowchart TD
    U[Evaluadores autorizados] -->|HTTPS| W[App Service PartidasWeb]
    subgraph AzureDemo[Grupo de recursos demo]
        W -->|EF Core| S[(Azure SQL una base)]
        W -->|SDK| B[(Blob privado)]
        W -.-> P[App Service Plan]
    end
    W -->|API o SMTP autorizado| C[Correo]
    W -.->|API opcional| A[Proveedor IA]
    F[Firmante autorizado] -->|HTTPS PDF| W
    F -->|Aprueba simulacion| W
```

Mailpit es el perfil local; en Azure se requiere correo autorizado y FAQ de respaldo para IA. M05 usa aprobación simulada interna, y SAT/RENIEC son internos simulados.

## 3. Configuración por entorno

| Parámetro lógico candidato | Local | Azure demo |
| --- | --- | --- |
| ConnectionStrings:DefaultConnection | SQL Server local dedicado a pruebas | Una Azure SQL DB de demo; TLS y preferentemente identidad administrada. |
| Contextos EF Core | Revisar IdentityDbContext y AuditoriaDbContext | Misma base física; migraciones y tablas de historial sin colisiones. |
| Storage:Provider | Local | AzureBlob |
| Storage:Root / Container | Directorio privado | Cuenta y contenedor privados |
| Sat:Mode / Reniec:Mode | Simulated | Simulated; impedir arranque con modos reales. |
| Email:Provider | Mailpit candidato | SMTP/API autorizado y probado. |
| Assistant:Provider | LocalFallback | LocalFallback o Azure con cuota y límite. |
| App:PublicBaseUrl | URL de desarrollo | HTTPS de la app; enlaces y QR no derivados del Host arbitrario. |
| ASPNETCORE_ENVIRONMENT | Development en local | Production (sin errores detallados), aun siendo demo. |
| Demo:Enabled | true | true, rótulo visible y funciones de prueba restringidas. |

Nombres de claves candidatos, verificar `appsettings`/Options y contextos existentes. En configuración de entorno .NET usa `__` para jerarquía cuando corresponda. No copiar cadenas reales al README. No subir `appsettings` con secretos, publish profiles, tokens o certificados. Preferir identidad administrada de App Service para SQL y Blob con permisos mínimos [F3/F4]; rol de despliegue/migración distinto del de ejecución, no dar db_owner al proceso por comodidad. Limitar firewall/red a orígenes necesarios; no abrir SQL a Internet indiscriminadamente. Blob sin acceso anónimo no significa necesariamente endpoint de red privado: restringir red según posibilidades y comprobar autorización. Claves de ASP.NET Core Data Protection persistentes y protegidas para reinicios según arquitectura y política de recuperación; no exponerlas ni reutilizarlas para otros propósitos.

## 4. Preparación y publicación (procedimiento futuro)

| Paso | Acción | Criterio de salida |
| --- | --- | --- |
| 1 | Revisar rama, código, `.csproj`, Program.cs, DbContext, migraciones y OpenSpec; reconciliar documento 21. | Alcance aprobado; no cambios destructivos. |
| 2 | Resolver PD relevantes y prueba temprana del botón simulado, correo y runtime; fijar versión/commit de demo. | Evidencias verificadas o bloqueo explícito. |
| 3 | Consultar saldo, región, catálogo de planes y calculadora [F5/F6]; aprobar presupuesto máximo. | Estimación con fecha y SKU; sin compromiso no autorizado. |
| 4 | Crear grupo y recursos de demo separados del entorno real; configurar acceso, identidad, alertas y secretos. | SQL/Blob no públicos anónimos; conexión segura. |
| 5 | Compilar y ejecutar pruebas en Release; generar artefacto reproducible con SDK/OS correctos. | Build y pruebas aprobados o desviaciones registradas. |
| 6 | Revisar scripts de migración de cada contexto y aplicar una vez con cuenta de despliegue sobre BD de demo respaldada. | Sin pérdida de datos, esquema correcto; sin migraciones concurrentes al iniciar. |
| 7 | Reutilizar la fixture inicial y los PDF privados compatibles. Reservar el perfil de 1.000 actas para capacidad en un entorno separado. | Inventario y cuentas de prueba, sin contraseña en Git. |
| 8 | Publicar con Visual Studio o pipeline autorizado desde commit fijado. | Una app, HTTPS, configuración y versión verificadas. |
| 9 | Ejecutar prueba de humo, seguridad, firma, correo y tareas durables; verificar reinicio. | Lista de aceptación y coste medido. |
| 10 | Realizar exposición de un día y monitorizar; preservar evidencias mínimas. | Recorridos realizados y limitaciones documentadas. |

No se ejecutan estos pasos durante la elaboración de documentación. No utilizar `EnsureDeleted`, reset destructivo, migraciones automáticas no revisadas ni credenciales de producción. Si se aprueba publicación autocontenida excepcional de .NET 9, verificar RID/SO/arquitectura y bibliotecas nativas en entorno restringido, sin asumir soporte de seguridad. GitHub Actions es opcional, no requisito para la demo; Visual Studio Publish es suficiente si control de versión y secretos son correctos.

## 5. Presupuesto y costes

Azure for Students anuncia USD 100 en créditos durante los primeros 12 meses para usuarios elegibles, sujeto a condiciones [F5]. No se ha consultado saldo de esta cuenta ni cotizado una región/SKU concretos. Calcular antes de crear recursos en [Azure Pricing Calculator][F6], sin fijar precio inventado. Costes pueden incluir días de preparación y recursos que continúan facturando tras detener la app.

| Partida | Cantidad / medición | Fórmula orientativa |
| --- | --- | --- |
| App Service Plan | Horas facturables desde creación hasta eliminación o cambio | Tarifa por hora x horas (según SKU). |
| Azure SQL | Según SKU: cómputo, almacenamiento, copias | Tarifa de cómputo x uso + almacenamiento/copias; revisar mínimo y condiciones de pausa/oferta. |
| Blob | GB-mes, transacciones, versiones y salida | Volumen prorrateado + operaciones + transferencia según reglas. |
| Correo | Mensajes y datos | Tarifa del proveedor x consumo, más recursos asociados si aplica. |
| IA | Tokens de entrada y salida | Tokens por unidad de precio x tarifa específica del modelo; limitar cuota y longitud. |
| Diagnóstico y otros | Ingestión, retención, red y servicios adicionales | Según medición y plan; incluir en estimación. |

Presupuesto candidato: máximo USD 10 para toda la preparación y demo, sujeto a saldo y aprobación PD-08/09; no es pronóstico de coste. Alertas candidatas 50 %, 80 % y 100 % del presupuesto; no constituyen límite automático de consumo. Verificar disponibilidad de alertas y revisar costes manualmente antes/durante/después, considerando retrasos de medición. Si no cabe en presupuesto, reducir recursos no esenciales (IA externa primero) o usar demo local; no eliminar autenticación, integridad ni controles de acceso para ahorrar.

## 6. Lista de aceptación y guion de exposición

| ID | Recorrido | Evidencia mínima |
| --- | --- | --- |
| AZT-01 | Portal y HTTPS, claro/oscuro | URL y versión desplegada; sin stack ni secretos. |
| AZT-02 | Alta, confirmación, segundo paso y recuperación | Correo recibido y consumo válido; no mostrar tokens en evidencia. |
| AZT-03 | Búsqueda pública limitada y tres cupos | Acta ficticia, cuarto trámite rechazado. |
| AZT-04 | Pago simulado confirmado y repetido | Un pago, una transición; S/ 13.40 histórico. |
| AZT-05 | Acta apta vs física | Rutas directa a firmante y manual verificadas. |
| AZT-06 | Aprobación simulada y entrega | PDF marcado, una emisión privada, QR mínimo con modo, SHA-256 final y descarga ajena denegada. |
| AZT-07 | Devolución de uso único | Un cobro simulado, segundo rechazado. |
| AZT-08 | Chatbot y fallback | Orientación, sin acceso a datos privados. |
| AZT-09 | Reinicio de app y trabajos | Recuperación sin duplicar pagos/asignaciones/avisos. |
| AZT-10 | Auditoría y respaldo | Eventos minimizados, restauración verificable. |
| AZT-11 | Rendimiento y disponibilidad | Medir p95, errores y carga con autorización; 50 VU objetivo candidato, sin probar terceros. |
| AZT-12 | Cierre de recursos y costes | Inventario final, respaldo independiente, retirada verificada. |

No presentar como resultado aprobado una prueba que no se haya ejecutado. Pruebas k6 en entorno dedicado, con carga y límites autorizados; no enviar cientos de correos ni llamadas a IA durante carga. Si proveedor falla, conservar error y fallback previsto; no simular éxito de firma, autenticación o pago incierto.

## 7. Recuperación, rollback y retirada

Si falla publicación, detener acceso externo, registrar correlación y diagnóstico sin secretos. Volver a artefacto conocido solo si esquema compatible; si no, restaurar SQL y documentos en entorno aislado y reconciliar antes de reabrir. No retroceder base sin verificar pagos/devoluciones confirmados. Aplicar RCV-01 a RCV-12 y objetivos aprobados RPO 1 h/RTO 2 h, medidos, no garantizados.

Al finalizar: deshabilitar entradas nuevas, terminar o inventariar trabajos, preservar copia SQL restaurable/exportación compatible y archivos privados con manifiesto/hash, probar restauración aislada, conservar commit y pruebas sin datos personales, revocar cuentas/secretos de demo, retirar recursos únicamente del grupo dedicado tras autorización y comprobar recursos dependientes en otros grupos. Detener Web App no elimina necesariamente costes del plan, SQL o Storage. Comprobar consumo residual posteriormente en portal; conservar registro de retirada. No eliminar copia necesaria ni recursos ajenos. La URL de QR de la demo dejará de funcionar cuando se retire el servicio; informar que no tiene validez oficial ni disponibilidad permanente.

## 8. Fuentes y pendientes

Documentos internos: [enfoque](enfoque-arquitectonico.md), [mapeo EF](mapeo-ef-core.md), [almacenamiento](almacenamiento-documental.md), [integraciones](integraciones-externas.md), [validación](../analisis-de-sistema/21-validacion-del-analisis.md), [respaldo](../analisis-de-sistema/11-respaldo-y-recuperacion.md).

Fuentes públicas consultadas el 01/12/2026 (fecha local del proyecto):

- [F1] Microsoft, política de soporte .NET: https://dotnet.microsoft.com/es-es/platform/support/policy/dotnet-core
- [F2] Microsoft Learn, Language Runtime Support Policy: https://learn.microsoft.com/azure/app-service/language-support-policy
- [F3] Microsoft Learn, Managed Identities: https://learn.microsoft.com/azure/app-service/overview-managed-identity
- [F4] Microsoft Learn, ASP.NET Core y Azure SQL: https://learn.microsoft.com/azure/app-service/tutorial-dotnetcore-sqldb-app
- [F5] Microsoft, oferta Azure for Students: https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0170p/
- [F6] Herramienta de estimación (usar antes de contratar): https://azure.microsoft.com/pricing/calculator/

[F6]: https://azure.microsoft.com/pricing/calculator/

Pendientes: remitente y proveedor autorizado, modelo y cuota IA, región, SKU, costes, runtime en Azure, destinos SQL, migraciones, red y Data Protection. Verificar la prueba de concepto SIMULADO y el recorrido integral antes de la demo. Azure y sus costes reales siguen sin comprobarse.
