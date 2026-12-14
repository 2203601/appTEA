using System;

// Lo que dice el dino. Frases cortas, cálidas y sin presión; nunca marcan un error ni apuran.
public static class FrasesDelDino
{
    static readonly string[] AlTocar =
    {
        "¡Hola!", "¡Me hacés cosquillas!", "¡Qué bueno verte!", "¡Acá estoy!", "¡Un abrazo grande!",
        "¡Me gusta jugar con vos!", "¡Sos un genio!", "¡Qué divertido!", "¡Te quiero mucho!",
    };

    static readonly string[] EnElInicio =
    {
        "¡Hola! ¿Jugamos?", "¡Qué lindo verte!", "¡Te estaba esperando!", "¡Hoy va a ser un lindo día!",
        "¡Vamos a divertirnos!",
    };

    // Al iniciar sesión todavía no se sabe quién juega: saludo general, para el adulto y el niño
    static readonly string[] AlIniciarSesion =
    {
        "¡Hola! ¡Qué bueno verte!", "¡Te estaba esperando!", "¡Entrá y jugamos juntos!", "¡Hola! ¿Jugamos un ratito?",
    };

    static readonly string[] EnElMenu =
    {
        "¿A qué jugamos hoy?", "¡Elegí el que quieras!", "¡Todos son divertidos!", "¡Yo juego con vos!",
    };

    static readonly string[] AlTerminar =
    {
        "¡Lo lograste!", "¡Qué bien jugaste!", "¡Estoy muy orgulloso!", "¡Sos un genio!", "¡Qué lindo jugar con vos!",
    };

    static string Elegir(string[] frases, int numero) => frases[Math.Abs(numero) % frases.Length];

    // Cuando le ponen nombre, una frase más es su nombre
    public static string Tocar(string nombre, int numero)
    {
        bool tieneNombre = !string.IsNullOrEmpty(nombre);
        int cual = Math.Abs(numero) % (AlTocar.Length + (tieneNombre ? 1 : 0));
        return cual < AlTocar.Length ? AlTocar[cual] : "¡Me llamo " + nombre + "!";
    }

    // Con nombre, de vez en cuando se presenta
    public static string Inicio(string nombre, int numero) =>
        !string.IsNullOrEmpty(nombre) && Math.Abs(numero) % (EnElInicio.Length + 1) == EnElInicio.Length
            ? "¡Hola! Soy " + nombre + ". ¿Jugamos?"
            : Elegir(EnElInicio, numero);

    // De qué trata cada juego, para que el dino se lo cuente al niño al elegirlo (el id no distingue mayúsculas)
    public static string DeJuego(string idDelJuego)
    {
        switch ((idDelJuego ?? "").ToLowerInvariant())
        {
            case "memoria": return "Hay cartas escondidas. ¡Buscá dos iguales para hacer un par!";
            case "linea": return "Con tu dedo, seguí el camino de la línea. ¡Sin apuro!";
            case "piezas": return "Agarrá una pieza y ponela donde le toca. ¡Es como un rompecabezas!";
            case "emociones": return "Vamos a mirar caritas. ¿Cómo se sentirá? ¡Ayudame a adivinar!";
            case "completar": return "Se perdió una letra o un número. ¡Ayudame a encontrarlo!";
            case "objetos": return "Hay cosas escondidas. ¡Busquemos de a uno, por turnos!";
            default: return "¡Vamos a jugar!";
        }
    }

    public static string Menu(int numero) => Elegir(EnElMenu, numero);

    public static string Sesion(int numero) => Elegir(AlIniciarSesion, numero);

    public static string Terminar(int numero) => Elegir(AlTerminar, numero);
}
