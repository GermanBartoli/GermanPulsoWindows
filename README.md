<p align="center"><img src="Paquete/Imagenes/Logo150.png" alt="Germán Pulso para Windows" width="104" /></p>

<h1 align="center">Germán Pulso para Windows</h1>

<p align="center"><strong>Llevá tus widgets de cuota, reloj, memoria y temperatura al escritorio de Windows.</strong></p>

<p align="center">
  <a href="https://github.com/GermanBartoli/GermanPulsoWindows/releases"><img src="https://img.shields.io/badge/versi%C3%B3n-v1.6.25-235b85?style=flat-square" alt="Última versión publicada" /></a>
  <img src="https://img.shields.io/badge/Tecnolog%C3%ADa-C%23%20%2B%20.NET%2011-235b85?style=flat-square" alt="Tecnología · C# + .NET 11" />
  <img src="https://img.shields.io/badge/Proyecto-Windows%2011%20x64-235b85?style=flat-square" alt="Proyecto · Windows 11 x64" />
  <img src="https://img.shields.io/badge/Funci%C3%B3n-Widgets%20de%20escritorio-235b85?style=flat-square" alt="Función · Widgets de escritorio" />
  <img src="https://img.shields.io/badge/Funci%C3%B3n-Sensores%20de%20temperatura-235b85?style=flat-square" alt="Función · Sensores de temperatura" />
</p>

<p align="center">
  <a href="#usar-la-app">Usar la app</a> ·
  <a href="#instalar">Instalar</a> ·
  <a href="#compilar">Compilar</a>
</p>

![Guía visual de Pulso para Windows](docs/readme/portada.svg)

Panel de widgets personales para Windows 11 x64, escrito en C# con .NET 11, WPF y Windows App SDK. La app usa datos del equipo y consulta la cuota con la sesión local de Codex.

## Usar la app

