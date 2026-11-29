using System;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;

namespace GermanPulso;

internal static class Temperaturas
{
    // La sesión de Windows aísla el mapa. Pulso y el proveedor solo lo abren en lectura.
    internal static readonly string Mapa = @"Local\GermanPulso.Termometros." + Process.GetCurrentProcess().SessionId;
    internal const int Capacidad = 32;
    internal static Lectura Leer(string id)
    {
        try
        {
            using var mapa = MemoryMappedFile.OpenExisting(Mapa, MemoryMappedFileRights.Read);
            using var vista = mapa.CreateViewAccessor(0, Capacidad, MemoryMappedFileAccess.Read);
            for (int intento = 0; intento < 3; intento++)
            {
                long marca = vista.ReadInt64(0);
                int indice = id switch { "temp-cpu" => 0, "temp-gpu" => 1, _ => 2 };
                float valor = vista.ReadSingle(8 + indice * sizeof(float));
                if (marca != vista.ReadInt64(0) || marca <= 0) continue;
                if (DateTime.UtcNow.Ticks - marca > TimeSpan.FromSeconds(30).Ticks) return new("—", "Lectura desactualizada");
                string detalle = indice switch { 0 => "Paquete de CPU o núcleo más caliente", 1 => "Núcleo gráfico más caliente", _ => "Módulo de RAM más caliente" };
                return float.IsFinite(valor) ? new($"{valor:0} °C", detalle) : new("—", "El componente no informa temperatura");
            }
            return new("—", "Actualizando sensores");
        }
        catch (FileNotFoundException) { return new("—", "Elegí Activar sensores en Pulso"); }
        catch (UnauthorizedAccessException) { return new("—", "Sin acceso a los sensores"); }
        catch (IOException) { return new("—", "Sensores no disponibles"); }
    }
}
