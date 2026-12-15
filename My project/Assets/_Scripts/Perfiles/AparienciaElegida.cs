using UnityEngine;

// Colores de cada perfil, recordados en la tablet para que se vean también sin conexión.
public static class AparienciaElegida
{
    static string Clave(string perfilId) => "apariencia_" + perfilId;

    // Devuelve los ids de fondo e intensidad
    public static void Obtener(string perfilId, out string fondo, out string intensidad)
    {
        string[] partes = PlayerPrefs.GetString(Clave(perfilId), "").Split('|');
        bool completo = partes.Length == 2;
        fondo = completo ? partes[0] : Apariencia.Original;
        intensidad = completo ? partes[1] : Apariencia.Original;
    }

    public static void Guardar(string perfilId, string fondo, string intensidad)
    {
        PlayerPrefs.SetString(Clave(perfilId), fondo + "|" + intensidad);
        PlayerPrefs.Save();
    }

    // Lo que llegó de la base reemplaza a lo recordado
    public static void Recordar(Perfil perfil)
    {
        ConfigColores c = perfil.accessibility_config;
        ServicioDeSonido.Recordar(perfil);
        Guardar(perfil.id,
            Apariencia.Fondos[Apariencia.IndiceFondo(c?.color_palette)].Id,
            Apariencia.Intensidades[Apariencia.IndiceIntensidad(c?.intensity)].Id);
    }
}
