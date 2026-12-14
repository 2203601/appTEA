using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// Convierte los datos guardados en el texto que lee el adulto. No usa Unity.
public static class FormatoPanel
{
    public static string NombreJuego(string juegoId)
    {
        if (!Guid.TryParse(juegoId, out Guid id)) return "Juego";
        if (id == IdsDeJuegos.Memoria) return "Memoria";
        if (id == IdsDeJuegos.Encajar) return "Encajar piezas";
        if (id == IdsDeJuegos.Completar) return "Completar";
        if (id == IdsDeJuegos.Linea) return "Seguir la línea";
        if (id == IdsDeJuegos.Emociones) return "Emociones";
        if (id == IdsDeJuegos.Objetos) return "Identificar objetos";
        return "Juego";
    }

    public static string Dificultad(string valor)
    {
        switch (valor)
        {
            case "facil": return "Fácil";
            case "medio": return "Medio";
            case "dificil": return "Difícil";
            default: return "-";
        }
    }

    public static string Duracion(int segundos)
    {
        if (segundos < 60) return segundos + " s";
        return segundos / 60 + " min " + (segundos % 60).ToString("00") + " s";
    }

    // La base guarda la hora en UTC; se muestra en la hora del dispositivo
    public static string Fecha(string iso, TimeZoneInfo zona)
    {
        if (!DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset fecha))
            return "-";
        return TimeZoneInfo.ConvertTime(fecha, zona).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    // Una línea de la lista
    public static string Resumen(Participacion p, TimeZoneInfo zona)
    {
        DatosSesion s = p.game_sessions;
        return Fecha(s.started_at, zona) + "  ·  " + NombreJuego(s.game_id) + "  ·  " + Dificultad(s.difficulty) +
               "  ·  " + Duracion(s.duration_sec) + (s.completed ? "" : "  ·  Incompleta");
    }

    public static string Detalle(Participacion p, TimeZoneInfo zona)
    {
        DatosSesion s = p.game_sessions;
        var t = new StringBuilder();
        t.Append(NombreJuego(s.game_id)).Append("  ·  ").Append(Fecha(s.started_at, zona)).Append('\n');
        t.Append("Nivel ").Append(s.level).Append(" (").Append(Dificultad(s.difficulty)).Append(")  ·  ")
         .Append(s.completed ? "Completada" : "Incompleta").Append('\n');
        t.Append("Tiempo de juego: ").Append(Duracion(s.duration_sec));
        if (s.paused_sec > 0) t.Append("  ·  En pausa: ").Append(Duracion(s.paused_sec));
        t.Append('\n');

        Guid.TryParse(s.game_id, out Guid juego);
        DatosMetricas m = p.metrics != null && p.metrics.Length > 0 ? p.metrics[0] : null;

        // Seguir la línea no tiene aciertos, errores ni pistas
        if (m != null && juego != IdsDeJuegos.Linea)
            t.Append("Aciertos: ").Append(m.correct_answers).Append("  ·  Errores: ").Append(m.wrong_answers)
             .Append("  ·  Pistas: ").Append(m.hints_used).Append('\n');

        var valores = new Dictionary<string, double>();
        if (p.game_metrics_detail != null)
            foreach (DatosDetalle d in p.game_metrics_detail) valores[d.metric_key] = d.metric_value;

        foreach (var (clave, etiqueta, unidad) in Etiquetas(juego))
        {
            if (!valores.TryGetValue(clave, out double valor)) continue;
            t.Append(etiqueta).Append(": ").Append(Numero(valor)).Append(unidad).Append('\n');
            valores.Remove(clave);
        }

        // Confusiones de emociones, de la más repetida a la menos
        foreach (var confusion in valores.Where(v => v.Key.StartsWith("confusion:"))
                     .OrderByDescending(v => v.Value).ThenBy(v => v.Key, StringComparer.Ordinal).ToList())
        {
            string[] par = confusion.Key.Substring("confusion:".Length).Split('>');
            if (par.Length != 2) continue;
            t.Append("Era ").Append(par[0]).Append(" y eligió ").Append(par[1]).Append(": ")
             .Append(Numero(confusion.Value)).Append(confusion.Value == 1 ? " vez" : " veces").Append('\n');
            valores.Remove(confusion.Key);
        }

        // Una métrica nueva sin etiqueta se muestra igual, para no ocultar datos
        foreach (var resto in valores.OrderBy(v => v.Key, StringComparer.Ordinal))
            t.Append(resto.Key).Append(": ").Append(Numero(resto.Value)).Append('\n');

        return t.ToString().TrimEnd('\n');
    }

    internal static (string, string, string)[] Etiquetas(Guid juego)
    {
        if (juego == IdsDeJuegos.Memoria)
            return new[] { ("intentos", "Intentos", "") };
        if (juego == IdsDeJuegos.Completar)
            return new[]
            {
                ("items", "Casilleros completados", ""), ("items_primer_intento", "Al primer intento", ""),
                ("items_con_pista", "Con pista", ""), ("porcentaje_correctas", "Respuestas correctas", " %")
            };
        if (juego == IdsDeJuegos.Emociones)
            return new[]
            {
                ("items", "Rondas resueltas", ""), ("items_primer_intento", "Al primer intento", ""),
                ("porcentaje_correctas", "Acierto", " %")
            };
        if (juego == IdsDeJuegos.Encajar)
            return new[]
            {
                ("items", "Piezas colocadas", ""), ("items_primer_intento", "Al primer intento", ""),
                ("items_con_pista", "Con ayuda", ""), ("arrastres", "Arrastres", ""), ("llegadas", "Llegó al lugar", ""),
                ("detenciones_antes", "Se detuvo antes", ""), ("arrastre_promedio_seg", "Sostuvo la pieza (promedio)", " s"),
                ("arrastre_max_seg", "Sostuvo la pieza (máximo)", " s")
            };
        if (juego == IdsDeJuegos.Linea)
            return new[]
            {
                ("figuras_completadas", "Figuras completadas", ""), ("precision_pct", "Precisión del trazo", " %"),
                ("salidas", "Salidas del camino", ""), ("salida_max_pct", "Mayor distancia fuera del camino", " % de la figura"),
                ("frenos", "Frenos", ""), ("frenado_total_seg", "Tiempo frenado", " s")
            };
        if (juego == IdsDeJuegos.Objetos)
            return new[]
            {
                ("espera_tolerada_seg", "Esperó con el dedo apoyado", " s"), ("levantadas_antes", "Levantó el dedo antes", "")
            };
        return new (string, string, string)[0];
    }

    // Con coma decimal, como se escribe en Argentina
    public static string Numero(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');
}
