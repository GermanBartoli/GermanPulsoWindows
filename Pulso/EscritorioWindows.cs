using System;
using System.Runtime.InteropServices;

namespace GermanPulso;

internal sealed class EscritorioWindows : IDisposable
{
    const uint CambioDeVentanaActiva = 3, CambioDeOrden = 0x8004, OmitirProcesoPropio = 2;
    readonly Notificacion notificar;
    readonly IntPtr registro, registroOrden;

    internal EscritorioWindows(Action cambio)
    {
        // Con Win+D, Windows puede adelantar los iconos después de notificar el cambio de foco.
        var contenedor = GetDesktopWindow();
        notificar = (_, evento, ventana, _, _, _, _) => {
            if (evento == CambioDeVentanaActiva || (ventana == contenedor && EstaActivo(GetForegroundWindow())))
                cambio();
        };
        registro = SetWinEventHook(CambioDeVentanaActiva, CambioDeVentanaActiva, IntPtr.Zero, notificar, 0, 0, 0);
        registroOrden = SetWinEventHook(CambioDeOrden, CambioDeOrden, IntPtr.Zero, notificar, 0, 0, OmitirProcesoPropio);
    }

    internal static bool EstaActivo(IntPtr activa) => activa != IntPtr.Zero &&
        (activa == GetShellWindow() || FindWindowEx(activa, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero);

    internal static void ColocarAlFondo(IntPtr widget, IntPtr escritorio)
    {
        const int EstiloExtendido = -20, SiempreEncima = 0x0008;
        IntPtr referencia = new(1); // HWND_BOTTOM
        if (escritorio != IntPtr.Zero)
        {
            // Recorrer de adelante hacia atrás. Si el widget ya está delante de los
            // iconos, conservar su posición sin reordenar los demás widgets.
            bool cubierto = false;
            EnumWindows((ventana, _) => {
                if (ventana == widget) return false;
                if (ventana == escritorio) { cubierto = true; return false; }
                return true;
            }, IntPtr.Zero);
            if (!cubierto || GetForegroundWindow() != escritorio) return;
            referencia = GetWindow(escritorio, 3); // GW_HWNDPREV
            if (referencia != IntPtr.Zero && (GetWindowLong(referencia, EstiloExtendido) & SiempreEncima) != 0)
                referencia = IntPtr.Zero; // HWND_TOP del grupo normal
        }
        SetWindowPos(widget, referencia, 0, 0, 0, 0, 0x0013);
    }

    public void Dispose()
    {
        if (registro != IntPtr.Zero) UnhookWinEvent(registro);
        if (registroOrden != IntPtr.Zero) UnhookWinEvent(registroOrden);
    }

    delegate void Notificacion(IntPtr registro, uint evento, IntPtr ventana, int objeto, int hijo, uint hilo, uint tiempo);
    delegate bool VisitarVentana(IntPtr ventana, IntPtr datos);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] static extern bool EnumWindows(VisitarVentana visitar, IntPtr datos);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr ventana, uint comando);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr ventana, int indice);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr padre, IntPtr anterior, string clase, string? titulo);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint primero, uint ultimo, IntPtr modulo, Notificacion callback, uint proceso, uint hilo, uint opciones);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr registro);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr ventana, IntPtr referencia, int x, int y, int ancho, int alto, uint opciones);
}
