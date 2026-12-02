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

        $content = Get-Content -LiteralPath $path -Raw -Encoding UTF8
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
            $ids = [regex]::Matches($content, "(?m)^\|[ \t]*\**($idPattern)\**[ \t]*\|") |
                ForEach-Object { $_.Groups[1].Value }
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

function Get-DocumentRows {
    param([string]$File, [string]$IdPattern)

    foreach ($line in ($contents[$File] -split '\r?\n')) {
        if ($line -cmatch "^\|[ \t]*\**($IdPattern)\**[ \t]*\|.*\|[ \t]*$") {
            [pscustomobject]@{
                Id = $Matches[1]
                Cells = $line.Trim().Trim('|').Split('|').Trim()
            }
        }
    }
}

$coverageFile = "07-requisitos-no-funcionales.md"
$stories = @{}
foreach ($row in (Get-DocumentRows "02-historias-de-usuario.md" 'HU-\d+')) {
    $stories[$row.Id] = $row
}
$cases = @{}
foreach ($row in (Get-DocumentRows "08-casos-de-uso.md" 'CU-\d+')) {
    $cases[$row.Id] = $row
}

if ($contents.ContainsKey($coverageFile)) {
    $coveredStories = [System.Collections.Generic.HashSet[string]]::new()
    $coveredRequirements = [System.Collections.Generic.HashSet[string]]::new()
    $coveragePatterns = @('ACT-\d+', 'RF-\d+', 'RNF-\d+', 'AC-\d+', 'RC-\d+', 'DA-\d+', 'CU-\d+')
    foreach ($row in (Get-DocumentRows $coverageFile 'HU-\d+')) {
        $storyId = $row.Id
        if (-not $coveredStories.Add($storyId)) {
            Add-ValidationError ("{0}: fila de cobertura duplicada para '{1}'." -f $coverageFile, $storyId)
        }
        if ($row.Cells.Count -ne 9 -or [string]::IsNullOrWhiteSpace($row.Cells[8])) {
            Add-ValidationError ("{0}: '{1}' requiere las nueve columnas de cobertura y evidencia de aceptacion." -f $coverageFile, $storyId)
            continue
        }

        for ($index = 0; $index -lt $coveragePatterns.Count; $index++) {
            $pattern = $coveragePatterns[$index]
            if ($row.Cells[$index + 1] -cnotmatch "^(?:$pattern)(?:,[ \t]*(?:$pattern))*$") {
                Add-ValidationError ("{0}: '{1}' requiere enlaces de cobertura '{2}'." -f $coverageFile, $storyId, $pattern)
            }
        }

        $story = $stories[$storyId]
        if ($null -eq $story -or $story.Cells.Count -ne 6) {
            Add-ValidationError ("{0}: '{1}' requiere una historia con actor y referencias." -f $coverageFile, $storyId)
            continue
        }
        if ($row.Cells[1] -cne $story.Cells[1]) {
            Add-ValidationError ("{0}: el actor de '{1}' difiere del de la historia." -f $coverageFile, $storyId)
        }

        $storyLinks = [System.Collections.Generic.HashSet[string]]::new()
        foreach ($link in [regex]::Matches($story.Cells[5], '\b(?:RF|RNF|CU)-\d+\b').Value) {
            [void]$storyLinks.Add($link)
        }
        $coverageLinks = [string[]](@($row.Cells[2], $row.Cells[3], $row.Cells[7]) -split ',\s*')
        if (-not $storyLinks.SetEquals($coverageLinks)) {
            Add-ValidationError ("{0}: los enlaces RF, RNF y CU de '{1}' deben coincidir con la historia." -f $coverageFile, $storyId)
        }

        $caseRequirements = [System.Collections.Generic.HashSet[string]]::new()
        foreach ($caseId in ($row.Cells[7] -split ',\s*')) {
            $case = $cases[$caseId]
            if ($null -eq $case -or $case.Cells.Count -ne 7 -or $case.Cells[6] -cnotmatch "\b$([regex]::Escape($storyId))\b") {
                Add-ValidationError ("{0}: '{1}' requiere un enlace de retorno desde '{2}'." -f $coverageFile, $storyId, $caseId)
                continue
            }
            foreach ($requirement in [regex]::Matches($case.Cells[6], '\bRF-\d+\b').Value) {
                [void]$caseRequirements.Add($requirement)
            }
        }
        foreach ($requirement in ($row.Cells[2] -split ',\s*')) {
            if (-not $caseRequirements.Contains($requirement)) {
                Add-ValidationError ("{0}: los casos de '{1}' no cubren '{2}'." -f $coverageFile, $storyId, $requirement)
            }
            [void]$coveredRequirements.Add($requirement)
        }
        foreach ($requirement in ($row.Cells[3] -split ',\s*')) {
            [void]$coveredRequirements.Add($requirement)
        }
    }

    foreach ($storyId in $stories.Keys) {
        if (-not $coveredStories.Contains($storyId)) {
            Add-ValidationError ("{0}: la matriz de cobertura no incluye '{1}'." -f $coverageFile, $storyId)
        }
    }
    foreach ($id in $knownIds) {
        if ($id -cmatch '^(?:RF|RNF)-\d+$' -and -not $coveredRequirements.Contains($id)) {
            Add-ValidationError ("{0}: requisito '{1}' sin cobertura." -f $coverageFile, $id)
        }
    }
}

if ($errors.Count -gt 0) {
    Write-Error ("Validacion documental fallida:`n - " + ($errors -join "`n - "))
    exit 1
}

Write-Output "Validacion documental exitosa: $($analysisFiles.Count) documentos de analisis, $($architectureFiles.Count) documentos arquitectonicos y $($c4Files.Count) vistas C4 verificados."
exit 0
