using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace GermanPulso;

internal sealed class SelectorTipos : Window
{
    public string Elegido { get; private set; }

    internal SelectorTipos(Ficha ficha,TiposWidget[] tipos,string actual,string color,Func<string,Lectura> leer)
    {
        Elegido=actual; Title=$"Tipos de {ficha.Nombre}"; Width=430; Height=660; MinWidth=310; MinHeight=330;
        WindowStartupLocation=WindowStartupLocation.CenterOwner; Background=Ventana.Pincel("#171B20");
        var raiz=new DockPanel { Margin=new Thickness(20) };
        var titulo=Ventana.Texto(Title,24); DockPanel.SetDock(titulo,Dock.Top); raiz.Children.Add(titulo);
        var cancelar=Ventana.Boton("Cancelar",()=>DialogResult=false); cancelar.IsCancel=true;
        DockPanel.SetDock(cancelar,Dock.Bottom); raiz.Children.Add(cancelar);
        var opciones=new StackPanel();
        foreach(var tipo in tipos)
        {
            var tarjeta=new StackPanel();
            tarjeta.Children.Add(Ventana.Texto(tipo.Nombre+(tipo.Id==actual ? " · seleccionado" : ""),15));
            tarjeta.Children.Add(Muestra(ficha,leer(tipo.Id),color));
            var boton=Ventana.Boton(tipo.Nombre,()=>{ Elegido=tipo.Id; DialogResult=true; });
            AutomationProperties.SetName(boton,tipo.Nombre);
            boton.Content=tarjeta; boton.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            boton.Margin=new Thickness(0,8,0,0); opciones.Children.Add(boton);
        }
        raiz.Children.Add(new ScrollViewer { Content=opciones, VerticalScrollBarVisibility=ScrollBarVisibility.Auto }); Content=raiz;
    }

    internal static Border Muestra(Ficha ficha,Lectura lectura,string color)
    {
        var pila=new StackPanel();
        if(!lectura.SoloTexto) pila.Children.Add(ficha.Id.StartsWith("temp-") ? CabeceraTermica.Crear(ficha,color,13) : Ventana.Texto(ficha.Nombre,13));
        var valor=Ventana.Texto(lectura.Valor,29,color); valor.FontWeight=FontWeights.SemiBold; pila.Children.Add(valor);
        if(lectura.Detalle.Length>0) pila.Children.Add(Ventana.Texto(lectura.Detalle,12,"#BEC9D0"));
        return Ventana.Caja(pila,"#182024");
    }
}
