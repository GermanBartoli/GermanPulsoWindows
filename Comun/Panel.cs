using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace GermanPulso;

public record Ficha(string Id, string Nombre, string Grupo, string Icono, string Color);
public record Lectura(string Valor, string Detalle);
public sealed record DisenoBloqueo(double X = 0.61, double Base = 0.93, double Escala = 1, bool Titulo = true, bool Detalle = true);
public class Preferencias
{
    public string Acento { get; set; } = "";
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
    public string Nota { get; set; } = "";
    public string Evento { get; set; } = "Mi evento";
    public DateTime Fecha { get; set; } = DateTime.Today.AddDays(7);
    public DisenoBloqueo Diseno { get; set; } = new();
    public bool FondoAutomatico { get; set; }
    public bool Hora24 { get; set; } = true;
    public HashSet<string> IconosBandeja { get; set; } = ["reloj"];
    public string Bloqueo { get; set; } = "fecha";
    public Dictionary<string, Preferencias> Widgets { get; set; } = new();
    public Preferencias Opciones(string id)
    {
        if (!Widgets.TryGetValue(id, out var p)) Widgets[id] = p = new();
        return p;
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
    public Lectura Leer(string id, DateTime ahora)
    {
        switch (id)
        {
            case "temp-cpu": case "temp-gpu": case "temp-ram": return Temperaturas.Leer(id);
            case "codex": return CuotaCodex.Leer();
            case "reloj": return new(ahora.ToString(Hora24 ? "HH:mm" : "hh:mm tt", Cultura), "Hora local");
            case "fecha": return new(ahora.ToString("d 'de' MMMM", Cultura), Cultura.TextInfo.ToTitleCase(ahora.ToString("dddd", Cultura)));
            case "nota": return new(string.IsNullOrWhiteSpace(Nota) ? "Sin nota" : Nota, "Nota personal");
            case "cuenta":
                var dias = (Fecha.Date - ahora.Date).Days;
                return new(dias == 0 ? "Hoy" : dias == 1 ? "Mañana" : dias < 0 ? "Finalizado" : $"{dias} días", Evento);
            case "ram":
                var memoria = new Memoria { Longitud = (uint)Marshal.SizeOf<Memoria>() };
                if (GlobalMemoryStatusEx(ref memoria))
                    return new($"{memoria.Carga} %", $"{(memoria.Total - memoria.Libre) / 1073741824d:N1} de {memoria.Total / 1073741824d:N1} GB en uso");
                break;
            case "disco":
                try
                {
                    var disco = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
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
