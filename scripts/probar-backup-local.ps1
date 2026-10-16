$ErrorActionPreference = "Stop"
$container = "assaylab-backup-test-{0}" -f ([Guid]::NewGuid().ToString("N"))
$password = [Guid]::NewGuid().ToString("N")
$backupDirectory = [System.IO.Path]::GetFullPath((Join-Path (Get-Location) "output/backups-test"))
$workspace = [System.IO.Path]::GetFullPath((Get-Location))
if (-not $backupDirectory.StartsWith($workspace, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "El directorio de prueba debe permanecer dentro del workspace."
}

try {
    docker run --detach --name $container -e "POSTGRES_PASSWORD=$password" -p 127.0.0.1::5432 postgres:17.9-alpine | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "No se pudo iniciar PostgreSQL temporal." }
    $ready = $false
    foreach ($attempt in 1..30) {
        docker exec $container pg_isready -U postgres | Out-Null
        if ($LASTEXITCODE -eq 0) { $ready = $true; break }
        Start-Sleep -Seconds 1
    }
    if (-not $ready) { throw "PostgreSQL temporal no quedo disponible." }

    $portLine = docker port $container 5432/tcp
    $port = ($portLine -split ":")[-1]
    $env:ConnectionStrings__AssayLab = "Host=127.0.0.1;Port=$port;Database=postgres;Username=postgres;Password=$password;Include Error Detail=false"
    dotnet run --project src/AssayLab.DatabaseMigrator --no-build
    if ($LASTEXITCODE -ne 0) { throw "El migrador fallo." }

    $env:ASSAYLAB_PG_URL = "postgresql://postgres:$password@host.docker.internal:$port/postgres"
    & "$PSScriptRoot/respaldar-postgresql.ps1" -OutputDirectory "output/backups-test"
    $dump = (Get-ChildItem -LiteralPath $backupDirectory -Filter "*.dump" | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName
    & "$PSScriptRoot/verificar-restauracion-postgresql.ps1" -DumpPath $dump
}
finally {
    Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
    Remove-Item Env:ASSAYLAB_PG_URL -ErrorAction SilentlyContinue
    docker rm --force $container 2>$null | Out-Null
    if (Test-Path -LiteralPath $backupDirectory) {
        Remove-Item -LiteralPath $backupDirectory -Recurse -Force
    }
    $password = $null
}
