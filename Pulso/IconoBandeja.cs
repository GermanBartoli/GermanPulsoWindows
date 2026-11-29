using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
namespace GermanPulso;

internal static class IconoBandeja
{
    internal static Icon Crear(Ficha ficha,string color,Lectura lectura,DateTime ahora)
    {
        using var imagen=new Bitmap(48,48);
        using var g=Graphics.FromImage(imagen);
        g.SmoothingMode=SmoothingMode.AntiAlias; g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        using var fondo=new SolidBrush(ColorTranslator.FromHtml(color));
        using var tinta=new SolidBrush(Color.FromArgb(16,34,37));
        g.FillEllipse(fondo,1,1,46,46);
        if(ficha.Id=="reloj")
        {
            using var lapiz=new Pen(tinta,3.8f) { StartCap=LineCap.Round,EndCap=LineCap.Round };
            void Aguja(double fraccion,float longitud)
            {
                double a=fraccion*2*Math.PI-Math.PI/2;
                g.DrawLine(lapiz,24,24,24+(float)Math.Cos(a)*longitud,24+(float)Math.Sin(a)*longitud);
            }
            Aguja((ahora.Hour%12+ahora.Minute/60d)/12,10); Aguja(ahora.Minute/60d,16);
        }
        else
        {
            bool numero=ficha.Id is "fecha" or "ram" or "codex" or "temp-cpu" or "temp-gpu" or "temp-ram";
            string texto=ficha.Id switch { "fecha" => ahora.Day.ToString(), "ram" or "codex" or "temp-cpu" or "temp-gpu" or "temp-ram" => lectura.Valor.Split(' ')[0], _ => ficha.Icono };
            using var fuente=new Font(numero ? "Segoe UI" : "Segoe Fluent Icons",numero ? 23 : 24,numero ? FontStyle.Bold : FontStyle.Regular,GraphicsUnit.Pixel);
            using var formato=new StringFormat { Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center };
            g.DrawString(texto,fuente,tinta,new RectangleF(0,0,48,48),formato);
        }
        IntPtr h=imagen.GetHicon();
        try { using var prestado=Icon.FromHandle(h); return (Icon)prestado.Clone(); }
        finally { DestroyIcon(h); }
    }
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icono);
}

internal sealed class IndicadorBandeja : IDisposable
{
    readonly System.Windows.Forms.NotifyIcon bandeja = new();
    string? claveAnterior;

    public IndicadorBandeja(System.Windows.Forms.ContextMenuStrip menu, Action abrir)
    {
        bandeja.ContextMenuStrip = menu;
        bandeja.MouseClick += (_, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) abrir(); };
    }

    public void Actualizar(Ficha ficha, Panel modelo)
    {
        var ahora = DateTime.Now;
        var lectura = modelo.Leer(ficha.Id, ahora);
        ahora = modelo.MomentoLectura(ficha.Id,ahora);
        string color = modelo.Color(ficha);
        string clave = color + (ficha.Id switch {
            "reloj" => ahora.ToString("HHmm"),
            "ram" or "fecha" or "codex" or "temp-cpu" or "temp-gpu" or "temp-ram" => lectura.Valor,
            _ => ""
        });
        if (clave != claveAnterior)
        {
            var anterior = bandeja.Icon;
            bandeja.Icon = IconoBandeja.Crear(ficha, color, lectura, ahora);
            anterior?.Dispose();
            claveAnterior = clave;
        }
        string texto = $"{ficha.Nombre} · {lectura.Valor}\n{lectura.Detalle}";
        bandeja.Text = texto[..Math.Min(texto.Length, 127)];
        bandeja.Visible = true;
    }

    public void Dispose()
    {
        bandeja.Visible = false;
        var icono = bandeja.Icon;
        bandeja.ContextMenuStrip = null;
        bandeja.Dispose();
        icono?.Dispose();
    }
}
