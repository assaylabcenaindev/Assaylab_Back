param(
    [ValidateSet('GuardarToken', 'Exportar', 'InspeccionarPanel', 'ConfigurarFiltros', 'InspeccionarAsignaciones', 'NormalizarAsignaciones')]
    [string]$Accion = 'GuardarToken'
)

$ErrorActionPreference = 'Stop'
$sitio = 'https://udla-team-q2p0la5a.atlassian.net'
$carpeta = Join-Path $env:LOCALAPPDATA 'AssayLab'
$archivoToken = Join-Path $carpeta 'jira-token.dpapi'
function Convert-JiraDate($valor) {
    if ($null -eq $valor -or [string]$valor -eq '') { return '' }
    if ($valor -is [datetimeoffset]) { return $valor.ToUniversalTime().ToString('o') }
    if ($valor -is [datetime]) { return $valor.ToUniversalTime().ToString('o') }
    return [string]$valor
}

if ($Accion -eq 'GuardarToken') {
    New-Item -ItemType Directory -Path $carpeta -Force | Out-Null
    Write-Host 'Introduce un token NUEVO de Atlassian. La entrada no se mostrara.'
    $seguro = Read-Host 'Token nuevo' -AsSecureString
    if ($seguro.Length -eq 0) { throw 'El token esta vacio.' }
    $seguro | ConvertFrom-SecureString | Set-Content -LiteralPath $archivoToken -Encoding UTF8
    Write-Host 'Token nuevo guardado cifrado para este usuario de Windows. No se copio al proyecto ni al chat.'
    exit 0
}

if (-not (Test-Path -LiteralPath $archivoToken)) {
    throw 'Falta el token nuevo. Ejecuta primero -Accion GuardarToken.'
}
$correo = [Environment]::GetEnvironmentVariable('JIRA_EMAIL')
if (-not $correo) { $correo = Read-Host 'Correo de tu cuenta Atlassian' }
if (-not $correo) { throw 'Falta el correo de la cuenta Atlassian.' }

