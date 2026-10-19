param(
    [string]$Project = "src/AssayLab.Provisioning",
    [string]$AdminEmail = "admin@assaylab.com",
    [string]$AdminName = "Administrador AssayLab"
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

$adminPassword = Read-SecretText "Clave inicial segura del administrador"
if ($adminPassword.Length -lt 12 -or $adminPassword -cnotmatch '[a-z]' -or
    $adminPassword -cnotmatch '[A-Z]' -or $adminPassword -notmatch '[0-9]' -or
    $adminPassword -notmatch '[^a-zA-Z0-9]') {
    throw "La clave del administrador debe tener minimo 12 caracteres, minuscula, mayuscula, numero y simbolo."
}

try {
    $env:ASSAYLAB_ADMIN_PASSWORD = $adminPassword
    dotnet run --project $Project -- admin-crear --email $AdminEmail --nombre $AdminName
    if ($LASTEXITCODE -ne 0) { throw "El aprovisionamiento del administrador fallo." }
}
finally {
    Remove-Item Env:ASSAYLAB_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    $adminPassword = $null
}

Write-Host "Administrador configurado sin modificar roles, migraciones ni credenciales PostgreSQL."
