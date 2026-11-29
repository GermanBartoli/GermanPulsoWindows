using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace GermanPulso;

public sealed class Editor : Window
{
    readonly StackPanel formulario = new();
    readonly TextBlock vista;
    readonly TextBox texto = new() { MaxLength=140 };
    readonly DatePicker fecha = new();
    readonly CheckBox hora = new() { Content="Usar formato de 24 horas" };
    readonly CheckBox escritorio = new() { Content="Mostrar en el escritorio" };
    readonly CheckBox encima = new() { Content="Mantener sobre otras ventanas" };
    readonly ComboBox escala = new() { ItemsSource=new int[] { 240,290,360 }, MinWidth=120, HorizontalAlignment=HorizontalAlignment.Left };
    public Editor(Panel modelo, Ficha ficha)
    {
        Title=$"Editar {ficha.Nombre}"; Width=445; Height=630; MinHeight=400; MinWidth=350;
        WindowStartupLocation=WindowStartupLocation.CenterOwner; Background=Ventana.Pincel("#171B20");
        var raiz=new DockPanel { Margin=new Thickness(24) };
        var p=modelo.Opciones(ficha.Id);
        string color=modelo.Color(ficha);
        var acciones=new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right };
        DockPanel.SetDock(acciones,Dock.Bottom); raiz.Children.Add(acciones);
        var cancelar=Ventana.Boton("Cancelar",() => DialogResult=false); cancelar.IsCancel=true; acciones.Children.Add(cancelar);
        var guardar=Ventana.Boton("Guardar",() => {
            if(ficha.Id=="cuenta" && (fecha.SelectedDate == null || string.IsNullOrWhiteSpace(texto.Text))) { MessageBox.Show(this,"Ingresá un nombre y una fecha para el evento."); return; }
            p.Acento=color; p.Ancho=(int)escala.SelectedItem; p.Escritorio=escritorio.IsChecked == true; p.Encima=encima.IsChecked == true;
            if(ficha.Id=="nota") modelo.Nota=texto.Text.Trim();
            if(ficha.Id=="cuenta") { modelo.Evento=texto.Text.Trim(); modelo.Fecha=fecha.SelectedDate!.Value; }
            if(ficha.Id=="reloj") modelo.Hora24=hora.IsChecked == true;
            DialogResult=true;
        });
        guardar.IsDefault=true; acciones.Children.Add(guardar);
        raiz.Children.Add(new ScrollViewer { Content=formulario, VerticalScrollBarVisibility=ScrollBarVisibility.Auto });
        formulario.Children.Add(ficha.Id.StartsWith("temp-") ? CabeceraTermica.Crear(ficha,color,22) : Ventana.Texto(ficha.Nombre,28));
        vista=Ventana.Texto(modelo.Leer(ficha.Id,DateTime.Now).Valor,23,color); vista.MaxHeight=100;
        var caja=Ventana.Caja(vista); caja.Margin=new Thickness(0,12,8,4); formulario.Children.Add(caja);
        Etiqueta("Color de acento");
        var colores=new WrapPanel();
        string[] nombres=["Menta","Lavanda","Azul","Durazno","Ámbar","Rosa"];
        for(int i=0;i<Panel.Colores.Length;i++)
        {
            string valor=Panel.Colores[i];
            var b=new RadioButton { Content=nombres[i], Foreground=Ventana.Pincel(valor), Margin=new Thickness(0,0,12,5), IsChecked=color==valor };
            b.Checked+=(_,_) => { color=valor; vista.Foreground=Ventana.Pincel(valor); };
            colores.Children.Add(b);
        }
        formulario.Children.Add(colores);
        if(ficha.Id=="reloj")
        {
            hora.IsChecked=modelo.Hora24; formulario.Children.Add(hora);
            hora.Click+=(_,_) => vista.Text=DateTime.Now.ToString(hora.IsChecked == true ? "HH:mm" : "hh:mm tt");
        }
        if(ficha.Id=="nota" || ficha.Id=="cuenta")
        {
            string etiqueta=ficha.Id=="nota" ? "Texto de la nota" : "Nombre del evento";
            Etiqueta(etiqueta); AutomationProperties.SetName(texto,etiqueta);
            texto.Text=ficha.Id=="nota" ? modelo.Nota : modelo.Evento;
            formulario.Children.Add(texto);
            if(ficha.Id=="nota") texto.TextChanged+=(_,_) => vista.Text=string.IsNullOrWhiteSpace(texto.Text) ? "Sin nota" : texto.Text;
            else { Etiqueta("Fecha del evento"); fecha.SelectedDate=modelo.Fecha; AutomationProperties.SetName(fecha,"Fecha del evento"); formulario.Children.Add(fecha); }
        }
        Etiqueta("Ventana de escritorio");
        escritorio.IsChecked=p.Escritorio; encima.IsChecked=p.Encima;
        formulario.Children.Add(escritorio); formulario.Children.Add(encima);
        Etiqueta("Ancho del widget"); escala.SelectedItem=escala.Items.Cast<int>().Contains(p.Ancho) ? p.Ancho : 290;
        AutomationProperties.SetName(escala,"Ancho del widget"); formulario.Children.Add(escala);
        Content=raiz;
    }
    void Etiqueta(string nombre)
    {
        var etiqueta=Ventana.Texto(nombre,14,"#C3CFD3"); etiqueta.Margin=new Thickness(0,14,0,6); formulario.Children.Add(etiqueta);
    }
}
