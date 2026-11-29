using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace GermanPulso;

internal static class Paleta
{
    static readonly Dictionary<string,string> claros=new()
    {
        ["#101418"]="#EBEFF0",
        ["#182024"]="#F4F8F8",
        ["#294641"]="#C1DFD9",
        ["#475158"]="#A7B3B7",
        ["#F4F6F7"]="#19252B",
        ["#323A40"]="#EFF3F4",
        ["#404D52"]="#DDE8E9",
        ["#7ADFCC"]="#096C5F",
        ["#171B20"]="#F6F7F8",
        ["#30363A"]="#CFD6D8",
        ["#A8B2B7"]="#526069",
        ["#9CA6AC"]="#526069",
        ["#B6C0C6"]="#485963",
        ["#22282E"]="#FFFFFF",
        ["#373E44"]="#CCD5D8",
        ["#292D31"]="#F1F4F5",
        ["#2E403E"]="#CDE5E0",
        ["#B8C4C8"]="#475963",
        ["#BDC8CE"]="#485962",
        ["#BEC9D0"]="#44555F",
        ["#C3CFD3"]="#485962",
        ["#D9E0E3"]="#36454E",
        ["#DAE1E5"]="#26343C",
        ["#C2B0FC"]="#6542A0",
        ["#8EC8FF"]="#165F97",
        ["#FFBB88"]="#974811",
        ["#F4D581"]="#755807",
        ["#FEABC1"]="#9D3658",
    };
    static readonly Dictionary<string,SolidColorBrush> pinceles=new();
    static bool claro;
    static Color ColorActual(string codigo) => (Color)ColorConverter.ConvertFromString(claro && claros.TryGetValue(codigo,out var valor) ? valor : codigo);
    internal static SolidColorBrush Pincel(string codigo)
    {
        if(!pinceles.TryGetValue(codigo,out var pincel)) pinceles[codigo]=pincel=new SolidColorBrush(ColorActual(codigo));
        return pincel;
    }
    internal static void Aplicar(string tema)
    {
        claro=tema=="Claro";
        var app=Application.Current;
#pragma warning disable WPF0001 // WPF expone el cambio dinámico de tema como API experimental en .NET 10.
        app.ThemeMode=claro ? ThemeMode.Light : ThemeMode.Dark;
#pragma warning restore WPF0001
        foreach(var par in pinceles) par.Value.Color=ColorActual(par.Key);
        foreach(string codigo in claros.Keys) app.Resources["Pulso"+codigo[1..]]=new SolidColorBrush(ColorActual(codigo));
    }
}
