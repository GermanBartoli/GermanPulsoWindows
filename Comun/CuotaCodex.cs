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

internal sealed class CuotaCodex
{
    internal static readonly CuotaCodex Consumo = new();
    internal static readonly CuotaCodex Diario = new();
    static readonly CuotaCodex[] widgets = [Consumo, Diario];
    static DateTime ultimaLectura;
    CuotaCodex() { }

    static readonly object control = new();
    DateTime ultimaConsulta;
    bool pendiente;
    internal static string Estado
    {
        get { lock(control) return ultimaLectura == default ? "Sin cuota en caché" : $"Última lectura de Codex a las {ultimaLectura:HH:mm:ss}"; }
    }
    internal static void Limpiar()
    {
        lock(control)
        {
            foreach (var widget in widgets)
            {
                widget.ultima=null;
                widget.error=null;
                widget.ultimaConsulta=default;
                widget.presupuesto=null;
            }
            ultimaLectura=default;
            PresupuestoDiario.Borrar();
        }
    }
    internal static void SolicitarConsulta()
    {
        lock(control) foreach (var widget in widgets) widget.ultimaConsulta=default;
    }
    static bool consultando;
    sealed record Limite(int Queda, string Periodo, DateTimeOffset? Reinicio, string Texto);
    List<Limite>? ultima;
    PresupuestoDiario? presupuesto;
    long? cantidadReinicios;
    List<long> vencimientos = [];
    DateTime obtenida;
    string? error;

    internal Lectura Leer(string tipo, DateTimeOffset ahora, int segundos)
    {
        lock (control)
        {
            if ((DateTime.UtcNow-ultimaConsulta).TotalSeconds >= segundos ||
                (error is null && presupuesto != null && ahora >= presupuesto.Corte))
            {
                // Una consulta en curso puede servir a ambos widgets si les toca actualizarse.
                pendiente = true;
                if (!consultando)
                {
                    consultando = true;
                    _ = Task.Run(Actualizar);
                }
            }
            if(tipo is "diario" or "plan") return LeerPresupuesto(ahora, tipo=="plan");
            if(tipo=="horas")
            {
                if(error!=null) return new("Sin actualizar","",true);
                if(ultima is null) return new("Consultando…","",true);
                var fechas=ultima.Where(v=>v.Reinicio.HasValue).Select(v=>v.Reinicio!.Value).ToArray();
                if(fechas.Length==0) return new("Sin fecha de reinicio","",true);
                var proximo=fechas.Where(f=>f>ahora).DefaultIfEmpty(ahora).Min();
                return new(TiposWidget.SoloHoras(proximo-ahora),"",true);
            }
            if (ultima is null) return new("—", error ?? "Consultando tu cuota…");
            if (ultima.Count==0) return new("—","Codex no informó límites para esta cuenta.");
            var limites=tipo=="semanal" ? ultima.Where(v=>v.Periodo=="Semanal").ToList() : ultima;
            if(limites.Count==0) return new("—","Codex no informó la cuota semanal.");
            if(tipo is "valor-horas" or "valor-tiempo" or "valor-reinicios")
            {
                var limite=limites.OrderBy(v=>v.Queda).ThenBy(v=>v.Reinicio ?? DateTimeOffset.MaxValue).First();
                string tiempo="Sin fecha de reinicio";
                if(limite.Reinicio is DateTimeOffset fin)
                    tiempo=tipo!="valor-horas" ? TiposWidget.TiempoDetallado(fin-ahora) : TiposWidget.SoloHoras(fin-ahora);
                if(tipo=="valor-reinicios" && error is null)
                {
                    long? proximo=vencimientos.Where(v=>v>ahora.ToUnixTimeSeconds()).Min(v=>(long?)v);
                    string aviso=proximo is long fecha
                        ? TiposWidget.TiempoDetallado(DateTimeOffset.FromUnixTimeSeconds(fecha)-ahora)+" para que venza un reinicio total"
                        : cantidadReinicios==0 ? "Sin reinicios totales disponibles" : "Sin vencimiento de reinicio informado";
                    tiempo+="\n"+aviso;
                    if (presupuesto != null && ahora < presupuesto.Corte && ultima.FirstOrDefault(v => v.Periodo == "Semanal") is Limite semanal)
                        tiempo += "\n" + presupuesto.Resumen(semanal.Queda);
                }
                return new($"{limite.Queda} % libre",error is null ? tiempo : $"Sin actualizar desde {obtenida:HH:mm}");
            }
            var detalle=string.Join("\n",limites.Select(v => tipo=="restante" && v.Reinicio is DateTimeOffset fin
                ? v.Texto+" · "+(fin<=ahora ? "Esperando renovación" : "Faltan "+TiposWidget.Restante(fin-ahora)) : v.Texto));
            if(error!=null) detalle=$"Sin actualizar desde {obtenida:dd/MM HH:mm} · {detalle}";
            return new($"{limites.Min(v=>v.Queda)} % libre",detalle);
        }
    }