$seguro = (Get-Content -Raw -LiteralPath $archivoToken).Trim() | ConvertTo-SecureString
$puntero = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($seguro)
try {
    $token = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($puntero)
    $basic = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("${correo}:${token}"))
    $cabeceras = @{ Authorization = "Basic $basic"; Accept = 'application/json' }
    if ($Accion -eq 'InspeccionarPanel') {
        $filtros = Invoke-RestMethod -Uri "$sitio/rest/api/3/filter/my?includeFavourites=true" -Headers $cabeceras -TimeoutSec 30
        $tableros = Invoke-RestMethod -Uri "$sitio/rest/api/3/dashboard?filter=my&maxResults=100" -Headers $cabeceras -TimeoutSec 30
        $gadgets = Invoke-RestMethod -Uri "$sitio/rest/api/3/dashboard/gadgets" -Headers $cabeceras -TimeoutSec 30
        Write-Host 'Filtros AssayLab existentes:'
        @($filtros) | Where-Object { $_.name -like '*AssayLab*' } | Select-Object id,name,jql | Format-Table -AutoSize | Out-String -Width 180 | Write-Host
        Write-Host 'Tableros AssayLab existentes:'
        @($tableros.dashboards) | Where-Object { $_.name -like '*AssayLab*' } | Select-Object id,name,view | Format-Table -AutoSize | Out-String -Width 180 | Write-Host
        Write-Host 'Gadgets relevantes disponibles:'
        @($gadgets.gadgets) | Where-Object { $_.title -match 'Filter Results|Pie Chart|Resultados|Gráfico circular' } | Select-Object title,moduleKey,uri | Format-Table -AutoSize | Out-String -Width 220 | Write-Host
        return
    }
    if ($Accion -eq 'ConfigurarFiltros') {
        $actuales = Invoke-RestMethod -Uri "$sitio/rest/api/3/filter/my?includeFavourites=true" -Headers $cabeceras -TimeoutSec 30
        $definiciones = @(
            @{ nombre = 'AssayLab - Todas las incidencias'; jql = 'project = GS ORDER BY key ASC'; descripcion = 'Inventario completo de AssayLab sin filtros de sprint, fecha ni estado.' },
            @{ nombre = 'AssayLab - Finalizadas'; jql = 'project = GS AND statusCategory = Done ORDER BY key ASC'; descripcion = 'Incidencias finalizadas del proyecto completo.' },
            @{ nombre = 'AssayLab - En curso'; jql = 'project = GS AND statusCategory = "In Progress" ORDER BY key ASC'; descripcion = 'Trabajo en curso del proyecto completo.' },
            @{ nombre = 'AssayLab - Pendientes'; jql = 'project = GS AND statusCategory = "To Do" ORDER BY key ASC'; descripcion = 'Trabajo pendiente del proyecto completo.' }
        )
        foreach ($definicion in $definiciones) {
            $existente = $actuales | Where-Object { $_.name -eq $definicion.nombre } | Select-Object -First 1
            if ($existente) {
                if ($existente.jql -ne $definicion.jql) { throw "El filtro '$($definicion.nombre)' ya existe con otra consulta. Revisalo manualmente antes de modificarlo." }
                Write-Host "Ya existe: $($definicion.nombre) [$($existente.id)]"
                continue
            }
            $cuerpoFiltro = @{ name = $definicion.nombre; jql = $definicion.jql; description = $definicion.descripcion; favourite = $true; sharePermissions = @() } | ConvertTo-Json -Depth 5
            $creado = Invoke-RestMethod -Uri "$sitio/rest/api/3/filter" -Method Post -Headers $cabeceras -ContentType 'application/json' -Body $cuerpoFiltro -TimeoutSec 30
            Write-Host "Creado: $($creado.name) [$($creado.id)]"
        }
        return
    }
    if ($Accion -in @('InspeccionarAsignaciones', 'NormalizarAsignaciones')) {
        $sinResponsable = @('GS-53','GS-54','GS-55','GS-56','GS-57','GS-58','GS-59','GS-60','GS-61','GS-62','GS-63','GS-64','GS-72','GS-73','GS-75','GS-76')
        # GS-72 se resolvio el 15/10/2026, dentro del Sprint 2. Jira no admite agregar incidencias a Sprint 1 cerrado.
        $sinSprint = [ordered]@{ 'GS-32' = 133; 'GS-47' = 134; 'GS-74' = 134; 'GS-72' = 131 }
        $incidencias = @{}
        $siguiente = $null
        do {
            $cuerpoBusqueda = @{ jql = 'project = GS ORDER BY key ASC'; maxResults = 100; fields = @('summary','issuetype','status','assignee','parent','customfield_10020') }
            if ($siguiente) { $cuerpoBusqueda.nextPageToken = $siguiente }
            $pagina = Invoke-RestMethod -Uri "$sitio/rest/api/3/search/jql" -Method Post -Headers $cabeceras -ContentType 'application/json' -Body ($cuerpoBusqueda | ConvertTo-Json -Depth 5) -TimeoutSec 30
            foreach ($incidencia in $pagina.issues) { $incidencias[[string]$incidencia.key] = $incidencia }
            $siguiente = $pagina.nextPageToken
        } while ($siguiente)
        if ($incidencias.Count -lt 76) { throw "Jira devolvio solo $($incidencias.Count) incidencias; no se cambiara ninguna." }
        Write-Host 'Plan de responsables (solo incidencias que sigan sin asignar):'
        foreach ($clave in $sinResponsable) {
            $incidencia = $incidencias[$clave]
            $padreClave = [string]$incidencia.fields.parent.key
            if (-not $padreClave -or -not $incidencias[$padreClave].fields.assignee.accountId) { throw "Falta responsable en el padre de $clave." }
            $nombre = [string]$incidencias[$padreClave].fields.assignee.displayName
            if ($nombre -notmatch 'Cristian Justin|Jhoel Su') { throw "Responsable inesperado en el padre de $clave." }
            $actual = [string]$incidencia.fields.assignee.displayName
            Write-Host "$clave : padre $padreClave : $nombre : actual [$actual]"
        }
        Write-Host 'Plan de sprints (solo incidencias que sigan sin sprint):'
        foreach ($clave in $sinSprint.Keys) {
            $actual = @($incidencias[$clave].fields.customfield_10020 | Where-Object { $_.id } | ForEach-Object { $_.name }) -join ', '
            $destino = $sinSprint[$clave]
            Write-Host "$clave : actual [$actual] : Sprint $($destino - 129) ($destino)"
        }
        if ($Accion -eq 'InspeccionarAsignaciones') { return }
        foreach ($clave in $sinResponsable) {
            $incidencia = $incidencias[$clave]
            if ($incidencia.fields.assignee.accountId) { continue }
            $padreClave = [string]$incidencia.fields.parent.key
            $cuenta = [string]$incidencias[$padreClave].fields.assignee.accountId
            $cuerpo = @{ accountId = $cuenta } | ConvertTo-Json
            Invoke-RestMethod -Uri "$sitio/rest/api/3/issue/$($clave)/assignee" -Method Put -Headers $cabeceras -ContentType 'application/json' -Body $cuerpo -TimeoutSec 30 | Out-Null
            Write-Host "Responsable asignado: $clave"
        }
        foreach ($clave in $sinSprint.Keys) {
            if (@($incidencias[$clave].fields.customfield_10020 | Where-Object { $_.id }).Count -gt 0) { continue }
            $destino = $sinSprint[$clave]
            $cuerpo = @{ issues = @($clave) } | ConvertTo-Json
            try {
                Invoke-RestMethod -Uri "$sitio/rest/agile/1.0/sprint/$destino/issue" -Method Post -Headers $cabeceras -ContentType 'application/json' -Body $cuerpo -TimeoutSec 30 | Out-Null
                Write-Host "Sprint asignado: $clave -> Sprint $($destino - 129)"
            } catch {
                $detalleError = [string]$_.ErrorDetails.Message
                Write-Warning "Jira rechazo la asignacion de $clave al Sprint $($destino - 129): $($_.Exception.Message) $detalleError"
            }
        }
        return
    }
    $endpoint = "$sitio/rest/api/3/search/jql"
    $campos = @('summary', 'description', 'status', 'issuetype', 'customfield_10020',
        'reporter', 'assignee', 'created', 'updated', 'duedate', 'resolutiondate',
        'resolution', 'priority', 'parent', 'labels', 'components', 'fixVersions',
        'timeoriginalestimate', 'timespent')
    $camposDisponibles = Invoke-RestMethod -Uri "$sitio/rest/api/3/field" -Headers $cabeceras -TimeoutSec 30
    $campoInicio = $camposDisponibles | Where-Object { $_.name -in @('Start date', 'Fecha de inicio') } | Select-Object -First 1
    if ($campoInicio -and $campoInicio.id -notin $campos) { $campos += [string]$campoInicio.id }
    $resultados = [System.Collections.Generic.List[object]]::new()
    $siguiente = $null
    $paginas = 0
    do {
        $cuerpo = @{ jql = 'project = GS ORDER BY key ASC'; maxResults = 100; fields = $campos }
        if ($siguiente) { $cuerpo.nextPageToken = $siguiente }
        $respuesta = Invoke-RestMethod -Uri $endpoint -Method Post -Headers $cabeceras -ContentType 'application/json' -Body ($cuerpo | ConvertTo-Json -Depth 8) -TimeoutSec 30
        foreach ($incidencia in $respuesta.issues) {
            $sprints = @($incidencia.fields.customfield_10020 | Where-Object { $null -ne $_ } | ForEach-Object {
                [pscustomobject]@{
                    id = [string]$_.id
                    name = [string]$_.name
                    state = [string]$_.state
                    startDate = Convert-JiraDate $_.startDate
                    endDate = Convert-JiraDate $_.endDate
                    completeDate = Convert-JiraDate $_.completeDate
                    goal = [string]$_.goal
                }
            })
            $camposIncidencia = $incidencia.fields
            $inicio = if ($campoInicio) { Convert-JiraDate $camposIncidencia.($campoInicio.id) } else { '' }
            $resultados.Add([pscustomobject]@{
                key = [string]$incidencia.key
                summary = [string]$camposIncidencia.summary
                description = $camposIncidencia.description
                status = [string]$camposIncidencia.status.name
                statusCategory = [string]$camposIncidencia.status.statusCategory.name
                type = [string]$camposIncidencia.issuetype.name
                sprints = $sprints
                reporter = [string]$camposIncidencia.reporter.displayName
                assignee = [string]$camposIncidencia.assignee.displayName
                created = Convert-JiraDate $camposIncidencia.created
                updated = Convert-JiraDate $camposIncidencia.updated
                startDate = $inicio
                dueDate = Convert-JiraDate $camposIncidencia.duedate
                resolutionDate = Convert-JiraDate $camposIncidencia.resolutiondate
                resolution = [string]$camposIncidencia.resolution.name
                priority = [string]$camposIncidencia.priority.name
                parent = [string]$camposIncidencia.parent.key
                labels = @($camposIncidencia.labels | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_ })
                components = @($camposIncidencia.components | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_.name })
                fixVersions = @($camposIncidencia.fixVersions | Where-Object { $null -ne $_ } | ForEach-Object { [string]$_.name })
                originalEstimateSeconds = $camposIncidencia.timeoriginalestimate
                timeSpentSeconds = $camposIncidencia.timespent
            })
        }
        $siguiente = $respuesta.nextPageToken
        $paginas++
        if ($paginas -gt 30) { throw 'La paginacion de Jira excedio el limite de seguridad.' }
    } while ($siguiente)
    $idsSprint = @($resultados | ForEach-Object { $_.sprints } | Where-Object { $_.id } | Select-Object -ExpandProperty id -Unique)
    $detalleSprint = @{}
    foreach ($idSprint in $idsSprint) {
        try {
            $detalleSprint[$idSprint] = Invoke-RestMethod -Uri "$sitio/rest/agile/1.0/sprint/$idSprint" -Headers $cabeceras -TimeoutSec 20
        } catch {
            Write-Warning "No se pudo ampliar el calendario del sprint $idSprint; se conservaran las fechas que devolvio la busqueda."
        }
    }
    foreach ($incidencia in $resultados) {
        foreach ($sprint in $incidencia.sprints) {
            if ($detalleSprint.ContainsKey($sprint.id)) {
                $detalle = $detalleSprint[$sprint.id]
                foreach ($propiedad in @('state', 'startDate', 'endDate', 'completeDate', 'goal')) {
                    if ($detalle.$propiedad) {
                        $sprint.$propiedad = if ($propiedad -in @('startDate', 'endDate', 'completeDate')) {
                            Convert-JiraDate $detalle.$propiedad
                        } else { [string]$detalle.$propiedad }
                    }
                }
            }
        }
    }
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($puntero)
    Remove-Variable token, basic, cabeceras -ErrorAction SilentlyContinue
}

