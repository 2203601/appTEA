using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Totales de las partidas de un período
public class ResumenReporte
{
    public int Partidas;
    public int Completadas;
    public int TiempoSeg;
    public double? PorcentajeAciertos;   // null si ninguna partida tuvo respuestas para contar
}

// Un reporte guardado. Los nombres coinciden con la tabla reports, así lo lee JsonUtility.
[Serializable]
public class DatosReporte
{
    public string id;
    public string date_from;
    public string date_to;
    public int total_sessions;
    public string observations;
    public string generated_by;   // el profesional que lo generó
    public bool shared;           // la familia lo ve solo si está compartido
    public string generated_at;
}

// Un juego de un reporte guardado (tabla report_games)
[Serializable]
public class JuegoDelReporte
{
    public string game_id;
}

[Serializable]
public class ListaDeJuegosDelReporte
{
    public JuegoDelReporte[] items;
}

[Serializable]
public class ListaDeReportes
{
    public DatosReporte[] items;
}

// Reporte de un niño entre dos fechas. Solo describe lo que pasó: no interpreta si es mejor o peor.
public static class Reportes
{
    public const int LargoMaximoObservaciones = 200;
    public const int MetricasPorJuego = 3;

    static readonly Guid[] Orden =
    {
        IdsDeJuegos.Memoria, IdsDeJuegos.Encajar, IdsDeJuegos.Completar, IdsDeJuegos.Linea, IdsDeJuegos.Emociones,
        IdsDeJuegos.Objetos
    };

    // Devuelve null si el período sirve, o el mensaje para mostrar. Las fechas llegan como DD/MM/AAAA.
    public static string Validar(string desde, string hasta, DateTime hoy)
    {
        if (string.IsNullOrWhiteSpace(desde) || string.IsNullOrWhiteSpace(hasta)) return "Elegí las dos fechas.";
        DateTime? d = ContratoPerfiles.LeerFecha(desde);
        DateTime? h = ContratoPerfiles.LeerFecha(hasta);
        if (d == null || h == null) return "Esa fecha no existe. Revisá el día y el mes.";
        if (d > h) return "La fecha \"Desde\" tiene que ser anterior a \"Hasta\".";
        if (d > hoy.Date) return "La fecha \"Desde\" no puede ser posterior a hoy.";
        return null;
    }

    public static ResumenReporte Resumir(IEnumerable<Participacion> partidas)
    {
        var resumen = new ResumenReporte();
        var porcentajes = new List<double>();
        foreach (Participacion p in partidas)
        {
            resumen.Partidas++;
            if (p.game_sessions.completed) resumen.Completadas++;
            resumen.TiempoSeg += p.game_sessions.duration_sec;

            // Seguir la línea no tiene aciertos ni errores
            if (Es(p, IdsDeJuegos.Linea) || p.metrics == null || p.metrics.Length == 0) continue;
            int respuestas = p.metrics[0].correct_answers + p.metrics[0].wrong_answers;
            if (respuestas > 0) porcentajes.Add(100.0 * p.metrics[0].correct_answers / respuestas);
        }
        if (porcentajes.Count > 0) resumen.PorcentajeAciertos = Math.Round(porcentajes.Average(), 1);
        return resumen;
    }

    // Los juegos que tienen partidas en el período, siempre en el mismo orden
    public static List<Guid> Juegos(IEnumerable<Participacion> partidas)
    {
        var lista = partidas.ToList();
        return Orden.Where(juego => lista.Any(p => Es(p, juego))).ToList();
    }

    // Los juegos que el profesional puede elegir para un reporte (los que ya están en la app)
    public static IReadOnlyList<Guid> Elegibles => ExplicacionMetricas.Juegos;

    // Solo las partidas de los juegos elegidos; sin elección (reportes viejos), todas
    public static Participacion[] Filtrar(IEnumerable<Participacion> partidas, ICollection<Guid> elegidos)
    {
        if (elegidos == null || elegidos.Count == 0) return partidas.ToArray();
        return partidas.Where(p => Guid.TryParse(p.game_sessions.game_id, out Guid id) && elegidos.Contains(id)).ToArray();
    }

