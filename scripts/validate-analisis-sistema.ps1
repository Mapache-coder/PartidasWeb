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
    "contratos-integracion-datos.md",
    "despliegue-azure.md"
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
    "13-reglas-de-negocio.md",
    "14-modulos-funcionales.md",
    "15-procesos-de-negocio.md",
    "16-estados-y-transiciones.md",
    "17-diseno-de-interfaz.md",
    "18-matriz-de-permisos.md",
    "19-datos-de-prueba.md",
    "20-matriz-de-trazabilidad.md",
    "21-validacion-del-analisis.md",
    "requerimientos.md"
)
$c4Files = @(
    "c1-contexto.md",
    "c2-contenedores.md",
    "c3-componentes.md"
)
# La seccion propietaria define cada ID; las tablas de cobertura solo lo citan.
$catalogs = @{
    "01-actores.md" = @{ 1 = 'ACT-\d+' }
    "02-historias-de-usuario.md" = @{ 1 = 'HU-\d+'; 2 = 'E-\d+' }
    "03-requisitos-funcionales.md" = @{ 2 = 'RF-\d+' }
    "04-atributos-de-calidad.md" = @{ 2 = 'AC-\d+'; 3 = 'ESC-AC-\d+' }
    "05-restricciones.md" = @{ 1 = 'RC-\d+' }
    "06-drivers-arquitectonicos.md" = @{ 2 = 'DA-\d+' }
    "07-requisitos-no-funcionales.md" = @{ 1 = 'RNF-\d+' }
    "08-casos-de-uso.md" = @{ 2 = 'CU-\d+' }
    "09-gestion-de-errores.md" = @{ 2 = 'ERR-\d+' }
    "10-flujos-de-seguridad.md" = @{ 2 = 'SEG-\d+' }
    "11-respaldo-y-recuperacion.md" = @{ 2 = 'RCV-\d+'; 7 = 'PR-RCV-\d+' }
    "12-matriz-de-auditoria.md" = @{ 2 = 'AUD-\d+'; 3 = 'AUD-\d+'; 5 = 'EVT-\d+'; 7 = 'PA-AUD-\d+' }
    "13-reglas-de-negocio.md" = @{ 2 = 'RN-\d+'; 3 = 'RN-\d+'; 4 = 'RN-\d+'; 5 = 'RN-\d+'; 6 = 'RN-\d+' }
    "14-modulos-funcionales.md" = @{ 2 = 'M\d{2}' }
    "15-procesos-de-negocio.md" = @{ 1 = 'PN-\d+'; 5 = 'DEM-\d+' }
    "16-estados-y-transiciones.md" = @{ 9 = 'ET-\d+' }
    "17-diseno-de-interfaz.md" = @{ 4 = 'UI-\d+'; 8 = 'UX-\d+' }
    "18-matriz-de-permisos.md" = @{ 2 = 'PER-\d+'; 6 = 'AP-\d+' }
    "19-datos-de-prueba.md" = @{ 6 = 'CP-NF-\d+' }
    "21-validacion-del-analisis.md" = @{ 2 = 'PD-\d+'; 3 = 'VAL-\d+' }
    "requerimientos.md" = @{ 3 = 'REQ-RC-\d+'; 6 = 'REQ-NF-\d+'; 7 = 'INT-RC-\d+' }
    "c1-contexto.md" = @{ 2 = 'C4-C1-\d+'; 3 = 'C4-C1-\d+' }
    "c2-contenedores.md" = @{ 2 = 'C4-C2-\d+'; 3 = 'C4-C2-\d+' }
    "c3-componentes.md" = @{ 2 = 'C4-C3-\d+'; 3 = 'C4-C3-\d+' }
    "almacenamiento-documental.md" = @{ 2 = 'ALM-\d+'; 3 = 'ALM-\d+'; 8 = 'PA-ALM-\d+' }
    "arquitectura-inicial.md" = @{ 3 = 'ARQ-\d+'; 5 = 'INT-\d+' }
    "contratos-integracion-datos.md" = @{ 3 = 'CT-\d+'; 8 = 'CT-P\d+' }
    "despliegue-azure.md" = @{ 2 = 'AZ-\d+'; 6 = 'AZT-\d+' }
    "enfoque-arquitectonico.md" = @{ 3 = 'DEC-\d+' }
    "estilo-arquitectonico.md" = @{ 2 = 'MOD-\d+'; 4 = 'EST-\d+' }
    "integraciones-externas.md" = @{ 1 = 'EXT-\d+'; 2 = 'EXT-\d+'; 8 = 'PI-\d+' }
    "mapeo-ef-core.md" = @{ 6 = 'MIG-\d+'; 7 = 'EF-\d+' }
    "modelado-base-datos.md" = @{ 6 = 'BD-\d+' }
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

    }
}

