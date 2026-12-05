#requires -Version 5.1
param(
    [string]$MailpitExe,
    [switch]$SoloVerificar
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$base = 'MiPartidaDigitalV2_Integral'
$raiz = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) $base
$documentos = Join-Path $raiz 'documentos'
$mdf = Join-Path $raiz 'sql/Integral.mdf'
$ldf = Join-Path $raiz 'sql/Integral_log.ldf'
$origen = 'http://127.0.0.1:5228'
$conexion = 'Server=(localdb)\MSSQLLocalDB;Database=MiPartidaDigitalV2_Integral;Integrated Security=True;Encrypt=False;Pooling=False'

function Confirmar-Ruta([string]$Ruta) {
    $item = Get-Item -LiteralPath $Ruta
    while ($null -ne $item) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "La ruta Integral contiene un enlace o punto de montaje: $Ruta"
        }
        $item = if ($item -is [IO.DirectoryInfo]) { $item.Parent } else { $item.Directory }
    }
}

foreach ($ruta in @($documentos, $mdf, $ldf)) { Confirmar-Ruta $ruta }
$sql = New-Object System.Data.SqlClient.SqlConnection $conexion
try {
    $sql.Open()
    $cmd = $sql.CreateCommand()
    $cmd.CommandText = @'
SELECT DB_NAME(), CAST(SERVERPROPERTY('IsLocalDB') AS int),
    (SELECT physical_name FROM sys.database_files WHERE file_id = 1),
    (SELECT physical_name FROM sys.database_files WHERE file_id = 2),
    OBJECT_ID(N'dbo.__IdentityMigrationsHistory'), OBJECT_ID(N'dbo.__EFMigrationsHistory');
'@
    $fila = $cmd.ExecuteReader()
    try {
        if (-not $fila.Read() -or $fila[0] -ne $base -or $fila[1] -ne 1 -or
            [IO.Path]::GetFullPath([string]$fila[2]) -ne [IO.Path]::GetFullPath($mdf) -or
            [IO.Path]::GetFullPath([string]$fila[3]) -ne [IO.Path]::GetFullPath($ldf) -or
            $fila.IsDBNull(4) -or $fila.IsDBNull(5)) {
            throw 'La conexion no corresponde a la base Integral preparada con ambos historiales.'
        }
    } finally { $fila.Dispose() }
} finally { $sql.Dispose() }

if (-not $MailpitExe) { $MailpitExe = Join-Path $raiz 'herramientas/mailpit.exe' }
$MailpitExe = (Get-Item -LiteralPath $MailpitExe).FullName
if ((Split-Path -Leaf $MailpitExe) -ne 'mailpit.exe') { throw 'Indica un ejecutable mailpit.exe.' }
Confirmar-Ruta $MailpitExe
Write-Host "Integral verificado: $base, almacenamiento privado y ambos historiales."
Write-Host "Portal $origen | Mailpit 127.0.0.1:1025 y http://127.0.0.1:8025"
if ($SoloVerificar) { return }

$reservados = 1025, 8025, 5228
$ocupados = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() |
    Where-Object { $_.Port -in $reservados }
if ($ocupados) { throw 'Un puerto de Integral o Mailpit esta ocupado. No se detuvo ningun proceso.' }

$ajustes = @{
    'DOTNET_ENVIRONMENT'                       = 'Development'
    'ASPNETCORE_ENVIRONMENT'                   = 'Development'
    'ConnectionStrings__DefaultConnection'    = $conexion
    'RegistryCatalog__PrivateRoot'             = $documentos
    'RegistryCatalog__FictionalCitizenSearch'  = 'true'
    'IdentityMail__Enabled'                   = 'true'
    'IdentityMail__Provider'                  = 'Mailpit'
    'IdentityMail__Host'                      = '127.0.0.1'
    'IdentityMail__Port'                      = '1025'
    'IdentityMail__Sender'                    = 'integral@example.test'
    'IdentityMail__UserName'                  = $null
    'IdentityMail__Password'                  = $null
    'IdentityMail__PublicOrigin'              = $origen
    'Certificacion__UrlPublicaBase'           = $origen
    'OcrSettings__Enabled'                    = 'false'
    'SatPaymentSettings__Enabled'             = 'false'
    'DigitalSignatureSettings__Enabled'      = 'false'
    'DigitalSignatureSettings__EnableLocalSandbox' = 'false'
}
$previos = @{}
$mailpit = $null
try {
    $mpPrevias = @(Get-ChildItem Env: | Where-Object Name -Like 'MP_*')
    try {
        foreach ($var in $mpPrevias) { [Environment]::SetEnvironmentVariable($var.Name, $null, 'Process') }
        $mailpit = Start-Process -FilePath $MailpitExe -WindowStyle Hidden -PassThru -ArgumentList @(
            '--smtp', '127.0.0.1:1025', '--listen', '127.0.0.1:8025',
            '--smtp-allowed-recipients', '@example[.]test$', '--smtp-disable-rdns', '--disable-version-check'
        )
    } finally {
        foreach ($var in $mpPrevias) { [Environment]::SetEnvironmentVariable($var.Name, $var.Value, 'Process') }
    }
    $limite = [DateTime]::UtcNow.AddSeconds(10)
    do {
        if ($mailpit.HasExited) { throw 'Mailpit no pudo iniciar.' }
        $listos = @([Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners() |
            Where-Object { $_.Address.Equals([Net.IPAddress]::Loopback) -and $_.Port -in @(1025, 8025) })
        if ($listos.Count -eq 2) { break }
        Start-Sleep -Milliseconds 150
    } while ([DateTime]::UtcNow -lt $limite)
    if ($listos.Count -ne 2) { throw 'Mailpit no confirmo ambos puertos de loopback.' }
    foreach ($key in $ajustes.Keys) {
        $previos[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
        [Environment]::SetEnvironmentVariable($key, $ajustes[$key], 'Process')
    }
    dotnet run --project (Join-Path $repo 'PartidasWeb/PartidasWeb.csproj') --no-launch-profile -- --urls $origen
    if ($LASTEXITCODE -ne 0) { throw "El portal Integral termino con codigo $LASTEXITCODE." }
} finally {
    foreach ($key in $previos.Keys) { [Environment]::SetEnvironmentVariable($key, $previos[$key], 'Process') }
    if ($mailpit -and -not $mailpit.HasExited) { Stop-Process -Id $mailpit.Id }
}
