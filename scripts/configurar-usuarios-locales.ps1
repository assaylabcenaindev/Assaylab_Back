param(
    [string]$Project = "src/AssayLab.Api",
    [string]$AdminEmail = "admin@assaylab.com",
    [string]$AdminName = "Administrador AssayLab",
    [string]$SupabaseProjectRef,
    [string]$SupabasePoolerHost = "aws-0-us-east-1.pooler.supabase.com"
)

$ErrorActionPreference = "Stop"

function Read-SecretText {
    param([Parameter(Mandatory)][string]$Prompt)

    $secureValue = Read-Host $Prompt -AsSecureString
    try {
        return [System.Net.NetworkCredential]::new([string]::Empty, $secureValue).Password
    }
    finally {
        $secureValue.Dispose()
    }
}

function Read-ValidatedSecretText {
    param(
        [Parameter(Mandatory)][string]$Prompt,
        [Parameter(Mandatory)][int]$MinimumLength,
        [switch]$RequireComplexity,
        [string]$DifferentFrom
    )
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        $candidate = Read-SecretText "$Prompt (intento $attempt de 3)"
        $valid = $candidate.Length -ge $MinimumLength -and
            (-not $DifferentFrom -or $candidate -ne $DifferentFrom)
        if ($RequireComplexity) {
            $valid = $valid -and $candidate -cmatch '[a-z]' -and $candidate -cmatch '[A-Z]' -and
                $candidate -match '[0-9]' -and $candidate -match '[^a-zA-Z0-9]'
        }
        if ($valid) { return $candidate }
        $candidate = $null
        if ($attempt -eq 3) { throw "$Prompt no cumple los requisitos después de tres intentos." }
        Write-Warning "$Prompt no cumple los requisitos. No se ha modificado la base de datos."
    }
}

Write-Warning "Este comando ya no crea usuarios locales ni restablece claves al iniciar la API."
if ($SupabaseProjectRef) {
    $adminConnection = $null
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        $supabasePassword = Read-SecretText "Clave NUEVA de la base de datos Supabase (intento $attempt de 3)"
        $adminBuilder = [System.Data.Common.DbConnectionStringBuilder]::new()
        $adminBuilder["Host"] = $SupabasePoolerHost
        $adminBuilder["Port"] = 5432
        $adminBuilder["Database"] = "postgres"
        $adminBuilder["Username"] = "postgres.$SupabaseProjectRef"
        $adminBuilder["Password"] = $supabasePassword
        $adminBuilder["SSL Mode"] = "Require"
        $adminBuilder["Trust Server Certificate"] = $true
        $adminBuilder["Include Error Detail"] = $false
        $candidateConnection = $adminBuilder.get_ConnectionString()
        $env:ConnectionStrings__AssayLab = $candidateConnection
        dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-verificar
        Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
        if ($LASTEXITCODE -eq 0) {
            $adminConnection = $candidateConnection
            break
        }
        Write-Warning "Supabase rechazo la clave. Copiela nuevamente desde el gestor sin espacios adicionales."
    }
    if ([string]::IsNullOrWhiteSpace($adminConnection)) {
        throw "No fue posible autenticar la conexion Supabase despues de tres intentos."
    }
}
else {
    $adminConnection = $null
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        $candidateConnection = Read-SecretText "Connection string Npgsql administrativa (intento $attempt de 3; formato Host=...; no URL)"
        $env:ConnectionStrings__AssayLab = $candidateConnection
        dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-verificar
        Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
        if ($LASTEXITCODE -eq 0) {
            $adminConnection = $candidateConnection
            break
        }
        $candidateConnection = $null
        if ($attempt -eq 3) { throw 'No fue posible autenticar la conexión administrativa después de tres intentos.' }
        Write-Warning 'La conexión fue rechazada. Comprueba host, usuario y clave antes del siguiente intento.'
    }
}
$jwt = Read-ValidatedSecretText "Clave JWT aleatoria" 32
$migratorPassword = Read-ValidatedSecretText "Clave nueva del rol assaylab_migrator" 16
$appPassword = Read-ValidatedSecretText "Clave nueva del rol assaylab_app" 16 -DifferentFrom $migratorPassword
$adminPassword = Read-ValidatedSecretText "Clave inicial segura del administrador" 12 -RequireComplexity
if ([string]::IsNullOrWhiteSpace($adminConnection) -or [string]::IsNullOrWhiteSpace($jwt) -or
    [string]::IsNullOrWhiteSpace($migratorPassword) -or [string]::IsNullOrWhiteSpace($appPassword) -or
    [string]::IsNullOrWhiteSpace($adminPassword)) {
    throw "La conexion y todas las claves son obligatorias."
}
if ($jwt.Length -lt 32) {
    throw "La clave JWT debe tener al menos 32 caracteres."
}
if ($migratorPassword.Length -lt 16 -or $appPassword.Length -lt 16) {
    throw "Las claves de los roles PostgreSQL deben tener al menos 16 caracteres."
}
if ($migratorPassword -eq $appPassword) {
    throw "Las claves del migrador y de la aplicacion deben ser diferentes."
}
if ($adminPassword.Length -lt 12 -or $adminPassword -cnotmatch '[a-z]' -or
    $adminPassword -cnotmatch '[A-Z]' -or $adminPassword -notmatch '[0-9]' -or
    $adminPassword -notmatch '[^a-zA-Z0-9]') {
    throw "La clave del administrador debe tener minimo 12 caracteres, minuscula, mayuscula, numero y simbolo."
}
if ($SupabaseProjectRef -and $SupabaseProjectRef -notmatch '^[a-z0-9]{20}$') {
    throw "SupabaseProjectRef debe contener exactamente 20 caracteres en minusculas o numeros."
}

