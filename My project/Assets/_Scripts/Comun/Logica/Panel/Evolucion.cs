using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public class Metrica
{
    public string Clave { get; }
    public string Nombre { get; }
    public string Unidad { get; }

    public Metrica(string clave, string nombre, string unidad)
    {
        Clave = clave;
        Nombre = nombre;
        Unidad = unidad;
    }
}

public class Punto
{
    public string Fecha;      // ISO, como llega de la base
    public double Valor;
}

// Cómo cambia una métrica a lo largo de las partidas. Solo describe: no interpreta si es mejor o peor.
public static class Evolucion
{
    public const int PartidasPorExtremo = 3;

    // Las métricas que se pueden elegir para un juego
    public static List<Metrica> Metricas(Guid juego)
    {
        var lista = new List<Metrica>();
        if (juego != IdsDeJuegos.Linea)
        {
            lista.Add(new Metrica("aciertos", "Aciertos", ""));
            lista.Add(new Metrica("errores", "Errores", ""));
            lista.Add(new Metrica("pistas", "Pistas", ""));
        }
        foreach (var (clave, etiqueta, unidad) in FormatoPanel.Etiquetas(juego))
            lista.Add(new Metrica(clave, etiqueta, unidad));
        lista.Add(new Metrica("duracion", "Tiempo de juego", " s"));
        return lista;
    }

    // null si la partida no tiene ese dato
    public static double? Valor(Participacion p, string clave)
    {
        if (clave == "duracion") return p.game_sessions.duration_sec;

        if (clave == "aciertos" || clave == "errores" || clave == "pistas")
        {
            if (p.metrics == null || p.metrics.Length == 0) return null;
            DatosMetricas m = p.metrics[0];
            return clave == "aciertos" ? m.correct_answers : clave == "errores" ? m.wrong_answers : m.hints_used;
        }

        DatosDetalle d = p.game_metrics_detail?.FirstOrDefault(x => x.metric_key == clave);
        return d != null ? d.metric_value : (double?)null;
    }

    // De la más vieja a la más nueva; las partidas sin el dato se saltean
    public static List<Punto> Serie(IEnumerable<Participacion> partidas, string clave)
    {
        return partidas
            .Select(p => new { p.game_sessions.started_at, valor = Valor(p, clave) })
            .Where(x => x.valor.HasValue)
            .OrderBy(x => DateTimeOffset.Parse(x.started_at, CultureInfo.InvariantCulture))
            .Select(x => new Punto { Fecha = x.started_at, Valor = x.valor.Value })
            .ToList();
    }

    // Altura de una barra entre 0 y 1
    public static float Altura(double valor, double maximo) =>
        maximo <= 0 ? 0f : (float)Math.Max(0, Math.Min(1, valor / maximo));

    // Promedio de las primeras partidas frente a las últimas, sin que se superpongan
    public static string Comparar(IList<Punto> serie, string unidad)
    {
        if (serie.Count < 2) return "Hacen falta al menos 2 partidas para comparar.";

        int n = Math.Min(PartidasPorExtremo, serie.Count / 2);
        double antes = serie.Take(n).Average(p => p.Valor);
        double despues = serie.Skip(serie.Count - n).Average(p => p.Valor);
        double diferencia = Math.Round(despues - antes, 2);

        string primeras = n == 1 ? "Primera partida" : "Promedio de las primeras " + n;
        string ultimas = n == 1 ? "última" : "de las últimas " + n;
        string cambio = diferencia == 0 ? "sin cambios" : (diferencia > 0 ? "+" : "") + FormatoPanel.Numero(diferencia) + unidad;

        return primeras + ": " + FormatoPanel.Numero(antes) + unidad + "  ·  " + ultimas + ": " +
               FormatoPanel.Numero(despues) + unidad + "  ·  Diferencia: " + cambio;
    }
}