$unicos = @($resultados | Sort-Object key -Unique)
if ($unicos.Count -lt 71) { throw "Jira devolvio solo $($unicos.Count) incidencias; comprueba permisos y alcance antes de presentar cifras." }
$marcaTiempo = Get-Date
$fechaConsulta = $marcaTiempo.ToUniversalTime().ToString('o')
$fechaActualizacionJira = @($unicos | Where-Object { $_.updated } | Sort-Object updated -Descending | Select-Object -First 1 -ExpandProperty updated)[0]
$datos = [pscustomobject]@{
    schemaVersion = 2
    source = 'Jira Cloud API'
    site = $sitio
    project = 'GS'
    jql = 'project = GS ORDER BY key ASC'
    exportedAt = $fechaConsulta
    latestIssueUpdate = $fechaActualizacionJira
    issueCount = $unicos.Count
    issues = $unicos
}
$marcaArchivo = $marcaTiempo.ToString('yyyyMMdd-HHmmss')
$salida = Join-Path $carpeta ("gs-backlog-$marcaArchivo.json")
$datos | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath $salida -Encoding utf8
$salidaCsv = Join-Path $carpeta ("gs-backlog-$marcaArchivo.csv")
$unicos | ForEach-Object {
    [pscustomobject]@{
        Clave = $_.key; Resumen = $_.summary; Estado = $_.status; Tipo = $_.type
        Sprint = ($_.sprints.name -join ' | '); Informador = $_.reporter; Responsable = $_.assignee
        Creada = $_.created; Modificada = $_.updated; Inicio = $_.startDate; Vencimiento = $_.dueDate
        Resuelta = $_.resolutionDate; Resolucion = $_.resolution; Prioridad = $_.priority; Padre = $_.parent
    }
} | Export-Csv -LiteralPath $salidaCsv -NoTypeInformation -Encoding utf8
$raizRepositorio = Split-Path -Parent $PSScriptRoot
$rutaPanel = Join-Path $raizRepositorio 'docs/planificacion/dashboard_avance_jira_datos.json'
$exclusion = Join-Path $raizRepositorio '.git/info/exclude'
$patrones = @('docs/planificacion/dashboard_avance_jira_datos.json',
    'docs/planificacion/dashboard_avance_jira_offline.html')
