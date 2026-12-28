using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using Microsoft.Win32;
using Windows.ApplicationModel;

namespace GermanPulso;

public partial class Ventana
{
    sealed record Respaldo(int Version,Panel Ajustes);
    void MostrarConfiguracion()
    {
        StackPanel Grupo(string nombre)
        {
            var grupo=new StackPanel();
            var titulo=Texto(nombre,20);
            titulo.Margin=new Thickness(0,0,0,12);
            grupo.Children.Add(titulo);
            var caja=Caja(grupo);
            caja.Margin=new Thickness(0,0,0,12);
            Contenido.Children.Add(caja);
            return grupo;
        }
        var apariencia=Grupo("Apariencia");
        var temas=new ComboBox { ItemsSource=new[]{"Oscuro","Claro"}, SelectedItem=modelo.Tema, Width=180, HorizontalAlignment=HorizontalAlignment.Left };
        AutomationProperties.SetName(temas,"Tema");
        temas.SelectionChanged+=(_,_)=>{
            if(temas.SelectedItem is not string tema) return;
            modelo.Tema=tema;
            modelo.Guardar();
            Paleta.Aplicar(tema);
            ultimaLectura=null;
        };
        apariencia.Children.Add(temas);
        ConfigurarInicio(Grupo("Inicio con Windows"));
        var bandeja=Grupo("Barra de tareas");
        void Opcion(string nombre,bool activa,Action<bool> cambiar)
        {
            var casilla=new CheckBox { Content=nombre, IsChecked=activa, Margin=new Thickness(0,0,0,8) };
            casilla.Click+=(_,_)=>{ cambiar(casilla.IsChecked==true); modelo.Guardar(); };
            bandeja.Children.Add(casilla);
        }
        Opcion("Iniciar Pulso en la bandeja, con el panel oculto",modelo.IniciarEnBandeja,v=>modelo.IniciarEnBandeja=v);
        Opcion("Mantener Pulso en la bandeja al cerrar con la cruz",modelo.OcultarAlCerrar,v=>modelo.OcultarAlCerrar=v);
        Opcion("Ocultar el panel en la bandeja al minimizar",modelo.OcultarAlMinimizar,v=>modelo.OcultarAlMinimizar=v);
        bandeja.Children.Add(Texto("Un clic en el ícono abre el panel y otro lo oculta. Con clic derecho podés salir.",13,"#B8C4C8"));
        var datos=Grupo("Datos y backup");
        datos.Children.Add(Texto("El backup guarda tus widgets, sus posiciones y preferencias.",14));
        var fila=new WrapPanel { Margin=new Thickness(0,9,0,0) };
        datos.Children.Add(fila);
        void Accion(string nombre,Action ejecutar)
        {
            fila.Children.Add(Boton(nombre,()=>{
                try { ejecutar(); }
                catch(Exception ex) { MessageBox.Show(this,ex.Message,nombre); }
            }));
        }
        Accion("Crear backup",()=>{
            var archivo=new SaveFileDialog { Filter="Backup de Pulso (*.json)|*.json", FileName=$"Pulso-{DateTime.Today:yyyy-MM-dd}.json" };
            if(archivo.ShowDialog(this)==true) File.WriteAllText(archivo.FileName,JsonSerializer.Serialize(new Respaldo(1,modelo),new JsonSerializerOptions { WriteIndented=true }));
        });
        Accion("Importar backup",Importar);
        Accion("Abrir carpeta de datos",()=>{
            modelo.Guardar();
            var carpeta=Path.GetDirectoryName(Panel.Ruta)!;
            try {
                var local=Path.Combine(Windows.Storage.ApplicationData.Current.LocalCacheFolder.Path,"Local","GermanPulso");
                if(Directory.Exists(local)) carpeta=local;
            } catch(InvalidOperationException) { }
            Process.Start(new ProcessStartInfo(carpeta){UseShellExecute=true});
        });
        var cache=Grupo("Caché de lecturas");
        var estado=Texto("",14);
        cache.Children.Add(estado);
        actualizaciones.Add(()=>estado.Text=CuotaCodex.Estado);
        var limpiar=Boton("Borrar caché",()=>{ modelo.LimpiarLecturas(); CuotaCodex.Limpiar(); Refrescar(); });
        limpiar.HorizontalAlignment=HorizontalAlignment.Left;
        limpiar.Margin=new Thickness(0,8,0,0);
        cache.Children.Add(limpiar);
    }
    void ConfigurarInicio(StackPanel grupo)
    {
        var iniciar=new CheckBox { Content="Abrir Germán Pulso al iniciar sesión en Windows", IsEnabled=false };
        var estado=Texto("",13,"#B8C4C8");
        estado.Margin=new Thickness(0,6,0,12);
        var abrir=Boton("Abrir aplicaciones de inicio",()=>{
            try { Process.Start(new ProcessStartInfo("ms-settings:startupapps"){ UseShellExecute=true }); }
            catch(Exception ex) { MessageBox.Show(this,ex.Message,"Aplicaciones de inicio"); }
        });
        abrir.HorizontalAlignment=HorizontalAlignment.Left;
        grupo.Children.Add(iniciar);
        grupo.Children.Add(estado);
        grupo.Children.Add(abrir);

        bool ocupado=false;
        async System.Threading.Tasks.Task Actualizar(bool? activar=null)
        {
            if(ocupado) return;
            ocupado=true;
            iniciar.IsEnabled=false;
            try {
                var tarea=await StartupTask.GetAsync("InicioGermanPulso");
                if(activar==true && tarea.State==StartupTaskState.Disabled) await tarea.RequestEnableAsync();
                if(activar==false && tarea.State==StartupTaskState.Enabled) tarea.Disable();
                var actual=tarea.State;
                iniciar.IsChecked=actual is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
                iniciar.IsEnabled=actual is StartupTaskState.Enabled or StartupTaskState.Disabled;
                estado.Text=actual switch {
                    StartupTaskState.DisabledByUser => "Para volver a activarlo, habilitá Germán Pulso en Aplicaciones de inicio de Windows.",
                    StartupTaskState.EnabledByPolicy or StartupTaskState.DisabledByPolicy => "El administrador del equipo controla esta opción.",
                    StartupTaskState.Enabled => "Pulso se abrirá automáticamente cuando inicies sesión.",
                    _ => "El inicio automático está desactivado."
                };
            } catch(Exception) {
                iniciar.IsChecked=null;
                estado.Text="No se pudo consultar o cambiar el inicio de Pulso. Revisalo en Aplicaciones de inicio de Windows.";
            } finally { ocupado=false; }
        }
        async void AlVolver(object? origen,EventArgs e) => await Actualizar();
        grupo.Loaded+=async (_,_)=>{ Activated+=AlVolver; await Actualizar(); };
        grupo.Unloaded+=(_,_)=>Activated-=AlVolver;
        iniciar.Click+=async (_,_)=>await Actualizar(iniciar.IsChecked);
    }

