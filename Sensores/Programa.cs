using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using LibreHardwareMonitor.Hardware;

namespace GermanPulso;

internal static class Programa
{
    static int Main(string[] args)
    {
        if (args.Length != 1 || !int.TryParse(args[0], out int id)) return 1;
        try
        {
            using var panel = Process.GetProcessById(id);
            if (panel.ProcessName != "GermanPulso" || panel.SessionId != Process.GetCurrentProcess().SessionId) return 1;
            using var mapa = MemoryMappedFile.CreateNew(@"Local\GermanPulso.Termometros." + panel.SessionId, 32);
            using var vista = mapa.CreateViewAccessor();
            var equipo = new Computer { IsCpuEnabled=true, IsGpuEnabled=true, IsMemoryEnabled=true };
            try
            {
                equipo.Open();
                do
                {
                    float[] maximos = [float.NaN, float.NaN, float.NaN];
                    foreach (var dispositivo in equipo.Hardware) Medir(dispositivo, maximos);
                    vista.Write(0, -1L);
                    Thread.MemoryBarrier();
                    vista.WriteArray(8, maximos, 0, maximos.Length);
                    Thread.MemoryBarrier();
                    vista.Write(0, DateTime.UtcNow.Ticks);
                }
                while (!panel.WaitForExit(3000));
            }
            finally { equipo.Close(); }
            return 0;
        }
        catch (Exception) { return 1; }
    }

    static void Medir(IHardware dispositivo, float[] maximos)
    {
        try
        {
            dispositivo.Update();
            var temperaturas = dispositivo.Sensors.Where(s => s.SensorType == SensorType.Temperature && s.Value is float v && float.IsFinite(v));
            var (indice, candidatos) = dispositivo.HardwareType switch {
                HardwareType.Cpu => (0, temperaturas.Where(s => s.Name is "CPU Package" or "Core (Tctl/Tdie)" or "Core (Tdie)")),
                HardwareType.GpuAmd or HardwareType.GpuIntel or HardwareType.GpuNvidia => (1, temperaturas.Where(s => s.Name is "GPU Core" or "GPU Temperature")),
                // El índice cero es la medición del módulo. Los demás son límites y resolución del sensor.
                HardwareType.Memory when dispositivo.Identifier.ToString().Contains("/dimm/") => (2, temperaturas.Where(s => s.Index == 0 && s.Name.StartsWith("DIMM #", StringComparison.Ordinal))),
                _ => (-1, Enumerable.Empty<ISensor>())
            };
            if (indice == 0 && !candidatos.Any())
                candidatos = temperaturas.Where(s => s.Name.Contains("Core") && !s.Name.Contains("Distance") && !s.Name.Contains("Average"));
            foreach (var sensor in candidatos)
            {
                float valor = sensor.Value!.Value;
                if (float.IsNaN(maximos[indice]) || valor > maximos[indice]) maximos[indice] = valor;
            }
        }
        catch (Exception) { /* Un sensor sin acceso no debe interrumpir los demás. */ }
        foreach (var hijo in dispositivo.SubHardware) Medir(hijo, maximos);
    }
}