function Get-DocumentSection {
    param([string]$File, [int]$Number)

    if ($contents.ContainsKey($File)) {
        $pattern = '(?ms)^## ' + $Number + '\.[^\r\n]*\r?\n(.*?)(?=^## |\z)'
        return [regex]::Match($contents[$File], $pattern).Groups[1].Value
    }
}

function Register-Definitions {
    param([string]$File, [string[]]$Ids, [int]$Section)

    if ($Ids.Count -eq 0) {
        Add-ValidationError ("{0}: seccion {1} sin definiciones de catalogo." -f $File, $Section)
    }
    foreach ($id in $Ids) {
        if (-not $knownIds.Add($id)) {
            Add-ValidationError ("{0}: definicion duplicada '{1}'." -f $File, $id)
        }
    }
}

Test-DocumentSet -Directory $analysisPath -ExpectedFiles $analysisFiles -RequireMermaid $false
Test-DocumentSet -Directory $architecturePath -ExpectedFiles $architectureFiles -RequireMermaid $true
Test-DocumentSet -Directory $c4Path -ExpectedFiles $c4Files -RequireMermaid $true
$readmePath = Join-Path $RootPath "README.md"
if (Test-Path -LiteralPath $readmePath -PathType Leaf) {
    $contents["README.md"] = Get-Content -LiteralPath $readmePath -Raw -Encoding UTF8
} else {
    Add-ValidationError "README.md: falta el documento requerido."
}

foreach ($file in $catalogs.Keys) {
    foreach ($section in $catalogs[$file].Keys) {
        $pattern = '(?m)^\|\s*(' + $catalogs[$file][$section] + ')\s*\|'
        $body = Get-DocumentSection $file $section
        $ids = @([regex]::Matches([string]$body, $pattern) | ForEach-Object { $_.Groups[1].Value })
        Register-Definitions $file $ids $section
    }
}
$caseTests = Get-DocumentSection "19-datos-de-prueba.md" 5
$ids = @([regex]::Matches([string]$caseTests, '(?m)^### (CP-\d+)\.') | ForEach-Object { $_.Groups[1].Value })
Register-Definitions "19-datos-de-prueba.md" $ids 5

foreach ($section in 3..5) {
    $heading = [regex]::Match($contents["integraciones-externas.md"], "(?m)^## $section\.[^\r\n]*(EXT-\d+)\s*$")
    $ids = @($heading.Groups[1].Value | Where-Object { $_ })
    Register-Definitions "integraciones-externas.md" $ids $section
}

# Identificadores C4 retirados o diferidos, conservados en las equivalencias historicas.
$historicalC4 = @(
    'C4-C1-06', 'C4-C1-07', 'C4-C1-09', 'C4-C1-14', 'C4-C1-15', 'C4-C1-17',
    'C4-C2-01', 'C4-C2-03', 'C4-C2-04', 'C4-C2-07', 'C4-C2-08', 'C4-C2-09', 'C4-C2-10', 'C4-C2-12', 'C4-C2-14',
    'C4-C3-09', 'C4-C3-10', 'C4-C3-17', 'C4-C3-20'
)
foreach ($id in $historicalC4) {
    [void]$knownIds.Add($id)
}

$patterns = @($catalogs.Values | ForEach-Object { $_.Values }) + 'CP-\d+'
$referencePattern = '\b(?:' + (($patterns | Sort-Object -Unique) -join '|') + ')\b'
foreach ($entry in $contents.GetEnumerator()) {
    $references = [regex]::Matches($entry.Value, $referencePattern) | ForEach-Object Value | Select-Object -Unique
    foreach ($reference in $references) {
        if (-not $knownIds.Contains($reference)) {
            Add-ValidationError ("{0}: referencia desconocida '{1}'." -f $entry.Key, $reference)
        }
    }
}

$excludedTerms = @("\blicencias? (?:de funcionamiento|municipales)\b", "\bITSE\b", "\bSUNAT\b", "\bZero Trust\b", "\bREQ-LIC-", "\bREQ-ITSE-", "\bINT-SUNAT-")
foreach ($entry in $contents.GetEnumerator()) {
    foreach ($term in $excludedTerms) {
        if ($entry.Value -match $term) {
            Add-ValidationError ("{0}: contiene rastro fuera del alcance limpio ('{1}')." -f $entry.Key, $term)
        }
    }
}

