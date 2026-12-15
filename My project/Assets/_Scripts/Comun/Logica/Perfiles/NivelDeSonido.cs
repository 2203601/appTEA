using System;

// Cuánto suena la app para un perfil. Los sonidos ya son suaves de por sí; el adulto elige entre apagado, bajo y medio.
// En la base se guarda como sound_enabled y volume (0 a 100). No usa Unity.
public static class NivelDeSonido
{
    public static readonly string[] Nombres = { "Apagado", "Bajo", "Medio" };
    static readonly int[] Volumenes = { 0, 30, 60 };
    public const int PorDefecto = 2;    // medio

    public static int Cantidad => Nombres.Length;

    public static float Volumen(int nivel) => Volumenes[Math.Max(0, Math.Min(nivel, Volumenes.Length - 1))] / 100f;

    // De lo que guarda la base al nivel. Un volumen en 0 con el sonido prendido es "sin elegir" (null en la base).
    public static int Desde(bool sonidoActivo, int volumen)
    {
        if (!sonidoActivo) return 0;
        if (volumen <= 0) return PorDefecto;
        return volumen < 45 ? 1 : 2;
    }

    public static bool Activo(int nivel) => nivel > 0;

    // Un apagado conserva un volumen válido para cuando se vuelva a prender
    public static int VolumenParaGuardar(int nivel) => nivel <= 0 ? Volumenes[1] : Volumenes[Math.Min(nivel, Volumenes.Length - 1)];
}
