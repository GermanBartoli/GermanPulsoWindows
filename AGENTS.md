# Guía de Germán Pulso para Windows

Pulso muestra widgets personales en Windows 11 x64. Para cambiar la interfaz, revisá el proyecto WPF en `Pulso/`. Si el cambio afecta los widgets de Windows, revisá también `Proveedor/` y el código compartido en `Comun/`.

Desde la raíz, compilá la aplicación con `dotnet build Pulso/Pulso.csproj -c Release` y el proveedor con `dotnet build Proveedor/Proveedor.csproj -c Release`. Si modificás la lectura de temperaturas, verificá en Windows cómo se muestra un sensor sin lectura. Para probar cambios en la bandeja, comprobá que podés volver a abrir el panel desde el icono.

Consultá el [README](README.md) para preparar el paquete e instalarlo. Mantené las credenciales y los datos de la sesión local de Codex fuera de los registros y del repositorio.

## Publicaciones

En cada release, comprobar la actualización con Pulso abierto, preservar el acceso de Inicio y verificar la versión registrada en Windows. Para instalar la compilación local se puede usar el `Instalar.ps1` generado junto al MSIX. Informar en el chat la versión publicada y la instalada.
