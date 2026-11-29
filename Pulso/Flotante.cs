using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace GermanPulso;

public sealed class Flotante : Window
{
    readonly Panel modelo;
    readonly Ficha ficha;
    readonly FrameworkElement titulo;
    readonly TextBlock valor=Ventana.Texto("",29);
    readonly TextBlock detalle=Ventana.Texto("",12,"#BEC9D0");
    public Flotante(Panel modelo,Ficha ficha, Action movido, Action quitar, Action editar)
    {
        this.modelo=modelo; this.ficha=ficha;
        Title=$"Pulso · {ficha.Nombre}"; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true; Background=Brushes.Transparent; ShowInTaskbar=false; ShowActivated=false;
        SizeToContent=SizeToContent.Height;
        var p=modelo.Opciones(ficha.Id); Width=p.Ancho;
        var area=SystemParameters.WorkArea;
        Left=p.X ?? area.Right-Width-20;
        Top=p.Y ?? area.Top+20;
        var pila=new StackPanel();
        titulo=ficha.Id.StartsWith("temp-") ? CabeceraTermica.Crear(ficha,modelo.Color(ficha),13) : Ventana.Texto(ficha.Nombre,13);
        pila.Children.Add(titulo); valor.FontWeight=FontWeights.SemiBold; valor.MaxHeight=120;
        pila.Children.Add(valor); pila.Children.Add(detalle); Content=Ventana.Caja(pila,"#182024");
        var menu=new ContextMenu();
        foreach(var (nombre,accion) in new[]{("Editar widget",editar),("Quitar del escritorio",quitar)})
        {
            var item=new MenuItem { Header=nombre }; item.Click+=(_,_) => accion(); menu.Items.Add(item);
        }
        ContextMenu=menu;
        SourceInitialized+=(_,_) => {
            var hwnd=new WindowInteropHelper(this).Handle;
            if(MonitorFromWindow(hwnd,0)==IntPtr.Zero) { Left=area.Left+20; Top=area.Top+20; }
        };
        MouseLeftButtonDown+=(_,e) => {
            if(e.ClickCount==2) { editar(); return; }
            DragMove(); p.X=Left; p.Y=Top; movido();
        };
    }
    IntPtr ultimaActiva;
    internal IntPtr Handle => new WindowInteropHelper(this).Handle;

    internal void ActualizarOrden(bool escritorio, IntPtr activa)
    {
        bool encima = modelo.Opciones(ficha.Id).Encima || escritorio;
        bool cambioDeModo = Topmost != encima;
        if (cambioDeModo) Topmost = encima;
        if (!encima && activa != Handle && (cambioDeModo || activa != ultimaActiva))
            EscritorioWindows.ColocarAlFondo(Handle);
        ultimaActiva = activa;
    }

    public void Actualizar()
    {
        var p=modelo.Opciones(ficha.Id); Width=p.Ancho;
        var lectura=modelo.LeerTarjeta(ficha.Id,DateTime.Now);
        titulo.Visibility=lectura.SoloTexto ? Visibility.Collapsed : Visibility.Visible;
        detalle.Visibility=lectura.Detalle.Length==0 ? Visibility.Collapsed : Visibility.Visible;
        valor.Text=lectura.Valor; valor.Foreground=Ventana.Pincel(modelo.Color(ficha)); detalle.Text=lectura.Detalle;
    }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr ventana,uint opciones);
}
