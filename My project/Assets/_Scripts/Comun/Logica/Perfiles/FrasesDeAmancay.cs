using System;

// Amancay: el dino que acompaña a los profesionales. Es el mismo para todos y explica cada parte de su pantalla.
// Habla de manera clara y amable, sin tecnicismos.
public static class FrasesDeAmancay
{
    public const string Nombre = "Amancay";

    static readonly string[] Consejos =
    {
        "Soy Amancay. Tocame cuando quieras y te cuento algo.",
        "Los juegos no marcan errores: registran cómo juega cada niño, sin presión.",
        "En el seguimiento ves la evolución de cada paciente.",
        "Podés generar reportes para compartir con la familia.",
        "Para sumar un paciente, la familia te da el código de su perfil.",
    };

    // Qué es cada sección de la pantalla del profesional (por el nombre del panel)
    public static string Panel(string nombreDelPanel)
    {
        switch (nombreDelPanel)
        {
            case "PanelEstado": return "Acá ves el estado de tu cuenta. Cuando la aprueben, vas a poder entrar.";
            case "PanelInicio": return "¡Hola! Soy Amancay. Desde acá ves a tus pacientes o sumás uno nuevo.";
            case "PanelPacientes": return "Estos son tus pacientes. Tocá uno para ver cómo le va en los juegos.";
            case "PanelVincular": return "Pedile a la familia el código del perfil y escribilo acá.";
            case "PanelHistorial": return "Estas son las partidas. Elegí juego, nivel y período para comparar.";
            case "PanelDetalle": return "Este es el detalle de una partida: cuánto tardó y cómo le fue.";
            case "PanelEvolucion": return "El gráfico muestra cómo fue cambiando con el tiempo.";
            case "PanelReportes": return "Acá armás reportes para guardar o compartir con la familia.";
            default: return "¡Hola! Soy Amancay.";
        }
    }

    public static string Consejo(int numero) => Consejos[Math.Abs(numero) % Consejos.Length];
}
