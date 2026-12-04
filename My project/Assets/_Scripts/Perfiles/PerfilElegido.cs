using System;
using UnityEngine;

// Qué niño está usando la tablet. Se recuerda por cada cuenta, así sirve también sin conexión.
public static class PerfilElegido
{
    static string Clave(string usuarioId) => "perfil_elegido_" + usuarioId;

    public static Guid Obtener(string usuarioId) =>
        Guid.TryParse(PlayerPrefs.GetString(Clave(usuarioId), ""), out Guid id) ? id : Guid.Empty;

    public static void Guardar(string usuarioId, string perfilId)
    {
        PlayerPrefs.SetString(Clave(usuarioId), perfilId);
        PlayerPrefs.Save();
    }

    public static void Olvidar(string usuarioId)
    {
        PlayerPrefs.DeleteKey(Clave(usuarioId));
        PlayerPrefs.Save();
    }
}
