using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// Lee el historial de un perfil. Se usa con StartCoroutine.
public static class ServicioPanel
{
    // alTerminar recibe (partidas, null) o (null, mensaje de error)
    public static IEnumerator Listar(Guid perfilId, int desde, int cantidad, Action<Participacion[], string> alTerminar)
    {
        var auth = ServicioAutenticacion.Instancia;
        yield return auth.PrepararToken();

        if (!auth.HaySesion || auth.Config == null || !auth.Config.EstaCompleta)
        {
            alTerminar(null, ContratoPerfiles.MensajeDeError(401));
            yield break;
        }

        string url = auth.Config.urlProyecto.Trim().TrimEnd('/') +
                     ContratoPanel.RutaHistorial(perfilId.ToString(), desde, cantidad);

        using (UnityWebRequest peticion = UnityWebRequest.Get(url))
        {
            peticion.timeout = 20;
            peticion.SetRequestHeader("apikey", auth.Config.anonKey.Trim());
            peticion.SetRequestHeader("Authorization", "Bearer " + auth.Sesion.TokenAcceso);

            yield return peticion.SendWebRequest();

            int codigo = peticion.result == UnityWebRequest.Result.ConnectionError ? 0 : (int)peticion.responseCode;
            if (codigo < 200 || codigo >= 300)
            {
                if (codigo != 0) Debug.LogWarning("[Panel] " + codigo + ": " + peticion.downloadHandler.text);
                alTerminar(null, ContratoPerfiles.MensajeDeError(codigo));
                yield break;
            }

            var lista = JsonUtility.FromJson<ListaDeParticipaciones>("{\"items\":" + peticion.downloadHandler.text + "}");
            alTerminar(lista.items ?? new Participacion[0], null);
        }
    }
}
