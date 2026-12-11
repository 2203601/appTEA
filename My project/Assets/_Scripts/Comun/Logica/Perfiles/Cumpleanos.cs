using System;

// El día del cumpleaños del niño, el dino lo saluda. Quien nació un 29 de febrero lo festeja el 1 de marzo en los
// años no bisiestos (igual que ContratoPerfiles.Edad).
public static class Cumpleanos
{
    public static bool EsHoy(string nacimientoIso, DateTime hoy)
    {
        DateTime? f = ContratoPerfiles.LeerFechaDeLaBase(nacimientoIso);
        if (f == null) return false;
        if (f.Value.Month == 2 && f.Value.Day == 29 && !DateTime.IsLeapYear(hoy.Year))
            return hoy.Month == 3 && hoy.Day == 1;
        return hoy.Month == f.Value.Month && hoy.Day == f.Value.Day;
    }

    public static string Saludo(string nombre) =>
        string.IsNullOrWhiteSpace(nombre) ? "¡Feliz cumple!" : "¡Feliz cumple, " + nombre.Trim() + "!";
}
