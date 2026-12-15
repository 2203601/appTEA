using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Lee, crea, edita y elimina los perfiles del adulto que ingresó. Se usa con StartCoroutine.
public static class ServicioPerfiles
{
    // alTerminar recibe (perfiles, null) o (null, mensaje de error)
    public static IEnumerator Listar(Action<Perfil[], string> alTerminar)
    {
        yield return Pedir("GET", sesion => ContratoPerfiles.RutaListar(sesion.UsuarioId), null,
            (perfiles, error) =>
            {
                string usuario = ServicioAutenticacion.Instancia.HaySesion ? ServicioAutenticacion.Instancia.Sesion.UsuarioId : "";
                if (error == null) GuardarCopia(usuario, perfiles);
                // Sin conexión se usan los perfiles (y su configuración) de la última vez
                else if (error == ContratoPerfiles.MensajeDeError(0))
                {
                    Perfil[] copia = LeerCopia(usuario);
                    if (copia != null) { perfiles = copia; error = null; }
                }
                alTerminar(perfiles, error);
            });
    }

    static string ClaveCopia(string usuarioId) => "perfiles_copia_" + usuarioId;

    static void GuardarCopia(string usuarioId, Perfil[] perfiles)
    {
        if (string.IsNullOrEmpty(usuarioId)) return;
        PlayerPrefs.SetString(ClaveCopia(usuarioId), JsonUtility.ToJson(new ListaDePerfiles { items = perfiles }));
        PlayerPrefs.Save();
    }

    static Perfil[] LeerCopia(string usuarioId)
    {
        string json = PlayerPrefs.GetString(ClaveCopia(usuarioId), "");
        return json.Length == 0 ? null : JsonUtility.FromJson<ListaDePerfiles>(json).items;
    }

    // Al cerrar sesión o borrar un perfil no quedan datos viejos en la tablet
    public static void BorrarCopia(string usuarioId)
    {
        PlayerPrefs.DeleteKey(ClaveCopia(usuarioId));
        PlayerPrefs.Save();
    }

    // alTerminar recibe (perfil creado, null) o (null, mensaje de error)
    public static IEnumerator Crear(string nombre, string apellido, DateTime nacimiento, string dni, Action<Perfil, string> alTerminar)
    {
        yield return Pedir("POST", sesion => ContratoPerfiles.RutaCrear,
            sesion => ContratoPerfiles.CuerpoCrear(sesion.UsuarioId, nombre, apellido, nacimiento, dni),
            (perfiles, error) =>
            {
                if (error == null && perfiles.Length == 1) alTerminar(perfiles[0], null);
                else alTerminar(null, error ?? ContratoPerfiles.MensajeDeError(-1));
            });
    }

    // alTerminar recibe (perfil con los cambios, null) o (null, mensaje de error)
    public static IEnumerator Editar(string perfilId, string nombre, string apellido, DateTime nacimiento, string dni,
        Action<Perfil, string> alTerminar)
    {
        yield return Pedir("PATCH", sesion => ContratoPerfiles.RutaModificar(perfilId),
            sesion => ContratoPerfiles.CuerpoEditar(nombre, apellido, nacimiento, dni),
            (perfiles, error) => alTerminar(Unico(perfiles, error), error ?? Fallo(perfiles)));
    }

    // Guarda fondo e intensidad. alTerminar recibe null si se guardó, o el mensaje de error
    public static IEnumerator GuardarColores(string perfilId, string fondo, string intensidad,
        Action<string> alTerminar, int sonido = NivelDeSonido.PorDefecto)
    {
        string problema = null;
        yield return Pedir("POST", sesion => ContratoPerfiles.RutaColores,
            sesion => ContratoPerfiles.CuerpoColores(perfilId, fondo, intensidad, sonido),
            (filas, error) => problema = error ?? Fallo(filas), "resolution=merge-duplicates,");
        alTerminar(problema);
    }

