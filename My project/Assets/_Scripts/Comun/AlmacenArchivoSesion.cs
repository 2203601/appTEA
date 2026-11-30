using System;
using System.Globalization;
using System.IO;
using UnityEngine;

// Guarda la sesión en un archivo privado de la app. La contraseña no se guarda nunca:
// solo los tokens que entrega Supabase.
public class AlmacenArchivoSesion : IAlmacenDeSesion
{
    [Serializable]
    class Datos
    {
        public string tokenAcceso, tokenRenovacion, venceEn, usuarioId, email;
    }

    readonly string ruta = Path.Combine(Application.persistentDataPath, "sesion.json");

    public SesionUsuario Cargar()
    {
        try
        {
            if (!File.Exists(ruta)) return null;
            Datos d = JsonUtility.FromJson<Datos>(File.ReadAllText(ruta));
            if (d == null || string.IsNullOrEmpty(d.tokenRenovacion)) return null;

            return new SesionUsuario
            {
                TokenAcceso = d.tokenAcceso,
                TokenRenovacion = d.tokenRenovacion,
                VenceEn = DateTime.Parse(d.venceEn, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                UsuarioId = d.usuarioId,
                Email = d.email
            };
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo leer la sesión guardada: " + e.Message);
            return null;
        }
    }

    public void Guardar(SesionUsuario s)
    {
        var d = new Datos
        {
            tokenAcceso = s.TokenAcceso,
            tokenRenovacion = s.TokenRenovacion,
            venceEn = s.VenceEn.ToString("o", CultureInfo.InvariantCulture),
            usuarioId = s.UsuarioId,
            email = s.Email
        };
        try { File.WriteAllText(ruta, JsonUtility.ToJson(d)); }
        catch (Exception e) { Debug.LogWarning("No se pudo guardar la sesión: " + e.Message); }
    }

    public void Borrar()
    {
        try { if (File.Exists(ruta)) File.Delete(ruta); }
        catch (Exception e) { Debug.LogWarning("No se pudo borrar la sesión: " + e.Message); }
    }
}
