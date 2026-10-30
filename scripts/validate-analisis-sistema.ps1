[CmdletBinding()]
param(
    [string]$RootPath = ""
)

$ErrorActionPreference = "Stop"
$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Definition
if ([string]::IsNullOrWhiteSpace($RootPath)) {
    $RootPath = (Resolve-Path (Join-Path $scriptDirectory "..")).Path
}
$analysisPath = Join-Path $RootPath "analisis-de-sistema"
$expectedFiles = @(
    "01-actores.md",
    "02-historias-de-usuario.md",
    "03-requisitos-funcionales.md",
    "04-atributos-de-calidad.md",
    "05-restricciones.md",
    "06-drivers-arquitectonicos.md",
    "07-requisitos-no-funcionales.md"
)
$idPatterns = @{
    "01-actores.md" = "\bACT-\d+\b"
    "02-historias-de-usuario.md" = "\bHU-\d+\b"
    "03-requisitos-funcionales.md" = "\bRF-\d+\b"
    "04-atributos-de-calidad.md" = "\bAC-\d+\b"
    "05-restricciones.md" = "\bRC-\d+\b"
    "06-drivers-arquitectonicos.md" = "\bDA-\d+\b"
    "07-requisitos-no-funcionales.md" = "\bRNF-\d+\b"
}
$errors = [System.Collections.Generic.List[string]]::new()
$knownIds = [System.Collections.Generic.HashSet[string]]::new()
$fileContents = @{}

function Add-ValidationError {
    param([string]$Message)
    [void]$errors.Add($Message)
}

if (-not (Test-Path -LiteralPath $analysisPath -PathType Container)) {
    Add-ValidationError "analisis-de-sistema: falta el directorio requerido."
}
else {
    $actualFiles = @(Get-ChildItem -LiteralPath $analysisPath -File -Filter "*.md" | Select-Object -ExpandProperty Name)
    foreach ($file in $expectedFiles) {
        if ($file -notin $actualFiles) {
            Add-ValidationError "$($file): falta el documento requerido."
        }
    }

    foreach ($file in $actualFiles) {
        if ($file -notin $expectedFiles) {
            Add-ValidationError "$($file): documento inesperado; conserve exactamente los siete archivos definidos."
        }
    }

    foreach ($file in $expectedFiles) {
        $path = Join-Path $analysisPath $file
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            continue
        }

        $content = Get-Content -LiteralPath $path -Raw
        $fileContents[$file] = $content
        $tableRows = [regex]::Matches($content, "(?m)^\|.*\|\r?$")
        if ($tableRows.Count -lt 3) {
            Add-ValidationError "$($file): debe contener una tabla Markdown con encabezado, separador y al menos una fila."
        }

        $ids = [regex]::Matches($content, "(?m)^\|\s*($($idPatterns[$file]))\s*\|") | ForEach-Object { $_.Groups[1].Value }
        if ($ids.Count -eq 0) {
            Add-ValidationError "$($file): no contiene identificadores con el formato esperado."
        }
        foreach ($id in $ids) {
            if (-not $knownIds.Add($id)) {
                Add-ValidationError "$($file): identificador duplicado '$id'."
            }
        }
    }
}

foreach ($entry in $fileContents.GetEnumerator()) {
    $references = [regex]::Matches($entry.Value, "\b(?:ACT|HU|RF|AC|RC|DA|RNF)-\d+\b") | ForEach-Object Value
    foreach ($reference in ($references | Select-Object -Unique)) {
        if (-not $knownIds.Contains($reference)) {
            Add-ValidationError "$($entry.Key): referencia '$reference' no apunta a un identificador existente."
        }
    }
}

if ($fileContents.ContainsKey("07-requisitos-no-funcionales.md") -and $fileContents.ContainsKey("02-historias-de-usuario.md")) {
    $matrix = $fileContents["07-requisitos-no-funcionales.md"]
    foreach ($story in ([regex]::Matches($fileContents["02-historias-de-usuario.md"], "\bHU-\d+\b") | ForEach-Object Value | Select-Object -Unique)) {
        if ($matrix -notmatch "(?m)^\|\s*$story\s*\|") {
            Add-ValidationError "07-requisitos-no-funcionales.md: la matriz de cobertura no incluye '$story'."
        }
    }
}

if ($errors.Count -gt 0) {
    Write-Error ("Validación documental fallida:`n - " + ($errors -join "`n - "))
    exit 1
}

Write-Output "Validación documental exitosa: $($expectedFiles.Count) archivos, tablas, identificadores y referencias verificadas."
exit 0
