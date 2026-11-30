using System;

// Consulta del historial de un niño. Las políticas de la base solo dejan leer a quien corresponde.
public static class ContratoPanel
{
    // Las más nuevas primero. "desde" y "cantidad" sirven para pasar de página.
    public static string RutaHistorial(string perfilId, int desde, int cantidad) =>
        "/rest/v1/game_session_participants" +
        "?select=id,game_sessions!inner(id,game_id,started_at,duration_sec,paused_sec,completed,difficulty,level)," +
        "metrics(correct_answers,wrong_answers,hints_used),game_metrics_detail(metric_key,metric_value)" +
        "&profile_id=eq." + Uri.EscapeDataString(perfilId) +
        "&order=game_sessions(started_at).desc" +
        "&offset=" + desde + "&limit=" + cantidad;
}