- **Mis widgets** reúne consumo y presupuesto diario de Codex, reloj, calendario, memoria RAM, almacenamiento del disco del sistema, nota y cuenta regresiva. En **Editar** podés cambiar el acento de cada widget, el formato del reloj, el texto de la nota o la fecha del evento.
- En **Mis widgets → Editar secciones**, tomá un cuadro por la manito y arrastralo al puesto de otro. La tarjeta acompaña el movimiento. Cada movimiento se guarda automáticamente. Tocá **Listo** para terminar.
- **Consumo de Codex** consulta, por defecto, cada cinco minutos el porcentaje disponible, el consumido y el próximo reinicio de las ventanas que informa Codex. El indicador principal muestra el menor porcentaje disponible, como en Pulso de Germán para Android. Requiere la app de Codex con sesión iniciada.
- En **Consumo de Codex → Editar**, **Presupuesto diario estimado** muestra cuánto más podés usar hoy y cuánto tendrías por día si parás ahora. La vista **Cuota y vencimiento del reinicio total** también muestra el margen de hoy debajo de los reinicios.
- En **Escritorio → Presupuesto diario de Codex → Agregar** podés colocar el cálculo en un widget independiente. Elegí **Solo el valor** para ahorrar espacio o **Plan y consumo de hoy** para ver el detalle. En **Mis widgets → Presupuesto diario de Codex → Editar** podés elegir un intervalo distinto del de **Consumo de Codex**. Al actualizar Pulso, los dos conservan la frecuencia que usabas hasta que la cambies.
- Cada jornada dura 24 horas y termina a la hora del reinicio semanal. Pulso divide el saldo inicial entre las jornadas restantes y descuenta lo que vas usando. Con el 100 % para siete días, el objetivo es 14,29 %. Si usás solo el 5 %, al día siguiente quedan 95 % para seis días, o 15,83 % por día. El límite de 5 horas se aplica por separado.
- Pulso guarda en la caché local el saldo de la primera lectura de cada jornada y el corte. Si empezás a mitad de semana o borrás la caché, el cálculo parte de la primera lectura disponible. El primer día parte del 100 %. La estimación se actualiza al consultar la cuota y no cambia los límites de Codex.
- **Temperaturas de CPU, GPU y RAM** muestran grados Celsius en tarjetas independientes. Al abrir Pulso, aceptá el aviso de Windows para iniciar el lector automáticamente. Si lo cancelás, podés volver a intentarlo con **Activar sensores**. El lector usa [LibreHardwareMonitorLib 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6) y necesita [PawnIO](https://pawnio.eu/) para los sensores que requieren acceso al hardware. Para la RAM muestra el módulo más caliente. Un guion indica que no hay lectura.
- En **Editar → Tipos**, elegí **Escritorio** o **Pantalla de bloqueo** y abrí **Elegir tipo…**. La galería muestra las variantes del widget con sus datos. Guardar aplica la selección de cada destino. Para Codex, **Tiempo hasta el reinicio** conserva el porcentaje y la fecha y agrega los días, horas y minutos que faltan para cada límite informado.
- **Escritorio** agrega ventanas flotantes independientes. Con un clic, Pulso muestra la tarjeta en **Mis widgets** y resalta su borde. Arrastralas para ubicarlas o usá el menú contextual para editarlas o quitarlas. La app recuerda sus posiciones, su ancho y la opción de mantenerlas sobre otras ventanas.
- **Actualizar ya** vuelve a consultar los valores de los widgets sin esperar al próximo intervalo.
- En **Configuración → Inicio con Windows**, elegí si querés abrir Germán Pulso al iniciar sesión. El inicio automático viene desactivado. Con **Abrir aplicaciones de inicio** podés buscar **Germán Pulso** en Windows y volver a habilitarlo si lo desactivaste desde el Administrador de tareas.
- En **Configuración → Barra de tareas**, activá **Iniciar Pulso en la bandeja, con el panel oculto** para arrancar en segundo plano. Los widgets de escritorio siguen visibles. Pulso inicia el lector de sensores aunque el panel esté oculto. Si Windows solicita permiso, aceptalo para ver las temperaturas en los widgets.
- **Bandeja** permite marcar varios widgets a la vez. Cada uno tiene su propio ícono con información al pasar el puntero. La selección se conserva al reiniciar. El ícono de Pulso está siempre disponible mientras se ejecuta. Un clic abre el panel y otro lo oculta. Elegí **Salir** desde el menú contextual para cerrar Pulso.
- **Configuración** permite elegir el tema claro u oscuro, decidir qué hace la cruz y dónde queda la ventana al minimizar, exportar o importar los ajustes y borrar la caché de lecturas. El backup incluye el contenido y el diseño de los widgets. La foto original permanece en el equipo.
- En **Editar → Actualizar cada (segundos)** ingresá un intervalo independiente para cada widget, entre 1 y 86400 segundos. Si los dos widgets de Codex necesitan actualizarse al mismo tiempo, Pulso realiza una sola consulta.
- **Bloqueo** elige el contenido de la tarjeta pequeña. Abrí **Configuración → Personalización → Pantalla de bloqueo → Widgets → Agregar widget** y seleccioná **Germán Pulso** si aparece en el catálogo del equipo. La fijación la administra Windows.
- Si el selector de Windows no ofrece la tarjeta, **Editar diseño del bloqueo…** permite arrastrar la tarjeta sobre tu foto original, ubicarla a la izquierda o derecha del clima, ajustar el tamaño y elegir si se muestran el título y el detalle. Presioná **Aplicar a mi bloqueo** para guardar el diseño. Las posiciones junto al clima son aproximadas y podés afinarlas con las flechas al seleccionar la tarjeta. Podés activar la actualización según el intervalo del widget mientras la app esté abierta y detenerla desde **Bloqueo**. Para volver a tu imagen anterior, elegila desde Personalización.

### Personalizar la tarjeta nativa

En **Bloqueo**, elegí el contenido y usá **Personalizar tarjeta nativa** para cambiar el formato de los datos y el acento. Podés ajustar el tamaño del valor, la alineación, el título y el detalle desde la misma sección. Windows adapta el color al tema y administra la ubicación de la tarjeta. La imagen del calendario en el selector es una captura de presentación.

![Germán Pulso en el selector de widgets de la pantalla de bloqueo de Windows](docs/readme/widget-nativo.png)

Al detectar la tarjeta fijada en el bloqueo, Pulso desactiva el diseño sobre la foto y detiene su actualización. Si el equipo no informa la fijación, podés seleccionar **Usar el widget nativo de Windows** en Pulso. Al pasar al modo nativo, Pulso restaura la foto original solo si el fondo actual coincide con la última imagen generada por la aplicación.

![El tiempo de Mendiolaza junto al consumo de Codex y los controles de música en la pantalla de bloqueo](docs/readme/bloqueo-en-uso.png)

## Instalar

1. Descargá el ZIP **GermanPulso-`versión`-win-x64.zip** de la [última release](https://github.com/GermanBartoli/GermanPulsoWindows/releases/latest) y elegí **Extraer todo**.
2. Abrí **GermanPulso-Setup.exe** junto a la carpeta **Paquete**, aceptá el permiso de administrador con tu cuenta y elegí **Instalar**. Necesitás Windows 11 x64 y [Microsoft Windows App Runtime 2.7 x64](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads).
3. Abrí **Germán Pulso** desde Inicio. Para actualizar, ejecutá el asistente del nuevo ZIP y elegí **Actualizar**. Windows cierra los componentes de Pulso que estén en uso, actualiza el mismo paquete y conserva los ajustes y el registro del proveedor de widgets. Podés desinstalarlo desde **Aplicaciones instaladas**.

Para actualizar desde una compilación local, ejecutá como administrador el `Instalar.ps1` generado junto al MSIX por `Publicar.ps1`. Ambos corresponden a esa misma compilación. El acceso de Inicio sigue abriendo el paquete registrado.

**Firma e integridad.** El asistente comprueba el SHA-256 del MSIX de esta versión antes de instalarlo. El asistente y el MSIX se distribuyen sin firma de editor. Se conserva la identidad del paquete privado de Windows 11 para actualizar instalaciones anteriores. Windows puede mostrar «Editor desconocido». Descargá el ZIP desde la release oficial. El SHA-256 publicado permite comprobar que recibiste exactamente ese archivo. Una firma de editor permite verificar además quién lo publicó.

## Compilar

Desde la raíz del repositorio, con el SDK de .NET 11:

```powershell
dotnet build Pulso/Pulso.csproj -c Release
dotnet build Proveedor/Proveedor.csproj -c Release
./Publicar.ps1
```

Para preparar la release, instalá Inno Setup 6.7.3 o posterior de la serie 6. `Publicar.ps1` usa MakeAppx y toma la versión del manifiesto para generar `salida/GermanPulso-<versión>-win-x64.zip`. Publicá ese ZIP completo en GitHub Releases. El panel y el proveedor comparten el modelo de configuración y las lecturas en `Comun/Panel.cs`.
