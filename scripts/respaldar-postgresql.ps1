param(
    [string]$OutputDirectory = "output/backups"
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($env:ASSAYLAB_PG_URL)) {
    throw "Defina ASSAYLAB_PG_URL en la sesion actual. No escriba la URL con clave en el repositorio."
}

$resolvedOutput = [System.IO.Path]::GetFullPath((Join-Path (Get-Location) $OutputDirectory))
New-Item -ItemType Directory -Path $resolvedOutput -Force | Out-Null
$fileName = "assaylab-{0}.dump" -f (Get-Date -Format "yyyyMMdd-HHmmss")

docker run --rm `
    -e "ASSAYLAB_PG_URL=$($env:ASSAYLAB_PG_URL)" `
    -v "${resolvedOutput}:/respaldo" `
    postgres:17.9-alpine `
    sh -c "pg_dump --dbname=`"`$ASSAYLAB_PG_URL`" --format=custom --no-owner --no-privileges --file=`"/respaldo/$fileName`""
if ($LASTEXITCODE -ne 0) { throw "pg_dump fallo." }

$dump = Join-Path $resolvedOutput $fileName
if (-not (Test-Path -LiteralPath $dump) -or (Get-Item -LiteralPath $dump).Length -eq 0) {
    throw "El respaldo no fue creado correctamente."
}
Write-Host "Respaldo creado: $dump"
