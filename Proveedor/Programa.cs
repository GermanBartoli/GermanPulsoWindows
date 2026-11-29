using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Windows.Widgets.Providers;
using WinRT;

namespace GermanPulso;

[ComVisible(true), Guid("00000001-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IFabrica
{
    [PreserveSig] int CreateInstance(IntPtr exterior, ref Guid interfaz, out IntPtr objeto);
    [PreserveSig] int LockServer(bool bloquear);
}
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public sealed class Fabrica : IFabrica
{
    public int CreateInstance(IntPtr exterior,ref Guid interfaz,out IntPtr objeto)
    {
        objeto=IntPtr.Zero;
        if(exterior!=IntPtr.Zero) return unchecked((int)0x80040110);
        var referencia=MarshalInspectable<IWidgetProvider>.FromManaged(new Tarjeta());
        try { return Marshal.QueryInterface(referencia,in interfaz,out objeto); }
        finally { Marshal.Release(referencia); }
    }
    public int LockServer(bool bloquear) => 0;
}
internal static class Programa
{
    internal const string Clase="DF753F54-793E-40FC-9890-B2E0B462BF86";
    [DllImport("ole32.dll")] static extern int CoRegisterClassObject(in Guid clase,[MarshalAs(UnmanagedType.IUnknown)] object fabrica,uint contexto,uint opciones,out uint cookie);
    [DllImport("ole32.dll")] static extern int CoRevokeClassObject(uint cookie);
    [MTAThread]
    static void Main()
    {
        Marshal.ThrowExceptionForHR(CoRegisterClassObject(new Guid(Clase),new Fabrica(),4,1,out var cookie));
        try
        {
            int ciclosSinWidgets=0;
            while(ciclosSinWidgets<4)
            {
                Thread.Sleep(TimeSpan.FromSeconds(15));
                try
                {
                    var widgets=WidgetManager.GetDefault().GetWidgetIds();
                    ciclosSinWidgets=widgets.Length == 0 ? ciclosSinWidgets+1 : 0;
                    foreach(var id in widgets) Tarjeta.Actualizar(id);
                }
                catch(COMException) { ciclosSinWidgets++; }
            }
        }
        finally { CoRevokeClassObject(cookie); }
    }
}
