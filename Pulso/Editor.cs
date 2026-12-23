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
    readonly ContentControl vista=new();
    readonly TextBox texto = new() { MaxLength=140 };
    readonly DatePicker fecha = new();
    readonly CheckBox hora = new() { Content="Usar formato de 24 horas" };
    readonly CheckBox escritorio = new() { Content="Mostrar en el escritorio" };
    readonly CheckBox encima = new() { Content="Mantener sobre otras ventanas" };
    readonly ComboBox escala = new() { ItemsSource=new int[] { 240,290,360 }, MinWidth=120, HorizontalAlignment=HorizontalAlignment.Left };
    public Editor(Panel modelo, Ficha ficha, bool bloqueo=false)
    {
        Title=$"Editar {ficha.Nombre}"; Width=445; Height=630; MinHeight=400; MinWidth=350;
        WindowStartupLocation=WindowStartupLocation.CenterOwner; Background=Ventana.Pincel("#171B20");
        var raiz=new DockPanel { Margin=new Thickness(24) };
        var p=modelo.Opciones(ficha.Id);
        string color=modelo.Color(ficha);
        string tipoEscritorio=p.TipoEscritorio, tipoBloqueo=p.TipoBloqueo;
        var borrador=new Panel { Nota=modelo.Nota, Evento=modelo.Evento, Fecha=modelo.Fecha, Hora24=modelo.Hora24 };
        borrador.Opciones(ficha.Id=="presupuesto" ? "codex" : ficha.Id).IntervaloSegundos=modelo.Intervalo(ficha.Id);
        var intervalo=new TextBox { Text=modelo.Intervalo(ficha.Id).ToString(), MaxLength=5, Width=110, HorizontalAlignment=HorizontalAlignment.Left };
        AutomationProperties.SetName(intervalo,"Intervalo en segundos");
        var tipos=TiposWidget.De(ficha.Id).ToArray();
        var destino=new ComboBox { ItemsSource=new[] {"Escritorio","Pantalla de bloqueo"}, SelectedIndex=bloqueo ? 1 : 0 };
        AutomationProperties.SetName(destino,"Destino del tipo");
        string TipoActual() => destino.SelectedIndex==1 ? tipoBloqueo : tipoEscritorio;
        var tipoVisible=Ventana.Texto("",14);
        var margen=Ventana.Texto("",21,color);
        var proyeccion=Ventana.Texto("",13,"#BEC9D0");
        (Lectura?,string?) previa=(null,null);
        var elegir=Ventana.Boton("Elegir tipo…",() => {
            var selector=new SelectorTipos(ficha,tipos,TipoActual(),color,t=>borrador.Leer(ficha.Id,DateTime.Now,t)) { Owner=this };
            if(selector.ShowDialog()==true)
            {
                if(destino.SelectedIndex==1) tipoBloqueo=selector.Elegido; else tipoEscritorio=selector.Elegido;
                ActualizarVista();
            }
        });

        void ActualizarVista()
        {
            if(ficha.Id is "nota" or "cuenta" or "reloj") borrador.LimpiarLecturas();
            var tipo=TipoActual();
            tipoVisible.Text=tipos.FirstOrDefault(t=>t.Id==tipo)?.Nombre ?? "Clásico";
            var lectura=borrador.Leer(ficha.Id,DateTime.Now,tipo);
            if(ficha.Id=="codex")
            {
                var plan=CuotaCodex.LeerPresupuesto(DateTimeOffset.Now, true);
                margen.Text=plan.Valor;
                margen.Foreground=Ventana.Pincel(color);
                proyeccion.Text=plan.Detalle;
            }
            if(previa==(lectura,color)) return;
            previa=(lectura,color);
            vista.Content=SelectorTipos.Muestra(ficha,lectura,color);
        }
        var acciones=new StackPanel { Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right };
        DockPanel.SetDock(acciones,Dock.Bottom); raiz.Children.Add(acciones);
        var cancelar=Ventana.Boton("Cancelar",() => DialogResult=false); cancelar.IsCancel=true; acciones.Children.Add(cancelar);
        var guardar=Ventana.Boton("Guardar",() => {
            if(ficha.Id=="cuenta" && (fecha.SelectedDate == null || string.IsNullOrWhiteSpace(texto.Text))) { MessageBox.Show(this,"Ingresá un nombre y una fecha para el evento."); return; }
            if(!int.TryParse(intervalo.Text,out int segundos) || segundos is <1 or >86400)
            { MessageBox.Show(this,"Ingresá un intervalo entre 1 y 86400 segundos."); intervalo.Focus(); return; }
            if(ficha.Id!="presupuesto") p.IntervaloSegundos=segundos;
            modelo.LimpiarLecturas();
            p.TipoEscritorio=tipoEscritorio; p.TipoBloqueo=tipoBloqueo;
            p.Acento=color; p.Ancho=(int)escala.SelectedItem; p.Escritorio=escritorio.IsChecked == true; p.Encima=encima.IsChecked == true;
            if(ficha.Id=="nota") modelo.Nota=texto.Text.Trim();
            if(ficha.Id=="cuenta") { modelo.Evento=texto.Text.Trim(); modelo.Fecha=fecha.SelectedDate!.Value; }
            if(ficha.Id=="reloj") modelo.Hora24=hora.IsChecked == true;
            DialogResult=true;
        });
        guardar.IsDefault=true; acciones.Children.Add(guardar);
        raiz.Children.Add(new ScrollViewer { Content=formulario, VerticalScrollBarVisibility=ScrollBarVisibility.Auto });
        formulario.Children.Add(ficha.Id.StartsWith("temp-") ? CabeceraTermica.Crear(ficha,color,22) : Ventana.Texto(ficha.Nombre,28));
        vista.Width=p.Ancho; vista.HorizontalAlignment=HorizontalAlignment.Left; vista.HorizontalContentAlignment=HorizontalAlignment.Stretch; vista.Margin=new Thickness(0,12,8,4); formulario.Children.Add(vista);
        if(ficha.Id=="codex")
        {
            var plan=new StackPanel();
            plan.Children.Add(Ventana.Texto("Presupuesto diario estimado",15));
            margen.FontWeight=FontWeights.SemiBold;
            plan.Children.Add(margen);
            plan.Children.Add(proyeccion);
            var ayuda=Ventana.Texto("Se reparte la cuota semanal en jornadas de 24 h. El límite de 5 h se aplica por separado.",12,"#B8C4C8");
            ayuda.Margin=new Thickness(0,8,0,0);
            plan.Children.Add(ayuda);
            formulario.Children.Add(Ventana.Caja(plan));
        }
        Etiqueta("Tipos");
        formulario.Children.Add(destino);
        var fila=new DockPanel { Margin=new Thickness(0,8,0,0) };
        DockPanel.SetDock(elegir,Dock.Right); fila.Children.Add(elegir); fila.Children.Add(tipoVisible); formulario.Children.Add(fila);
        destino.SelectionChanged+=(_,_)=>ActualizarVista();
        ActualizarVista();
        var refresco=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromSeconds(1) };
        refresco.Tick+=(_,_)=> { if(IsVisible && IsEnabled) ActualizarVista(); };
        Loaded+=(_,_)=>refresco.Start(); Closed+=(_,_)=>refresco.Stop();
        if(ficha.Id=="presupuesto") Etiqueta("Se actualiza junto con Consumo de Codex.");
        else
        {
            Etiqueta("Actualizar cada (segundos)");
            formulario.Children.Add(intervalo);
        }
        Etiqueta("Color de acento");
        var colores=new WrapPanel();
        string[] nombres=["Menta","Lavanda","Azul","Durazno","Ámbar","Rosa"];
        for(int i=0;i<Panel.Colores.Length;i++)
        {
            string valor=Panel.Colores[i];
            var b=new RadioButton { Content=nombres[i], Foreground=Ventana.Pincel(valor), Margin=new Thickness(0,0,12,5), IsChecked=color==valor };
            b.Checked+=(_,_) => { color=valor; ActualizarVista(); };
            colores.Children.Add(b);
        }
        formulario.Children.Add(colores);
        if(ficha.Id=="reloj")
        {
            hora.IsChecked=modelo.Hora24; formulario.Children.Add(hora);
            hora.Click+=(_,_) => { borrador.Hora24=hora.IsChecked==true; ActualizarVista(); };
        }
        if(ficha.Id=="nota" || ficha.Id=="cuenta")
        {
            string etiqueta=ficha.Id=="nota" ? "Texto de la nota" : "Nombre del evento";
            Etiqueta(etiqueta); AutomationProperties.SetName(texto,etiqueta);
            texto.Text=ficha.Id=="nota" ? modelo.Nota : modelo.Evento;
            formulario.Children.Add(texto);
            if(ficha.Id=="nota") texto.TextChanged+=(_,_) => { borrador.Nota=texto.Text; ActualizarVista(); };
            else { texto.TextChanged+=(_,_)=>{borrador.Evento=texto.Text; ActualizarVista();}; fecha.SelectedDateChanged+=(_,_)=>{borrador.Fecha=fecha.SelectedDate ?? modelo.Fecha; ActualizarVista();}; Etiqueta("Fecha del evento"); fecha.SelectedDate=modelo.Fecha; AutomationProperties.SetName(fecha,"Fecha del evento"); formulario.Children.Add(fecha); }
        }
        Etiqueta("Ventana de escritorio");
        escritorio.IsChecked=p.Escritorio; encima.IsChecked=p.Encima;
        formulario.Children.Add(escritorio); formulario.Children.Add(encima);
        Etiqueta("Ancho del widget"); escala.SelectedItem=escala.Items.Cast<int>().Contains(p.Ancho) ? p.Ancho : 290;
        escala.SelectionChanged+=(_,_)=>{ if(escala.SelectedItem is int ancho) vista.Width=ancho; };
        AutomationProperties.SetName(escala,"Ancho del widget"); formulario.Children.Add(escala);
        Content=raiz;
    }
    void Etiqueta(string nombre)
    {
        var etiqueta=Ventana.Texto(nombre,14,"#C3CFD3"); etiqueta.Margin=new Thickness(0,14,0,6); formulario.Children.Add(etiqueta);
    }
}
