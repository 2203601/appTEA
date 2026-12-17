using System;

// Límite de tiempo de juego por día para cada perfil. Lo elige el adulto (0 = sin límite) y se guarda en
// profiles.daily_time_limit, en minutos. La partida que está en curso nunca se corta: el límite se aplica al
// querer empezar otra.
public static class LimiteDeTiempo
{
    public static readonly int[] Opciones = { 0, 15, 30, 45, 60, 90, 120 };

    public static int Indice(int minutos)
    {
        int i = Array.IndexOf(Opciones, minutos);
        return i < 0 ? 0 : i;
    }

    public static string Nombre(int minutos)
    {
        if (minutos <= 0) return "Sin límite";
        if (minutos < 60) return minutos + " min";
        return minutos % 60 == 0 ? minutos / 60 + " h" : minutos / 60 + " h " + minutos % 60 + " min";
    }

    // Segundos que quedan hoy; null si no hay límite
    public static int? Restante(int limiteMinutos, int jugadoSeg) =>
        limiteMinutos <= 0 ? (int?)null : Math.Max(0, limiteMinutos * 60 - Math.Max(0, jugadoSeg));

    // Total jugado según las partidas que devuelve la base
    public static int SumarDuraciones(Participacion[] partidas)
    {
        int total = 0;
        foreach (Participacion p in partidas ?? new Participacion[0])
            if (p?.game_sessions != null) total += Math.Max(0, p.game_sessions.duration_sec);
        return total;
    }

    public static bool Agotado(int limiteMinutos, int jugadoSeg) => Restante(limiteMinutos, jugadoSeg) == 0;

    // Qué parte del tiempo de hoy queda (1 = todo, 0 = nada); 1 si no hay límite
    public static float Fraccion(int limiteMinutos, int jugadoSeg)
    {
        int? queda = Restante(limiteMinutos, jugadoSeg);
        return queda == null ? 1f : (float)queda.Value / (limiteMinutos * 60);
    }

    // Lo que ve el niño: minutos redondeados para arriba, para que "0 min" signifique que se terminó
    static readonly string[] Descansar =
    {
        "Por hoy, ¡a descansar!", "¡Qué lindo jugar hoy! Mañana más.", "Por hoy terminamos. ¡Hasta mañana!",
        "Hoy jugamos mucho. ¡A descansar!",
    };

    // "variante" (por ejemplo el día del año) cambia la frase de "se terminó" para que no sea siempre la misma
    public static string TextoRestante(int limiteMinutos, int jugadoSeg, int variante = 0)
    {
        int? queda = Restante(limiteMinutos, jugadoSeg);
        if (queda == null) return "";
        if (queda.Value == 0) return Descansar[Math.Abs(variante) % Descansar.Length];
        int minutos = (queda.Value + 59) / 60;
        return minutos == 1 ? "Hoy queda 1 min" : "Hoy quedan " + minutos + " min";
    }

    static readonly string[] Dormido =
    {
        "Zzz... ¡Jugamos mucho hoy! Mañana seguimos.", "Zzz... Estoy cansadito. ¡Mañana jugamos más!",
        "Zzz... Ya es hora de descansar. ¡Hasta mañana!", "Zzz... Descansamos un ratito. ¡Mañana seguimos!",
    };

    static readonly string[] DormidoDeNoche =
    {
        "Zzz... ¡Buenas noches! Mañana jugamos de nuevo.", "Zzz... Ya es de noche. ¡A soñar bonito!",
        "Zzz... Tengo sueñito. ¡Hasta mañana!",
    };

    // De noche (desde las 19 hasta las 5) el dino se despide con buenas noches
    public static string FraseDormido(int numero, int hora = 12) =>
        hora >= 19 || hora < 6 ? DormidoDeNoche[Math.Abs(numero) % DormidoDeNoche.Length] : Dormido[Math.Abs(numero) % Dormido.Length];

    // daily_time_limit: null en la base si no hay límite
    public static string CuerpoLimite(int minutos) =>
        "{\"daily_time_limit\":" + (minutos <= 0 ? "null" : minutos.ToString()) + "}";
}
