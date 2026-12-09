[CmdletBinding(SupportsShouldProcess)]
param([string]$Paquete=(Join-Path $PSScriptRoot 'GermanPulso-1.6.12-x64.msix'))
$ErrorActionPreference='Stop'
$huellaPublicada = 'DD7C11A11960324B6D2F093A9863087DD24CBD69F1E34BEF8ED0973F550D3A65'
$ruta = (Get-Item -LiteralPath $Paquete).FullName
$archivo = [IO.File]::Open($ruta, 'Open', 'Read', 'Read')
try {
    $huella = (Get-FileHash -InputStream $archivo -Algorithm SHA256).Hash
    if ($huella -ne $huellaPublicada) { throw 'El SHA-256 del MSIX no coincide con la publicación. Se canceló la instalación.' }
    if (!$PSCmdlet.ShouldProcess($ruta, 'Instalar Germán Pulso verificado')) { return }

    # El servicio de Windows vuelve a abrir la ruta. Darle una copia en una carpeta protegida evita sustituciones.
    $directorio = Join-Path ([Environment]::GetFolderPath('ProgramFiles')) ('GermanPulso-' + [guid]::NewGuid().ToString('N'))
    $copia = Join-Path $directorio 'GermanPulso.msix'
    $null = [IO.Directory]::CreateDirectory($directorio)
    try {
        $destino = [IO.File]::Open($copia, 'CreateNew', 'Write', 'None')
        try { $archivo.Position = 0; $archivo.CopyTo($destino) } finally { $destino.Dispose() }
        $verificado = [IO.File]::Open($copia, 'Open', 'Read', 'Read')
        try {
            if ((Get-FileHash -InputStream $verificado -Algorithm SHA256).Hash -ne $huellaPublicada) { throw 'La copia del MSIX no superó la verificación.' }
            Add-AppxPackage -Path $copia -AllowUnsigned
        } finally { $verificado.Dispose() }
    } finally {
        [IO.File]::Delete($copia)
        [IO.Directory]::Delete($directorio)
    }
} finally { $archivo.Dispose() }
Get-AppxPackage GermanBartoli.GermanPulso | Select-Object Name, Version, Status
