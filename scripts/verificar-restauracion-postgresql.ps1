param(
    [Parameter(Mandatory = $true)]
    [string]$DumpPath
)

$ErrorActionPreference = "Stop"
$resolvedDump = (Resolve-Path -LiteralPath $DumpPath).Path
$temporaryDirectory = [System.IO.Path]::GetTempPath()
if (-not $resolvedDump.StartsWith($temporaryDirectory, [System.StringComparison]::OrdinalIgnoreCase) -and
    -not $resolvedDump.StartsWith([System.IO.Path]::GetFullPath((Get-Location)), [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "El respaldo debe estar dentro del workspace o del directorio temporal."
}

$container = "assaylab-restore-{0}" -f ([Guid]::NewGuid().ToString("N"))
$password = [Guid]::NewGuid().ToString("N")
try {
    docker run --detach --name $container -e "POSTGRES_PASSWORD=$password" postgres:17.9-alpine | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "No se pudo iniciar PostgreSQL temporal." }

    $ready = $false
    foreach ($attempt in 1..30) {
        docker exec $container pg_isready -U postgres | Out-Null
        if ($LASTEXITCODE -eq 0) { $ready = $true; break }
        Start-Sleep -Seconds 1
    }
    if (-not $ready) { throw "PostgreSQL temporal no quedo disponible." }

    docker cp $resolvedDump "${container}:/tmp/assaylab.dump" | Out-Null
    docker exec -e "PGPASSWORD=$password" $container pg_restore -U postgres -d postgres --clean --if-exists --no-owner /tmp/assaylab.dump
    if ($LASTEXITCODE -ne 0) { throw "La restauracion fallo." }

    $history = docker exec -e "PGPASSWORD=$password" $container psql -U postgres -d postgres -Atc 'SELECT COUNT(*) FROM assaylab."__EFMigrationsHistory";'
    if ($LASTEXITCODE -ne 0 -or [int]$history -lt 1) { throw "La restauracion no contiene historial de migraciones valido." }
    Write-Host "Restauracion verificada en PostgreSQL 17. Migraciones encontradas: $history"
}
finally {
    docker rm --force $container 2>$null | Out-Null
    $password = $null
}
