using System;

// Respuesta de la consulta del panel: la participación de un niño en una sesión, con la sesión y sus
// métricas. Los nombres coinciden con las tablas, así los lee JsonUtility (un número vacío llega como 0).
[Serializable]
public class Participacion
{
    public string id;
    public DatosSesion game_sessions;
    public DatosMetricas[] metrics;
    public DatosDetalle[] game_metrics_detail;
}

[Serializable]
public class DatosSesion
{
    public string id;
    public string game_id;
    public string started_at;
    public int duration_sec;
    public int paused_sec;
    public bool completed;
    public string difficulty;
    public int level;
}

[Serializable]
public class DatosMetricas
{
    public int correct_answers;
    public int wrong_answers;
    public int hints_used;
}

[Serializable]
public class DatosDetalle
{
    public string metric_key;
    public double metric_value;
}

[Serializable]
public class ListaDeParticipaciones
{
    public Participacion[] items;
}
