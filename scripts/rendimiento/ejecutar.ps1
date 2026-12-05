#requires -Version 5.1
param(
    [Parameter(Mandatory)][string]$MailpitExe,
    [ValidateSet('humo','lectura','escritura','concurrencia','estres')][string]$Perfil = 'humo',
    [switch]$AutorizarCarga,
    [switch]$NominalAcreditada
)

$ErrorActionPreference = 'Stop'
if ($Perfil -ne 'humo' -and !$AutorizarCarga) { throw 'La carga requiere autorizacion de la fase 5.2.' }
if ($Perfil -eq 'estres' -and !$NominalAcreditada) { throw 'Acredita la meseta antes del estres.' }
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$origen = 'http://127.0.0.1:15328'
$puertos = 15328, 11028, 18028, 16568
if ([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() |
    Where-Object { $_.Port -in $puertos }) { throw 'Uno de los puertos aislados ya esta ocupado.' }
$mail = (Get-Item -LiteralPath $MailpitExe).FullName
if ((Split-Path -Leaf $mail) -ne 'mailpit.exe') { throw 'Indica el binario local de Mailpit.' }

$id = [Guid]::NewGuid().ToString('N')
$base = "MiPartidaDigitalV2_Rendimiento_$id"
$raiz = Join-Path (Join-Path $env:TEMP 'MiPartida-Rendimiento') $id
New-Item -Type Directory -Path $raiz | Out-Null
for ($item = Get-Item -LiteralPath $raiz; $item; $item = $item.Parent) {
    if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'La ruta contiene un enlace.' }
}
$privado = (New-Item -ItemType Directory -Path (Join-Path $raiz 'privado')).FullName
$servidor = 'Server=(localdb)\MSSQLLocalDB;Integrated Security=True;Encrypt=False;Pooling=False'
$conexion = "$servidor;Database=$base"
$mdf = (Join-Path $raiz 'rendimiento.mdf').Replace("'","''")
$ldf = (Join-Path $raiz 'rendimiento_log.ldf').Replace("'","''")

function Consulta([string]$Destino,[string]$Texto,[switch]$SinResultado) {
    $sql = [Data.SqlClient.SqlConnection]::new($Destino)
    try {
        $sql.Open()
        $cmd = $sql.CreateCommand()
        $cmd.CommandTimeout = 60
        $cmd.CommandText = $Texto
        if ($SinResultado) { $null = $cmd.ExecuteNonQuery(); return }
        $lector = $cmd.ExecuteReader()
        try {
            $filas = [Data.DataTable]::new()
            $filas.Load($lector)
            $filas.Rows
        } finally { $lector.Dispose() }
    } finally { $sql.Dispose() }
}

function Comprobar-Entorno {
    $os = Get-CimInstance Win32_OperatingSystem
    $cpu = Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter "Name='_Total'"
    [pscustomobject]@{
        RAMGiB = [math]::Round($os.TotalVisibleMemorySize / 1MB, 2)
        LibreGiB = [math]::Round($os.FreePhysicalMemory / 1MB, 2)
        DiscoGiB = [math]::Round(([IO.DriveInfo]::new([IO.Path]::GetPathRoot($raiz))).AvailableFreeSpace / 1GB, 2)
        CPU = [int]$cpu.PercentProcessorTime
    }
}

