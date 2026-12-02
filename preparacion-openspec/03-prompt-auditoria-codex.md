# Prompt para Codex — Auditoría de solo lectura de PartidasWeb V2

Actúa como arquitecto de software y revisor de ASP.NET Core MVC, EF Core, SQL Server y SDD con OpenSpec. Estás en el repositorio PartidasWeb. El objetivo es conocer el estado real antes de implementar MiPartida Digital V2.

## Límites obligatorios

- Comprueba `git branch --show-current` y `git status --short`. La rama esperada es `desarrollo-v2`. Si no coincide, informa y detente sin cambiar de rama. Si hay cambios locales, no los reviertas, ocultes ni modifiques; informa y realiza únicamente inspección que no los altere.
- Solo lectura: no editar, crear, borrar ni mover archivos; no ejecutar build, restore, pruebas, migraciones, actualización de base, seed, instalación de dependencias, publicación, llamadas externas ni comandos que escriban en el repositorio. No hacer commit, push, checkout, reset o stash. No solicitar ni mostrar secretos, cadenas de conexión completas, DNI reales o datos personales. No abrir conexiones a servicios o bases reales.
- Entrega el informe en el chat. No uses `/opsx-propose` ni apliques cambios todavía.

## Contexto aprobado y alcance

Monolito modular ASP.NET Core MVC en un único proyecto web, ocho módulos, una base física SQL Server por entorno, Azure SQL en demo, archivos privados. Reutilizar solución existente, .NET 9 vigente en la línea base aunque sin soporte, evaluar .NET 10 LTS por separado. RENIEC y SAT simulados; una copia y pago S/ 13.40; máximo tres activas; dos días calendario; acta apta pasa directo a firmante; otra requiere atención; devoluciones simuladas de uso único; autenticación y recuperación por correo; datos ficticios.

Lee README, `analisis-de-sistema/`, `arquitectura/`, `openspec/` y scripts disponibles. Usa `21-validacion-del-analisis.md` para PD/VAL. Si están disponibles, lee los archivos de preparación y la propuesta de firma, sin asumir aprobación. La línea base anterior requiere DNIe; se evalúa botón único con firma simulada y opción criptográfica de prueba, sin integración oficial obligatoria. Analiza ambas rutas, no implementes ninguna.

## Inspección solicitada

1. Solución, proyectos, TargetFramework, paquetes directos, estructura de Areas/Controllers/Views/Models/Services/Data, DI en Program.cs, filtros y autorización. Identifica dependencias entre módulos y acoplamientos.
2. Contextos reales y registros DI, entidades, claves y relaciones, migrations/snapshots, nombre de configuración de conexiones sin sus valores. Determina si Identity y negocio apuntan a la misma base por configuración inspeccionable; si no es comprobable estáticamente, declara incertidumbre. Evalúa conservar contextos o unificarlos, sin migrar. Revisa relación ActaRegistral–Expediente, obligatoriedad del archivo, restricciones y concurrencia.
3. Identidad: registro, roles, verificación de identidad, confirmación de correo, segundo paso, recuperación, revocación y acceso por recurso. Distingue implementación, simulación y mera vista.
4. Búsqueda, catálogo registral, solicitudes, pagos, asignación, digitalización, plazos, devoluciones, auditoría, notificaciones, interfaz y chatbot. Evalúa capacidad real, componentes reutilizables, faltantes y discrepancias con RF-01 a RF-34.
5. Firma: inspecciona preparación PDF, QR, almacenamiento, firma existente, sandbox, proveedores, paquetes y licencias declaradas, validación, auditoría, permisos y estados. Identifica cómo soportar un botón de demostración sin permisos oficiales y cómo separar claramente los modos simulado, certificado de prueba y real. Indica pruebas necesarias, sin afirmar que existen si no hay evidencia.
6. Tests, validador documental, OpenSpec instalado/configurado (solo evidencia de archivos, no instalar ni invocar), specs actuales, cambios activos/archivados e inconsistencias. No borres especificaciones heredadas.
7. Riesgos de seguridad y datos, runtime, despliegue Azure y recuperación. Detecta secretos potenciales sin reproducirlos. Identifica bloqueantes y decisiones pendientes PD-01 a PD-10; reconciliación de VAL-01 a VAL-16.

## Formato del informe

A. Resumen ejecutivo y rama/estado Git. B. Inventario real con archivos y líneas cuando sea posible. C. Tabla por RF-01..RF-34: ID | estado (confirmado por código, parcial, ausente, diferido o no verificable) | evidencia ruta:línea | brecha | módulo | prioridad. D. Tabla por los ocho módulos: reutilizar, adaptar, nuevo, dependencias y riesgos. E. Contextos y persistencia: alternativas y recomendación basada en evidencia, plan de migración conceptual no ejecutado. F. Firma: situación real, alternativas, impacto RF-06/RN-33/DEC-03, seguridad y prueba de concepto. G. OpenSpec y validador: inventario, discrepancias y estrategia no destructiva. H. Hallazgos de seguridad, decisiones pendientes, dependencias y propuesta de cambios incrementales con criterios de aceptación. I. Limitaciones y verificaciones posteriores que requieren autorización.

No confundas documentación con implementación ni evidencia estática con pruebas ejecutadas. Si un archivo falta o una capacidad no puede verificarse, indícalo. Prioriza conservar comportamiento probado y evitar reescritura total. No modifiques el repositorio.
