using System;
using System.IO;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Storage;
using Windows.System.UserProfile;

namespace GermanPulso;

internal sealed class FondoBloqueo : Window
{
    static string Original => Path.Combine(Path.GetDirectoryName(Panel.Ruta)!,"foto-original");
    internal static void ConservarFoto()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Original)!);
        using var origen=LockScreen.GetImageStream().AsStreamForRead();
        using var memoria=new MemoryStream(); origen.CopyTo(memoria);
        if(memoria.Length==0) throw new IOException("Windows no entregó la foto de bloqueo.");
        var ultima=Path.Combine(Path.GetDirectoryName(Original)!,"bloqueo.png");
        if(File.Exists(Original) && File.Exists(ultima) && memoria.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(ultima))) return;
        if(File.Exists(Original)) return;
        File.WriteAllBytes(Original,memoria.ToArray());
    }
    internal static async System.Threading.Tasks.Task RestaurarFotoSiEsDePulso()
    {
        var ultima = Path.Combine(Path.GetDirectoryName(Original)!, "bloqueo.png");
        if (!File.Exists(ultima) || !File.Exists(Original)) return;
        using var actual = LockScreen.GetImageStream().AsStreamForRead();
        using var generada = File.OpenRead(ultima);
        using var hash = System.Security.Cryptography.SHA256.Create();
        if (!hash.ComputeHash(actual).AsSpan().SequenceEqual(hash.ComputeHash(generada))) return;
        using var foto = File.OpenRead(Original);
        await LockScreen.SetImageStreamAsync(foto.AsRandomAccessStream());
    }
    public FondoBloqueo(Panel panel, Ficha ficha)
    {
        Title="Diseño del bloqueo"; Width=890; Height=660; MinWidth=600; MinHeight=520;
        WindowStartupLocation=WindowStartupLocation.CenterOwner; Background=Ventana.Pincel("#171B20");
        var marco=new DockPanel { Margin=new Thickness(20) };
        var instrucciones=Ventana.Texto("Arrastrá la tarjeta sobre tu foto o elegí una posición junto al clima. Con las flechas del teclado podés ajustar su ubicación.",14);
        DockPanel.SetDock(instrucciones,Dock.Top); marco.Children.Add(instrucciones);

        var opciones=new StackPanel { Margin=new Thickness(0,10,0,0) };
        DockPanel.SetDock(opciones,Dock.Bottom); marco.Children.Add(opciones);
        var posiciones=new WrapPanel();
        var estilo=panel.Diseno with {};
        var escena=CrearEscena();
        var tarjeta=CrearTarjeta(panel,ficha,estilo,escena);
        escena.Children.Add(tarjeta);
        void Redibujar()
        {
            escena.Children.Remove(tarjeta);
            tarjeta=CrearTarjeta(panel,ficha,estilo,escena);
            escena.Children.Add(tarjeta);
        }
        void Situar(double x, double baseY)
        {
            estilo=estilo with { X=Math.Clamp(x,0,1-tarjeta.Width/escena.Width), Base=Math.Clamp(baseY,tarjeta.DesiredSize.Height/escena.Height,1) };
            Colocar(escena,tarjeta,estilo);
        }
        posiciones.Children.Add(Ventana.Boton("Izquierda del clima",() => Situar(.40-tarjeta.Width/escena.Width,.93)));
        posiciones.Children.Add(Ventana.Boton("Derecha del clima",() => Situar(.61,.93)));
        opciones.Children.Add(posiciones);

        var ajustes=new WrapPanel { Margin=new Thickness(0,4,0,5) };
        ajustes.Children.Add(Ventana.Texto("Tamaño",14));
        var escala=new Slider { Minimum=.7, Maximum=1.6, Value=estilo.Escala, Width=135, TickFrequency=.05, IsSnapToTickEnabled=true, Margin=new Thickness(10,0,18,0) };
        AutomationProperties.SetName(escala,"Tamaño de la tarjeta");
        escala.ValueChanged+=(_,_) => { estilo=estilo with { Escala=escala.Value }; Redibujar(); };
        ajustes.Children.Add(escala);
        var titulo=new CheckBox { Content="Título", IsChecked=estilo.Titulo, Margin=new Thickness(0,0,12,0) };
        var detalle=new CheckBox { Content="Detalle del consumo", IsChecked=estilo.Detalle };
        detalle.Content=ficha.Id=="codex" ? "Detalle del consumo" : "Detalle";
        titulo.Click+=(_,_) => { estilo=estilo with { Titulo=titulo.IsChecked==true }; Redibujar(); };
        detalle.Click+=(_,_) => { estilo=estilo with { Detalle=detalle.IsChecked==true }; Redibujar(); };
        ajustes.Children.Add(titulo); ajustes.Children.Add(detalle); opciones.Children.Add(ajustes);
        var automatico=new CheckBox { Content="Actualizar el fondo mientras Pulso esté abierto", IsChecked=panel.FondoAutomatico };
        opciones.Children.Add(automatico);
        var acciones=new WrapPanel { Margin=new Thickness(0,8,0,0) };
        var aplicar=new Button { Content="Aplicar a mi bloqueo" };
        aplicar.Click+=async (_,_) => {
            IsEnabled=false;
            try
            {
                await Aplicar(Dibujar(panel,ficha,estilo));
                panel.Diseno=estilo; panel.FondoAutomatico=automatico.IsChecked==true;
                panel.Guardar(); DialogResult=true;
            }
            catch(Exception ex) { IsEnabled=true; MessageBox.Show(this,$"Windows no pudo aplicar el diseño. {ex.Message}","Germán Pulso"); }
        };
        acciones.Children.Add(aplicar); acciones.Children.Add(Ventana.Boton("Cancelar",() => DialogResult=false)); opciones.Children.Add(acciones);

        var vista=new Viewbox { Child=escena, Stretch=Stretch.Uniform, Focusable=true, Margin=new Thickness(0,10,0,0) };
        AutomationProperties.SetName(vista,"Posición de la tarjeta");
        Point? agarre=null;
        escena.MouseLeftButtonDown+=(_,e) => {
            var punto=e.GetPosition(tarjeta);
            if(punto.X<0 || punto.Y<0 || punto.X>tarjeta.ActualWidth || punto.Y>tarjeta.ActualHeight) return;
            agarre=punto; vista.Focus(); escena.CaptureMouse(); e.Handled=true;
        };
        escena.MouseMove+=(_,e) => {
            if(agarre is not Point offset || e.LeftButton!=MouseButtonState.Pressed) return;
            var punto=e.GetPosition(escena);
            Situar((punto.X-offset.X)/escena.Width,(punto.Y-offset.Y+tarjeta.DesiredSize.Height)/escena.Height);
        };
        escena.MouseLeftButtonUp+=(_,_) => { agarre=null; escena.ReleaseMouseCapture(); };
        vista.KeyDown+=(_,e) => {
            var paso=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? .025 : .003;
            switch(e.Key)
            {
                case Key.Left: Situar(Canvas.GetLeft(tarjeta)/escena.Width-paso,estilo.Base); break;
                case Key.Right: Situar(Canvas.GetLeft(tarjeta)/escena.Width+paso,estilo.Base); break;
                case Key.Up: Situar(estilo.X,estilo.Base-paso); break;
                case Key.Down: Situar(estilo.X,estilo.Base+paso); break;
                default: return;
            }
            e.Handled=true;
        };
        marco.Children.Add(vista); Content=marco;
    }

    static Canvas CrearEscena()
    {
        var dimensiones=System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        int ancho=Math.Min(dimensiones.Width,3840);
        int alto=(int)((double)ancho*dimensiones.Height/dimensiones.Width);
        var foto=new BitmapImage();
        foto.BeginInit(); foto.CacheOption=BitmapCacheOption.OnLoad; foto.UriSource=new Uri(Original); foto.EndInit(); foto.Freeze();
        return new Canvas { Width=ancho, Height=alto, ClipToBounds=true, Background=new ImageBrush(foto) { Stretch=Stretch.UniformToFill } };
    }

    static Border CrearTarjeta(Panel panel,Ficha ficha,DisenoBloqueo estilo,Canvas escena)
    {
        var lectura=panel.LeerTarjeta(ficha.Id,DateTime.Now,true);
        double escala=Math.Min(escena.Width/1600,escena.Height/900)*Math.Clamp(estilo.Escala,.7,1.6);
        var pila=new StackPanel();
        if(estilo.Titulo && !lectura.SoloTexto) pila.Children.Add(Ventana.Texto(ficha.Nombre,15*escala,"#DAE1E5"));
        var valor=Ventana.Texto(lectura.Valor,26*escala,panel.Color(ficha)); valor.FontWeight=FontWeights.SemiBold; pila.Children.Add(valor);
        if(estilo.Detalle && lectura.Detalle.Length>0) pila.Children.Add(Ventana.Texto(lectura.Detalle,13*escala,"#D9E0E3"));
        var tarjeta=Ventana.Caja(pila,"#292D31"); tarjeta.Width=266*escala; tarjeta.Padding=new Thickness(14*escala,10*escala,14*escala,10*escala);
        tarjeta.CornerRadius=new CornerRadius(6*escala); tarjeta.Cursor=Cursors.SizeAll;
        tarjeta.MaxHeight=escena.Height; tarjeta.ClipToBounds=true;
        tarjeta.Measure(new Size(tarjeta.Width,escena.Height)); Colocar(escena,tarjeta,estilo);
        return tarjeta;
    }

    static void Colocar(Canvas escena,Border tarjeta,DisenoBloqueo estilo)
    {
        Canvas.SetLeft(tarjeta,Math.Clamp(escena.Width*estilo.X,0,escena.Width-tarjeta.Width));
        Canvas.SetTop(tarjeta,Math.Clamp(escena.Height*estilo.Base-tarjeta.DesiredSize.Height,0,escena.Height-tarjeta.DesiredSize.Height));
    }

    internal static RenderTargetBitmap Dibujar(Panel panel,Ficha ficha,DisenoBloqueo? estilo=null)
    {
        var escena=CrearEscena();
        escena.Children.Add(CrearTarjeta(panel,ficha,estilo ?? panel.Diseno,escena));
        var tam=new Size(escena.Width,escena.Height);
        escena.Measure(tam); escena.Arrange(new Rect(tam)); escena.UpdateLayout();
        var imagen=new RenderTargetBitmap((int)tam.Width,(int)tam.Height,96,96,PixelFormats.Pbgra32);
        imagen.Render(escena); imagen.Freeze(); return imagen;
    }
    internal static async System.Threading.Tasks.Task Aplicar(BitmapSource imagen)
    {
        string ruta=Path.Combine(Path.GetDirectoryName(Panel.Ruta)!,"bloqueo.png");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(imagen));
        using(var archivo=File.Create(ruta)) png.Save(archivo);
        await LockScreen.SetImageFileAsync(await StorageFile.GetFileFromPathAsync(ruta));
    }
}
