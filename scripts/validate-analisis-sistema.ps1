[CmdletBinding()]
param(
    [string]$RootPath = ""
)

$ErrorActionPreference = "Stop"
$scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Definition
if ([string]::IsNullOrWhiteSpace($RootPath)) {
    $RootPath = (Resolve-Path (Join-Path $scriptDirectory "..")).Path
}

$errors = [System.Collections.Generic.List[string]]::new()
$knownIds = [System.Collections.Generic.HashSet[string]]::new()
$contents = @{}
$analysisPath = Join-Path $RootPath "analisis-de-sistema"
$architecturePath = Join-Path $RootPath "arquitectura"
$c4Path = Join-Path $architecturePath "C4"

$architectureFiles = @(
    "arquitectura-inicial.md",
    "enfoque-arquitectonico.md",
    "estilo-arquitectonico.md",
    "almacenamiento-documental.md",
    "integraciones-externas.md",
    "modelado-base-datos.md",
    "mapeo-ef-core.md",
    "contratos-integracion-datos.md"
)
$analysisFiles = @(
    "01-actores.md",
    "02-historias-de-usuario.md",
    "03-requisitos-funcionales.md",
    "04-atributos-de-calidad.md",
    "05-restricciones.md",
    "06-drivers-arquitectonicos.md",
    "07-requisitos-no-funcionales.md",
    "08-casos-de-uso.md",
    "09-gestion-de-errores.md",
    "10-flujos-de-seguridad.md",
    "11-respaldo-y-recuperacion.md",
    "12-matriz-de-auditoria.md",
    "requerimientos.md"
)
$c4Files = @(
    "c1-contexto.md",
    "c2-contenedores.md",
    "c3-componentes.md"
)
$idPatterns = @{
    "01-actores.md" = "ACT-\d+"
    "02-historias-de-usuario.md" = "HU-\d+"
    "03-requisitos-funcionales.md" = "RF-\d+"
    "04-atributos-de-calidad.md" = "AC-\d+"
    "05-restricciones.md" = "RC-\d+"
    "06-drivers-arquitectonicos.md" = "DA-\d+"
    "07-requisitos-no-funcionales.md" = "RNF-\d+"
    "08-casos-de-uso.md" = "CU-\d+"
    "09-gestion-de-errores.md" = "ERR-\d+"
    "10-flujos-de-seguridad.md" = "SEG-\d+"
    "11-respaldo-y-recuperacion.md" = "RCV-\d+"
    "12-matriz-de-auditoria.md" = "AUD-\d+"
    "requerimientos.md" = "REQ-(RC|NF)-\d+|INT-RC-\d+"
    "c1-contexto.md" = "C4-C1-\d+"
    "c2-contenedores.md" = "C4-C2-\d+"
    "c3-componentes.md" = "C4-C3-\d+"
    "almacenamiento-documental.md" = "ALM-\d+"
    "integraciones-externas.md" = "EXT-\d+"
}

function Add-ValidationError {
    param([string]$Message)
    [void]$errors.Add($Message)
}

function Test-DocumentSet {
    param(
        [string]$Directory,
        [string[]]$ExpectedFiles,
        [bool]$RequireMermaid
    )

    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) {
        Add-ValidationError "$Directory`: falta el directorio requerido."
        return
    }

    $actualFiles = @(Get-ChildItem -LiteralPath $Directory -File -Filter "*.md" | Select-Object -ExpandProperty Name)
    foreach ($file in $ExpectedFiles) {
        if ($file -notin $actualFiles) {
            Add-ValidationError "$($file): falta el documento requerido."
        }
    }
    foreach ($file in $actualFiles) {
        if ($file -notin $ExpectedFiles) {
            Add-ValidationError "$($file): documento inesperado en $Directory."
        }
    }

    foreach ($file in $ExpectedFiles) {
        $path = Join-Path $Directory $file
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            continue
        }

        $content = Get-Content -LiteralPath $path -Raw
        $contents[$file] = $content
        $tableRows = [regex]::Matches($content, "(?m)^\|.*\|\r?$")
        if ($tableRows.Count -lt 3) {
            Add-ValidationError ("{0}: requiere una tabla Markdown con encabezado, separador y fila." -f $file)
        }
        if ($RequireMermaid -and $content -notmatch '(?ms)```mermaid\s+.+?```') {
            Add-ValidationError ("{0}: requiere al menos un bloque Mermaid cerrado." -f $file)
        }

        if ($idPatterns.ContainsKey($file)) {
            $idPattern = $idPatterns[$file]
            $ids = [regex]::Matches($content, "(?m)^\|\s*\**($idPattern)\**\s*\|") |
                ForEach-Object { $_.Groups[1].Value } |
                Select-Object -Unique
            if ($ids.Count -eq 0) {
                Add-ValidationError ("{0}: no contiene identificadores en la primera columna." -f $file)
            }
            foreach ($id in $ids) {
                if (-not $knownIds.Add($id)) {
                    Add-ValidationError ("{0}: identificador duplicado '{1}'." -f $file, $id)
                }
            }
        }
    }
}

Test-DocumentSet -Directory $analysisPath -ExpectedFiles $analysisFiles -RequireMermaid $false
Test-DocumentSet -Directory $architecturePath -ExpectedFiles $architectureFiles -RequireMermaid $true
Test-DocumentSet -Directory $c4Path -ExpectedFiles $c4Files -RequireMermaid $true

foreach ($entry in $contents.GetEnumerator()) {
    $references = [regex]::Matches($entry.Value, "\b(?:ACT|HU|RF|AC|RC|DA|RNF|CU|ERR|SEG|RCV|AUD|ALM|EXT)-\d+\b|\b(?:REQ-(?:RC|NF)|INT-RC)-\d+\b|\bC4-C[123]-\d+\b") |
        ForEach-Object Value |
        Select-Object -Unique
    foreach ($reference in $references) {
        if (-not $knownIds.Contains($reference)) {
            Add-ValidationError ("{0}: referencia '{1}' no apunta a un identificador de análisis existente." -f $entry.Key, $reference)
        }
    }

}

$excludedTerms = @("\bLicen", "\bITSE\b", "\bSUNAT\b", "\bZero Trust\b", "\bREQ-LIC-", "\bREQ-ITSE-", "\bINT-SUNAT-")
foreach ($entry in $contents.GetEnumerator()) {
    foreach ($term in $excludedTerms) {
        if ($entry.Value -match $term) {
            Add-ValidationError ("{0}: contiene rastro fuera del alcance limpio ('{1}')." -f $entry.Key, $term)
        }
    }
}

if ($contents.ContainsKey("07-requisitos-no-funcionales.md") -and $contents.ContainsKey("02-historias-de-usuario.md")) {
    foreach ($story in ([regex]::Matches($contents["02-historias-de-usuario.md"], "\bHU-\d+\b") |
        ForEach-Object Value |
        Select-Object -Unique)) {
        if ($contents["07-requisitos-no-funcionales.md"] -notmatch "(?m)^\|\s*$story\s*\|") {
            Add-ValidationError ("07-requisitos-no-funcionales.md: la matriz de cobertura no incluye '{0}'." -f $story)
        }
    }
}

if ($errors.Count -gt 0) {
    Write-Error ("Validacion documental fallida:`n - " + ($errors -join "`n - "))
    exit 1
}

Write-Output "Validacion documental exitosa: $($analysisFiles.Count) documentos de analisis, $($architectureFiles.Count) documentos arquitectonicos y $($c4Files.Count) vistas C4 verificados."
exit 0
