using System;
using System.Runtime.InteropServices;

namespace GermanPulso;

internal sealed class EscritorioWindows : IDisposable
{
    const uint CambioDeVentanaActiva = 3;
    readonly Notificacion notificar;
    readonly IntPtr registro;

    internal EscritorioWindows(Action cambio)
    {
        notificar = (_, _, _, _, _, _, _) => cambio();
        registro = SetWinEventHook(CambioDeVentanaActiva, CambioDeVentanaActiva, IntPtr.Zero, notificar, 0, 0, 0);
    }

    internal static bool EstaActivo(IntPtr activa) => activa != IntPtr.Zero &&
        (activa == GetShellWindow() || FindWindowEx(activa, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero);

    internal static void ColocarAlFondo(IntPtr widget)
    {
        // HWND_BOTTOM coloca el widget debajo de todas las aplicaciones sin activarlo.
        SetWindowPos(widget, new IntPtr(1), 0, 0, 0, 0, 0x0013);
    }

    public void Dispose() { if (registro != IntPtr.Zero) UnhookWinEvent(registro); }

    delegate void Notificacion(IntPtr registro, uint evento, IntPtr ventana, int objeto, int hijo, uint hilo, uint tiempo);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr padre, IntPtr anterior, string clase, string? titulo);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint primero, uint ultimo, IntPtr modulo, Notificacion callback, uint proceso, uint hilo, uint opciones);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr registro);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr ventana, IntPtr referencia, int x, int y, int ancho, int alto, uint opciones);
}