function Get-DocumentRows {
    param([string]$File, [int]$Section, [string]$IdPattern, [int]$Columns)

    foreach ($line in ((Get-DocumentSection $File $Section) -split '\r?\n')) {
        if ($line -cmatch "^\|\s*($IdPattern)\s*\|.*\|\s*$") {
            $id = $Matches[1]
            $cells = $line.Trim().Trim('|').Split('|').Trim()
            if ($cells.Count -ne $Columns -or ($cells -contains "")) {
                Add-ValidationError ("{0}: fila '{1}' requiere {2} columnas no vacias." -f $File, $id, $Columns)
                continue
            }
            [pscustomobject]@{ Id = $id; Cells = $cells }
        }
    }
}

function Get-RowIndex {
    param([string]$File, [int]$Section, [string]$IdPattern, [int]$Columns)

    $index = @{}
    foreach ($row in (Get-DocumentRows $File $Section $IdPattern $Columns)) {
        if ($index.ContainsKey($row.Id)) {
            Add-ValidationError ("{0}: fila '{1}' duplicada en seccion {2}." -f $File, $row.Id, $Section)
        }
        $index[$row.Id] = $row.Cells
    }
    return $index
}

function Test-SameLinks {
    param([string[]]$Left, [string[]]$Right, [string]$Message)

    if ((($Left | Sort-Object -Unique) -join ",") -cne (($Right | Sort-Object -Unique) -join ",")) {
        Add-ValidationError $Message
    }
}

function Test-Coverage {
    param([hashtable]$Index, [string]$IdPattern, [string]$Name)

    foreach ($id in $knownIds) {
        if ($id -cmatch "^(?:$IdPattern)$" -and -not $Index.ContainsKey($id)) {
            Add-ValidationError ("{0}: falta la fila de '{1}'." -f $Name, $id)
        }
    }
}

$coverage = Get-RowIndex "07-requisitos-no-funcionales.md" 3 'HU-\d+' 9
$stories = Get-RowIndex "02-historias-de-usuario.md" 1 'HU-\d+' 6
$cases = Get-RowIndex "08-casos-de-uso.md" 2 'CU-\d+' 6
$requirements = Get-RowIndex "20-matriz-de-trazabilidad.md" 2 'RF-\d+' 11
$storyTrace = Get-RowIndex "20-matriz-de-trazabilidad.md" 3 'HU-\d+' 5
$caseTrace = Get-RowIndex "20-matriz-de-trazabilidad.md" 5 'CU-\d+' 5

Test-Coverage $coverage 'HU-\d+' "Cobertura de calidad 07"
Test-Coverage $storyTrace 'HU-\d+' "Trazabilidad HU de 20"
Test-Coverage $requirements 'RF-\d+' "Trazabilidad RF de 20"
Test-Coverage $caseTrace 'CU-\d+' "Trazabilidad CU de 20"

$coveredQuality = [System.Collections.Generic.HashSet[string]]::new()
$coveragePatterns = @('ACT-\d+', 'RF-\d+', 'RNF-\d+', 'AC-\d+', 'RC-\d+', 'DA-\d+', 'CU-\d+')
foreach ($id in $coverage.Keys) {
    $row = $coverage[$id]
    for ($column = 0; $column -lt $coveragePatterns.Count; $column++) {
        $pattern = $coveragePatterns[$column]
        if ($row[$column + 1] -cnotmatch "^(?:$pattern)(?:,\s*(?:$pattern))*$") {
            Add-ValidationError ("07: '{0}' requiere enlaces de cobertura '{1}'." -f $id, $pattern)
        }
    }

    if (-not $stories.ContainsKey($id) -or -not $storyTrace.ContainsKey($id)) {
        Add-ValidationError ("'{0}' requiere historia en 02 y fila inversa en 20." -f $id)
        continue
    }
    $story = $stories[$id]
    $trace = $storyTrace[$id]
    Test-SameLinks ($row[1] -split ',\s*') ($story[1] -split ',\s*') "07: el actor de '$id' difiere de 02."
    Test-SameLinks ($trace[1] -split ',\s*') ($story[1] -split ',\s*') "20: el actor de '$id' difiere de 02."
    Test-SameLinks ($row[2] -split ',\s*') ($trace[3] -split ',\s*') "Los RF de '$id' difieren entre 07 y 20."

    # 02 puede citar REQ y un subconjunto de vínculos explícitos; 07 conserva los enlaces de calidad.
    $coverageLinks = @($row[2], $row[3], $row[7]) -split ',\s*'
    foreach ($link in [regex]::Matches($story[5], '\b(?:RF|RNF|CU)-\d+\b').Value) {
        if ($link -cnotin $coverageLinks) {
            Add-ValidationError ("02: '{0}' cita '{1}' fuera de la cobertura de 07." -f $id, $link)
        }
    }

    $caseRequirements = [System.Collections.Generic.HashSet[string]]::new()
    foreach ($caseId in ($row[7] -split ',\s*')) {
        if (-not $cases.ContainsKey($caseId)) {
            Add-ValidationError ("07: '{0}' cita un caso sin catalogo '{1}'." -f $id, $caseId)
            continue
        }
        foreach ($requirement in ($cases[$caseId][5] -split ',\s*')) {
            [void]$caseRequirements.Add($requirement)
        }
    }
    foreach ($requirement in ($row[2] -split ',\s*')) {
        if (-not $caseRequirements.Contains($requirement)) {
            Add-ValidationError ("07: los casos de '{0}' no cubren '{1}'." -f $id, $requirement)
        }
    }
    foreach ($requirement in ($row[3] -split ',\s*')) {
        [void]$coveredQuality.Add($requirement)
    }
}

