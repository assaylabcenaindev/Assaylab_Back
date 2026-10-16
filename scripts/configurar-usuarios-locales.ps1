param(
    [string]$Project = "src/AssayLab.Api",
    [string]$AdminEmail = "admin@assaylab.com",
    [string]$AdminName = "Administrador AssayLab"
)

$ErrorActionPreference = "Stop"

Write-Warning "Este comando ya no crea usuarios locales ni restablece claves al iniciar la API."
$adminConnection = Read-Host "Connection string Npgsql administrativa (formato Host=...; no URL)" -MaskInput
$jwt = Read-Host "Clave JWT aleatoria (minimo 32 caracteres)" -MaskInput
$migratorPassword = Read-Host "Clave nueva del rol assaylab_migrator" -MaskInput
$appPassword = Read-Host "Clave nueva del rol assaylab_app" -MaskInput
$adminPassword = Read-Host "Clave inicial segura del administrador" -MaskInput
if ([string]::IsNullOrWhiteSpace($adminConnection) -or [string]::IsNullOrWhiteSpace($jwt) -or
    [string]::IsNullOrWhiteSpace($migratorPassword) -or [string]::IsNullOrWhiteSpace($appPassword) -or
    [string]::IsNullOrWhiteSpace($adminPassword)) {
    throw "La conexion y todas las claves son obligatorias."
}
if ($migratorPassword -eq $appPassword) {
    throw "Las claves del migrador y de la aplicacion deben ser diferentes."
}

try {
    $migratorConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
    $migratorConnection.ConnectionString = $adminConnection
    $appConnection = [System.Data.Common.DbConnectionStringBuilder]::new()
    $appConnection.ConnectionString = $adminConnection
    foreach ($builder in @($migratorConnection, $appConnection)) {
        foreach ($key in @("User ID", "UserId", "UID", "Username", "Password", "Pwd", "Options")) {
            [void]$builder.Remove($key)
        }
    }
    $migratorConnection["Username"] = "assaylab_migrator"
    $migratorConnection["Password"] = $migratorPassword
    $migratorConnection["Options"] = "-c role=assaylab_owner"
    $appConnection["Username"] = "assaylab_app"
    $appConnection["Password"] = $appPassword

    $env:ConnectionStrings__AssayLab = $adminConnection
    $env:ASSAYLAB_MIGRATOR_PASSWORD = $migratorPassword
    $env:ASSAYLAB_APP_PASSWORD = $appPassword
    dotnet run --project src/AssayLab.DatabaseMigrator -- roles-preparar
    if ($LASTEXITCODE -ne 0) { throw "La preparacion de roles fallo." }

    $env:ConnectionStrings__AssayLab = $migratorConnection.ConnectionString
    dotnet run --project src/AssayLab.DatabaseMigrator
    if ($LASTEXITCODE -ne 0) { throw "El migrador fallo." }

    dotnet user-secrets set "ConnectionStrings:AssayLab" $appConnection.ConnectionString --project $Project | Out-Null
    dotnet user-secrets set "Identidad:Jwt:Clave" $jwt --project $Project | Out-Null
    $env:ConnectionStrings__AssayLab = $appConnection.ConnectionString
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
    $appConnection = $null
    $jwt = $null
    $migratorPassword = $null
    $appPassword = $null
    $adminPassword = $null
}

Write-Host "Entorno configurado. La cuenta se persiste en PostgreSQL y no se recrea al reiniciar."
