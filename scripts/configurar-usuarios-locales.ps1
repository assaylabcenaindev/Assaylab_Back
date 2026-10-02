param(
    [string]$Project = "src/AssayLab.Api"
)

$ErrorActionPreference = "Stop"

function Set-LocalUserSecret {
    param(
        [string]$Key,
        [string]$Email,
        [string]$Name,
        [string]$Role
    )

    $secret = Read-Host "Clave local para $Email" -MaskInput
    if ([string]::IsNullOrWhiteSpace($secret)) {
        throw "La clave local para $Email no puede quedar vacia."
    }

    dotnet user-secrets set "Identidad:UsuariosLocales:$Key:Email" $Email --project $Project | Out-Null
    dotnet user-secrets set "Identidad:UsuariosLocales:$Key:Nombre" $Name --project $Project | Out-Null
    dotnet user-secrets set "Identidad:UsuariosLocales:$Key:Rol" $Role --project $Project | Out-Null
    dotnet user-secrets set "Identidad:UsuariosLocales:$Key:Clave" $secret --project $Project | Out-Null
}

Set-LocalUserSecret -Key "Admin" -Email "admin@assaylab.local" -Name "Administrador local" -Role "ADMIN"
Set-LocalUserSecret -Key "Secretaria" -Email "secretaria@assaylab.local" -Name "Secretaria local" -Role "SECRETARIA"
Set-LocalUserSecret -Key "Analista" -Email "analista@assaylab.local" -Name "Analista local" -Role "ANALISTA"
Set-LocalUserSecret -Key "DireccionTecnica" -Email "direccion.tecnica@assaylab.local" -Name "Direccion tecnica local" -Role "DIRECCION_TECNICA"
Set-LocalUserSecret -Key "Auditor" -Email "auditor@assaylab.local" -Name "Auditor local" -Role "AUDITOR"

Write-Host "Usuarios locales configurados en user-secrets. No se escribieron claves en el repositorio."
