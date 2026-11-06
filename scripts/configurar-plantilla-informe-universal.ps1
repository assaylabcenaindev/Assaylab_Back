param(
    [string]$ApiBase = 'http://127.0.0.1:5087',
    [string]$CorreoAdmin,
    [ValidateRange(1, 3)][int]$MaxIntentosLogin = 3
)

$ErrorActionPreference = 'Stop'
$nombrePlantilla = 'Informe universal CENAIN 2026-10'
$uriBase = [uri]$ApiBase
if ($uriBase.Scheme -ne 'https' -and -not ($uriBase.Scheme -eq 'http' -and $uriBase.Host -in @('127.0.0.1', 'localhost'))) {
    throw 'La API debe usar HTTPS o ejecutarse localmente.'
}
if (-not $CorreoAdmin) { $CorreoAdmin = Read-Host 'Correo de administrador de AssayLab' }

try {
    Invoke-WebRequest -Method Get -Uri "$ApiBase/health/ready" -TimeoutSec 15 | Out-Null
}
catch {
    throw 'La API todavía no está lista. Verifica las migraciones y /health/ready antes de configurar la plantilla.'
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
        if ($codigo -ne 401) { throw "No se pudo iniciar sesión (HTTP $codigo). No se cambió ninguna plantilla." }
        if ($intento -eq $MaxIntentosLogin) {
            throw "Credenciales rechazadas en $MaxIntentosLogin intentos. No se cambió ninguna plantilla."
        }
        Write-Warning "Credenciales no válidas. Quedan $($MaxIntentosLogin - $intento) intentos."
    }
    finally {
        $clave = $null
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($puntero)
        $claveSegura.Dispose()
    }
}
if (-not $login.accessToken) { throw 'La API no entregó una sesión válida.' }
if ($login.usuario.permisos -notcontains 'PLANTILLAS_GESTIONAR') {
    throw 'La cuenta autenticada no puede administrar plantillas.'
}

$cabeceras = @{ Authorization = "Bearer $($login.accessToken)" }
try {
    $existentes = @(Invoke-RestMethod -Method Get -Uri "$ApiBase/api/v1/plantillas-documento" -Headers $cabeceras -TimeoutSec 20)
    $plantilla = $existentes | Where-Object { $_.nombre -eq $nombrePlantilla -and $_.tipo -eq 'InformeResultados' } | Select-Object -First 1
    if (-not $plantilla) {
        $configuracion = @{
            organizacion = 'Laboratorio CENAIN AssayLab Cía. Ltda.'
            titulo = 'INFORME DE RESULTADOS'
            subtitulo = 'Análisis físico-químico y microbiológico de alimentos, aguas y afines'
            colorPrimario = '#718700'
            piePagina = 'Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador'
            responsable = 'Dirección Técnica'
            cargoResponsable = 'Responsable autorizado del laboratorio'
            descripcionLaboratorio = 'Análisis Físico - Químico y Microbiológico de Alimentos, Aguas y Afines. Servicios Profesionales'
            notaAcreditacion = 'Los métodos cubiertos por acreditación se identifican según el alcance oficial vigente del laboratorio.'
            codigoFormato = 'Informe de resultados · formato controlado'
            contactoPie = 'Laboratorio CENAIN AssayLab Cía. Ltda. · Quito, Ecuador'
            acreditacionCabecera = 'Información de acreditación según alcance oficial vigente'
        } | ConvertTo-Json -Compress
        $plantilla = Invoke-RestMethod -Method Post -Uri "$ApiBase/api/v1/plantillas-documento" -Headers $cabeceras `
            -ContentType 'application/json' -Body (@{
                nombre = $nombrePlantilla
                configuracionJson = $configuracion
                tipo = 'InformeResultados'
            } | ConvertTo-Json -Compress) -TimeoutSec 30
    }
    if (-not $plantilla.activa) {
        $plantilla = Invoke-RestMethod -Method Post -Uri "$ApiBase/api/v1/plantillas-documento/$($plantilla.id)/activar" `
            -Headers $cabeceras -ContentType 'application/json' -Body '{}' -TimeoutSec 30
    }
    Write-Host "Plantilla de informe universal activa. Versión: $($plantilla.numeroVersion)." -ForegroundColor Green
}
finally {
    $cabeceras.Authorization = $null
    $login = $null
}
