using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace GermanPulso;

public record Ficha(string Id, string Nombre, string Grupo, string Icono, string Color);
public record Lectura(string Valor, string Detalle, bool SoloTexto=false);
public sealed record DisenoBloqueo(double X = 0.61, double Base = 0.93, double Escala = 1, bool Titulo = true, bool Detalle = true);
public class Preferencias
{
    public int IntervaloSegundos { get; set; }
    public string Acento { get; set; } = "";
    public string TipoEscritorio { get; set; } = "clasico";
    public string TipoBloqueo { get; set; } = "clasico";
    public bool Escritorio { get; set; }
    public bool Encima { get; set; }
    public double? X { get; set; }
    public double? Y { get; set; }
    public int Ancho { get; set; } = 290;
}
public class Panel
{
    public static readonly Ficha[] Catalogo = [
        new("codex", "Consumo de Codex", "CODEX", "\uE9D9", "#7ADFCC"),
        new("reloj", "Reloj", "TIEMPO", "\uE917", "#7ADFCC"),
        new("presupuesto", "Presupuesto diario de Codex", "CODEX", "\uE9D9", "#7ADFCC"),
        new("fecha", "Calendario", "AGENDA", "\uE787", "#C2B0FC"),
        new("ram", "Memoria RAM", "SISTEMA", "\uE950", "#8EC8FF"),
        new("disco", "Almacenamiento", "SISTEMA", "\uEDA2", "#FFBB88"),
        new("nota", "Nota rápida", "PERSONAL", "\uE70B", "#F4D581"),
        new("cuenta", "Cuenta regresiva", "AGENDA", "\uE823", "#FEABC1"),
        new("temp-cpu", "Temperatura de CPU", "SENSORES", "\uE9CA", "#FFBB88"),
        new("temp-gpu", "Temperatura de GPU", "SENSORES", "\uE9CA", "#C2B0FC"),
        new("temp-ram", "Temperatura de RAM", "SENSORES", "\uE9CA", "#8EC8FF")
    ];
    public static readonly string[] Colores = Catalogo.Select(f => f.Color).Distinct().ToArray();
    static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");
    public static string Ruta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GermanPulso", "panel.json");
    public List<string> OrdenSecciones { get; set; } = [];
    public IEnumerable<Ficha> SeccionesOrdenadas()
    {
        var pendientes = Catalogo.ToDictionary(ficha => ficha.Id);
        foreach (var id in OrdenSecciones ?? [])
            if (id != null && pendientes.Remove(id, out var ficha)) yield return ficha;
        foreach (var ficha in Catalogo)
            if (pendientes.ContainsKey(ficha.Id)) yield return ficha;
    }
    public string Nota { get; set; } = "";
    public string Evento { get; set; } = "Mi evento";
    public DateTime Fecha { get; set; } = DateTime.Today.AddDays(7);
    public DisenoBloqueo Diseno { get; set; } = new();
    public bool PreferirNativo { get; set; }
    public bool TituloNativo { get; set; } = true;
    public bool DetalleNativo { get; set; } = true;
    public string TamanoNativo { get; set; } = "Normal";
    public string AlineacionNativa { get; set; } = "Izquierda";
    public bool FondoAutomatico { get; set; }
    public string Tema { get; set; } = "Oscuro";
    internal const string EventoActualizarProveedor = @"Local\GermanPulso.ActualizarProveedor";
    public bool IniciarEnBandeja { get; set; }
    public bool OcultarAlCerrar { get; set; } = true;
    public bool OcultarAlMinimizar { get; set; } = true;
    readonly Dictionary<(string Id,string Tipo), (DateTime Momento,Lectura Dato)> lecturas = new();
    public int Intervalo(string id)
    {
        int segundos=Opciones(id).IntervaloSegundos;
        return segundos is >=1 and <=86400 ? segundos : id is "codex" or "presupuesto" ? 300 : id=="reloj" ? 1 : 3;
    }
    public DateTime MomentoLectura(string id, DateTime ahora) => lecturas.TryGetValue((id,"clasico"),out var previa) ? previa.Momento : ahora;
    public void LimpiarLecturas() => lecturas.Clear();
    public bool Hora24 { get; set; } = true;
    public HashSet<string> IconosBandeja { get; set; } = ["reloj"];
    public string Bloqueo { get; set; } = "fecha";
    public Dictionary<string, Preferencias> Widgets { get; set; } = new();
    public Preferencias Opciones(string id)
    {
        if (!Widgets.TryGetValue(id, out var p)) Widgets[id] = p = new();
        return p;
    }
    internal void SepararIntervaloPresupuesto()
    {
        // En versiones anteriores ambos widgets usaban el intervalo de consumo.
        var presupuesto = Opciones("presupuesto");
        if (presupuesto.IntervaloSegundos == 0) presupuesto.IntervaloSegundos = Intervalo("codex");
    }
    public static Panel Cargar()
    {
        try
        {
            using var documento = JsonDocument.Parse(File.ReadAllText(Ruta));
            var panel = documento.RootElement.Deserialize<Panel>() ?? new();
            if (!documento.RootElement.TryGetProperty(nameof(IconosBandeja), out _) &&
                documento.RootElement.TryGetProperty("Bandeja", out var anterior) && anterior.ValueKind == JsonValueKind.String)
                panel.IconosBandeja = [anterior.GetString()!];
            panel.IconosBandeja ??= [];
            panel.IconosBandeja.IntersectWith(Catalogo.Select(f => f.Id));
            panel.SepararIntervaloPresupuesto();
            return panel;
        }
        catch (FileNotFoundException) { return new(); }
        catch (DirectoryNotFoundException) { return new(); }
        catch (JsonException) { return new(); }
    }
    public void Guardar()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
        var temporal = Ruta + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temporal, JsonSerializer.Serialize(this));
            File.Move(temporal, Ruta, true);
        }
        finally { File.Delete(temporal); }
    }
    public string Color(Ficha ficha) => Colores.Contains(Opciones(ficha.Id).Acento) ? Opciones(ficha.Id).Acento : ficha.Color;
    public Lectura LeerTarjeta(string id, DateTime ahora, bool bloqueo=false)
    {
        var opciones=Opciones(id);
        return Leer(id, ahora, bloqueo ? opciones.TipoBloqueo : opciones.TipoEscritorio);
    }
    public Lectura Leer(string id, DateTime ahora, string tipo="clasico")
    {
        if(id=="codex") return Formatear(CuotaCodex.Consumo.Leer(tipo,new DateTimeOffset(ahora),Intervalo(id)),tipo);
        if(id=="presupuesto") return Formatear(CuotaCodex.Diario.Leer(tipo=="detallado" ? "plan" : "diario",new DateTimeOffset(ahora),Intervalo(id)),tipo);
        var clave=(id,tipo);
        if(lecturas.TryGetValue(clave,out var previa) && ahora>=previa.Momento && (ahora-previa.Momento).TotalSeconds<Intervalo(id))
            return previa.Dato;
        var lectura=Formatear(LeerContenido(id,ahora,tipo),tipo);
        if (id.StartsWith("temp-", StringComparison.Ordinal) && lectura.Valor == "—")
        {
            lecturas.Remove(clave);
            return lectura;
        }
        lecturas[clave]=(ahora,lectura);
        return lectura;
    }
    static Lectura Formatear(Lectura lectura,string tipo)
    {
        return tipo=="compacto" && lectura.Valor!="—" && lectura.Valor!="Sin datos" ? lectura with { Detalle="" } : lectura;
    }
    Lectura LeerContenido(string id, DateTime ahora, string tipo)
    {
        switch (id)
        {
            case "temp-cpu": case "temp-gpu": case "temp-ram": {
                var lectura=Temperaturas.Leer(id);
                if(tipo=="fahrenheit" && int.TryParse(lectura.Valor.Split(' ')[0],out int grados))
                    return new($"{grados*1.8+32:0} °F", $"{lectura.Valor} · {lectura.Detalle}");
                return lectura;
            }
            case "reloj" when tipo=="segundos": return new(ahora.ToString(Hora24 ? "HH:mm:ss" : "hh:mm:ss tt", Cultura), ahora.ToString("dddd d MMMM", Cultura));
            case "reloj": return new(ahora.ToString(Hora24 ? "HH:mm" : "hh:mm tt", Cultura), "Hora local");
            case "fecha" when tipo=="semana": return new($"Semana {ISOWeek.GetWeekOfYear(ahora)}", ahora.ToString("dddd d 'de' MMMM 'de' yyyy", Cultura));
            case "fecha": return new(ahora.ToString("d 'de' MMMM", Cultura), Cultura.TextInfo.ToTitleCase(ahora.ToString("dddd", Cultura)));
            case "nota" when tipo=="extension": return new(string.IsNullOrWhiteSpace(Nota) ? "Sin nota" : Nota, $"{Nota.Length} de 140 caracteres");
            case "nota": return new(string.IsNullOrWhiteSpace(Nota) ? "Sin nota" : Nota, "Nota personal");
            case "cuenta":
                var dias = (Fecha.Date - ahora.Date).Days;
                if(tipo=="restante") return new(TiposWidget.Restante(Fecha.Date-ahora), $"{Evento} · {Fecha:dd/MM/yyyy}");
                return new(dias == 0 ? "Hoy" : dias == 1 ? "Mañana" : dias < 0 ? "Finalizado" : $"{dias} días", Evento);
            case "ram":
                var memoria = new Memoria { Longitud = (uint)Marshal.SizeOf<Memoria>() };
                if (GlobalMemoryStatusEx(ref memoria))
                {
                    if(tipo=="libre") return new($"{memoria.Libre/1073741824d:N1} GB libres", $"{memoria.Carga} % en uso");
                    return new($"{memoria.Carga} %", $"{(memoria.Total - memoria.Libre) / 1073741824d:N1} de {memoria.Total / 1073741824d:N1} GB en uso");
                }
                break;
            case "disco":
                try
                {
                    var disco = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
                    if(tipo=="ocupado") return new($"{100d*(disco.TotalSize-disco.TotalFreeSpace)/disco.TotalSize:N0} % usado", $"{disco.AvailableFreeSpace/1073741824d:N0} GB disponibles en {disco.Name}");
                    return new($"{disco.AvailableFreeSpace / 1073741824d:N0} GB", $"Libres en {disco.Name} · {disco.TotalSize / 1073741824d:N0} GB totales");
                }
                catch (IOException) { }
                break;
        }
        return new("Sin datos", "Lectura no disponible");
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Memoria
    {
        public uint Longitud, Carga;
        public ulong Total, Libre, Paginacion, PaginacionLibre, Virtual, VirtualLibre, Extendida;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memoria memoria);
}