function Estado-Sql {
    Consulta $conexion @'
SELECT DB_NAME() AS Catalogo,
 (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) AS MigracionesNegocio,
 (SELECT COUNT(*) FROM dbo.__IdentityMigrationsHistory) AS MigracionesIdentidad,
 (SELECT COUNT(*) FROM dbo.AspNetUsers) AS Ciudadanos, (SELECT COUNT(*) FROM dbo.ActasRegistrales) AS Actas,
 (SELECT COUNT(*) FROM dbo.OriginalesDigitales) AS Originales,
 (SELECT COUNT(*) FROM dbo.SolicitudesCiudadanas) AS Solicitudes, (SELECT COUNT(*) FROM dbo.CuposSolicitudes) AS Cupos,
 (SELECT COUNT(*) FROM dbo.CobrosSatV2) AS Cobros, (SELECT COUNT(*) FROM dbo.OrdenesSatV2) AS Ordenes,
 (SELECT COUNT(*) FROM dbo.AvisosTramite WHERE Tipo='PagoConfirmado') AS AvisosPago,
 (SELECT COUNT(*) FROM dbo.SolicitudesCiudadanas s JOIN dbo.Expedientes e ON e.ExpedienteId=s.ExpedienteId
     WHERE s.Importe=13.40 AND s.Moneda='PEN' AND s.Copias=1 AND e.Estado='PendientePago'
     AND s.OrdenId IS NULL AND s.PagoConfirmadoUtc IS NULL AND s.PlazoHastaUtc IS NULL
     AND DATEDIFF(second,e.FechaCreacionUtc,s.ReservaHastaUtc)=900) AS ReservasValidas,
 (SELECT COUNT(*) FROM (SELECT SolicitanteId,ActaRegistralId FROM dbo.CuposSolicitudes
     GROUP BY SolicitanteId,ActaRegistralId HAVING COUNT(*)>1) d) AS ActasDuplicadas,
 (SELECT COUNT(*) FROM (SELECT SolicitanteId FROM dbo.CuposSolicitudes
     GROUP BY SolicitanteId HAVING COUNT(*)>3) d) AS TitularesSobreCupo,
 (SELECT COUNT(*) FROM dbo.CuposSolicitudes c JOIN dbo.SolicitudesCiudadanas s ON s.ExpedienteId=c.ExpedienteId
     AND s.SolicitanteId=c.SolicitanteId AND s.ActaRegistralId=c.ActaRegistralId
     WHERE c.Posicion BETWEEN 1 AND 3) AS CuposValidos,
 (SELECT COUNT(*) FROM dbo.SolicitudesCiudadanas WHERE Importe=13.40 AND Moneda='PEN' AND Copias=1
     AND DATEDIFF(second, PagoConfirmadoUtc, PlazoHastaUtc)=172800) AS PagadasValidas,
 (SELECT COUNT(*) FROM dbo.CobrosSatV2 c JOIN dbo.OrdenesSatV2 o ON o.Id=c.OrdenId AND o.ExpedienteId=c.ExpedienteId
     JOIN dbo.SolicitudesCiudadanas s ON s.ExpedienteId=c.ExpedienteId AND s.OrdenId=o.Id
     WHERE o.Importe=s.Importe AND o.Moneda=s.Moneda AND o.Importe=13.40 AND o.Moneda='PEN' AND o.Estado='Pagada') AS CobrosValidos;
'@ | Select-Object Catalogo,MigracionesNegocio,MigracionesIdentidad,Ciudadanos,Actas,Originales,Solicitudes,Cupos,Cobros,Ordenes,AvisosPago,ReservasValidas,ActasDuplicadas,TitularesSobreCupo,CuposValidos,PagadasValidas,CobrosValidos
}

$recursos = Comprobar-Entorno
$procesadores = @(Get-CimInstance Win32_Processor)
$recursos | Add-Member -NotePropertyName Procesador -NotePropertyValue ($procesadores.Name -join ', ')
$recursos | Add-Member -NotePropertyName Nucleos -NotePropertyValue (($procesadores | Measure-Object NumberOfCores -Sum).Sum)
$recursos | Add-Member -NotePropertyName Hilos -NotePropertyValue ([Environment]::ProcessorCount)
$recursos | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $raiz 'equipo.json')
if ($recursos.LibreGiB -lt 1.5 -or $recursos.DiscoGiB -lt 10) { throw 'Recursos iniciales insuficientes.' }
$crear = @"
IF CAST(SERVERPROPERTY('IsLocalDB') AS int) <> 1 OR DB_ID(N'$base') IS NOT NULL
 THROW 50000, 'Destino SQL no desechable.', 1;
CREATE DATABASE [$base] ON PRIMARY (NAME=N'Rendimiento',FILENAME=N'$mdf')
 LOG ON (NAME=N'RendimientoLog',FILENAME=N'$ldf');
"@
Consulta "$servidor;Database=master" $crear -SinResultado

