using UnityEngine;

// Si la cuenta es de un profesional o de una familia. Se recuerda para abrir la pantalla correcta sin consultar.
public static class TipoDeCuenta
{
    static string Clave(string usuarioId) => "tipo_cuenta_" + usuarioId;

    public static bool EsProfesional(string usuarioId) => PlayerPrefs.GetInt(Clave(usuarioId), 0) == 1;

    public static void Guardar(string usuarioId, bool profesional)
    {
        PlayerPrefs.SetInt(Clave(usuarioId), profesional ? 1 : 0);
        PlayerPrefs.Save();
    }
}
