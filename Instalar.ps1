[CmdletBinding()]
param([string]$Paquete=(Join-Path $PSScriptRoot 'GermanPulso-1.5.1-x64.msix'))
$ErrorActionPreference='Stop'
$Paquete=(Resolve-Path -LiteralPath $Paquete).Path
# El paquete privado sin firma requiere una consola elevada en Windows 11.
Add-AppxPackage -Path $Paquete -AllowUnsigned
Get-AppxPackage GermanBartoli.GermanPulso | Select-Object Name, Version, Status
