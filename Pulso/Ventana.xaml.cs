using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Forms = System.Windows.Forms;


namespace GermanPulso;

public partial class Ventana : Window
{
    Panel modelo = Panel.Cargar();
    readonly Dictionary<string, Flotante> flotantes = new();
    readonly List<Action> actualizaciones = new();
    readonly Dictionary<string, IndicadorBandeja> indicadores = new();
    readonly EscritorioWindows escritorioWindows;
    bool viendoEscritorio;
    readonly Forms.NotifyIcon principal = new();
    WindowState estadoAnterior = WindowState.Normal;
    readonly Forms.ContextMenuStrip menuBandeja = new();
    readonly DispatcherTimer reloj = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly Dictionary<string, Button> secciones = new();
    DateTime siguienteFondo;
    bool aplicandoFondo;
    bool fijadoEnBloqueo;
    bool modoNativoAnterior;
    DateTime proximaConsultaNativa;
    bool ModoNativo => fijadoEnBloqueo || modelo.PreferirNativo;
    string? ultimaLectura;
    string? errorFondo;


    string pagina = "Mis widgets";
    bool editandoSecciones;
    Border? origenArrastre;
    static readonly System.Windows.Input.Cursor manoAbierta = CargarCursor("ManoAbierta");
    static readonly System.Windows.Input.Cursor manoCerrada = CargarCursor("ManoCerrada");
    static System.Windows.Input.Cursor CargarCursor(string nombre)
    {
        using var recurso = Application.GetResourceStream(new Uri($"pack://application:,,,/Cursores/{nombre}.cur")).Stream;
        return new System.Windows.Input.Cursor(recurso, true);
    }
    bool salir;
    Process? lectorTermico;
    internal static SolidColorBrush Pincel(string color) => Paleta.Pincel(color);
    internal static TextBlock Texto(string s, double tam, string color = "#F4F6F7") => new() { Text=s, FontSize=tam, Foreground=Pincel(color), TextWrapping=TextWrapping.Wrap };
    internal static Button Boton(string texto, Action accion)
    {
        var boton = new Button { Content=texto };
        boton.Click += (_, _) => accion();
        return boton;
    }
    internal static Border Caja(UIElement hijo, string fondo = "#22282E") => new() { Background=Pincel(fondo), BorderBrush=Pincel("#373E44"), BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(12), Padding=new Thickness(18), Child=hijo };
    public Ventana()
    {
        Paleta.Aplicar(modelo.Tema);
        InitializeComponent();
        foreach (var (nombre, icono) in new[] { ("Mis widgets","\uECA5"), ("Escritorio","\uE770"), ("Bandeja","\uE74A"), ("Bloqueo","\uE72E"), ("Configuración","\uE713") })
        {
            var linea = new StackPanel { Orientation=Orientation.Horizontal };
            linea.Children.Add(new TextBlock { Text=icono, FontFamily=new FontFamily("Segoe Fluent Icons"), FontSize=17, Margin=new Thickness(0,0,12,0) });
            linea.Children.Add(Texto(nombre,14));
            var boton = Boton(nombre, () => Mostrar(nombre));
            boton.Content=linea;
            boton.HorizontalContentAlignment=HorizontalAlignment.Left;
            boton.BorderThickness=new Thickness(0);
            AutomationProperties.SetName(boton,nombre);
            Navegacion.Children.Add(boton);
            secciones[nombre]=boton;
        }
        menuBandeja.Items.Add("Abrir Germán Pulso", null, (_, _) => Abrir());
        menuBandeja.Items.Add("Widgets de escritorio", null, (_, _) => { Abrir(); Mostrar("Escritorio"); });
        menuBandeja.Items.Add("Configurar bandeja", null, (_, _) => { Abrir(); Mostrar("Bandeja"); });
        menuBandeja.Items.Add("Salir", null, (_, _) => Salir());
        principal.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        principal.Text="Germán Pulso";
        principal.ContextMenuStrip=menuBandeja;
        principal.MouseClick+=(_,e)=>{ if(e.Button==Forms.MouseButtons.Left) AlternarPanel(); };
        principal.Visible=true;
        StateChanged+=(_,_)=>{
            if(WindowState!=WindowState.Minimized) estadoAnterior=WindowState;
            else if(modelo.OcultarAlMinimizar) Hide();
        };
        Mostrar(pagina);
        reloj.Tick += async (_, _) => {
            Refrescar();
            reloj.Interval=TimeSpan.FromSeconds(1);
            if (!aplicandoFondo && DateTime.Now >= proximaConsultaNativa)
            {
                proximaConsultaNativa = DateTime.Now.AddSeconds(3);
                bool antes = fijadoEnBloqueo;
                fijadoEnBloqueo = DetectarFijacion();
                bool activar = ModoNativo && (!modoNativoAnterior || modelo.FondoAutomatico);
                modoNativoAnterior = ModoNativo;
                if (activar)
                {
                    aplicandoFondo = true;
                    try {
                        if (modelo.FondoAutomatico) { modelo.FondoAutomatico = false; modelo.Guardar(); }
                        foreach (var editor in OwnedWindows.OfType<FondoBloqueo>().ToList())
                            if (editor.IsEnabled) editor.DialogResult = false;
                        await FondoBloqueo.RestaurarFotoSiEsDePulso();
                    }
                    catch (Exception ex) { errorFondo = ex.Message; }
                    finally { aplicandoFondo = false; }
                }
                if (pagina == "Bloqueo" && (antes != fijadoEnBloqueo || activar)) Mostrar(pagina);
            }
            if(ModoNativo || !IsEnabled || !modelo.FondoAutomatico || aplicandoFondo || DateTime.Now < siguienteFondo) return;
            siguienteFondo=DateTime.Now.AddSeconds(1);
            var ficha=Panel.Catalogo.First(f => f.Id == modelo.Bloqueo);
            string clave=ficha.Id+modelo.Color(ficha)+modelo.LeerTarjeta(ficha.Id,DateTime.Now,true);
            if(clave == ultimaLectura) return;
            aplicandoFondo=true;
            try {
                await FondoBloqueo.Aplicar(FondoBloqueo.Dibujar(modelo,ficha));
                ultimaLectura=clave;
            } catch(Exception ex) {
                modelo.FondoAutomatico=false; modelo.Guardar(); errorFondo=ex.Message;
                if(pagina=="Bloqueo") Mostrar(pagina);
            } finally { aplicandoFondo=false; }
        };
        escritorioWindows = new EscritorioWindows(() => Dispatcher.BeginInvoke(ActualizarOrden));
        reloj.Start();
    }
    internal void Iniciar()
    {
        if (!modelo.IniciarEnBandeja) Show();
        foreach (var ficha in Panel.Catalogo.Where(f => modelo.Opciones(f.Id).Escritorio)
                     .OrderByDescending(f => modelo.Opciones(f.Id).X.HasValue && modelo.Opciones(f.Id).Y.HasValue))
            CrearFlotante(ficha);
        ActivarSensores();
    }
    void ActualizarYa()
    {
        modelo.LimpiarLecturas();
        CuotaCodex.SolicitarConsulta();
        foreach (var ficha in Panel.Catalogo) modelo.LeerTarjeta(ficha.Id, DateTime.Now);
        siguienteFondo=default;
        Refrescar();
        if (System.Threading.EventWaitHandle.TryOpenExisting(Panel.EventoActualizarProveedor, out var evento))
            using (evento) evento.Set();
    }
    void ActivarSensores()
    {
        try
        {
            if (lectorTermico is { HasExited: false }) return;
            lectorTermico?.Dispose();
            lectorTermico=null;
            string ejecutable=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,"../Sensores/Sensores.exe"));
            lectorTermico=Process.Start(new ProcessStartInfo(ejecutable,Environment.ProcessId.ToString()) {
                UseShellExecute=true, Verb="runas", WorkingDirectory=System.IO.Path.GetDirectoryName(ejecutable)!
            });
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) { }
        catch (Exception ex) { MessageBox.Show($"No se pudo activar la lectura de sensores. {ex.Message}"); }
    }
    void ActualizarOrden()
    {
        if (salir || flotantes.Count == 0) return;
        var activa = EscritorioWindows.GetForegroundWindow();
        if (activa == IntPtr.Zero) return;
        // Al arrastrar un widget el foco pasa al propio widget.
        if (!flotantes.Values.Any(f => f.Handle == activa))
            viendoEscritorio = EscritorioWindows.EstaActivo(activa);
        foreach (var flotante in flotantes.Values) flotante.ActualizarOrden(viendoEscritorio, activa);
    }
    void AlternarPanel()
    {
        if(OwnedWindows.Cast<Window>().FirstOrDefault(v=>v.IsVisible) is Window dialogo) { dialogo.Activate(); return; }
        if(IsVisible && WindowState!=WindowState.Minimized) Hide(); else Abrir();
    }
    internal void Abrir() { Show(); if (WindowState == WindowState.Minimized) WindowState=estadoAnterior; Activate(); }
    void Salir()
    {
        salir=true; reloj.Stop(); escritorioWindows.Dispose();
        foreach (var f in flotantes.Values) f.Close();
        foreach (var indicador in indicadores.Values) indicador.Dispose();
        var icono=principal.Icon; principal.Dispose(); icono?.Dispose();
        menuBandeja.Dispose();
        Application.Current.Shutdown();
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (salir) return;
        if (modelo.OcultarAlCerrar) { e.Cancel=true; Hide(); }
        else { e.Cancel=true; Dispatcher.BeginInvoke(Salir); }
    }
    internal void Guardar() { modelo.Guardar(); Refrescar(); }
    void Refrescar()
    {
        ActualizarOrden();
        foreach (var actualizar in actualizaciones) actualizar();
        foreach (var f in flotantes.Values) f.Actualizar();
        foreach (var ficha in Panel.Catalogo)
        {
            if (!modelo.IconosBandeja.Contains(ficha.Id))
            {
                if (indicadores.Remove(ficha.Id, out var anterior)) anterior.Dispose();
                continue;
            }
            if (!indicadores.TryGetValue(ficha.Id, out var indicador))
                indicadores[ficha.Id] = indicador = new IndicadorBandeja(menuBandeja, AlternarPanel);
            indicador.Actualizar(ficha, modelo);
        }
    }
    void Mostrar(string nombre, Ficha? seleccion = null)
    {
        if (nombre != "Mis widgets") editandoSecciones=false;
        Border? destacada = null;
        pagina=nombre;
        Titulo.Text=nombre == "Bloqueo" ? "Pantalla de bloqueo" : nombre;
        Descripcion.Text=nombre switch {
            "Mis widgets" when editandoSecciones => "Arrastrá un cuadro al lugar de otro. Cada movimiento se guarda automáticamente.",
            "Mis widgets" => "Elegí un widget para cambiar su aspecto y dónde verlo.",
            "Configuración" => "Personalizá Pulso y administrá tus datos.",
            "Escritorio" => "Activá tus widgets y arrastralos hasta donde los quieras.",
            "Bandeja" => "Marcá los widgets que querés ver en la bandeja. Cada uno tiene su propio ícono.",
            _ => "Elegí qué dato mostrar antes de iniciar sesión."
        };
        foreach (var (seccion, boton) in secciones) boton.Background=Pincel(seccion == nombre ? "#2E403E" : "#101418");
        Contenido.Children.Clear(); actualizaciones.Clear(); Desplazamiento.ScrollToTop();
        if (nombre != "Bloqueo" && nombre != "Configuración")
        {
            var acciones=new WrapPanel();
            acciones.Children.Add(Boton("Actualizar ya", ActualizarYa));
            var activar=Boton("Activar sensores", ActivarSensores);
            activar.HorizontalAlignment=HorizontalAlignment.Left;
            activar.ToolTip="Inicia el lector de temperaturas con permisos de administrador hasta que cierres Pulso.";
            acciones.Children.Add(activar);
            if (nombre == "Mis widgets")
                acciones.Children.Add(Boton(editandoSecciones ? "Listo" : "Editar secciones", () => {
                    editandoSecciones = !editandoSecciones;
                    Mostrar(nombre);
                }));
            Contenido.Children.Add(acciones);
        }
        if (nombre == "Mis widgets" || nombre == "Escritorio")
        {
            var grilla=new System.Windows.Controls.Primitives.UniformGrid { Columns=ActualWidth >= 1180 ? 3 : 2 };
            foreach (var f in nombre == "Mis widgets" ? modelo.SeccionesOrdenadas() : Panel.Catalogo)
            {
                var tarjeta = Tarjeta(f, nombre == "Escritorio");
                if (editandoSecciones) PrepararArrastre(tarjeta, f, grilla);
                if (f.Id == seleccion?.Id) destacada = tarjeta;
                grilla.Children.Add(tarjeta);
            }
            Contenido.Children.Add(grilla);
        }
        else if (nombre == "Bandeja") MostrarBandeja();
        else if(nombre=="Configuración") MostrarConfiguracion();
        else MostrarBloqueo();
        Refrescar();
        if (destacada != null && seleccion != null)
        {
            UpdateLayout();
            destacada.BringIntoView();
            ResaltarBorde(destacada, Pincel(modelo.Color(seleccion)));
        }
    }
    static void ResaltarBorde(Border tarjeta, SolidColorBrush acento)
    {
        var normal = (SolidColorBrush)tarjeta.BorderBrush;
        var pincel = normal.Clone();
        tarjeta.BorderBrush = pincel;
        var duracion = TimeSpan.FromMilliseconds(850);
        var color = new ColorAnimation(acento.Color, normal.Color, duracion) { RepeatBehavior = new RepeatBehavior(2) };
        var grosor = new ThicknessAnimation(new Thickness(3), new Thickness(1), duracion) {
            RepeatBehavior = new RepeatBehavior(2), FillBehavior = FillBehavior.Stop
        };
        color.Completed += (_, _) => {
            if (tarjeta.BorderBrush == pincel) tarjeta.BorderBrush = normal;
        };
        pincel.BeginAnimation(SolidColorBrush.ColorProperty, color);
        tarjeta.BeginAnimation(Border.BorderThicknessProperty, grosor);
    }
    void PrepararArrastre(Border tarjeta, Ficha ficha, System.Windows.Controls.Primitives.UniformGrid grilla)
    {
        tarjeta.Tag = ficha.Id;
        tarjeta.AllowDrop = true;
        tarjeta.Cursor = manoAbierta;
        Point agarre = default;
        void MoverVistaPrevia()
        {
            var cursor = Forms.Cursor.Position;
            var posicion = CapaArrastre.PointFromScreen(new Point(cursor.X, cursor.Y));
            Canvas.SetLeft(VistaArrastre, posicion.X - agarre.X);
            Canvas.SetTop(VistaArrastre, posicion.Y - agarre.Y);
        }
        tarjeta.GiveFeedback += (_, e) => {
            MoverVistaPrevia();
            e.UseDefaultCursors = false;
            System.Windows.Input.Mouse.SetCursor(manoCerrada);
            e.Handled = true;
        };
        Point? inicio = null;
        tarjeta.MouseLeftButtonDown += (_, e) => {
            tarjeta.Cursor = manoCerrada;
            inicio = e.GetPosition(grilla);
            agarre = e.GetPosition(tarjeta);
        };
        void Soltar()
        {
            inicio = null;
            tarjeta.Cursor = manoAbierta;
        }
        tarjeta.MouseLeftButtonUp += (_, _) => Soltar();
        tarjeta.MouseLeave += (_, _) => Soltar();
        tarjeta.MouseMove += (_, e) => {
            if (inicio is not Point punto || e.LeftButton != System.Windows.Input.MouseButtonState.Pressed) return;
            var distancia = e.GetPosition(grilla) - punto;
            if (Math.Abs(distancia.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(distancia.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            inicio = null;
            VistaArrastre.Width = tarjeta.ActualWidth;
            VistaArrastre.Height = tarjeta.ActualHeight;
            VistaArrastre.Fill = new VisualBrush(tarjeta);
            MoverVistaPrevia();
            VistaArrastre.Visibility = Visibility.Visible;
            origenArrastre = tarjeta;
            try { DragDrop.DoDragDrop(tarjeta, new DataObject("Pulso.Seccion", ficha.Id), DragDropEffects.Move); }
            finally {
                VistaArrastre.Visibility = Visibility.Collapsed;
                VistaArrastre.Fill = null;
                origenArrastre = null;
                Soltar();
            }
        };
        tarjeta.DragOver += (_, e) => {
            e.Effects = origenArrastre != null ? DragDropEffects.Move : DragDropEffects.None;
            if (origenArrastre != null)
            {
                var y = e.GetPosition(Desplazamiento).Y;
                if (y < 40) Desplazamiento.LineUp();
                else if (y > Desplazamiento.ActualHeight - 40) Desplazamiento.LineDown();
                if (origenArrastre != tarjeta) tarjeta.BorderBrush = Pincel("#7ADFCC");
            }
            e.Handled = true;
        };
        tarjeta.DragLeave += (_, _) => tarjeta.BorderBrush = Pincel("#373E44");
        tarjeta.Drop += (_, e) => {
            tarjeta.BorderBrush = Pincel("#373E44");
            if (origenArrastre == null || origenArrastre == tarjeta) return;
            int destino = grilla.Children.IndexOf(tarjeta);
            grilla.Children.Remove(origenArrastre);
            grilla.Children.Insert(destino, origenArrastre);
            modelo.OrdenSecciones = grilla.Children.Cast<Border>().Select(caja => (string)caja.Tag).ToList();
            modelo.Guardar();
            e.Handled = true;
        };
    }
    Border Tarjeta(Ficha f, bool escritorio)
    {
        var columna=new StackPanel();
        bool termico = f.Id.StartsWith("temp-");
        if (termico) columna.Children.Add(CabeceraTermica.Crear(f,modelo.Color(f),16));
        else
        {
            var cabecera=new DockPanel();
            var icono=Texto(f.Icono,20,modelo.Color(f)); icono.FontFamily=new FontFamily("Segoe Fluent Icons"); icono.Margin=new Thickness(0,0,10,0);
            cabecera.Children.Add(icono);
            cabecera.Children.Add(Texto(f.Grupo,11,"#B8C4C8"));
            columna.Children.Add(cabecera);
        }
        var valor=Texto("",27,modelo.Color(f)); valor.FontWeight=FontWeights.SemiBold; valor.Height=41; valor.TextTrimming=TextTrimming.CharacterEllipsis; valor.TextWrapping=TextWrapping.NoWrap; valor.Margin=new Thickness(0,14,0,0);
        columna.Children.Add(valor);
        var detalle=Texto("",12,"#B8C4C8"); detalle.TextTrimming=TextTrimming.CharacterEllipsis; detalle.TextWrapping=f.Id == "codex" ? TextWrapping.Wrap : TextWrapping.NoWrap;
        columna.Children.Add(detalle);
        actualizaciones.Add(() => { var lectura=modelo.LeerTarjeta(f.Id,DateTime.Now); valor.Text=lectura.Valor; detalle.Text=lectura.Detalle; });
        var pie=new DockPanel { Margin=new Thickness(0,18,0,0) };
        var accion=Boton(escritorio ? modelo.Opciones(f.Id).Escritorio ? "Quitar" : "Agregar" : "Editar", () => {
            if(escritorio) Alternar(f); else Editar(f);
        });
        AutomationProperties.SetName(accion,$"{accion.Content} {f.Nombre}");
        if (editandoSecciones)
        {
            accion.Visibility = Visibility.Collapsed;
            var mano = Texto("✋", 22, modelo.Color(f));
            mano.FontFamily = new FontFamily("Segoe UI Symbol");
            mano.ToolTip = $"Arrastrar {f.Nombre}";
            AutomationProperties.SetName(mano, $"Arrastrar {f.Nombre}");
            DockPanel.SetDock(mano, Dock.Right);
            pie.Children.Add(mano);
            pie.LastChildFill = !termico;
        }
        accion.Margin=new Thickness(4,0,0,0); DockPanel.SetDock(accion,Dock.Right); pie.Children.Add(accion);
        if(escritorio)
        {
            var editar=Boton("Editar",()=>Editar(f)); AutomationProperties.SetName(editar,$"Editar {f.Nombre}");
            DockPanel.SetDock(editar,Dock.Right); pie.Children.Add(editar);
        }
        if (escritorio && modelo.Opciones(f.Id).Escritorio)
        {
            var ubicar=Boton("Ubicar", () => { if (flotantes.TryGetValue(f.Id,out var ventana)) Ubicar(ventana,true); });
            AutomationProperties.SetName(ubicar,$"Ubicar {f.Nombre}");
            DockPanel.SetDock(ubicar,Dock.Right); pie.Children.Add(ubicar);
        }
        if (!termico) { var nombre=Texto(f.Nombre,14); nombre.VerticalAlignment=VerticalAlignment.Center; pie.Children.Add(nombre); }
        columna.Children.Add(pie);
        var caja=Caja(columna); caja.Margin=new Thickness(0,0,10,10); return caja;
    }
    void Editar(Ficha f, bool bloqueo=false)
    {
        var dialogo=new Editor(modelo,f,bloqueo) { Owner=this };
        if(dialogo.ShowDialog() == true)
        {
            if(modelo.Opciones(f.Id).Escritorio && !flotantes.ContainsKey(f.Id)) CrearFlotante(f);
            if(!modelo.Opciones(f.Id).Escritorio && flotantes.Remove(f.Id,out var anterior)) anterior.Close();
            modelo.Guardar(); Mostrar(pagina);
        }
    }
    void CrearFlotante(Ficha f)
    {
        var ventana=new Flotante(modelo,f,() => modelo.Guardar(),() => Alternar(f),() => { Abrir(); Editar(f); });
        ventana.Seleccionado += () => { Abrir(); Mostrar("Mis widgets", f); };
        flotantes[f.Id]=ventana; ventana.Actualizar(); ventana.Show(); ActualizarOrden(); ventana.UpdateLayout();
        var p=modelo.Opciones(f.Id);
        if (!p.X.HasValue || !p.Y.HasValue) Ubicar(ventana,false);
    }
    void Ubicar(Flotante ventana, bool recordar)
    {
        var area=SystemParameters.WorkArea;
        double ancho=ventana.ActualWidth, alto=ventana.ActualHeight;
        var ocupados=flotantes.Values.Where(v => v!=ventana && v.IsVisible)
            .Select(v => new Rect(v.Left,v.Top,v.ActualWidth,v.ActualHeight)).ToList();
        if (IsVisible && WindowState!=WindowState.Minimized)
        {
            var marco=WindowState==WindowState.Maximized ? area : new Rect(Left,Top,ActualWidth,ActualHeight);
            ocupados.Add(marco);
        }
        var mejor=new Point(Math.Max(area.Left,area.Right-ancho-18),area.Top+18);
        double minimo=double.MaxValue;
        for (double x=mejor.X; x>=area.Left; x-=ancho+10)
        {
            for (double y=area.Top+18; y+alto<=area.Bottom; y+=alto+10)
            {
                var candidato=new Rect(x,y,ancho,alto);
                double solapamiento=0;
                foreach (var ocupado in ocupados)
                {
                    var interseccion=Rect.Intersect(candidato,ocupado);
                    if (!interseccion.IsEmpty) solapamiento+=interseccion.Width*interseccion.Height;
                }
                if (solapamiento<minimo) { minimo=solapamiento; mejor=new Point(x,y); }
                if (minimo==0) break;
            }
            if (minimo==0) break;
        }
        ventana.Left=mejor.X; ventana.Top=mejor.Y;
        ventana.Activate();
        if (recordar)
        {
            var p=modelo.Opciones(flotantes.First(par => par.Value==ventana).Key);
            p.X=ventana.Left; p.Y=ventana.Top; modelo.Guardar();
        }
    }
    void Alternar(Ficha f)
    {
        var p=modelo.Opciones(f.Id);
        p.Escritorio=!p.Escritorio;
        if(p.Escritorio) CrearFlotante(f);
        else if(flotantes.Remove(f.Id,out var ventana)) ventana.Close();
        modelo.Guardar(); Mostrar(pagina);
    }
    void MostrarBandeja()
    {
        var lista = new StackPanel();
        foreach (var ficha in Panel.Catalogo)
        {
            var opcion = new CheckBox { Content=ficha.Nombre, IsChecked=modelo.IconosBandeja.Contains(ficha.Id), Margin=new Thickness(0,5,0,0) };
            void CambiarSeleccion(object sender, RoutedEventArgs e)
            {
                if (opcion.IsChecked == true) modelo.IconosBandeja.Add(ficha.Id);
                else modelo.IconosBandeja.Remove(ficha.Id);
                Guardar();
            }
            opcion.Checked += CambiarSeleccion;
            opcion.Unchecked += CambiarSeleccion;
            lista.Children.Add(opcion);
            var dato = Texto("", 12, "#B8C4C8");
            dato.Margin = new Thickness(30,0,0,8);
            lista.Children.Add(dato);
            actualizaciones.Add(() => dato.Text = modelo.Leer(ficha.Id, DateTime.Now).Valor);
        }
        Contenido.Children.Add(Caja(lista));
    }

    static bool DetectarFijacion()
    {
        // En Windows 11 el host de bloqueo guarda las posiciones por id de instancia.
        // La carpeta del proveedor permite distinguir esos ids de los de otros widgets.
        const string bloqueo = @"Software\Microsoft\Windows\CurrentVersion\Lock Screen";
        const string posiciones = @"Software\Microsoft\Windows\CurrentVersion\Dsh\Widgets\Properties\3A44A231-7D1F-4DF3-A8C0-465BEBA4664A";
        try {
            using var ajustes = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(bloqueo);
            if (ajustes?.GetValue("LockScreenWidgetsEnabled") is 0) return false;
            using var host = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(posiciones);
            if (host == null) return false;
            var paquete = Windows.ApplicationModel.Package.Current.Id.FamilyName;
            var sesiones = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Packages\Microsoft.WidgetsPlatformRuntime_8wekyb3d8bbwe\LocalState\WidgetSessions",
                paquete + "!Pulso!!PulsoPersonal");
            return host.GetSubKeyNames().Any(id => Guid.TryParse(id, out _) &&
                System.IO.File.Exists(System.IO.Path.Combine(sesiones, id + ".dat")));
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.SecurityException) { return false; }
    }

    void MostrarBloqueo()
    {
        var columna=new StackPanel();
        columna.Children.Add(Texto("Widget de bloqueo",20));
        var lista=new ComboBox { Margin=new Thickness(0,12,0,14), HorizontalAlignment=HorizontalAlignment.Left, MinWidth=210, DisplayMemberPath="Nombre", SelectedValuePath="Id", ItemsSource=Panel.Catalogo, SelectedValue=modelo.Bloqueo };
        AutomationProperties.SetName(lista,"Contenido del bloqueo");
        columna.Children.Add(lista);
        var previa = new StackPanel();
        var titulo = Texto("",13);
        previa.Children.Add(titulo);
        var vista = Texto("",27);
        vista.FontWeight = FontWeights.SemiBold;
        previa.Children.Add(vista);
        var detalle=Texto("",12,"#B8C4C8"); previa.Children.Add(detalle);
        var tarjeta = Caja(previa, "#182024");
        tarjeta.HorizontalAlignment = HorizontalAlignment.Left;
        tarjeta.Width = 290;
        tarjeta.Margin = new Thickness(0,0,0,10);
        columna.Children.Add(tarjeta);
        actualizaciones.Add(() => {
            var ficha=Panel.Catalogo.FirstOrDefault(x => x.Id == modelo.Bloqueo) ?? Panel.Catalogo[1];
            var lectura=modelo.LeerTarjeta(ficha.Id,DateTime.Now,true);
            titulo.Text = ficha.Nombre;
            titulo.Visibility = modelo.TituloNativo && !lectura.SoloTexto ? Visibility.Visible : Visibility.Collapsed;
            detalle.Visibility = modelo.DetalleNativo && lectura.Detalle.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            vista.FontSize = modelo.TamanoNativo switch { "Chico" => 20, "Grande" => 32, _ => 27 };
            titulo.TextAlignment = vista.TextAlignment = detalle.TextAlignment = modelo.AlineacionNativa switch {
                "Centro" => TextAlignment.Center, "Derecha" => TextAlignment.Right, _ => TextAlignment.Left
            };
            vista.Text=lectura.Valor; vista.Foreground=Pincel(modelo.Color(ficha)); detalle.Text=lectura.Detalle;
        });
        lista.SelectionChanged+=(_,_) => { if(lista.SelectedValue is string id) { modelo.Bloqueo=id; Guardar(); } };
        var formato = new WrapPanel { Margin = new Thickness(0,0,0,8) };
        void Selector(string etiqueta, string[] opciones, string valor, Action<string> cambiar)
        {
            formato.Children.Add(Texto(etiqueta,14));
            var selector = new ComboBox { ItemsSource = opciones, SelectedItem = valor, Margin = new Thickness(6,0,14,0) };
            AutomationProperties.SetName(selector, etiqueta);
            selector.SelectionChanged += (_, _) => { if (selector.SelectedItem is string opcion) { cambiar(opcion); Guardar(); } };
            formato.Children.Add(selector);
        }
        Selector("Tamaño del valor", ["Chico","Normal","Grande"], modelo.TamanoNativo, v => modelo.TamanoNativo = v);
        Selector("Alineación", ["Izquierda","Centro","Derecha"], modelo.AlineacionNativa, v => modelo.AlineacionNativa = v);
        void Casilla(string nombre, bool valor, Action<bool> cambiar)
        {
            var casilla = new CheckBox { Content = nombre, IsChecked = valor, Margin = new Thickness(0,0,12,0) };
            casilla.Click += (_, _) => { cambiar(casilla.IsChecked == true); Guardar(); };
            formato.Children.Add(casilla);
        }
        Casilla("Título", modelo.TituloNativo, v => modelo.TituloNativo = v);
        Casilla("Detalle", modelo.DetalleNativo, v => modelo.DetalleNativo = v);
        columna.Children.Add(formato);
        columna.Children.Add(Boton("Personalizar tarjeta nativa",()=>Editar(Panel.Catalogo.First(f=>f.Id==modelo.Bloqueo),true)));
        var guia=Texto("Windows adapta el acento al tema y organiza las tarjetas. En Configuración de Windows, abrí los widgets de pantalla de bloqueo, elegí Agregar widget y seleccioná Germán Pulso. El contenido elegido será visible con el equipo bloqueado.",14,"#BDC8CE");
        guia.Margin=new Thickness(0,20,0,12); columna.Children.Add(guia);
        var abrir=Boton("Abrir configuración de bloqueo",() => Process.Start(new ProcessStartInfo("ms-settings:lockscreen") { UseShellExecute=true }));
        abrir.HorizontalAlignment=HorizontalAlignment.Left; columna.Children.Add(abrir);
        var nativo = new CheckBox { Content = fijadoEnBloqueo ? "Widget nativo fijado en el bloqueo" : "Usar el widget nativo de Windows",
            IsChecked = ModoNativo, IsEnabled = !fijadoEnBloqueo, Margin = new Thickness(0,10,0,8) };
        nativo.Click += (_, _) => {
            modelo.PreferirNativo = nativo.IsChecked == true;
            modelo.Guardar();
            proximaConsultaNativa = default;
            Mostrar(pagina);
        };
        columna.Children.Add(nativo);
        var fondo=Boton("Editar diseño del bloqueo…",() => {
            var seleccion=Panel.Catalogo.First(f => f.Id == modelo.Bloqueo);
            try { FondoBloqueo.ConservarFoto(); }
            catch(Exception ex) { MessageBox.Show(this,$"No se pudo recuperar tu foto de bloqueo. {ex.Message}"); return; }
            if(new FondoBloqueo(modelo,seleccion) { Owner=this }.ShowDialog()==true)
            { siguienteFondo=DateTime.Now.AddSeconds(1); errorFondo=null; Mostrar(pagina); }
        });
        fondo.IsEnabled = !ModoNativo; fondo.HorizontalAlignment=HorizontalAlignment.Left; columna.Children.Add(fondo);
        if(!ModoNativo && modelo.FondoAutomatico) columna.Children.Add(Boton("Detener actualización del fondo",() => { modelo.FondoAutomatico=false; modelo.Guardar(); Mostrar(pagina); }));
        if(errorFondo!=null) columna.Children.Add(Texto($"Se detuvo la actualización del fondo. {errorFondo}",13));
        Contenido.Children.Add(Caja(columna));
    }
}
