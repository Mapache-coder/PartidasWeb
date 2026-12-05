# Evidencia de Verify

El candidato corresponde a `desarrollo-v2` sobre `89831a2` con los cambios de trabajo del incremento. [Evidencia de USAB-02 y USAB-03](candidato-usab-02-03/) · [Evidencia de USAB-01](candidato-usab-01/) · [Matriz manual de Narrador](../matriz-narrador.md)

## Antecedente anterior a ACC-01 a ACC-03 y USAB-01

En la corrida anterior, las [huellas de los ensamblados](ensamblados.json) identifican la versión ensayada. El [inventario](inventario-casos.txt), el [TRX portátil](candidato-final.trx) y la [conciliación](conciliacion.json) registran 138 casos únicos, todos aprobados. La copia portátil del TRX conserva casos, tiempos y resultados. Se sustituyeron el equipo, el usuario y la ruta del perfil local en sus metadatos.

Los 43 originales cotejados por SHA-256 están en `TestResults/v2-pruebas-integrales`, bajo la raíz del repositorio y fuera de Git según su exclusión vigente. El [manifiesto](manifest-originales.json) indica sus rutas relativas, tamaños y huellas. Incluye el TRX sin alterar, las muestras crudas de k6 y los resultados de navegador. La documentación conserva también los [resúmenes de k6](rendimiento/), los [resultados de los 40 análisis axe-core](accesibilidad/) y el estado SQL agregado de las fixtures, sin copiar bases, credenciales ni registros del portal.

## Reproducción de la suite

Usar el candidato identificado, Windows con SQL Server LocalDB y Mailpit 1.34.1. En una sesión PowerShell dedicada, comprobar que los puertos estén libres y que las fixtures puedan crear catálogos desechables. En otra sesión dedicada, iniciar Mailpit con las opciones del siguiente comando tras limpiar las variables heredadas `MP_*` de ese proceso y detenerlo al finalizar. No activar retransmisión.

```powershell
Get-ChildItem Env:MP_* | Remove-Item
& $mailpitExe --smtp 127.0.0.1:19132 --listen 127.0.0.1:19832 --smtp-allowed-recipients '@example[.]test$' --smtp-disable-rdns --disable-version-check
```

Desde la raíz del repositorio y con los paquetes ya restaurados, ejecutar sin filtros. El archivo de inventario debe contener los mismos nombres de casos que el TRX generado. Se pueden comparar los resultados con la evidencia conservada sin volver a ejecutar la suite.

```powershell
$env:PARTIDAS_RUN_LOCALDB_REQUEST_TEST = '1'
$env:PARTIDAS_RUN_LOCALDB_IDENTITY_TEST = '1'
$env:PARTIDAS_RUN_LOCALDB_REGISTRY_TEST = '1'
$env:PARTIDAS_RUN_MAILPIT_TEST = '1'
$env:PARTIDAS_REGISTRY_DEMO_PROFILE = 'initial'
$env:PARTIDAS_TEST_MAILPIT_SMTP_PORT = '19132'
$env:PARTIDAS_TEST_MAILPIT_HTTP_PORT = '19832'
$salida = New-Item -ItemType Directory -Path (
    Join-Path 'TestResults' ('reproduccion-integral-' + [guid]::NewGuid().ToString('N'))
)
dotnet build PartidasWeb.sln --no-restore
if ($LASTEXITCODE) { throw 'Falló la compilación.' }
dotnet test PartidasWeb.Tests --no-build --no-restore --list-tests |
    Tee-Object -FilePath (Join-Path $salida.FullName 'descubrimiento.txt')
if ($LASTEXITCODE) { throw 'Falló el descubrimiento de pruebas.' }
dotnet test PartidasWeb.Tests --no-build --no-restore --results-directory $salida.FullName --logger 'trx;LogFileName=integral-candidato-final.trx'
if ($LASTEXITCODE) { throw 'Falló la suite integral.' }
```

Los perfiles `humo`, `lectura`, `estres` y `concurrencia` se preparan mediante el [lanzador de rendimiento](../../../scripts/rendimiento/ejecutar.ps1) y su fixture aislada. Los escenarios, límites de parada y navegadores quedan identificados en [el informe técnico](../informe.md) y [las tareas](../../../openspec/changes/archive/2026-12-05-v2-pruebas-integrales/tasks.md).
