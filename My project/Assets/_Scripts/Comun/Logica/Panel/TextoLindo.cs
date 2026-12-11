using System.Text;

// Da formato (texto enriquecido de Unity) a las explicaciones y al detalle de una partida, para que se lean
// mejor: título en color, el nombre de cada medición en negrita y una viñeta de color. No cambia las palabras.
public static class TextoLindo
{
    public const string ColorTitulo = "#2E6B5E";   // verde azulado, la gama de las pantallas del profesional
    public const string ColorVineta = "#5E9C8C";

    // "Título\n• Nombre: explicación\n• ...\nCierre" → título destacado, viñetas con el nombre en negrita
    public static string Explicacion(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        string[] lineas = texto.Split('\n');
        var t = new StringBuilder();
        for (int i = 0; i < lineas.Length; i++)
        {
            string linea = lineas[i];
            if (i > 0) t.Append("\n\n");
            if (i == 0) t.Append("<b><color=").Append(ColorTitulo).Append('>').Append(linea).Append("</color></b>");
            else if (linea.StartsWith("• ")) t.Append("<color=").Append(ColorVineta).Append(">●</color> ").Append(Negrita(linea.Substring(2)));
            else t.Append("<i>").Append(linea).Append("</i>");
        }
        return t.ToString();
    }

    // Detalle de una partida: la primera línea (juego y fecha) como título; en las demás, cada "Nombre: valor"
    // con el nombre en negrita
    public static string Detalle(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        string[] lineas = texto.TrimEnd('\n').Split('\n');
        var t = new StringBuilder();
        for (int i = 0; i < lineas.Length; i++)
        {
            if (i > 0) t.Append('\n');
            if (i == 0) { t.Append("<b><color=").Append(ColorTitulo).Append('>').Append(lineas[i]).Append("</color></b>"); continue; }
            string[] partes = lineas[i].Split(new[] { "  ·  " }, System.StringSplitOptions.None);
            for (int j = 0; j < partes.Length; j++)
            {
                if (j > 0) t.Append("  ·  ");
                t.Append(Negrita(partes[j]));
            }
        }
        return t.ToString();
    }

    // "A: 1  ·  B: 2" → un renglón por dato, con el nombre en negrita (para cuadros angostos)
    public static string Renglones(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        string[] partes = texto.Split(new[] { "  ·  " }, System.StringSplitOptions.None);
        for (int i = 0; i < partes.Length; i++) partes[i] = Negrita(partes[i]);
        return string.Join("\n", partes);
    }

    // "Nombre: resto" → "<b>Nombre:</b> resto" (si no hay dos puntos, queda igual)
    static string Negrita(string texto)
    {
        int dos = texto.IndexOf(": ", System.StringComparison.Ordinal);
        return dos <= 0 ? texto : "<b>" + texto.Substring(0, dos + 1) + "</b>" + texto.Substring(dos + 1);
    }
}
