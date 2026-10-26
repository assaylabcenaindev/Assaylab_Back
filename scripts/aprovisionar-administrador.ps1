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

$adminPassword = $null
for ($attempt = 1; $attempt -le 3; $attempt++) {
    $candidate = Read-SecretText "Clave inicial segura del administrador (intento $attempt de 3)"
    if ($candidate.Length -ge 12 -and $candidate -cmatch '[a-z]' -and
        $candidate -cmatch '[A-Z]' -and $candidate -match '[0-9]' -and
        $candidate -match '[^a-zA-Z0-9]') {
        $adminPassword = $candidate
        break
    }
    $candidate = $null
    if ($attempt -eq 3) { throw 'La clave del administrador no cumple los requisitos después de tres intentos.' }
    Write-Warning 'La clave debe tener mínimo 12 caracteres, minúscula, mayúscula, número y símbolo. Aún no se modificó la cuenta.'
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
