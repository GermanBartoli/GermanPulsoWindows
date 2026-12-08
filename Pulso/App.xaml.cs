using System;
using System.Threading;
using System.Windows;
namespace GermanPulso;

public partial class App : Application
{
    Mutex? instancia;
    EventWaitHandle? mostrar;
    RegisteredWaitHandle? escucha;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        instancia = new Mutex(true, @"Local\GermanPulso.Panel", out bool primera);
        mostrar = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\GermanPulso.Mostrar");
        if (!primera) { mostrar.Set(); Shutdown(); return; }
        var ventana = new Ventana();
        MainWindow = ventana;
        escucha = ThreadPool.RegisterWaitForSingleObject(mostrar, (_, _) => Dispatcher.BeginInvoke(ventana.Abrir), null, Timeout.Infinite, false);
        ventana.Iniciar();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        escucha?.Unregister(null);
        mostrar?.Dispose();
        instancia?.Dispose();
        base.OnExit(e);
    }
}
