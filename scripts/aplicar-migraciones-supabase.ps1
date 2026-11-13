param(
    [Parameter(Mandatory)][ValidatePattern('^[a-z0-9]{20}$')][string]$SupabaseProjectRef,
    [string]$SupabasePoolerHost = 'aws-0-us-east-1.pooler.supabase.com',
    [switch]$SoloFinalizar
)

$ErrorActionPreference = 'Stop'

function Read-SecretText {
    param([Parameter(Mandatory)][string]$Prompt)
    $secureValue = Read-Host $Prompt -AsSecureString
    try { return [System.Net.NetworkCredential]::new([string]::Empty, $secureValue).Password }
    finally { $secureValue.Dispose() }
}

function New-ConnectionBuilder([string]$user, [string]$password) {
    $builder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $builder['Host'] = $SupabasePoolerHost
    $builder['Port'] = 5432
    $builder['Database'] = 'postgres'
    $builder['Username'] = $user
    $builder['Password'] = $password
    $builder['SSL Mode'] = 'Require'
    $builder['Trust Server Certificate'] = $true
    $builder['Include Error Detail'] = $false
    return $builder
}

function Get-AppConnection {
    $lineas = dotnet user-secrets list --project src/AssayLab.Api/AssayLab.Api.csproj 2>$null
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron leer los User Secrets del proyecto AssayLab.Api.' }
    $linea = $lineas | Where-Object { $_ -match '^ConnectionStrings:AssayLab\s*=' } | Select-Object -First 1
    if (-not $linea) { throw 'Falta ConnectionStrings:AssayLab en User Secrets de AssayLab.Api.' }
    return ($linea -split '\s=\s', 2)[1]
}

$adminPassword = $null
$migratorPassword = $null
try {
    $adminConnection = $null
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        $adminPassword = Read-SecretText "Clave actual de la base de datos Supabase (intento $attempt de 3)"
        $candidateConnection = New-ConnectionBuilder "postgres.$SupabaseProjectRef" $adminPassword
        $env:ConnectionStrings__AssayLab = $candidateConnection.ConnectionString
        dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-verificar
        if ($LASTEXITCODE -eq 0) {
            $adminConnection = $candidateConnection
            break
        }
        Write-Warning 'Supabase rechazó la clave. Usa la contraseña PostgreSQL del proyecto, no la contraseña del usuario de la aplicación.'
    }
    if ($null -eq $adminConnection) { throw 'Supabase rechazó la clave en los tres intentos.' }

    if ($SoloFinalizar) {
        $env:ConnectionStrings__AssayLab = $adminConnection.ConnectionString
        dotnet run --project src/AssayLab.DatabaseMigrator -- permisos-finalizar
        if ($LASTEXITCODE -ne 0) { throw 'No se pudieron actualizar los permisos finales.' }
        $env:ConnectionStrings__AssayLab = Get-AppConnection
        dotnet run --project src/AssayLab.DatabaseMigrator -- roles-sin-migrar
        if ($LASTEXITCODE -ne 0) { throw 'No se pudieron sincronizar los roles de identidad.' }
        Write-Host 'Permisos y roles de Supabase finalizados. La migración no se repitió.' -ForegroundColor Green
        return
    }

    $migratorConnection = $null
    $migratorOwnershipConnection = $null
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        $migratorPassword = Read-SecretText "Clave actual de assaylab_migrator (intento $attempt de 3)"
        $candidateOwnership = New-ConnectionBuilder "assaylab_migrator.$SupabaseProjectRef" $migratorPassword
        $env:ConnectionStrings__AssayLab = $candidateOwnership.ConnectionString
        dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-esperar
        if ($LASTEXITCODE -eq 0) {
            $migratorOwnershipConnection = $candidateOwnership
            $migratorConnection = New-ConnectionBuilder "assaylab_migrator.$SupabaseProjectRef" $migratorPassword
            $migratorConnection['Options'] = '-c role=assaylab_owner'
            break
        }
        $migratorPassword = $null
        if ($attempt -eq 3) { throw 'No fue posible autenticar assaylab_migrator después de tres intentos.' }
        Write-Warning 'No se pudo autenticar assaylab_migrator. Comprueba la clave actual; no se han aplicado migraciones nuevas.'
    }

    $env:ConnectionStrings__AssayLab = $migratorOwnershipConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- propiedad-normalizar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo normalizar la propiedad de objetos del migrador.' }

    $env:ConnectionStrings__AssayLab = $migratorConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- migraciones-sin-roles
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron aplicar las migraciones.' }

    $env:ConnectionStrings__AssayLab = $migratorOwnershipConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- propiedad-normalizar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo normalizar la propiedad posterior de objetos.' }

    $env:ConnectionStrings__AssayLab = $adminConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- permisos-finalizar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron actualizar los permisos finales.' }
    $env:ConnectionStrings__AssayLab = Get-AppConnection
    dotnet run --project src/AssayLab.DatabaseMigrator -- roles-sin-migrar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron sincronizar los roles de identidad.' }
    Write-Host 'Migraciones de Supabase aplicadas correctamente. Ninguna clave fue almacenada ni mostrada.' -ForegroundColor Green
}
finally {
    Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
    $adminPassword = $null
    $migratorPassword = $null
}
