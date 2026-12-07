using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Un pedido a Supabase con la sesión del usuario (renueva el token si hace falta). Se usa con StartCoroutine.
public static class PedidoSupabase
{
    // alResponder recibe el código HTTP (0 si no hubo respuesta, 401 si no hay sesión) y el cuerpo.
    // Si el cuerpo es null es una consulta; si no, un alta que devuelve la fila creada.
    // Con metodo "PATCH" cambia filas y devuelve las que cambió.
    public static IEnumerator Enviar(string ruta, string cuerpo, Action<int, string> alResponder, string metodo = null)
    {
        var auth = ServicioAutenticacion.Instancia;
        yield return auth.PrepararToken();

        if (!auth.HaySesion || auth.Config == null || !auth.Config.EstaCompleta)
        {
            alResponder(401, "");
            yield break;
        }

        string url = auth.Config.urlProyecto.Trim().TrimEnd('/') + ruta;
        using (var peticion = new UnityWebRequest(url, metodo ?? (cuerpo == null ? "GET" : "POST")))
        {
            if (cuerpo != null)
            {
                peticion.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo));
                peticion.SetRequestHeader("Content-Type", "application/json");
                // Si se indica on_conflict en la ruta, un duplicado se ignora en vez de dar error
                peticion.SetRequestHeader("Prefer", "return=representation,resolution=ignore-duplicates");
            }
            peticion.downloadHandler = new DownloadHandlerBuffer();
            peticion.timeout = 20;
            peticion.SetRequestHeader("apikey", auth.Config.anonKey.Trim());
            peticion.SetRequestHeader("Authorization", "Bearer " + auth.Sesion.TokenAcceso);

            yield return peticion.SendWebRequest();

            int codigo = peticion.result == UnityWebRequest.Result.ConnectionError ? 0 : (int)peticion.responseCode;
            if (codigo != 0 && (codigo < 200 || codigo >= 300))
                Debug.LogWarning("[Supabase] " + codigo + " en " + ruta.Split('?')[0] + ": " + peticion.downloadHandler.text);
            alResponder(codigo, peticion.downloadHandler.text);
        }
    }

    public static bool Exito(int codigo) => codigo >= 200 && codigo < 300;

    // La API devuelve listas; JsonUtility necesita que estén dentro de un objeto
    public static T LeerLista<T>(string json) => JsonUtility.FromJson<T>("{\"items\":" + json + "}");
}