    internal Lectura LeerPresupuesto(DateTimeOffset ahora, bool detallado)
    {
        lock (control)
        {
            if (error != null) return new("—", error);
            if (ultima is null) return new("—", "Consultando tu cuota…");
            var semanal = ultima.FirstOrDefault(v => v.Periodo == "Semanal");
            if (semanal is null) return new("—", "Codex no informó la cuota semanal.");
            if (semanal.Reinicio is null) return new("—", "Sin fecha de reinicio semanal.");
            if (semanal.Reinicio <= ahora) return new("—", "Esperando renovación semanal.");
            if (presupuesto is null) return new("—", "Reinicio fuera de la semana actual.");
            if (ahora >= presupuesto.Corte) return new("—", "Actualizando el presupuesto…");
            return presupuesto.Calcular(semanal.Queda, detallado);
        }
    }

    static async Task Actualizar()
    {
        Resultado? lectura = null;
        string? fallo = null;
        try { lectura = await Consultar(); }
        catch (Exception ex)
        {
            fallo = ex is FileNotFoundException ? "Instalá Codex para consultar la cuota." : "No se pudo leer la cuota. Comprobá tu sesión en Codex.";
        }
        lock (control)
        {
            consultando = false;
            var momento = DateTime.UtcNow;
            if (lectura != null) ultimaLectura = momento.ToLocalTime();
            foreach (var widget in widgets)
            {
                if (!widget.pendiente) continue;
                widget.pendiente = false;
                widget.ultimaConsulta = momento;
                widget.error = fallo;
                if (lectura != null) widget.Registrar(lectura);
            }
        }
    }

    void Registrar(Resultado lectura)
    {
        ultima = lectura.Ventanas;
        cantidadReinicios = lectura.Cantidad;
        vencimientos = lectura.Vencimientos;
        obtenida = ultimaLectura;
        var semanal = ultima.FirstOrDefault(v => v.Periodo == "Semanal");
        if (semanal?.Reinicio is not DateTimeOffset fin) presupuesto = null;
        else if (presupuesto is null || presupuesto.Corte <= obtenida ||
                 presupuesto.Corte.AddDays(presupuesto.Dias - 1) != fin || semanal.Queda > presupuesto.SaldoInicial)
            presupuesto = PresupuestoDiario.Iniciar(obtenida, fin, semanal.Queda);
    }

    sealed record Resultado(List<Limite> Ventanas, long? Cantidad, List<long> Vencimientos);

    static async Task<Resultado> Consultar()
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
            var ventanas = new List<Limite>();
            foreach (var nombre in new[] { "primary", "secondary" })
            {
                if (!cuota.TryGetProperty(nombre, out var ventana) || ventana.ValueKind != JsonValueKind.Object ||
                    !ventana.TryGetProperty("usedPercent", out var uso) || !uso.TryGetInt32(out int usado)) continue;
                int queda = Math.Clamp(100 - usado, 0, 100);
                string periodo = ventana.TryGetProperty("windowDurationMins", out var d) && d.ValueKind == JsonValueKind.Number
                    ? d.GetInt32() switch { 10080 => "Semanal", 300 => "5 h", var minutos => $"{minutos} min" } : "Cuota";
                DateTimeOffset? fin = ventana.TryGetProperty("resetsAt", out var r) && r.ValueKind == JsonValueKind.Number
                    ? DateTimeOffset.FromUnixTimeSeconds(r.GetInt64()) : null;
                string reinicio=fin?.LocalDateTime.ToString("dd/MM HH:mm", CultureInfo.InvariantCulture) ?? "sin fecha";
                ventanas.Add(new(queda,periodo,fin,$"{periodo}: {queda} % libre, {usado} % usado · reinicia {reinicio}"));
            }
            long? cantidad=null;
            var fechas=new List<long>();
            if(respuesta.TryGetProperty("rateLimitResetCredits",out var resumen) && resumen.ValueKind==JsonValueKind.Object)
            {
                if(resumen.TryGetProperty("availableCount",out var total) && total.ValueKind==JsonValueKind.Number)
                    cantidad=total.GetInt64();
                if(cantidad!=0 && resumen.TryGetProperty("credits",out var creditos) && creditos.ValueKind==JsonValueKind.Array)
                    foreach(var credito in creditos.EnumerateArray())
                        if(credito.TryGetProperty("status",out var estado) && estado.GetString()=="available" &&
                           credito.TryGetProperty("resetType",out var tipo) && tipo.GetString()=="codexRateLimits" &&
                           credito.TryGetProperty("expiresAt",out var fecha) && fecha.ValueKind==JsonValueKind.Number &&
                           fecha.TryGetInt64(out long segundos) && segundos<=DateTimeOffset.MaxValue.ToUnixTimeSeconds())
                            fechas.Add(segundos);
            }
            return new(ventanas,cantidad,fechas);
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