$previas = @{}
$procesos = @()
try {
    $ajustes = @{
        DOTNET_ENVIRONMENT='Development'; ASPNETCORE_ENVIRONMENT='Development'
        ConnectionStrings__DefaultConnection=$conexion
        RegistryCatalog__PrivateRoot=$privado; RegistryCatalog__FictionalCitizenSearch='true'
        IdentityMail__Enabled='true'; IdentityMail__Provider='Mailpit'; IdentityMail__Host='127.0.0.1'
        IdentityMail__Port='11028'; IdentityMail__Sender='rendimiento@example.test'; IdentityMail__PublicOrigin=$origen
        IdentityMail__UserName=$null; IdentityMail__Password=$null
        Certificacion__UrlPublicaBase=$origen; OcrSettings__Enabled='false'; SatPaymentSettings__Enabled='false'
        DigitalSignatureSettings__Enabled='false'; DigitalSignatureSettings__EnableLocalSandbox='false'
        MIPARTIDA_PERF_PASSWORD=('Perf!A' + [Guid]::NewGuid().ToString('N')); MIPARTIDA_PERF_PROFILE=$Perfil
        K6_NO_USAGE_REPORT='true'; HTTP_PROXY=$null; HTTPS_PROXY=$null; ALL_PROXY=$null
    }
    Get-ChildItem Env: | Where-Object { $_.Name -like 'MP_*' -or $_.Name -like 'K6_*' } |
        ForEach-Object { if (!$ajustes.ContainsKey($_.Name)) { $ajustes[$_.Name] = $null } }
    foreach ($key in $ajustes.Keys) {
        $previas[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
        [Environment]::SetEnvironmentVariable($key, $ajustes[$key], 'Process')
    }

    Push-Location $repo
    try {
        dotnet run --project (Join-Path $PSScriptRoot 'Preparar.csproj') --no-launch-profile -- $raiz
        if ($LASTEXITCODE) { throw 'Fallo la preparacion de la fixture SQL.' }
    } finally { Pop-Location }
    $antes = Estado-Sql
    $antes | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $raiz 'antes.json')
    if ($antes.Catalogo -ne $base -or $antes.Solicitudes -ne 0 -or $antes.Actas -ne 102 -or $antes.Ciudadanos -ne 102 -or
        !$antes.MigracionesNegocio -or !$antes.MigracionesIdentidad -or @(Get-ChildItem -LiteralPath $privado).Count) {
        throw 'La instantanea inicial de la fixture es invalida.'
    }
    $smtp = Start-Process $mail -ArgumentList @('--smtp','127.0.0.1:11028','--listen','127.0.0.1:18028',
        '--smtp-allowed-recipients','@example[.]test$','--smtp-disable-rdns','--disable-version-check') -WindowStyle Hidden -PassThru
    $procesos += $smtp
    $appDir = Join-Path $repo 'PartidasWeb'
    $dll = Join-Path $appDir 'bin/Debug/net9.0/PartidasWeb.dll'
    $inicioApp = @{
        FilePath='dotnet'; WorkingDirectory=$appDir; ArgumentList=@(('"{0}"' -f $dll), '--urls', $origen)
        RedirectStandardOutput=(Join-Path $raiz 'portal.log'); RedirectStandardError=(Join-Path $raiz 'portal-error.log')
        WindowStyle='Hidden'; PassThru=$true
    }
    $app = Start-Process @inicioApp
    $procesos += $app
    $arranque = [DateTime]::UtcNow.AddSeconds(25)
    do {
        if ($app.HasExited -or $smtp.HasExited) { throw 'Fallo el arranque local.' }
        try {
            $null = Invoke-WebRequest -UseBasicParsing "$origen/Home/Privacy" -TimeoutSec 2
            $null = Invoke-WebRequest -UseBasicParsing 'http://127.0.0.1:18028/api/v1/info' -TimeoutSec 2
            break
        } catch {
            if ([DateTime]::UtcNow -ge $arranque) { throw }
            Start-Sleep -Milliseconds 300
        }
    } while ($true)

    Write-Host "Evidencia local: $raiz"
    $inicioK6 = @{
        FilePath='k6'; WorkingDirectory=$raiz; WindowStyle='Hidden'; PassThru=$true
        ArgumentList=@('run','--address','127.0.0.1:16568','--summary-export=metricas.json',
            '--out','json=muestras.ndjson',('"{0}"' -f (Join-Path $PSScriptRoot 'portal.k6.js')))
        RedirectStandardOutput=(Join-Path $raiz 'k6.log'); RedirectStandardError=(Join-Path $raiz 'k6-error.log')
    }
    $runner = Start-Process @inicioK6
    $procesos += $runner
    $null = $runner.Handle
    $limite = [DateTime]::UtcNow.AddMinutes($(if ($Perfil -eq 'humo') { 2 } else { 12 }))
    $cpuDesde = $null
    $ramDesde = $null
    $ultimas = [Collections.Generic.Queue[object]]::new()
    $muestras = $null
    try {
        while (!$runner.WaitForExit(5000)) {
            $ahora = [DateTime]::UtcNow
            $salud = Comprobar-Entorno
            $salud | Add-Member -NotePropertyName UTC -NotePropertyValue $ahora.ToString('o')
            $salud | Export-Csv -LiteralPath (Join-Path $raiz 'recursos.csv') -NoTypeInformation -Append
            $cpuDesde = if ($salud.CPU -lt 90) { $null } elseif (!$cpuDesde) { $ahora } else { $cpuDesde }
            $ramDesde = if ($salud.LibreGiB -ge 1.5) { $null } elseif (!$ramDesde) { $ahora } else { $ramDesde }
            if (!$muestras -and (Test-Path (Join-Path $raiz 'muestras.ndjson'))) {
                $stream = [IO.File]::Open((Join-Path $raiz 'muestras.ndjson'), 'Open', 'Read', 'ReadWrite')
                $muestras = [IO.StreamReader]::new($stream)
            }
            if ($muestras) {
                while (!$muestras.EndOfStream) {
                    $linea = $muestras.ReadLine()
                    if ($linea -notlike '*"metric":"fallos_inesperados"*') { continue }
                    try { $punto = $linea | ConvertFrom-Json } catch { continue }
                    if ($punto.type -eq 'Point' -and $punto.metric -eq 'fallos_inesperados') {
                        $ultimas.Enqueue(@([DateTimeOffset]::Parse($punto.data.time).UtcDateTime, $punto.data.value))
                    }
                }
            }
            while ($ultimas.Count -and $ultimas.Peek()[0] -lt $ahora.AddSeconds(-30)) { $null = $ultimas.Dequeue() }
            $fallos = 0
            foreach ($punto in $ultimas) { $fallos += $punto[1] }
            if ($ahora -ge $limite -or $app.HasExited -or $smtp.HasExited -or $salud.DiscoGiB -lt 10 -or
                ($cpuDesde -and ($ahora - $cpuDesde).TotalSeconds -ge 60) -or
                ($ramDesde -and ($ahora - $ramDesde).TotalSeconds -ge 30) -or
                ($ultimas.Count -ge 20 -and $fallos / $ultimas.Count -ge .05)) {
                "Parada: $ahora, perfil $Perfil, CPU $($salud.CPU), RAM $($salud.LibreGiB), disco $($salud.DiscoGiB), fallos $fallos/$($ultimas.Count)." |
                    Set-Content -Encoding UTF8 (Join-Path $raiz 'parada.txt')
                throw 'Se alcanzo un criterio de parada operativa.'
            }
        }
    } finally {
        if ($muestras) { $muestras.Dispose() }
        if (!$runner.HasExited) { Stop-Process -Id $runner.Id; $null = $runner.WaitForExit(10000); Start-Sleep -Seconds 2 }
        $despues = Estado-Sql
        $despues | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $raiz 'despues.json')
    }
    $runner.WaitForExit()
    if ($runner.ExitCode -ne 0) { throw "k6 termino con codigo $($runner.ExitCode)." }
    $pagadas = switch ($Perfil) { 'humo' { 1 }; 'escritura' { 10 }; 'concurrencia' { 1 }; default { 0 } }
    $reservas = if ($Perfil -eq 'concurrencia') { 2 } else { 0 }
    $esperadas = $pagadas + $reservas
    if ($despues.Catalogo -ne $antes.Catalogo -or $despues.Ciudadanos -ne 102 -or $despues.Actas -ne 102 -or
        $despues.MigracionesNegocio -ne $antes.MigracionesNegocio -or $despues.MigracionesIdentidad -ne $antes.MigracionesIdentidad -or
        $despues.Originales -ne 0 -or @(Get-ChildItem -LiteralPath $privado).Count -or
        $despues.ReservasValidas -ne $reservas -or $despues.ActasDuplicadas -ne 0 -or $despues.TitularesSobreCupo -ne 0 -or
        @($despues.Solicitudes,$despues.Cupos,$despues.CuposValidos | Where-Object { $_ -ne $esperadas }).Count -or
        @($despues.Cobros,$despues.Ordenes,$despues.AvisosPago,$despues.PagadasValidas,$despues.CobrosValidos |
            Where-Object { $_ -ne $pagadas }).Count) { throw 'El estado final no satisface los invariantes.' }
    $ventana = [Diagnostics.Stopwatch]::StartNew()
    do {
        $recuperacion = Invoke-WebRequest -UseBasicParsing "$origen/Home/Privacy" -TimeoutSec 5
        $salud = Comprobar-Entorno
        if ($salud.LibreGiB -lt 1.5 -or $salud.DiscoGiB -lt 10) { throw 'Recursos insuficientes durante la recuperacion.' }
        [pscustomobject]@{
            UTC = [DateTime]::UtcNow.ToString('o'); Http = [int]$recuperacion.StatusCode
            CPU = $salud.CPU; LibreGiB = $salud.LibreGiB; DiscoGiB = $salud.DiscoGiB
        } | Export-Csv -LiteralPath (Join-Path $raiz 'recuperacion.csv') -NoTypeInformation -Append
        if ($Perfil -ne 'estres' -or $ventana.Elapsed.TotalSeconds -ge 60) { break }
        Start-Sleep -Seconds 5
    } while ($true)
    @{ UTC = [DateTime]::UtcNow.ToString('o'); Http = [int]$recuperacion.StatusCode; Segundos = $ventana.Elapsed.TotalSeconds } |
        ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $raiz 'recuperacion.json')
    $despues | Format-List
} finally {
    foreach ($process in $procesos) { if (!$process.HasExited) { Stop-Process -Id $process.Id } }
    foreach ($key in $previas.Keys) { [Environment]::SetEnvironmentVariable($key, $previas[$key], 'Process') }
}
