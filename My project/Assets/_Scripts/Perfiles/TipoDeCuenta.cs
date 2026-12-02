using UnityEngine;

public enum TipoCuenta { Familia = 0, Profesional = 1, Administrador = 2 }

// Qué tipo de cuenta es. Se recuerda para abrir la pantalla correcta sin consultar.
public static class TipoDeCuenta
{
    static string Clave(string usuarioId) => "tipo_cuenta_" + usuarioId;

    public static TipoCuenta Obtener(string usuarioId) => (TipoCuenta)PlayerPrefs.GetInt(Clave(usuarioId), 0);

    public static bool EsProfesional(string usuarioId) => Obtener(usuarioId) == TipoCuenta.Profesional;

    public static bool EsAdministrador(string usuarioId) => Obtener(usuarioId) == TipoCuenta.Administrador;

    public static void Guardar(string usuarioId, TipoCuenta tipo)
    {
        PlayerPrefs.SetInt(Clave(usuarioId), (int)tipo);
        PlayerPrefs.Save();
    }
}
