using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Guarda las sesiones terminadas en la cola local y las sube cuando se puede.
// Si no hay conexión, las sesiones quedan en el dispositivo y se reintenta más tarde.
// Se crea solo al arrancar la app (no hace falta ponerlo en las escenas).
public class SubidorDeSesiones : MonoBehaviour
{
    const float SegundosEntreReintentos = 60f;

    public static SubidorDeSesiones Instancia { get; private set; }

    // Una cola por cuenta: lo pendiente solo se sube con la cuenta del adulto que lo generó.
    // Si la sesión se vence, la cola se conserva para seguir anotando y subir al volver a ingresar.
    ColaDeSesiones cola;
    string usuarioCola;
    bool subiendo;
    float proximoIntento;

    public int Pendientes => cola != null ? cola.Pendientes : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (Instancia != null) return;
        var objeto = new GameObject("SubidorDeSesiones");
        DontDestroyOnLoad(objeto);
        objeto.AddComponent<SubidorDeSesiones>();
    }

    void Awake()
    {
        Instancia = this;
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null) return;
        auth.SesionCambiada += AlCambiarSesion;
        AlCambiarSesion();
    }

    void OnDestroy()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth != null) auth.SesionCambiada -= AlCambiarSesion;
    }

    void AlCambiarSesion()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (!auth.HaySesion) return;

        string usuario = auth.Sesion.UsuarioId;
        if (usuario != usuarioCola)
        {
            usuarioCola = usuario;
            cola = new ColaDeSesiones(new AlmacenArchivoCola("sesiones_pendientes_" + usuario + ".txt"));
        }
        IntentarSubir();
    }

    void Update()
    {
        if (Pendientes > 0 && !subiendo && Time.unscaledTime >= proximoIntento) IntentarSubir();
    }

    // Lo llama cada juego al terminar la partida
    public void Registrar(SesionDeJuego sesion) =>
        Registrar(sesion, cola != null ? PerfilElegido.Obtener(usuarioCola) : System.Guid.Empty);

    // En los juegos de a dos se llama además para el perfil del otro chico
    public void Registrar(SesionDeJuego sesion, System.Guid perfil)
    {
        if (sesion == null) return;

        if (cola == null) perfil = System.Guid.Empty;
        if (perfil == System.Guid.Empty)
        {
            Debug.LogWarning("[Sesion] No se guardó: hay que iniciar sesión y elegir un perfil.");
            return;
        }

        TiempoDeJuego.Sumar(perfil.ToString(), sesion.DuracionActivaSeg);   // para el límite diario

        if (!cola.Encolar(perfil, sesion))
        {
            Debug.LogWarning("[Sesion] No se guardó: los datos de la partida no son válidos.");
            return;
        }
        Debug.Log("[Sesion] En cola para subir (" + cola.Pendientes + " pendientes).");
        IntentarSubir();
    }

    public void IntentarSubir()
    {
        proximoIntento = Time.unscaledTime + SegundosEntreReintentos;
        if (subiendo || Pendientes == 0 || !isActiveAndEnabled) return;
        StartCoroutine(Vaciar(cola, usuarioCola));
    }

    IEnumerator Vaciar(ColaDeSesiones pendientes, string usuario)
    {
        subiendo = true;
        var auth = ServicioAutenticacion.Instancia;

        while (pendientes.TieneProxima(out string payload))
        {
            yield return auth.PrepararToken();

            // Se cerró la sesión o ingresó otra cuenta: esta cola espera a su dueño
            if (!auth.HaySesion || auth.Sesion.UsuarioId != usuario) break;
            if (auth.Config == null || !auth.Config.EstaCompleta) break;

            string url = auth.Config.urlProyecto.Trim().TrimEnd('/') + ContratoSubida.Ruta;
            using (var peticion = new UnityWebRequest(url, "POST"))
            {
                peticion.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
                peticion.downloadHandler = new DownloadHandlerBuffer();
                peticion.timeout = 20;
                peticion.SetRequestHeader("Content-Type", "application/json");
                peticion.SetRequestHeader("apikey", auth.Config.anonKey.Trim());
                peticion.SetRequestHeader("Authorization", "Bearer " + auth.Sesion.TokenAcceso);

                yield return peticion.SendWebRequest();

                // Sin respuesta del servidor (sin red, tiempo agotado): se reintenta más tarde
                ResultadoSubida resultado = peticion.result == UnityWebRequest.Result.ConnectionError
                    ? ResultadoSubida.Reintentar
                    : ClienteSubida.Clasificar((int)peticion.responseCode);

                if (resultado == ResultadoSubida.Subida) Debug.Log("[Sesion] Guardada en la base.");
                else if (resultado == ResultadoSubida.Rechazada)
                    Debug.LogWarning("[Sesion] Rechazada por el servidor (" + peticion.responseCode + "): " + peticion.downloadHandler.text);
                else Debug.Log("[Sesion] No se pudo subir ahora (" + resultado + "): queda pendiente.");

                if (!pendientes.Resolver(resultado)) break;
            }
        }
        subiendo = false;
    }
}
