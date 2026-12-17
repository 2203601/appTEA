using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

// Reproduce los sonidos suaves de la app (Resources/Sonidos) con el volumen que el adulto eligió para el perfil.
// Nunca suena ante un error. Se crea solo al arrancar.
public class ServicioDeSonido : MonoBehaviour
{
    static ServicioDeSonido instancia;
    AudioSource fuente, fuenteCorta;       // la corta es para sonidos con tono variable (pasos, ruiditos del dino)
    readonly Dictionary<string, AudioClip> sonidos = new Dictionary<string, AudioClip>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Crear()
    {
        if (instancia != null) return;
        var objeto = new GameObject("ServicioDeSonido");
        DontDestroyOnLoad(objeto);
        instancia = objeto.AddComponent<ServicioDeSonido>();
        instancia.fuente = objeto.AddComponent<AudioSource>();
        instancia.fuente.playOnAwake = false;
        instancia.fuente.spatialBlend = 0;
        instancia.fuenteCorta = objeto.AddComponent<AudioSource>();
        instancia.fuenteCorta.playOnAwake = false;
        instancia.fuenteCorta.spatialBlend = 0;
    }

    // Un "tic" suave en cada botón de las pantallas de menú, perfiles, ajustes y paneles. En los juegos no: ahí cada
    // toque es una respuesta, y no tiene que sonar distinto al acertar o al equivocarse.
    readonly HashSet<int> conSonido = new HashSet<int>();
    float proximaRevision;

    void Awake() => SceneManager.sceneLoaded += (escena, modo) => { conSonido.Clear(); proximaRevision = 0; };

    void Update()
    {
        if (Time.unscaledTime < proximaRevision) return;
        proximaRevision = Time.unscaledTime + 0.25f;   // alcanza también a los botones que se crean después
        bool enJuego = SceneManager.GetActiveScene().name.StartsWith("Juego");
        foreach (Button boton in FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (enJuego && !EsDeNavegacion(boton)) continue;
            if (boton.GetComponentInParent<OptionButtonUI>() != null || boton.GetComponentInParent<GameCardUI>() != null) continue;   // tienen su propio sonido
            if (!conSonido.Add(boton.GetInstanceID())) continue;
            boton.onClick.AddListener(() => ReproducirConTono("toque", Random.Range(0.96f, 1.06f)));
        }
        if (enJuego) return;
        // Un "tic" muy suave en cada letra que se escribe (correo, nombre, código...)
        foreach (InputField campo in FindObjectsByType<InputField>(FindObjectsInactive.Include))
        {
            if (!conSonido.Add(campo.GetInstanceID())) continue;
            campo.onValueChanged.AddListener(texto => { if (campo.isFocused) ReproducirConTono("tecla", Random.Range(0.94f, 1.08f)); });
        }
        foreach (TMP_InputField campo in FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include))
        {
            if (!conSonido.Add(campo.GetInstanceID())) continue;
            campo.onValueChanged.AddListener(texto => { if (campo.isFocused) ReproducirConTono("tecla", Random.Range(0.94f, 1.08f)); });
        }
    }

    // Dentro de un juego solo suenan la pausa, el volver y los botones del cartel final
    static bool EsDeNavegacion(Button boton)
    {
        if (boton.name == "BotonMenu" || boton.name == "BotonSeguir" || boton.name == "BotonSalir") return true;
        for (Transform t = boton.transform.parent; t != null; t = t.parent)
            if (t.name == "PanelFin" || t.name == "Pausa") return true;
        return false;
    }

    static string Clave(string perfilId) => "sonido_" + perfilId;

    public static int NivelDe(string perfilId) =>
        string.IsNullOrEmpty(perfilId) ? NivelDeSonido.PorDefecto : PlayerPrefs.GetInt(Clave(perfilId), NivelDeSonido.PorDefecto);

    public static void GuardarNivel(string perfilId, int nivel)
    {
        if (string.IsNullOrEmpty(perfilId)) return;
        PlayerPrefs.SetInt(Clave(perfilId), nivel);
        PlayerPrefs.Save();
    }

    // Lo que llegó de la base reemplaza a lo recordado
    public static void Recordar(Perfil perfil)
    {
        ConfigColores c = perfil.accessibility_config;
        GuardarNivel(perfil.id, c == null ? NivelDeSonido.PorDefecto : NivelDeSonido.Desde(c.sound_enabled, c.volume));
    }

    static int NivelActual()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return NivelDeSonido.PorDefecto;
        System.Guid perfil = PerfilElegido.Obtener(auth.Sesion.UsuarioId);
        return perfil == System.Guid.Empty ? NivelDeSonido.PorDefecto : NivelDe(perfil.ToString());
    }

    // "acierto", "fin" o "turno". Con interrumpir, corta lo que estaba sonando (el cierre de la partida).
    public static void Reproducir(string nombre, bool interrumpir = false) => Reproducir(nombre, NivelActual(), interrumpir);

    // Un sonido corto con el tono cambiado (1 = normal): los pasos y los ruiditos del dino varían un poco
    public static void ReproducirConTono(string nombre, float tono, float volumen = 1f)
    {
        int nivel = NivelActual();
        if (instancia == null || !NivelDeSonido.Activo(nivel)) return;
        if (!instancia.sonidos.TryGetValue(nombre, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sonidos/" + nombre);
            instancia.sonidos[nombre] = clip;
        }
        if (clip == null) return;
        instancia.fuenteCorta.pitch = tono;
        instancia.fuenteCorta.PlayOneShot(clip, NivelDeSonido.Volumen(nivel) * volumen);
    }

    // Con un nivel dado: para que el adulto escuche cómo suena mientras lo elige
    public static void Reproducir(string nombre, int nivel, bool interrumpir = false)
    {
        if (instancia == null || !NivelDeSonido.Activo(nivel)) return;
        if (!instancia.sonidos.TryGetValue(nombre, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sonidos/" + nombre);
            instancia.sonidos[nombre] = clip;
        }
        if (clip == null) return;
        if (interrumpir) instancia.fuente.Stop();
        instancia.fuente.PlayOneShot(clip, NivelDeSonido.Volumen(nivel));
    }
}
