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
$manifiesto = [xml](Get-Content (Join-Path $Destino 'AppxManifest.xml') -Raw)
$version = ([version]$manifiesto.Package.Identity.Version).ToString(3)
$paquete = Join-Path (Split-Path $Destino) "GermanPulso-$version-x64.msix"
& $makeAppx.FullName pack /d $Destino /p $paquete /o | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'Falló la generación del MSIX.' }
$huella = (Get-FileHash -LiteralPath $paquete -Algorithm SHA256).Hash
$plantilla = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Instalar.ps1') -Raw
$plantilla = $plantilla.Replace('__VERSION__', $version)
$patron = "(?m)^(?<prefijo>\`$huellaPublicada = ')[0-9A-F]{64}'"
if ([regex]::Matches($plantilla,$patron).Count -ne 1) { throw 'La plantilla debe contener una única huella de publicación.' }
$instalador = [regex]::Replace($plantilla,$patron,('${prefijo}' + $huella + "'"))
$rutaInstalador = Join-Path (Split-Path $paquete) 'Instalar.ps1'
[IO.File]::WriteAllText($rutaInstalador, $instalador, [Text.UTF8Encoding]::new($true))
Write-Output "MSIX e instalador vinculados por SHA-256: $huella"

$iscc = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (!$iscc) { throw 'Para generar el asistente instalá Inno Setup 6.7.3 o posterior de la serie 6.' }
$trabajo = Join-Path (Split-Path $Destino) ('asistente-' + [guid]::NewGuid().ToString('N'))
$distribucion = Join-Path $trabajo 'distribucion'
try {
    $datos = New-Item -ItemType Directory -Path (Join-Path $distribucion 'Paquete') -Force
    Copy-Item -LiteralPath $paquete -Destination (Join-Path $datos.FullName 'GermanPulso.msix')
    & $iscc /Qp "/DVersionApp=$version" "/DScriptInstalar=$rutaInstalador" "/O$distribucion" "$PSScriptRoot\Instalador.iss"
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del asistente de Germán Pulso.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = Join-Path $trabajo "GermanPulso-$version-win-x64.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($distribucion, $zip)
    Move-Item -LiteralPath $zip -Destination (Join-Path (Split-Path $Destino) (Split-Path $zip -Leaf)) -Force
} finally {
    if ((Test-Path -LiteralPath $trabajo) -and (Get-Item -LiteralPath $trabajo).FullName -eq $trabajo) { Remove-Item -LiteralPath $trabajo -Recurse -Force }
}
