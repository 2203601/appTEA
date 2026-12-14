using System;
using System.Globalization;

// Consulta del historial de un niño. Las políticas de la base solo dejan leer a quien corresponde.
public static class ContratoPanel
{
    // Las más nuevas primero. "desde" y "cantidad" sirven para pasar de página.
    public static string RutaHistorial(string perfilId, int desde, int cantidad) =>
        Base(perfilId) + "&offset=" + desde + "&limit=" + cantidad;

    // Partidas completadas de un juego, para ver la evolución.
    // dificultad y desde son opcionales (null = todas / sin límite de fecha).
    public static string RutaEvolucion(string perfilId, Guid juegoId, string dificultad, DateTime? desde, int cantidad,
        DateTime? antesDe = null)
    {
        string ruta = Base(perfilId) + "&game_sessions.game_id=eq." + juegoId + "&game_sessions.completed=is.true";
        if (dificultad != null) ruta += "&game_sessions.difficulty=eq." + Uri.EscapeDataString(dificultad);
        if (desde.HasValue)
            ruta += "&game_sessions.started_at=gte." +
                    desde.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        if (antesDe.HasValue)
            ruta += "&game_sessions.started_at=lt." +
                    antesDe.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        return ruta + "&limit=" + cantidad;
    }

    // Cuánto jugó hoy un niño en todas las tablets: la duración de sus partidas desde "desde" (la medianoche de acá)
    public static string RutaJugadoDesde(string perfilId, DateTime desde) =>
        "/rest/v1/game_session_participants?select=game_sessions!inner(duration_sec)" +
        "&profile_id=eq." + Uri.EscapeDataString(perfilId) +
        "&game_sessions.started_at=gte." +
        desde.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    internal static string Base(string perfilId) =>
        "/rest/v1/game_session_participants" +
        "?select=id,game_sessions!inner(id,game_id,started_at,duration_sec,paused_sec,completed,difficulty,level)," +
        "metrics(correct_answers,wrong_answers,hints_used),game_metrics_detail(metric_key,metric_value)" +
        "&profile_id=eq." + Uri.EscapeDataString(perfilId) +
        "&order=game_sessions(started_at).desc";
}