try {
    $migratorConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
    $migratorConnection.set_ConnectionString($adminConnection)
    $migratorOwnershipConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
    $migratorOwnershipConnection.set_ConnectionString($adminConnection)
    $appConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
    $appConnection.set_ConnectionString($adminConnection)
    foreach ($builder in @($migratorConnection, $migratorOwnershipConnection, $appConnection)) {
        foreach ($key in @("User ID", "UserId", "UID", "Username", "Password", "Pwd", "Options")) {
            [void]$builder.Remove($key)
        }
    }
    $migratorUser = if ($SupabaseProjectRef) { "assaylab_migrator.$SupabaseProjectRef" } else { "assaylab_migrator" }
    $appUser = if ($SupabaseProjectRef) { "assaylab_app.$SupabaseProjectRef" } else { "assaylab_app" }
    $migratorConnection["Username"] = $migratorUser
    $migratorConnection["Password"] = $migratorPassword
    $migratorConnection["Options"] = "-c role=assaylab_owner"
    $migratorOwnershipConnection["Username"] = $migratorUser
    $migratorOwnershipConnection["Password"] = $migratorPassword
    $appConnection["Username"] = $appUser
    $appConnection["Password"] = $appPassword

    $env:ConnectionStrings__AssayLab = $adminConnection
    $env:ASSAYLAB_MIGRATOR_PASSWORD = $migratorPassword
    $env:ASSAYLAB_APP_PASSWORD = $appPassword
    dotnet run --project src/AssayLab.DatabaseMigrator -- roles-preparar
    if ($LASTEXITCODE -ne 0) { throw "La preparacion de roles fallo." }

    # El Session Pooler puede ignorar Options al crear la primera tabla de EF.
    # Como migrador se transfieren exclusivamente sus propios objetos al rol propietario.
    $env:ConnectionStrings__AssayLab = $migratorOwnershipConnection.get_ConnectionString()
    dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-esperar
    if ($LASTEXITCODE -ne 0) { throw "El Session Pooler no propago a tiempo la credencial del migrador." }
    dotnet run --project src/AssayLab.DatabaseMigrator -- propiedad-normalizar
    if ($LASTEXITCODE -ne 0) { throw "La normalizacion previa de propiedad fallo." }

    $env:ConnectionStrings__AssayLab = $migratorConnection.get_ConnectionString()
    dotnet run --project src/AssayLab.DatabaseMigrator
    if ($LASTEXITCODE -ne 0) { throw "El migrador fallo." }

    # Normaliza también los objetos recién creados cuando el pooler no aplicó el rol inicial.
    $env:ConnectionStrings__AssayLab = $migratorOwnershipConnection.get_ConnectionString()
    dotnet run --project src/AssayLab.DatabaseMigrator -- propiedad-normalizar
    if ($LASTEXITCODE -ne 0) { throw "La normalizacion final de propiedad fallo." }

    # Reaplicar permisos sin volver a rotar las claves garantiza acceso a objetos nuevos.
    $env:ConnectionStrings__AssayLab = $adminConnection
    dotnet run --project src/AssayLab.DatabaseMigrator -- permisos-finalizar
    if ($LASTEXITCODE -ne 0) { throw "La actualizacion final de privilegios fallo." }

    dotnet user-secrets set "ConnectionStrings:AssayLab" $appConnection.get_ConnectionString() --project $Project | Out-Null
    dotnet user-secrets set "Identidad:Jwt:Clave" $jwt --project $Project | Out-Null
    $env:ConnectionStrings__AssayLab = $appConnection.get_ConnectionString()
    dotnet run --project src/AssayLab.DatabaseMigrator -- conexion-esperar
    if ($LASTEXITCODE -ne 0) { throw "El Session Pooler no propago a tiempo la credencial de la aplicacion." }
    $env:ASSAYLAB_ADMIN_PASSWORD = $adminPassword
    dotnet run --project src/AssayLab.Provisioning -- admin-crear --email $AdminEmail --nombre $AdminName
    if ($LASTEXITCODE -ne 0) { throw "El aprovisionamiento fallo." }
}
finally {
    Remove-Item Env:ASSAYLAB_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:ASSAYLAB_MIGRATOR_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:ASSAYLAB_APP_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
    $adminConnection = $null
    $migratorConnection = $null
    $migratorOwnershipConnection = $null
    $appConnection = $null
    $jwt = $null
    $migratorPassword = $null
    $appPassword = $null
    $adminPassword = $null
    $supabasePassword = $null
    $adminBuilder = $null
    $candidateConnection = $null
}

Write-Host "Entorno configurado. La cuenta se persiste en PostgreSQL y no se recrea al reiniciar."
