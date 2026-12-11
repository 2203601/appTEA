using System;
using UnityEngine;

// Recuerda en la tablet el nombre y la fecha de nacimiento de cada perfil, para saber sin conexión si el niño
// que juega cumple años hoy. El confeti sale una sola vez por día.
public static class CumpleDelPerfil
{
    static string ClaveFecha(string perfilId) => "cumple_fecha_" + perfilId;
    static string ClaveNombre(string perfilId) => "cumple_nombre_" + perfilId;
    static string ClaveFestejo(string perfilId) => "cumple_festejado_" + perfilId;

    public static void Guardar(Perfil perfil)
    {
        if (perfil == null || string.IsNullOrEmpty(perfil.id)) return;
        PlayerPrefs.SetString(ClaveFecha(perfil.id), perfil.birth_date ?? "");
        PlayerPrefs.SetString(ClaveNombre(perfil.id), perfil.name ?? "");
        PlayerPrefs.Save();
    }

    // El saludo si el niño elegido cumple hoy; null si no
    public static string SaludoDeHoy(out bool festejarConConfeti)
    {
        festejarConConfeti = false;
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return null;
        Guid perfil = PerfilElegido.Obtener(auth.Sesion.UsuarioId);
        if (perfil == Guid.Empty) return null;
        string id = perfil.ToString();
        if (!Cumpleanos.EsHoy(PlayerPrefs.GetString(ClaveFecha(id), ""), DateTime.Today)) return null;

        string hoy = DateTime.Today.ToString("yyyy-MM-dd");
        festejarConConfeti = PlayerPrefs.GetString(ClaveFestejo(id), "") != hoy;
        if (festejarConConfeti)
        {
            PlayerPrefs.SetString(ClaveFestejo(id), hoy);
            PlayerPrefs.Save();
        }
        return Cumpleanos.Saludo(PlayerPrefs.GetString(ClaveNombre(id), ""));
    }
}
