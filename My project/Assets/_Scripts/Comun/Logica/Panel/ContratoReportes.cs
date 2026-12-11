using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Pedidos de los reportes. La base solo deja crearlos al profesional vinculado; la familia ve únicamente
// los que él compartió.
public static class ContratoReportes
{
    public const int MaximoPartidas = 1000;   // el máximo que devuelve Supabase en un pedido
    public const string RutaCrear = "/rest/v1/reports";
    public const string RutaJuegos = "/rest/v1/report_games";

    // Las partidas desde el comienzo del día "desde" hasta el final del día "hasta", en la hora del dispositivo
    public static string RutaPartidas(string perfilId, DateTime desde, DateTime hasta, TimeZoneInfo zona) =>
        ContratoPanel.Base(perfilId) +
        "&game_sessions.started_at=gte." + Utc(desde, zona) +
        "&game_sessions.started_at=lt." + Utc(hasta.AddDays(1), zona) +
        "&limit=" + MaximoPartidas;

    static string Utc(DateTime dia, TimeZoneInfo zona) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(dia.Date, DateTimeKind.Unspecified), zona)
            .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static string RutaListar(string perfilId, int desde, int cantidad) =>
        "/rest/v1/reports?select=id,date_from,date_to,total_sessions,observations,generated_by,shared&profile_id=eq." +
        Uri.EscapeDataString(perfilId) + "&order=generated_at.desc&offset=" + desde + "&limit=" + cantidad;

    // Compartir (PATCH) un reporte con la familia, o dejar de hacerlo
    public static string RutaCompartir(string reporteId) => "/rest/v1/reports?id=eq." + Uri.EscapeDataString(reporteId);

    public static string CuerpoCompartir(bool compartido) => "{\"shared\":" + (compartido ? "true" : "false") + "}";

    public static string CuerpoCrear(string perfilId, string profesionalId, DateTime desde, DateTime hasta,
        ResumenReporte resumen, string observaciones)
    {
        string nota = (observaciones ?? "").Trim();
        return "{\"profile_id\":" + ContratoSubida.Texto(perfilId) +
               ",\"generated_by\":" + ContratoSubida.Texto(profesionalId) +
               ",\"report_type\":\"periodo\"" +
               ",\"date_from\":" + Fecha(desde) +
               ",\"date_to\":" + Fecha(hasta) +
               ",\"total_sessions\":" + resumen.Partidas +
               ",\"total_time_sec\":" + resumen.TiempoSeg +
               ",\"avg_correct_pct\":" + (resumen.PorcentajeAciertos == null
                   ? "null" : resumen.PorcentajeAciertos.Value.ToString(CultureInfo.InvariantCulture)) +
               ",\"observations\":" + (nota.Length == 0 ? "null" : ContratoSubida.Texto(nota)) + "}";
    }

    static string Fecha(DateTime f) => "\"" + f.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "\"";

    // Qué juegos eligió el profesional para un reporte guardado
    public static string RutaJuegosDe(string reporteId) =>
        RutaJuegos + "?select=game_id&report_id=eq." + Uri.EscapeDataString(reporteId);

    public static List<Guid> LeerJuegos(ListaDeJuegosDelReporte lista)
    {
        var juegos = new List<Guid>();
        if (lista?.items == null) return juegos;
        foreach (JuegoDelReporte j in lista.items)
            if (Guid.TryParse(j.game_id, out Guid id) && !juegos.Contains(id)) juegos.Add(id);
        return juegos;
    }

    public static string CuerpoJuegos(string reporteId, IEnumerable<Guid> juegos) =>
        "[" + string.Join(",", juegos.Select(j =>
            "{\"report_id\":" + ContratoSubida.Texto(reporteId) + ",\"game_id\":\"" + j + "\"}")) + "]";
}
