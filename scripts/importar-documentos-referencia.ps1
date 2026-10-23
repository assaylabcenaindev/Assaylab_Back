param(
    [Parameter(Mandatory)][ValidatePattern('^[a-z0-9]{20}$')][string]$SupabaseProjectRef,
    [Parameter(Mandatory)][ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })][string]$Zip,
    [Parameter(Mandatory)][ValidatePattern('^[^@\s]+@[^@\s]+\.[^@\s]+$')][string]$CreadorEmail,
    [string]$SupabasePoolerHost = 'aws-0-us-east-1.pooler.supabase.com'
)

$ErrorActionPreference = 'Stop'

function Read-SecretText {
    param([Parameter(Mandatory)][string]$Prompt)
    $secureValue = Read-Host $Prompt -AsSecureString
    try { return [System.Net.NetworkCredential]::new([string]::Empty, $secureValue).Password }
    finally { $secureValue.Dispose() }
}

function New-ConnectionBuilder([string]$password) {
    $builder = [System.Data.Common.DbConnectionStringBuilder]::new()
    $builder['Host'] = $SupabasePoolerHost
    $builder['Port'] = 5432
    $builder['Database'] = 'postgres'
    $builder['Username'] = "postgres.$SupabaseProjectRef"
    $builder['Password'] = $password
    $builder['SSL Mode'] = 'Require'
    $builder['Trust Server Certificate'] = $true
    $builder['Include Error Detail'] = $false
    return $builder
}

$databasePassword = $null
try {
    $databasePassword = Read-SecretText 'Clave actual de la base de datos Supabase'
    $connection = New-ConnectionBuilder $databasePassword
    $env:ConnectionStrings__AssayLab = $connection.ConnectionString
    dotnet run --project src/AssayLab.Provisioning -- documentos-importar --zip $Zip --creador-email $CreadorEmail
    if ($LASTEXITCODE -ne 0) { throw 'No se pudieron importar los documentos de referencia.' }
    Write-Host 'Carga de documentos finalizada. La clave no fue almacenada ni mostrada.' -ForegroundColor Green
}
finally {
    Remove-Item Env:ConnectionStrings__AssayLab -ErrorAction SilentlyContinue
    $databasePassword = $null
}