    public static string ValidarJuegos(ICollection<Guid> elegidos) =>
        elegidos == null || elegidos.Count == 0 ? "Elegí al menos un juego." : null;

    public static List<Participacion> DelJuego(IEnumerable<Participacion> partidas, Guid juego) =>
        partidas.Where(p => Es(p, juego)).ToList();

    static bool Es(Participacion p, Guid juego) => Guid.TryParse(p.game_sessions.game_id, out Guid id) && id == juego;

    public static string TextoPeriodo(DateTime desde, DateTime hasta) => "Del " + Dia(desde) + " al " + Dia(hasta);

    static string Dia(DateTime f) => f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string TextoResumen(DateTime desde, DateTime hasta, ResumenReporte r) =>
        TextoPeriodo(desde, hasta) + "  ·  " + Cantidad(r.Partidas) + "  ·  " + FormatoPanel.Duracion(r.TiempoSeg) +
        (r.PorcentajeAciertos == null ? "" : "  ·  Aciertos: " + FormatoPanel.Numero(r.PorcentajeAciertos.Value) + " %");

    // Las tres cifras importantes, grandes arriba del reporte: número destacado y, debajo, qué es
    public static string[] Cifras(ResumenReporte r) => new[]
    {
        Cifra(r.Partidas.ToString(CultureInfo.InvariantCulture),
              (r.Partidas == 1 ? "partida" : "partidas") + " (" + r.Completadas + (r.Completadas == 1 ? " completada)" : " completadas)")),
        Cifra(FormatoPanel.Duracion(r.TiempoSeg), "de juego"),
        r.PorcentajeAciertos == null
            ? Cifra("—", "sin aciertos para contar")
            : Cifra(FormatoPanel.Numero(r.PorcentajeAciertos.Value) + " %", "de aciertos"),
    };

    static string Cifra(string numero, string que) =>
        "<size=26><b>" + numero + "</b></size>\n" + que;

    static string Cantidad(int partidas) => partidas == 1 ? "1 partida" : partidas + " partidas";

    // Dos líneas: cuánto jugó y los promedios de las partidas completadas
    public static string TextoJuego(IList<Participacion> delJuego, Guid juego)
    {
        ResumenReporte r = Resumir(delJuego);
        string primera = Cantidad(r.Partidas) + " (" + r.Completadas + (r.Completadas == 1 ? " completada" : " completadas") + ")  ·  Tiempo: " +
                         FormatoPanel.Duracion(r.TiempoSeg);

        var completas = delJuego.Where(p => p.game_sessions.completed).ToList();
        var promedios = new List<string>();
        foreach (Metrica m in Evolucion.Metricas(juego).Take(MetricasPorJuego))
        {
            List<Punto> serie = Evolucion.Serie(completas, m.Clave);
            if (serie.Count > 0)
                promedios.Add(m.Nombre + " " + FormatoPanel.Numero(serie.Average(p => p.Valor)) + m.Unidad);
        }
        return primera + "\n" + (promedios.Count == 0
            ? "Sin partidas completadas."
            : "Promedio por partida: " + string.Join("  ·  ", promedios));
    }

    // Una línea de la lista de reportes guardados. Al profesional se le marca cuáles ve la familia.
    public static string TextoFila(DatosReporte reporte, bool profesional)
    {
        string texto = "Del " + ContratoPerfiles.FechaParaMostrar(reporte.date_from) + " al " +
                       ContratoPerfiles.FechaParaMostrar(reporte.date_to) + "  ·  " + Cantidad(reporte.total_sessions);
        if (!string.IsNullOrWhiteSpace(reporte.observations)) texto += "  ·  con observación";
        return profesional && reporte.shared ? texto + "  ·  compartido" : texto;
    }
}
