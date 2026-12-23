using System;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace GermanPulso;

// El corte de cada jornada coincide con la hora del reinicio semanal.
internal sealed record PresupuestoDiario(DateTimeOffset Corte, int Dias, int SaldoInicial)
{
    static readonly string Ruta = Path.Combine(Path.GetDirectoryName(Panel.Ruta)!, "presupuesto.json");
    static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

    internal static PresupuestoDiario? Iniciar(DateTimeOffset ahora, DateTimeOffset reinicio, int saldo)
    {
        int dias = (int)Math.Ceiling((reinicio - ahora).TotalDays);
        if (dias is < 1 or > 7) return null;
        var corte = reinicio.AddDays(1 - dias);
        // El primer día conocemos el saldo de partida, aunque Pulso se abra más tarde.
        var nuevo = new PresupuestoDiario(corte, dias, dias == 7 ? 100 : saldo);
        try
        {
            if (File.Exists(Ruta))
            {
                var previo = JsonSerializer.Deserialize<PresupuestoDiario>(File.ReadAllText(Ruta));
                if (previo != null && previo.Corte == corte && previo.Dias == dias &&
                    previo.SaldoInicial >= saldo && previo.SaldoInicial <= 100) return previo;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Ruta)!);
            File.WriteAllText(Ruta, JsonSerializer.Serialize(nuevo));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return nuevo;
    }

    internal static void Borrar()
    {
        try { File.Delete(Ruta); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    static string Porcentaje(double valor) => valor.ToString("0.##", Cultura) + " %";
    double Objetivo() => (double)SaldoInicial / Dias;
    internal double Margen(int saldo) => Math.Max(0, Objetivo() - (SaldoInicial - saldo));

    internal string Resumen(int saldo)
    {
        double margen = Margen(saldo);
        return margen > 0 ? $"Podés usar {Porcentaje(margen)} hoy" : "Sin margen sugerido para hoy";
    }

    internal Lectura Calcular(int saldo, bool detallado)
    {
        string valor = $"{Porcentaje(Margen(saldo))} hoy";
        string detalle = $"Hasta {Corte.LocalDateTime:dd/MM HH:mm} · {saldo} % semanal libre";
        if (Dias == 1) return new(valor, detalle + "\nÚltima jornada antes del reinicio.");

        string siguiente = Porcentaje((double)saldo / (Dias - 1));
        if (detallado)
        {
            detalle += $"\nPlan de hoy: {Porcentaje(Objetivo())} · Uso registrado: {SaldoInicial - saldo} %";
            detalle += $"\nSi no usás más hoy, mañana te quedan {siguiente} por día.";
        }
        else detalle += $"\nSi parás ahora, mañana {siguiente} por día.";
        return new(valor, detalle);
    }
}
