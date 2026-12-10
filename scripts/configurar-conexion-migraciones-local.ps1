param([switch]$SoloVerificar)
$ErrorActionPreference = 'Stop'
$secretFile = Join-Path $env:APPDATA 'Microsoft\UserSecrets\assaylab-api-desarrollo\secrets.json'
if (-not (Test-Path -LiteralPath $secretFile)) { throw 'No existe el archivo de User Secrets de AssayLab.' }
$config = Get-Content -LiteralPath $secretFile -Raw | ConvertFrom-Json -AsHashtable
$builder = [System.Data.Common.DbConnectionStringBuilder]::new()
$connection = $config['ConnectionStrings:AssayLab']
if (-not $connection -and $config.ContainsKey('ConnectionStrings')) { $connection = $config['ConnectionStrings']['AssayLab'] }
if ([string]::IsNullOrWhiteSpace($connection)) { throw 'Falta ConnectionStrings:AssayLab. No se solicitará una clave hasta tener la conexión base.' }
# Usar el setter CLR: la asignación por propiedad en PowerShell puede crear
# una entrada del diccionario llamada ConnectionString en vez de analizarla.
$builder.set_ConnectionString($connection)
$usernameKey = @($builder.get_Keys() | Where-Object { $_ -match '^(Username|User ID|UserId|User Name|User)$' } | Select-Object -First 1)[0]
if ([string]::IsNullOrWhiteSpace($usernameKey)) { throw 'La conexión base no contiene un usuario PostgreSQL reconocido.' }
$currentUser = [string]$builder[$usernameKey]
if ($currentUser -match '\.(?<reference>[a-z0-9]{20})$') { $builder[$usernameKey] = 'postgres.' + $Matches.reference }
else { $builder[$usernameKey] = 'postgres' }
if ($SoloVerificar) { Write-Output 'Configuración base validada. La terminal puede solicitar la clave con entrada oculta.'; exit 0 }
Write-Host 'Pega la contraseña PostgreSQL del proyecto Supabase (Database Settings).' -ForegroundColor Cyan
Write-Host 'La entrada permanece oculta. No es la contraseña de AssayLab.'
$securePassword = Read-Host 'Contraseña PostgreSQL' -AsSecureString
try {
    $builder['Password'] = [System.Net.NetworkCredential]::new('', $securePassword).Password
    if ($config.ContainsKey('ConnectionStrings')) { $config['ConnectionStrings']['AssayLabMigraciones'] = $builder.get_ConnectionString() }
    else { $config['ConnectionStrings:AssayLabMigraciones'] = $builder.get_ConnectionString() }
    $json = $config | ConvertTo-Json -Depth 50
    [IO.File]::WriteAllText($secretFile, $json, [Text.UTF8Encoding]::new($false))
    Write-Host 'Conexión de migraciones guardada en User Secrets. Avisa en el chat para continuar.' -ForegroundColor Green
} finally { $securePassword.Dispose(); $builder.Clear(); $config.Clear(); $json = $null }
