using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Windows.Management.Deployment;

namespace GermanPulso;

internal static class CuotaCodex
{
    static readonly object control = new();
    static DateTime proxima;
    static bool consultando;
    static Lectura? ultima;
    static DateTime obtenida;
    static string? error;

    public static Lectura Leer()
    {
        lock (control)
        {
            if (!consultando && DateTime.UtcNow >= proxima)
            {
                consultando = true;
                _ = Task.Run(Actualizar);
            }
            if (ultima is null) return new("—", error ?? "Consultando tu cuota…");
            return error is null ? ultima : ultima with { Detalle = $"Sin actualizar desde {obtenida:dd/MM HH:mm} · {ultima.Detalle}" };
        }
    }

    static async Task Actualizar()
    {
        try
        {
            var lectura = await Consultar();
            lock (control) { ultima = lectura; obtenida = DateTime.Now; error = null; }
        }
        catch (Exception ex)
        {
            lock (control) error = ex is FileNotFoundException ? "Instalá Codex para consultar la cuota." : "No se pudo leer la cuota. Comprobá tu sesión en Codex.";
        }
        finally
        {
            lock (control) { proxima = DateTime.UtcNow.AddMinutes(error is null ? 5 : 1); consultando = false; }
        }
    }

    static async Task<Lectura> Consultar()
    {
        var paquete = new PackageManager().FindPackagesForUser("", "OpenAI.Codex_2p2nqsd0c76g0").FirstOrDefault();
        string? ejecutable = paquete is null ? null : Path.Combine(paquete.InstalledLocation.Path, "app", "resources", "codex.exe");
        if (!File.Exists(ejecutable)) throw new FileNotFoundException();
        var inicio = new ProcessStartInfo(ejecutable, "app-server --listen stdio://") {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true
        };
        using var proceso = Process.Start(inicio) ?? throw new IOException();
        using var plazo = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        proceso.ErrorDataReceived += (_, _) => { };
        proceso.BeginErrorReadLine();
        try
        {
            await proceso.StandardInput.WriteLineAsync("""{"id":1,"method":"initialize","params":{"clientInfo":{"name":"german_pulso","version":"1.1.0"}}}""");
            await Respuesta(proceso, 1, plazo.Token);
            await proceso.StandardInput.WriteLineAsync("""{"method":"initialized","params":{}}""");
            await proceso.StandardInput.WriteLineAsync("""{"id":2,"method":"account/rateLimits/read","params":{}}""");
            var respuesta = await Respuesta(proceso, 2, plazo.Token);
            var cuota = respuesta.TryGetProperty("rateLimitsByLimitId", out var grupos) && grupos.ValueKind == JsonValueKind.Object && grupos.TryGetProperty("codex", out var codex)
                ? codex : respuesta.GetProperty("rateLimits");
            var ventanas = new List<(int Queda, string Texto)>();
            foreach (var nombre in new[] { "primary", "secondary" })
            {
                if (!cuota.TryGetProperty(nombre, out var ventana) || ventana.ValueKind != JsonValueKind.Object ||
                    !ventana.TryGetProperty("usedPercent", out var uso) || !uso.TryGetInt32(out int usado)) continue;
                int queda = Math.Clamp(100 - usado, 0, 100);
                string periodo = ventana.TryGetProperty("windowDurationMins", out var d) && d.ValueKind == JsonValueKind.Number
                    ? d.GetInt32() switch { 10080 => "Semanal", 300 => "5 h", var minutos => $"{minutos} min" } : "Cuota";
                string reinicio = ventana.TryGetProperty("resetsAt", out var r) && r.ValueKind == JsonValueKind.Number
                    ? DateTimeOffset.FromUnixTimeSeconds(r.GetInt64()).LocalDateTime.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture) : "sin fecha";
                ventanas.Add((queda, $"{periodo}: {queda} % libre, {usado} % usado · reinicia {reinicio}"));
            }
            if (ventanas.Count == 0) return new("—", "Codex no informó límites para esta cuenta.");
            return new($"{ventanas.Min(v => v.Queda)} % libre", string.Join("\n", ventanas.Select(v => v.Texto)));
        }
        finally
        {
            if (!proceso.HasExited) proceso.Kill(true);
        }
    }

    static async Task<JsonElement> Respuesta(Process proceso, int id, CancellationToken fin)
    {
        while (await proceso.StandardOutput.ReadLineAsync(fin) is string linea)
        {
            using var documento = JsonDocument.Parse(linea);
            var raiz = documento.RootElement;
            if (raiz.TryGetProperty("id", out var recibido) && recibido.ValueKind == JsonValueKind.Number && recibido.GetInt32() == id)
                return raiz.GetProperty("result").Clone();
        }
        throw new EndOfStreamException();
    }
}
