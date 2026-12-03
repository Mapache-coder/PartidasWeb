param(
    [Parameter(Mandatory)][string]$Salida,
    [ValidateSet(134, 1000)][int]$Cantidad = 134
)

$ErrorActionPreference = 'Stop'
$destino = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Salida)
if ([IO.File]::Exists($destino) -or [IO.Directory]::Exists($destino)) {
    throw 'Indica un archivo CSV nuevo.'
}

# El orden por tipo y categoría preserva las claves del perfil inicial.
$tipos = @('Nacimiento', 'Matrimonio', 'Defuncion')
$distribucion = @(
    @{ Inicial = @(65, 5, 24); Completa = @(490, 35, 175) }
    @{ Inicial = @(14, 1, 5); Completa = @(105, 8, 37) }
    @{ Inicial = @(14, 1, 5); Completa = @(105, 7, 38) }
)
$categorias = @('A', 'N', 'F')
$filas = for ($tipo = 0; $tipo -lt $tipos.Count; $tipo++) {
    $perfil = if ($Cantidad -eq 134) { $distribucion[$tipo].Inicial } else { $distribucion[$tipo].Completa }
    for ($categoria = 0; $categoria -lt $categorias.Count; $categoria++) {
        for ($i = 1; $i -le $perfil[$categoria]; $i++) {
            $numero = 'DEMO-{0}-{1}-{2:D4}' -f $tipo, $categorias[$categoria], $i
            $identidad = 9000000 + 100000 * $tipo + 10000 * $categoria + $i
            $principal = "Titular ficticio $numero"
            $dniPrincipal = if ($i % 5 -ne 0) { '{0:D8}' -f $identidad }
            $secundario = $null
            $dniSecundario = $null
            if ($tipo -eq 1) {
                $secundario = "Contrayente ficticio $numero"
                if ($i % 3 -ne 0) { $dniSecundario = '{0:D8}' -f ($identidad + 5000) }
                if ($categoria -eq 0 -and $i -le 2) {
                    $principal = 'Contrayente ficticio recurrente'
                    $dniPrincipal = '09999901'
                }
            }
            [pscustomobject][ordered]@{
                Tipo = $tipos[$tipo]; Numero = $numero; AnioRegistral = 2000
                AnioHecho = $(if ($i % 5 -ne 0) { 1999 })
                TitularPrincipal = $principal; DniPrincipal = $dniPrincipal
                TitularSecundario = $secundario; DniSecundario = $dniSecundario; Visible = 'si'
            }
        }
    }
}

$csv = $filas | ConvertTo-Csv -NoTypeInformation
$stream = [IO.File]::Open($destino, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try {
    $writer = [IO.StreamWriter]::new($stream, [Text.UTF8Encoding]::new($false))
    try { foreach ($linea in $csv) { $writer.WriteLine($linea) } }
    finally { $writer.Dispose() }
}
finally { $stream.Dispose() }