    // Límite de tiempo por día (0 = sin límite). alTerminar recibe null si se guardó, o el mensaje de error
    public static IEnumerator GuardarLimite(string perfilId, int minutos, Action<string> alTerminar)
    {
        string problema = null;
        yield return Pedir("PATCH", sesion => ContratoPerfiles.RutaModificar(perfilId),
            sesion => LimiteDeTiempo.CuerpoLimite(minutos),
            (filas, error) => problema = error ?? Fallo(filas));
        alTerminar(problema);
    }

    // Guarda el color del dino (y lo que tiene puesto). alTerminar recibe null si se guardó, o el mensaje de error
    public static IEnumerator GuardarApariencia(string perfilId, string apariencia, string nombre, Action<string> alTerminar)
    {
        string problema = null;
        yield return Pedir("PATCH", sesion => ContratoPerfiles.RutaModificar(perfilId),
            sesion => Armario.CuerpoApariencia(apariencia, nombre),
            (filas, error) => problema = error ?? Fallo(filas));
        alTerminar(problema);
    }

    // alTerminar recibe null si se eliminó, o el mensaje de error
    public static IEnumerator Eliminar(string perfilId, Action<string> alTerminar)
    {
        yield return Pedir("DELETE", sesion => ContratoPerfiles.RutaModificar(perfilId), null,
            (perfiles, error) =>
            {
                if (error == null) BorrarCopia(ServicioAutenticacion.Instancia.Sesion.UsuarioId);
                alTerminar(error ?? Fallo(perfiles));
            });
    }

    // Si la base no dejó tocar el perfil no da error: devuelve una lista vacía
    static Perfil Unico(Perfil[] perfiles, string error) => error == null && perfiles.Length == 1 ? perfiles[0] : null;
    static string Fallo(Perfil[] perfiles) => perfiles.Length == 1 ? null : ContratoPerfiles.MensajeDeError(-1);

    static IEnumerator Pedir(string metodo, Func<SesionUsuario, string> rutaDe, Func<SesionUsuario, string> cuerpoDe,
        Action<Perfil[], string> alTerminar, string preferencia = "")
    {
        var auth = ServicioAutenticacion.Instancia;
        yield return auth.PrepararToken();

        if (!auth.HaySesion || auth.Config == null || !auth.Config.EstaCompleta)
        {
            alTerminar(null, ContratoPerfiles.MensajeDeError(401));
            yield break;
        }

        SesionUsuario sesion = auth.Sesion;
        string url = auth.Config.urlProyecto.Trim().TrimEnd('/') + rutaDe(sesion);

        using (var peticion = new UnityWebRequest(url, metodo))
        {
            if (cuerpoDe != null)
            {
                peticion.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpoDe(sesion)));
                peticion.SetRequestHeader("Content-Type", "application/json");
            }
            // Devuelve las filas creadas, cambiadas o borradas
            if (metodo != "GET") peticion.SetRequestHeader("Prefer", preferencia + "return=representation");
            peticion.downloadHandler = new DownloadHandlerBuffer();
            peticion.timeout = 20;
            peticion.SetRequestHeader("apikey", auth.Config.anonKey.Trim());
            peticion.SetRequestHeader("Authorization", "Bearer " + sesion.TokenAcceso);

            yield return peticion.SendWebRequest();

            int codigo = peticion.result == UnityWebRequest.Result.ConnectionError ? 0 : (int)peticion.responseCode;
            if (codigo < 200 || codigo >= 300)
            {
                if (codigo != 0) Debug.LogWarning("[Perfiles] " + codigo + ": " + peticion.downloadHandler.text);
                alTerminar(null, ContratoPerfiles.MensajeDeError(codigo));
                yield break;
            }

            // La API devuelve una lista; JsonUtility necesita que esté dentro de un objeto
            var lista = JsonUtility.FromJson<ListaDePerfiles>("{\"items\":" + peticion.downloadHandler.text + "}");
            alTerminar(lista.items ?? new Perfil[0], null);
        }
    }
}
