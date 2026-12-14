using System;

// Cómo mide la app cada juego, en palabras, para el profesional que lee un reporte.
// Si cambia la forma de medir de un juego, hay que cambiar este texto.
public static class ExplicacionMetricas
{
    public const string General =
        "¡Así hago las cuentas!\n" +
        "• Tiempo de juego: no cuenta las pausas ni el rato con la app en segundo plano.\n" +
        "• Completada: terminó todas las rondas. Si salió antes, queda incompleta.\n" +
        "• Los totales cuentan todas las partidas; los promedios y gráficos, solo las completadas.\n" +
        "• Aciertos (%) del período: promedio, por partida, de aciertos sobre aciertos más errores " +
        "(no incluye Seguir la línea).\n" +
        "• Comparación: promedio de las primeras partidas (hasta 3) frente al de las últimas.\n" +
        "La app describe lo que pasó; no interpreta si es mejor o peor.";

    // Se lee antes de generar un reporte
    public const string Reporte =
        "¡Hola! Elegí las fechas y tildá los juegos. Te muestro cada uno con promedios y un gráfico.\n" +
        "La familia no lo ve hasta que lo compartas.";

    // Las páginas de "¿Cómo se mide?": primero lo general y después cada juego implementado
    public static readonly Guid[] Juegos =
    {
        IdsDeJuegos.Memoria, IdsDeJuegos.Encajar, IdsDeJuegos.Completar, IdsDeJuegos.Linea, IdsDeJuegos.Emociones,
        IdsDeJuegos.Objetos
    };

    public static int Paginas => Juegos.Length + 1;

    public static int PaginaDe(Guid juego) => Array.IndexOf(Juegos, juego) + 1;   // 0 = general

    public static string Pagina(int numero) => numero <= 0 || numero > Juegos.Length ? General : De(Juegos[numero - 1]);

    public static string De(Guid juego)
    {
        if (juego == IdsDeJuegos.Memoria)
            return "Memoria\n" +
                   "• Acierto: encontró un par.\n" +
                   "• Error: dio vuelta dos cartas distintas.\n" +
                   "• Intentos: veces que dio vuelta dos cartas (aciertos más errores).\n" +
                   "• Pista: tras 180 segundos sin encontrar un par, brilla la carta que corresponde.";
        if (juego == IdsDeJuegos.Encajar)
            return "Encajar piezas\n" +
                   "• Acierto o pieza colocada: la pieza quedó en su lugar.\n" +
                   "• Error: en Fácil y Medio, soltar una pieza equivocada sobre la silueta; en Difícil, " +
                   "soltar sin que encaje.\n" +
                   "• Arrastres: veces que movió una pieza (no cuentan los toques muy cortos).\n" +
                   "• Se detuvo antes: la soltó antes de llegar al lugar.\n" +
                   "• Pista: brilla la pieza tras 20 segundos sin tocar la pantalla y, en Fácil y Medio, " +
                   "desde el segundo error.\n" +
                   "• Al primer intento: colocada en el primer arrastre, sin pista. Con ayuda: colocada después de una pista.\n" +
                   "• Sostuvo la pieza: segundos de cada arrastre, en promedio y el máximo.";
        if (juego == IdsDeJuegos.Completar)
            return "Completar\n" +
                   "• Acierto: completó un casillero.\n" +
                   "• Error: cada opción incorrecta que tocó.\n" +
                   "• Pista: al segundo error en un casillero, la opción correcta late (una por casillero).\n" +
                   "• Al primer intento: casilleros completados sin ningún error.\n" +
                   "• Respuestas correctas (%): casilleros al primer intento sobre casilleros completados.";
        if (juego == IdsDeJuegos.Linea)
            return "Seguir la línea\n" +
                   "• No tiene aciertos, errores ni pistas.\n" +
                   "• Precisión del trazo: parte del recorrido del dedo que fue dentro del camino.\n" +
                   "• Salidas: veces que se salió del camino. Mayor distancia: cuánto se alejó, " +
                   "en relación con el tamaño de la figura.\n" +
                   "• Freno: dedo apoyado y quieto medio segundo o más, después de haber arrancado.\n" +
                   "• Tiempo frenado: la suma de esos frenos.";
        if (juego == IdsDeJuegos.Emociones)
            return "Emociones\n" +
                   "• Acierto o ronda resuelta: eligió la emoción correcta.\n" +
                   "• Error: cada emoción equivocada que eligió. En el detalle de la partida se ve cuál confundió con cuál.\n" +
                   "• Pista: al segundo error se destaca la correcta (una por ronda).\n" +
                   "• Al primer intento: rondas resueltas sin ningún error.\n" +
                   "• Acierto (%): rondas al primer intento sobre rondas resueltas.";
        if (juego == IdsDeJuegos.Objetos)
            return "Identificar objetos\n" +
                   "• Acierto: encontró el objeto de su turno.\n" +
                   "• Error: tocó otro lugar en su turno.\n" +
                   "• Pista: al segundo error del turno se marca la zona.\n" +
                   "• Quien espera deja el dedo en su huella mientras la otra persona busca.\n" +
                   "• Esperó con el dedo apoyado: segundos que sostuvo la huella.\n" +
                   "• Levantó el dedo antes: veces que lo sacó sin que terminara el turno.";
        return "Todavía no hay una explicación para este juego.";
    }
}
