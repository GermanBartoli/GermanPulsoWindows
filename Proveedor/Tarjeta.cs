using System;
using System.Linq;
using System.Text.Json;
using Microsoft.Windows.Widgets.Providers;

namespace GermanPulso;

public sealed class Tarjeta : IWidgetProvider
{
    public void CreateWidget(WidgetContext contexto) => Actualizar(contexto.Id);
    public void DeleteWidget(string id, string estado) { }
    public void Activate(WidgetContext contexto) => Actualizar(contexto.Id);
    public void Deactivate(string id) { }
    public void OnActionInvoked(WidgetActionInvokedArgs accion) => Actualizar(accion.WidgetContext.Id);
    public void OnWidgetContextChanged(WidgetContextChangedArgs cambio) => Actualizar(cambio.WidgetContext.Id);

    internal static string Plantilla(Panel modelo, DateTime ahora)
    {
        var ficha=Panel.Catalogo.FirstOrDefault(f => f.Id == modelo.Bloqueo) ?? Panel.Catalogo[1];
        var lectura=modelo.LeerTarjeta(ficha.Id,ahora,true);
        return JsonSerializer.Serialize(new {
            type="AdaptiveCard", version="1.5",
            body=new object[] {
                new { type="TextBlock", text=ficha.Nombre, isVisible=!lectura.SoloTexto, size="Small", isSubtle=true, wrap=false },
                new { type="TextBlock", text=lectura.Valor, size="Large", weight="Bolder", wrap=true, maxLines=2, spacing="Small" },
                new { type="TextBlock", text=lectura.Detalle, isVisible=lectura.Detalle.Length>0, size="Small", wrap=true, maxLines=2, spacing="Small" }
            }
        });
    }
    internal static void Actualizar(string id) => Enviar(id,Plantilla(Panel.Cargar(),DateTime.Now));
    internal static void Enviar(string id,string plantilla)
    {
        WidgetManager.GetDefault().UpdateWidget(new WidgetUpdateRequestOptions(id) { Template=plantilla, Data="{}" });
    }
}
