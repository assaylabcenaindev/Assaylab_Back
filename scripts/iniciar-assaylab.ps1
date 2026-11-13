$ErrorActionPreference = 'Stop'

$repo = Split-Path -Parent $PSScriptRoot
$proyecto = Join-Path $repo 'src\AssayLab.Api\AssayLab.Api.csproj'

Set-Location -LiteralPath $repo

try {
    $respuesta = Invoke-WebRequest -UseBasicParsing -Uri 'http://127.0.0.1:5587/health/ready' -TimeoutSec 3
    if ($respuesta.StatusCode -eq 200) {
        Write-Host 'AssayLab ya está conectado a Supabase en http://127.0.0.1:5587' -ForegroundColor Green
        return
    }
}
catch {
    # La API todavía no está disponible; se inicia a continuación.
}

Write-Host 'INICIANDO ASSAYLAB CON LA CREDENCIAL SEGURA DE SUPABASE GUARDADA' -ForegroundColor Cyan
Write-Host 'No se solicitarán ni se mostrarán claves.'
$conexionHeredada = [Environment]::GetEnvironmentVariable('ConnectionStrings__AssayLab', 'Process')
$env:ConnectionStrings__AssayLab = $null
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5587'
try {
    dotnet run --project $proyecto -c Release --no-build --no-launch-profile
    if ($LASTEXITCODE -ne 0) { throw 'La API de AssayLab terminó con un error.' }
}
finally {
    if ($null -ne $conexionHeredada) {
        $env:ConnectionStrings__AssayLab = $conexionHeredada
    }
    else {
        Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
    }
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:ASPNETCORE_URLS -ErrorAction SilentlyContinue
}
