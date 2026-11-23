param(
    [string]$Manifest = 'output/private-informes/manifest.json',
    [string]$ApiBase = 'http://127.0.0.1:5587',
    [string]$CorreoAdmin,
    [ValidateRange(1, 3)][int]$MaxIntentosLogin = 3,
    [bool]$ReconstruirProcesos = $true
)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$rutaManifest = if ([IO.Path]::IsPathRooted($Manifest)) { $Manifest } else { Join-Path $raiz $Manifest }
if (-not (Test-Path -LiteralPath $rutaManifest -PathType Leaf)) {
    throw 'No se encontró el manifiesto privado. Prepara y revisa los metadatos antes de importar.'
}
$uriBase = [uri]$ApiBase
if ($uriBase.Scheme -ne 'https' -and -not ($uriBase.Scheme -eq 'http' -and $uriBase.Host -in @('127.0.0.1', 'localhost'))) {
    throw 'La API debe usar HTTPS o ejecutarse localmente.'
}
$registros = @(Get-Content -LiteralPath $rutaManifest -Raw -Encoding utf8 | ConvertFrom-Json)
$reservadosParaIngresoManual = @('4491-00-FQ1M1-S01', '4706-00-FQ1M1')
$registros = @($registros | Where-Object { [string]$_.numero -notin $reservadosParaIngresoManual })
if ($registros.Count -eq 0) { throw 'El manifiesto está vacío.' }
if (-not $CorreoAdmin) { $CorreoAdmin = Read-Host 'Correo de administrador de AssayLab' }

try {
    Invoke-WebRequest -Method Get -Uri "$ApiBase/health/ready" -TimeoutSec 15 | Out-Null
}
catch {
    throw 'La API todavía no está lista. Verifica las migraciones y /health/ready antes de importar.'
}

$login = $null
for ($intento = 1; $intento -le $MaxIntentosLogin; $intento++) {
    $claveSegura = Read-Host "Clave del administrador (intento $intento de $MaxIntentosLogin; no se muestra)" -AsSecureString
    $puntero = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($claveSegura)
    try {
        $clave = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($puntero)
        $login = Invoke-RestMethod -Method Post -Uri "$ApiBase/api/v1/auth/login" -ContentType 'application/json' `
            -Body (@{ email = $CorreoAdmin; clave = $clave } | ConvertTo-Json -Compress) -TimeoutSec 15
        break
    }
    catch {
        $codigo = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
        if ($codigo -ne 401) {
            throw "No se pudo iniciar sesión (HTTP $codigo). No se importó ningún informe."
        }
        if ($intento -eq $MaxIntentosLogin) {
            throw "Credenciales rechazadas en $MaxIntentosLogin intentos. No se importó ningún informe; evita nuevos intentos seguidos si la cuenta está bloqueada."
        }
        $restantes = $MaxIntentosLogin - $intento
        $unidad = if ($restantes -eq 1) { 'intento' } else { 'intentos' }
        Write-Warning "Credenciales no válidas. Quedan $restantes $unidad; todavía no se importó ningún informe."
    }
    finally {
        $clave = $null
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($puntero)
        $claveSegura.Dispose()
    }
}
if (-not $login.accessToken) { throw 'La API no entregó una sesión válida. No se importó ningún informe.' }
if ($login.usuario.roles -notcontains 'ADMIN' -or $login.usuario.permisos -notcontains 'DOCUMENTOS_REFERENCIA_GESTIONAR') {
    throw 'La cuenta autenticada no tiene permisos para importar informes históricos.'
}
$cabeceras = @{ Authorization = "Bearer $($login.accessToken)" }
$creados = 0
$existentes = 0
try {
    foreach ($registro in $registros) {
        $rutaPdf = [string]$registro.archivo
        if (-not [IO.Path]::IsPathRooted($rutaPdf)) { $rutaPdf = Join-Path (Split-Path -Parent $rutaManifest) $rutaPdf }
        if (-not (Test-Path -LiteralPath $rutaPdf -PathType Leaf)) { throw 'Falta uno de los PDF del manifiesto.' }
        $cliente = Invoke-RestMethod -Method Post -Uri "$ApiBase/api/v1/clientes-historicos" -Headers $cabeceras `
            -ContentType 'application/json' -Body (@{
                razonSocial = [string]$registro.cliente
                correoCuentaPortal = if ($registro.portalEmail) { [string]$registro.portalEmail } else { $null }
            } | ConvertTo-Json -Compress)
        $formulario = @{
            clienteId = [string]$cliente.id
            numeroOriginal = [string]$registro.numero
            fechaEmisionOriginal = [string]$registro.fecha
            muestra = [string]$registro.muestra
            archivo = Get-Item -LiteralPath $rutaPdf
        }
        if ($registro.datosTranscritosJson) {
            $formulario.datosTranscritosJson = [string]$registro.datosTranscritosJson
        }
        try {
            Invoke-RestMethod -Method Post -Uri "$ApiBase/api/v1/informes-historicos" -Headers $cabeceras -Form $formulario | Out-Null
            $creados++
        }
        catch {
            if ($_.Exception.Response.StatusCode -eq [Net.HttpStatusCode]::Conflict) { $existentes++ }
            else { throw 'Falló la importación de un PDF. Revisa el servicio y el manifiesto privado.' }
        }
    }
    try {
        $lista = @(Invoke-RestMethod -Method Get -Uri "$ApiBase/api/v1/informes-historicos" -Headers $cabeceras -TimeoutSec 30)
        Write-Host "Importación terminada. Nuevos: $creados. Ya existentes: $existentes. Informes visibles: $($lista.Count)."
        if ($ReconstruirProcesos) {
            $reconstruccion = Invoke-RestMethod -Method Post `
                -Uri "$ApiBase/api/v1/informes-historicos/reconstruir-procesos" `
                -Headers $cabeceras -ContentType 'application/json' -Body '{}' -TimeoutSec 180
            $nuevosProcesos = @($reconstruccion.reconstruidos | Where-Object { -not $_.yaExistia }).Count
            $procesosExistentes = @($reconstruccion.reconstruidos | Where-Object { $_.yaExistia }).Count
            $erroresProceso = @($reconstruccion.errores)
            Write-Host "Procesos históricos: nuevos $nuevosProcesos; ya existentes $procesosExistentes; errores $($erroresProceso.Count)."
            foreach ($errorProceso in $erroresProceso) {
                Write-Warning "No se reconstruyó $($errorProceso.informeHistoricoId): $($errorProceso.error)"
            }
        }
    }
    catch {
        Write-Warning "La carga terminó (nuevos: $creados; ya existentes: $existentes), pero falló la consulta final. Los registros no se deshacen; verifica la API antes de repetir."
    }
}
finally {
    $cabeceras.Authorization = $null
    $login = $null
}
