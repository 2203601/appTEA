using System;

// Colores que se pueden elegir para cada perfil: fondo e intensidad. No usa Unity.
// Los valores son los de la propuesta; falta que los confirmen las profesionales.
public static class Apariencia
{
    public const string Original = "original";

    public class Fondo
    {
        public string Id, Nombre;
        public int[] Oscuro, Medio, Claro;   // tonos a los que se lleva el dibujo (RGB 0 a 255)
    }

    public class Intensidad
    {
        public string Id, Nombre;
        public float Saturacion = 1, Contraste = 1, Brillo = 1, Tinte = 0;   // Tinte: cuánto lila se mezcla
    }

    public static readonly Fondo[] Fondos =
    {
        new Fondo { Id = Original, Nombre = "Original" },
        F("rosa", "Rosa", new[] { 120, 30, 80 }, new[] { 240, 130, 185 }, new[] { 255, 228, 242 }),
        F("verde", "Verde", new[] { 24, 84, 36 }, new[] { 120, 196, 110 }, new[] { 232, 252, 224 }),
        F("celeste", "Celeste", new[] { 16, 80, 112 }, new[] { 100, 196, 232 }, new[] { 224, 248, 255 }),
        F("lila", "Lila", new[] { 92, 32, 112 }, new[] { 190, 122, 214 }, new[] { 248, 230, 255 }),
        F("amarillo", "Amarillo", new[] { 112, 80, 8 }, new[] { 244, 206, 70 }, new[] { 255, 248, 206 }),
    };

    public static readonly Intensidad[] Intensidades =
    {
        new Intensidad { Id = Original, Nombre = "Original" },
        new Intensidad { Id = "suave", Nombre = "Suave", Saturacion = 0.75f, Contraste = 0.9f, Brillo = 1.03f, Tinte = 0.04f },
        new Intensidad { Id = "contraste", Nombre = "Alto contraste", Saturacion = 1.15f, Contraste = 1.3f },
    };

    static Fondo F(string id, string nombre, int[] oscuro, int[] medio, int[] claro) =>
        new Fondo { Id = id, Nombre = nombre, Oscuro = oscuro, Medio = medio, Claro = claro };

    // Lugar de cada opción en su lista; si no está guardada o no se conoce, la original (0)
    public static int IndiceFondo(string id) => Math.Max(0, Array.FindIndex(Fondos, f => f.Id == id));
    public static int IndiceIntensidad(string id) => Math.Max(0, Array.FindIndex(Intensidades, i => i.Id == id));

    // Lo que dice el dino al elegir cada opción
    public static string FraseFondo(int indice) =>
        indice == 0 ? "Así es el fondo de siempre." : "¡Mirá! Ahora el fondo es " + Fondos[indice].Nombre.ToLowerInvariant() + ".";

    public static string FraseIntensidad(int indice) =>
        Intensidades[indice].Id == "suave" ? "Colores más tranquilos."
        : Intensidades[indice].Id == "contraste" ? "Colores más fuertes." : "Los colores de siempre.";

    // Pasa a la opción siguiente (paso 1) o anterior (paso -1), dando la vuelta
    public static int Mover(int indice, int paso, int cantidad) => ((indice + paso) % cantidad + cantidad) % cantidad;
}
