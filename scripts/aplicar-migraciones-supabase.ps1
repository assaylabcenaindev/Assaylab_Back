param(
    [Parameter(Mandatory)][ValidatePattern('^[a-z0-9]{20}$')][string]$SupabaseProjectRef,
    [string]$SupabasePoolerHost = 'aws-0-us-east-1.pooler.supabase.com'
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

    $migratorPassword = Read-SecretText 'Clave actual de assaylab_migrator'
    $migratorConnection = New-ConnectionBuilder "assaylab_migrator.$SupabaseProjectRef" $migratorPassword
    $migratorOwnershipConnection = New-ConnectionBuilder "assaylab_migrator.$SupabaseProjectRef" $migratorPassword
    $migratorConnection['Options'] = '-c role=assaylab_owner'

    $env:ConnectionStrings__AssayLab = $migratorOwnershipConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-esperar
    if ($LASTEXITCODE -ne 0) { throw 'No está disponible el rol assaylab_migrator.' }
    dotnet run --project src/AssayLab.DatabaseMigrator -- propiedad-normalizar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo normalizar la propiedad de objetos del migrador.' }

    $env:ConnectionStrings__AssayLab = $migratorConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron aplicar las migraciones.' }

    $env:ConnectionStrings__AssayLab = $migratorOwnershipConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- propiedad-normalizar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo normalizar la propiedad posterior de objetos.' }

    $env:ConnectionStrings__AssayLab = $adminConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator -- permisos-finalizar
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron actualizar los permisos finales.' }
    Write-Host 'Migraciones de Supabase aplicadas correctamente. Ninguna clave fue almacenada ni mostrada.' -ForegroundColor Green
}
finally {
    Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
    $adminPassword = $null
    $migratorPassword = $null
}