foreach ($id in $requirements.Keys) {
    $row = $requirements[$id]
    $linkedStories = @($storyTrace.Keys | Where-Object { $id -in ($storyTrace[$_][3] -split ',\s*') })
    Test-SameLinks ($row[3] -split ',\s*') $linkedStories "20: relacion HU/RF no recíproca para '$id'."
    $linkedCases = @($cases.Keys | Where-Object { $id -in ($cases[$_][5] -split ',\s*') })
    Test-SameLinks ($row[4] -split ',\s*') $linkedCases "20: los CU de '$id' difieren del catalogo 08."
    $mainTest = $row[9]
    $expectedTest = "CP-" + $id.Substring(3)
    if ($mainTest -cne $expectedTest -or -not $knownIds.Contains($mainTest)) {
        Add-ValidationError ("20: '{0}' requiere el caso principal definido '{1}'." -f $id, $expectedTest)
    }
}

foreach ($id in $cases.Keys) {
    if ($caseTrace.ContainsKey($id)) {
        Test-SameLinks ($cases[$id][5] -split ',\s*') ($caseTrace[$id][2] -split ',\s*') "20: los RF de '$id' difieren del catalogo 08."
    }
}

$qualityTrace = Get-RowIndex "20-matriz-de-trazabilidad.md" 4 'RNF-\d+' 7
Test-Coverage $qualityTrace 'RNF-\d+' "Trazabilidad RNF de 20"
$functionalTrace = Get-RowIndex "20-matriz-de-trazabilidad.md" 4 'REQ-RC-\d+' 4
$nonFunctionalTrace = Get-RowIndex "20-matriz-de-trazabilidad.md" 4 'REQ-NF-\d+' 3
Test-Coverage $functionalTrace 'REQ-RC-\d+' "Trazabilidad REQ-RC de 20"
Test-Coverage $nonFunctionalTrace 'REQ-NF-\d+' "Trazabilidad REQ-NF de 20"

$crossCutting = Get-RowIndex "07-requisitos-no-funcionales.md" 2 'RNF-\d+' 3
foreach ($id in $crossCutting.Keys) {
    $test = $crossCutting[$id][1]
    $qualityRow = $qualityTrace[$id]
    $documentedTest = $qualityRow -and $test -cin ($qualityRow[6] -split ',\s*')
    if ($test -cnotmatch '^CP-NF-\d+$' -or -not $knownIds.Contains($test) -or -not $documentedTest) {
        Add-ValidationError ("07: '{0}' requiere prueba transversal definida y trazada en 20." -f $id)
        continue
    }
    [void]$coveredQuality.Add($id)
}
foreach ($id in $knownIds) {
    if ($id -cmatch '^RNF-\d+$' -and -not $coveredQuality.Contains($id)) {
        Add-ValidationError ("07: requisito '{0}' sin cobertura." -f $id)
    }
}

if ($errors.Count -gt 0) {
    Write-Error ("Validacion documental fallida:`n - " + ($errors -join "`n - "))
    exit 1
}

Write-Output "Validacion documental exitosa: $($contents.Count) documentos (README, $($analysisFiles.Count) de analisis, $($architectureFiles.Count) de arquitectura y $($c4Files.Count) vistas C4); $($requirements.Count) RF, $($stories.Count) HU y $($cases.Count) CU reconciliados."
exit 0
