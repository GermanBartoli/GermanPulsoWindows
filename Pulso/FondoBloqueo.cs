using System;
using System.IO;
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
    public FondoBloqueo(Panel panel,Ficha ficha)
    {
        Title="Vista previa del fondo de bloqueo"; Width=720; Height=500; MinWidth=470; MinHeight=370;
        WindowStartupLocation=WindowStartupLocation.CenterOwner; Background=Ventana.Pincel("#171B20");
        var marco=new DockPanel { Margin=new Thickness(20) };
        var explicacion=Ventana.Texto("Se aplicará esta imagen con el valor actual del widget. Podés volver a elegir tu fondo desde Personalización.",14);
        explicacion.Margin=new Thickness(0,0,0,12); DockPanel.SetDock(explicacion,Dock.Top); marco.Children.Add(explicacion);
        var acciones=new WrapPanel { Margin=new Thickness(0,12,0,0) };
        DockPanel.SetDock(acciones,Dock.Bottom); marco.Children.Add(acciones);
        var imagen=Dibujar(panel,ficha);
        marco.Children.Add(new Image { Source=imagen, Stretch=Stretch.Uniform });
        var automatico=new CheckBox { Content="Actualizar el fondo cada minuto mientras Pulso esté abierto", IsChecked=panel.FondoAutomatico, Margin=new Thickness(0,4,0,8) };
        acciones.Children.Add(automatico);
        var aplicar=new Button { Content="Aplicar a mi bloqueo" };
        aplicar.Click+=async (_,_) => {
            aplicar.IsEnabled=false;
            try
            {
                await Aplicar(imagen);
                panel.FondoAutomatico=automatico.IsChecked == true; panel.Guardar();
                MessageBox.Show(this,"Windows aplicó el fondo de bloqueo.","Germán Pulso"); DialogResult=true;
            }
            catch(Exception ex) { MessageBox.Show(this,$"Windows no pudo aplicar el fondo. {ex.Message}","Germán Pulso"); aplicar.IsEnabled=true; }
        };
        acciones.Children.Add(aplicar); acciones.Children.Add(Ventana.Boton("Cancelar",() => DialogResult=false)); Content=marco;
    }
    internal static RenderTargetBitmap Dibujar(Panel panel,Ficha ficha)
    {
        var lectura=panel.Leer(ficha.Id,DateTime.Now);
        var dimensiones=System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        int ancho=Math.Min(dimensiones.Width,3840);
        int alto=(int)((double)ancho*dimensiones.Height/dimensiones.Width);
        var foto=new BitmapImage();
        foto.BeginInit(); foto.CacheOption=BitmapCacheOption.OnLoad; foto.UriSource=new Uri(Original); foto.EndInit(); foto.Freeze();
        var superficie=new Grid { Width=ancho, Height=alto, Background=new LinearGradientBrush(Ventana.Pincel("#10181E").Color,Ventana.Pincel("#243D40").Color,35) };
        superficie.Background=new ImageBrush(foto) { Stretch=Stretch.UniformToFill };
        var pila=new StackPanel();
        double escala=Math.Min(ancho/1600d,alto/900d);
        pila.Children.Add(Ventana.Texto(ficha.Nombre,23*escala));
        var valor=Ventana.Texto(lectura.Valor,43*escala,panel.Color(ficha)); valor.FontWeight=FontWeights.SemiBold; pila.Children.Add(valor);
        pila.Children.Add(Ventana.Texto(lectura.Detalle,20*escala,"#C9D2D5"));
        var tarjeta=Ventana.Caja(pila,"#182024"); tarjeta.Width=ancho*0.39; tarjeta.Padding=new Thickness(24*escala);
        tarjeta.HorizontalAlignment=HorizontalAlignment.Left; tarjeta.VerticalAlignment=VerticalAlignment.Center; tarjeta.Margin=new Thickness(ancho*.09,0,0,0);
        superficie.Children.Add(tarjeta);
        superficie.Measure(new Size(ancho,alto)); superficie.Arrange(new Rect(0,0,ancho,alto)); superficie.UpdateLayout();
        var imagen=new RenderTargetBitmap(ancho,alto,96,96,PixelFormats.Pbgra32); imagen.Render(superficie); imagen.Freeze();
        return imagen;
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
