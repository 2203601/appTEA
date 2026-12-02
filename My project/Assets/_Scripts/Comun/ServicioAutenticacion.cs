using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

// Registro, ingreso y renovación de la sesión contra Supabase Auth.
// Se crea solo al arrancar la app (no hace falta ponerlo en las escenas) y lee la
// configuración de Resources/ConfigSupabase.
public class ServicioAutenticacion : MonoBehaviour
{
    const float SegundosEntreControles = 30f;

    public static ServicioAutenticacion Instancia { get; private set; }

    public SesionUsuario Sesion { get; private set; }
    public bool HaySesion => Sesion != null;

    // Avisa cada vez que se ingresa, se renueva el token o se cierra la sesión
    public event Action SesionCambiada;

    ConfigSupabase config;
    IAlmacenDeSesion almacen;
    bool renovando;
    float proximoControl;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Crear()
    {
        if (Instancia != null) return;
        var objeto = new GameObject("ServicioAutenticacion");
        DontDestroyOnLoad(objeto);
        objeto.AddComponent<ServicioAutenticacion>();
    }

    void Awake()
    {
        Instancia = this;
        config = Resources.Load<ConfigSupabase>("ConfigSupabase");
        almacen = new AlmacenArchivoSesion();
        Sesion = almacen.Cargar();
    }

    void Update()
    {
        if (Sesion == null || renovando || Time.unscaledTime < proximoControl) return;
        proximoControl = Time.unscaledTime + SegundosEntreControles;
        if (Sesion.NecesitaRenovar(DateTime.UtcNow)) StartCoroutine(Renovar());
    }

    public ConfigSupabase Config => config;

    // Antes de pedir datos: renueva el token si está por vencer (por ejemplo, al abrir la app)
    public IEnumerator PrepararToken()
    {
        while (renovando) yield return null;
        if (Sesion != null && Sesion.NecesitaRenovar(DateTime.UtcNow)) yield return Renovar();
    }

    // alTerminar recibe (true, aviso) o (false, mensaje de error)
    public void Registrar(string email, string contrasena, string nombre, Action<bool, string> alTerminar)
    {
        string problema = ContratoAuth.ValidarDatos(email, contrasena);
        if (problema != null) { alTerminar?.Invoke(false, problema); return; }

        RegistrarConCuerpo(ContratoAuth.CuerpoRegistro(email, contrasena, nombre), alTerminar);
    }

    // Para registros con más datos (profesionales). Los datos ya tienen que estar validados.
    public void RegistrarConCuerpo(string cuerpo, Action<bool, string> alTerminar)
    {
        string problema = FaltaConfiguracion();
        if (problema != null) { alTerminar?.Invoke(false, problema); return; }

        StartCoroutine(Enviar(ContratoAuth.RutaRegistro, cuerpo, null,
            (codigo, texto) =>
            {
                if (!Exito(codigo)) { alTerminar?.Invoke(false, Error(codigo, texto)); return; }

                // Con la confirmación de correo activada no llega una sesión
                if (Aceptar(texto)) alTerminar?.Invoke(true, "Cuenta creada.");
                else alTerminar?.Invoke(true, "Te enviamos un correo. Confirmalo y después iniciá sesión.");
            }));
    }

    public void IniciarSesion(string email, string contrasena, Action<bool, string> alTerminar)
    {
        string problema = ContratoAuth.ValidarDatos(email, contrasena) ?? FaltaConfiguracion();
        if (problema != null) { alTerminar?.Invoke(false, problema); return; }

        StartCoroutine(Enviar(ContratoAuth.RutaIngreso, ContratoAuth.CuerpoIngreso(email, contrasena), null,
            (codigo, texto) =>
            {
                if (Exito(codigo) && Aceptar(texto)) alTerminar?.Invoke(true, "");
                else alTerminar?.Invoke(false, Error(codigo, texto));
            }));
    }

    public void CerrarSesion()
    {
        if (Sesion == null) return;
        string token = Sesion.TokenAcceso;
        Olvidar();
        // Aviso al servidor; si no hay red, la sesión igual queda cerrada en el dispositivo
        if (FaltaConfiguracion() == null) StartCoroutine(Enviar(ContratoAuth.RutaSalida, "{}", token, null));
    }

    IEnumerator Renovar()
    {
        if (FaltaConfiguracion() != null) yield break;
        renovando = true;
        string tokenUsado = Sesion.TokenRenovacion;

        yield return Enviar(ContratoAuth.RutaRenovacion, ContratoAuth.CuerpoRenovacion(tokenUsado), null,
            (codigo, texto) =>
            {
                // Mientras tanto se pudo cerrar la sesión o ingresar con otra cuenta
                if (Sesion == null || Sesion.TokenRenovacion != tokenUsado) return;

                if (Exito(codigo)) Aceptar(texto);
                else if (ContratoAuth.SesionPerdida(codigo)) Olvidar();
            });

        renovando = false;
    }

    bool Aceptar(string texto)
    {
        SesionUsuario nueva = ContratoAuth.CrearSesion(Leer<RespuestaSesion>(texto), DateTime.UtcNow);
        if (nueva == null) return false;

        Sesion = nueva;
        almacen.Guardar(nueva);
        proximoControl = Time.unscaledTime + SegundosEntreControles;
        SesionCambiada?.Invoke();
        return true;
    }

    void Olvidar()
    {
        Sesion = null;
        almacen.Borrar();
        SesionCambiada?.Invoke();
    }

    // alResponder recibe el código HTTP (0 si no hubo respuesta) y el cuerpo
    IEnumerator Enviar(string rutaApi, string cuerpo, string token, Action<int, string> alResponder)
    {
        using (var peticion = new UnityWebRequest(config.urlProyecto.Trim().TrimEnd('/') + rutaApi, "POST"))
        {
            peticion.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo));
            peticion.downloadHandler = new DownloadHandlerBuffer();
            peticion.timeout = 20;
            peticion.SetRequestHeader("Content-Type", "application/json");
            peticion.SetRequestHeader("apikey", config.anonKey.Trim());
            if (!string.IsNullOrEmpty(token)) peticion.SetRequestHeader("Authorization", "Bearer " + token);

            yield return peticion.SendWebRequest();

            int codigo = peticion.result == UnityWebRequest.Result.ConnectionError ? 0 : (int)peticion.responseCode;
            alResponder?.Invoke(codigo, peticion.downloadHandler.text);
        }
    }

    string FaltaConfiguracion() =>
        config != null && config.EstaCompleta ? null : "Falta configurar la conexión (ConfigSupabase).";

    static bool Exito(int codigo) => codigo >= 200 && codigo < 300;

    static string Error(int codigo, string texto) => ContratoAuth.MensajeDeError(codigo, Leer<RespuestaError>(texto));

    static T Leer<T>(string json) where T : class
    {
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<T>(json); }
        catch (ArgumentException) { return null; }
    }
}
