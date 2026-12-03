using System;
using UnityEngine;

// El paciente que el profesional abrió para ver su seguimiento (separado del perfil que juega en la tablet de la familia).
// Al volver del seguimiento, la pantalla del profesional abre directamente "Mis pacientes".
public static class PacienteElegido
{
    static string Clave(string usuarioId) => "paciente_elegido_" + usuarioId;

    public static bool VolverAPacientes;

    public static Guid Obtener(string usuarioId) =>
        Guid.TryParse(PlayerPrefs.GetString(Clave(usuarioId), ""), out Guid id) ? id : Guid.Empty;

    public static void Guardar(string usuarioId, string perfilId)
    {
        PlayerPrefs.SetString(Clave(usuarioId), perfilId);
        PlayerPrefs.Save();
    }
}
