param(
    [string]$Manifest = 'output/private-informes/manifest.json',
    [string]$ApiBase = 'http://127.0.0.1:5087',
    [string]$CorreoAdmin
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
if ($registros.Count -eq 0) { throw 'El manifiesto está vacío.' }
if (-not $CorreoAdmin) { $CorreoAdmin = Read-Host 'Correo de administrador de AssayLab' }
$claveSegura = Read-Host 'Clave del administrador (no se muestra)' -AsSecureString
$puntero = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($claveSegura)
try {
    $clave = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($puntero)
    $login = Invoke-RestMethod -Method Post -Uri "$ApiBase/api/v1/auth/login" -ContentType 'application/json' -Body (@{ email = $CorreoAdmin; clave = $clave } | ConvertTo-Json -Compress)
}
finally {
    $clave = $null
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($puntero)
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
    $lista = @(Invoke-RestMethod -Method Get -Uri "$ApiBase/api/v1/informes-historicos" -Headers $cabeceras)
    Write-Host "Importación terminada. Nuevos: $creados. Ya existentes: $existentes. Informes visibles: $($lista.Count)."
}
finally {
    $cabeceras.Authorization = $null
    $login = $null
}