    void Importar()
    {
        var archivo=new OpenFileDialog { Filter="Backup de Pulso (*.json)|*.json" };
        if(archivo.ShowDialog(this)!=true) return;
        var copia=JsonSerializer.Deserialize<Respaldo>(File.ReadAllText(archivo.FileName));
        if(copia is not { Version:1, Ajustes:Panel nuevo } || nuevo.Widgets is null || nuevo.Diseno is null ||
           nuevo.IconosBandeja is null || !Panel.Catalogo.Any(f=>f.Id==nuevo.Bloqueo) ||
           nuevo.Widgets.Values.Any(p=>p is null || p.Ancho is <120 or >1000) ||
           nuevo.Diseno.Escala is <0.1 or >4 || nuevo.Tema is not ("Claro" or "Oscuro"))
            throw new InvalidDataException("Elegí un backup válido de Germán Pulso.");
        if(MessageBox.Show(this,"¿Reemplazar los ajustes actuales por los del backup?","Importar backup",MessageBoxButton.YesNo)!=MessageBoxResult.Yes) return;
        nuevo.SepararIntervaloPresupuesto();
        nuevo.Guardar();
        foreach(var ventana in flotantes.Values) ventana.Close();
        flotantes.Clear();
        modelo=nuevo;
        Paleta.Aplicar(modelo.Tema);
        foreach(var ficha in Panel.Catalogo.Where(f=>modelo.Opciones(f.Id).Escritorio)) CrearFlotante(ficha);
        ultimaLectura=null;
        siguienteFondo=default;
        Mostrar("Configuración");
    }
}