foreach ($patron in $patrones) {
    if (-not (Select-String -LiteralPath $exclusion -SimpleMatch $patron -Quiet)) {
        Add-Content -LiteralPath $exclusion -Value $patron
    }
}
Copy-Item -LiteralPath $salida -Destination $rutaPanel -Force
$plantilla = Get-Content -Raw -LiteralPath (Join-Path $raizRepositorio 'docs/planificacion/dashboard_avance_jira.html')
$codigo = Get-Content -Raw -LiteralPath (Join-Path $raizRepositorio 'docs/planificacion/dashboard_avance_jira.js')
$jsonSeguro = (Get-Content -Raw -LiteralPath $salida).Replace('&', '\u0026').Replace('<', '\u003c').Replace('>', '\u003e')
$incrustado = '<script id="jira-data" type="application/json">' + $jsonSeguro + '</script>' + "`n" + '<script>' + $codigo + '</script>'
$marcador = '<script src="dashboard_avance_jira.js"></script>'
if (-not $plantilla.Contains($marcador)) { throw 'No se encontro el marcador JavaScript del panel para construir la copia offline.' }
$offline = Join-Path $raizRepositorio 'docs/planificacion/dashboard_avance_jira_offline.html'
$plantilla.Replace($marcador, $incrustado) | Set-Content -LiteralPath $offline -Encoding utf8
Write-Host "Incidencias exportadas: $($unicos.Count)"
Write-Host "Ultima modificacion en Jira: $fechaActualizacionJira"
Write-Host "Consulta Jira: $fechaConsulta"
Write-Host "Datos privados: $salida"
Write-Host "CSV privado: $salidaCsv"
Write-Host "Copia offline: $offline"
Write-Host 'Panel local actualizado. JSON y copia offline quedan excluidos de Git.'
