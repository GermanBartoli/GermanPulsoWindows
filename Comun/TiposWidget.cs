using System;
using System.Collections.Generic;

namespace GermanPulso;

internal sealed record TiposWidget(string Id, string Nombre)
{
    internal static IEnumerable<TiposWidget> De(string id)
    {
        yield return new("clasico","Clásico");
        yield return new("compacto","Solo el valor");
        if(id=="presupuesto")
        {
            yield return new("detallado","Plan y consumo de hoy");
            yield break;
        }
        if(id=="codex")
        {
            yield return new("valor-horas","Valor y horas restantes");
            yield return new("valor-tiempo","Valor y tiempo restante detallado");
            yield return new("valor-reinicios","Cuota y vencimiento del reinicio total");
        }
        yield return id switch {
            "codex" => new("restante","Tiempo hasta el reinicio"),
            "reloj" => new("segundos","Hora con segundos y fecha"),
            "fecha" => new("semana","Semana del año"),
            "nota" => new("extension","Nota con contador de caracteres"),
            "cuenta" => new("restante","Tiempo hasta el evento"),
            "ram" => new("libre","Memoria disponible"),
            "disco" => new("ocupado","Porcentaje ocupado"),
            _ => new("fahrenheit","Fahrenheit y Celsius")
        };
        if(id=="codex")
        {
            yield return new("horas","Solo horas hasta el reinicio");
            yield return new("semanal","Cuota semanal");
        }
    }
    internal static string SoloHoras(TimeSpan plazo)
    {
        if(plazo<=TimeSpan.Zero) return "Esperando renovación";
        if(plazo<TimeSpan.FromHours(1)) return "Falta menos de 1 hora";
        var horas=(long)Math.Ceiling(plazo.TotalHours);
        return horas==1 ? "Falta 1 hora" : $"Faltan {horas} horas";
    }
    internal static string TiempoDetallado(TimeSpan plazo)
    {
        if(plazo<=TimeSpan.Zero) return "Esperando renovación";
        string horas=plazo.Hours==1 ? "1 hora" : $"{plazo.Hours} horas";
        if(plazo.Days>0)
        {
            string dias=plazo.Days==1 ? "Falta 1 día" : $"Faltan {plazo.Days} días";
            return $"{dias} con {horas}";
        }
        string minutos=plazo.Minutes==1 ? "1 minuto" : $"{plazo.Minutes} minutos";
        if(plazo.Hours>0) return $"{(plazo.Hours==1 ? "Falta" : "Faltan")} {horas} con {minutos}";
        if(plazo.Minutes==0) return "Falta menos de 1 minuto";
        return plazo.Minutes==1 ? "Falta 1 minuto" : $"Faltan {minutos}";
    }
    internal static string Restante(TimeSpan plazo)
    {
        if(plazo<=TimeSpan.Zero) return "Finalizado";
        var t=TimeSpan.FromMinutes(Math.Ceiling(plazo.TotalMinutes));
        if(t.Days>0) return $"{t.Days} d {t.Hours} h {t.Minutes} min";
        if(t.Hours>0) return $"{t.Hours} h {t.Minutes} min";
        return $"{t.Minutes} min";
    }
}
