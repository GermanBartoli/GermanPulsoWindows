[CmdletBinding()]
param([string]$Destino = (Join-Path $PSScriptRoot 'salida/GermanPulso'))
$ErrorActionPreference = 'Stop'
$Destino = [IO.Path]::GetFullPath($Destino)
foreach ($proyecto in @('Pulso','Proveedor','Sensores')) {
    $carpeta = if ($proyecto -eq 'Pulso') { 'App' } else { $proyecto }
    dotnet publish (Join-Path $PSScriptRoot "$proyecto/$proyecto.csproj") -c Release -r win-x64 --self-contained true -p:DebugType=None -o (Join-Path $Destino $carpeta)
    if ($LASTEXITCODE -ne 0) { throw "Falló la publicación de $proyecto." }
}
Copy-Item -Path (Join-Path $PSScriptRoot 'Paquete/*') -Destination $Destino -Recurse -Force
New-Item -ItemType Directory -Path (Join-Path $Destino 'Public') -Force | Out-Null
Write-Output "Germán Pulso está en $Destino."
$kits = Join-Path $env:USERPROFILE '.nuget/packages/microsoft.windows.sdk.buildtools'
$makeAppx = Get-ChildItem -LiteralPath $kits -Filter makeappx.exe -Recurse |
    Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending | Select-Object -First 1
if (!$makeAppx) { throw 'Instalá Microsoft.Windows.SDK.BuildTools para generar el MSIX.' }
$paquete = Join-Path (Split-Path $Destino) 'GermanPulso-1.6.15-x64.msix'
& $makeAppx.FullName pack /d $Destino /p $paquete /o | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'Falló la generación del MSIX.' }
$huella = (Get-FileHash -LiteralPath $paquete -Algorithm SHA256).Hash
$plantilla = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Instalar.ps1') -Raw
$patron = "(?m)^(?<prefijo>\`$huellaPublicada = ')[0-9A-F]{64}'"
if ([regex]::Matches($plantilla,$patron).Count -ne 1) { throw 'La plantilla debe contener una única huella de publicación.' }
$instalador = [regex]::Replace($plantilla,$patron,('${prefijo}' + $huella + "'"))
$rutaInstalador = Join-Path (Split-Path $paquete) 'Instalar.ps1'
[IO.File]::WriteAllText($rutaInstalador, $instalador, [Text.UTF8Encoding]::new($true))
Write-Output "MSIX e instalador vinculados por SHA-256: $huella"
