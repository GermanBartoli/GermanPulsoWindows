using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GermanPulso;

internal static class CabeceraTermica
{
    // Siluetas de procesador, placa gráfica y módulo DIMM en una cuadrícula de 24 unidades.
    public static FrameworkElement Crear(Ficha ficha, string color, double tamano)
    {
        string trazado = ficha.Id switch {
            "temp-cpu" => "M5,5 H19 V19 H5 Z M8,8 H16 V16 H8 Z M8,2 V5 M12,2 V5 M16,2 V5 M8,19 V22 M12,19 V22 M16,19 V22 M2,8 H5 M2,12 H5 M2,16 H5 M19,8 H22 M19,12 H22 M19,16 H22",
            "temp-gpu" => "M2,4 V20 M2,6 H22 V17 H2 M5,17 V20 H13 V17 M17,9 A2.7,2.7 0 1 1 16.99,9 M9,9 A2.7,2.7 0 1 1 8.99,9",
            _ => "M1,7 H23 V16 H1 Z M4,10 H8 V13 H4 Z M10,10 H14 V13 H10 Z M16,10 H20 V13 H16 Z M4,16 V19 M7,16 V19 M12,16 V19 M15,16 V19 M18,16 V19 M21,16 V19"
        };
        var linea = new StackPanel { Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center };
        var dibujo = new Canvas { Width=24, Height=24 };
        dibujo.Children.Add(new Path { Data=Geometry.Parse(trazado), Stroke=Ventana.Pincel(color), StrokeThickness=1.6, StrokeLineJoin=PenLineJoin.Round });
        linea.Children.Add(new Viewbox { Child=dibujo, Width=tamano*1.25, Height=tamano*1.25 });
        var termometro=Ventana.Texto("\uE9CA",tamano,color);
        termometro.FontFamily=new FontFamily("Segoe Fluent Icons");
        termometro.VerticalAlignment=VerticalAlignment.Center;
        termometro.Margin=new Thickness(3,0,6,0);
        linea.Children.Add(termometro);
        var nombre=Ventana.Texto(ficha.Nombre,tamano);
        nombre.VerticalAlignment=VerticalAlignment.Center;
        linea.Children.Add(nombre);
        return linea;
    }
}
