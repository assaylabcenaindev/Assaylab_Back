$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'configurar-conexion-migraciones-local.ps1'
if (-not (Test-Path -LiteralPath $script)) { throw 'No existe el script de configuración segura.' }
$shell = (Get-Command pwsh -ErrorAction Stop).Source
& $shell -NoProfile -File $script -SoloVerificar
if ($LASTEXITCODE -ne 0) { throw 'La comprobación previa falló; no se abrirá una terminal con configuración incompleta.' }
Start-Process -FilePath $shell -WorkingDirectory (Split-Path $PSScriptRoot -Parent) -ArgumentList '-NoProfile','-NoExit','-File',('"' + $script + '"')
