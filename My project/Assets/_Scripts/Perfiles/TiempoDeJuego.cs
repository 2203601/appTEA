using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Límite de tiempo diario del niño que juega. Cuenta en la tablet el tiempo activo de las partidas de hoy de cada
// perfil (sirve sin conexión) y, con conexión, suma lo jugado en otras tablets. Muestra cuánto queda en el inicio y en el menú de juegos y, al llegar al límite,
// el dino se duerme y no deja empezar otra partida. La partida en curso nunca se corta.
public class TiempoDeJuego : MonoBehaviour
{
    static string ClaveLimite(string perfilId) => "limite_minutos_" + perfilId;
    static string ClaveJugado(string perfilId) => "jugado_seg_" + perfilId + "_" + DateTime.Today.ToString("yyyy-MM-dd");

    public static void GuardarLimite(string perfilId, int minutos)
    {
        if (string.IsNullOrEmpty(perfilId)) return;
        PlayerPrefs.SetInt(ClaveLimite(perfilId), Math.Max(0, minutos));
        PlayerPrefs.Save();
    }

    public static int LimiteDe(string perfilId) => string.IsNullOrEmpty(perfilId) ? 0 : PlayerPrefs.GetInt(ClaveLimite(perfilId), 0);

    // Lo llama SubidorDeSesiones al terminar cada partida (completa o no)
    public static void Sumar(string perfilId, int segundos)
    {
        if (string.IsNullOrEmpty(perfilId) || segundos <= 0) return;
        PlayerPrefs.SetInt(ClaveJugado(perfilId), JugadoHoy(perfilId) + segundos);
        PlayerPrefs.Save();
    }

    // Para probar en el editor: deja el tiempo jugado hoy del niño elegido en ese valor
    public static void PonerJugadoHoy(int segundos)
    {
        string perfil = PerfilActual();
        if (perfil.Length == 0) return;
        PlayerPrefs.SetInt(ClaveJugado(perfil), Math.Max(0, segundos));
        PlayerPrefs.Save();
    }

    public static int LimiteActual => LimiteDe(PerfilActual());

    public static int JugadoHoy(string perfilId) => string.IsNullOrEmpty(perfilId) ? 0 : PlayerPrefs.GetInt(ClaveJugado(perfilId), 0);

    // El niño elegido de la cuenta de familia ("" para profesionales, administradores o sin sesión)
    static string PerfilActual()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return "";
        string usuario = auth.Sesion.UsuarioId;
        if (TipoDeCuenta.EsAdministrador(usuario) || TipoDeCuenta.EsProfesional(usuario)) return "";
        Guid perfil = PerfilElegido.Obtener(usuario);
        return perfil == Guid.Empty ? "" : perfil.ToString();
    }

    public static bool Agotado
    {
        get
        {
            string perfil = PerfilActual();
            return perfil.Length > 0 && LimiteDeTiempo.Agotado(LimiteDe(perfil), JugadoHoy(perfil));
        }
    }

    // Para la pausa: lo que queda hoy ("" si el perfil no tiene límite)
    public static string TextoDeHoy()
    {
        string perfil = PerfilActual();
        int limite = LimiteDe(perfil);
        return perfil.Length == 0 || limite <= 0 ? "" : LimiteDeTiempo.TextoRestante(limite, JugadoHoy(perfil), DateTime.Today.DayOfYear);
    }

    public static bool PuedeJugar() => !Agotado;

    // Solo el dino del inicio y del menú se duerme (en las pantallas del adulto sigue despierto)
    public static bool DormidoAca
    {
        get
        {
            string escena = SceneManager.GetActiveScene().name;
            return (escena == Flujo.EscenaInicio || escena == "Menu") && Agotado;
        }
    }

    // El dino de la pantalla avisa que ya es hora de descansar
    public static void AvisarDormido()
    {
        var dino = FindFirstObjectByType<DinoQueResponde>();
        if (dino != null) dino.Decir(LimiteDeTiempo.FraseDormido(UnityEngine.Random.Range(0, 1000), DateTime.Now.Hour));
    }

    // ---- Indicador y dino dormido, en el inicio y en el menú de juegos

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        var objeto = new GameObject("TiempoDeJuego");
        DontDestroyOnLoad(objeto);
        var tiempo = objeto.AddComponent<TiempoDeJuego>();
        SceneManager.sceneLoaded += (escena, modo) => tiempo.Armar(escena.name);
        tiempo.Armar(SceneManager.GetActiveScene().name);
    }

    RectTransform zetas;

    void Armar(string escena)
    {
        StopAllCoroutines();
        Mostrar(escena);
        if ((escena == Flujo.EscenaInicio || escena == "Menu") && LimiteActual > 0)
            StartCoroutine(SumarOtrasTablets(escena, PerfilActual()));
    }

    // La base tiene las partidas de todas las tablets. Se toma el mayor entre eso y lo contado acá,
    // que puede incluir partidas que todavía no se subieron.
    System.Collections.IEnumerator SumarOtrasTablets(string escena, string perfil)
    {
        string ruta = ContratoPanel.RutaJugadoDesde(perfil, DateTime.Today);
        int total = -1;
        yield return ServicioPanel.Listar(ruta, (partidas, error) =>
        {
            if (error == null) total = LimiteDeTiempo.SumarDuraciones(partidas);
        });
        if (total <= JugadoHoy(perfil) || PerfilActual() != perfil || SceneManager.GetActiveScene().name != escena) yield break;

        PlayerPrefs.SetInt(ClaveJugado(perfil), total);
        PlayerPrefs.Save();
        foreach (string nombre in new[] { "IndicadorDeTiempo", "Zetas" })
        {
            GameObject viejo = GameObject.Find(nombre);
            if (viejo != null) { viejo.name = "Viejo"; Destroy(viejo); }
        }
        Mostrar(escena);
    }

    void Mostrar(string escena)
    {
        zetas = null;
        if (escena != Flujo.EscenaInicio && escena != "Menu") return;
        string perfil = PerfilActual();
        int limite = LimiteDe(perfil);
        if (perfil.Length == 0 || limite <= 0) return;

        Image dino = Personaje();
        Canvas lienzo = dino != null ? dino.canvas.rootCanvas : FindFirstObjectByType<Canvas>();
        if (lienzo == null) return;
        Font fuente = FindFirstObjectByType<Text>()?.font;
        int jugado = JugadoHoy(perfil);
        Indicador(lienzo.transform, fuente, LimiteDeTiempo.TextoRestante(limite, jugado, DateTime.Today.DayOfYear), LimiteDeTiempo.Fraccion(limite, jugado));
        if (LimiteDeTiempo.Agotado(limite, jugado) && dino != null) Dormir(dino, fuente);
    }

    static Image Personaje()
    {
        foreach (Image imagen in FindObjectsByType<Image>(FindObjectsInactive.Exclude))
            if (imagen.name == "Personaje") return imagen;
        return null;
    }

    static readonly Color Oscuro = new Color(0.1f, 0.18f, 0.15f);

    static RectTransform Rect(string nombre, Transform padre)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform));
        objeto.layer = padre.gameObject.layer;
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        return rect;
    }

    static Image Pintar(RectTransform rect, Color color)
    {
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    static Text Escribir(RectTransform rect, Font fuente, string texto, int tamano)
    {
        var t = rect.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.text = texto;
        t.fontSize = tamano;
        t.color = Oscuro;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        return t;
    }

    // Arriba al centro: "Hoy quedan 25 min" y una barra que se vacía
    static void Indicador(Transform lienzo, Font fuente, string texto, float fraccion)
    {
        RectTransform caja = Rect("IndicadorDeTiempo", lienzo);
        caja.anchorMin = caja.anchorMax = new Vector2(0.5f, 1f);
        caja.pivot = new Vector2(0.5f, 1f);
        caja.anchoredPosition = new Vector2(0, -12);
        caja.sizeDelta = new Vector2(240, 46);
        Pintar(caja, new Color(0.97f, 0.98f, 0.95f, 0.95f));
        var borde = caja.gameObject.AddComponent<Outline>();
        borde.effectColor = Oscuro;
        borde.effectDistance = new Vector2(2, -2);

        RectTransform letras = Rect("Texto", caja);
        letras.anchorMin = new Vector2(0, 0.45f);
        letras.anchorMax = Vector2.one;
        letras.offsetMin = letras.offsetMax = Vector2.zero;
        Escribir(letras, fuente, texto, 18);

        RectTransform barra = Rect("Barra", caja);
        barra.anchorMin = new Vector2(0.08f, 0.16f);
        barra.anchorMax = new Vector2(0.92f, 0.36f);
        barra.offsetMin = barra.offsetMax = Vector2.zero;
        Pintar(barra, new Color(0.82f, 0.86f, 0.83f));

        RectTransform lleno = Rect("Lleno", barra);
        lleno.anchorMin = Vector2.zero;
        lleno.anchorMax = new Vector2(Mathf.Clamp01(fraccion), 1);
        lleno.offsetMin = lleno.offsetMax = Vector2.zero;
        // Siempre el mismo verde, sin colores de alerta: no es un reto ni hay que apurar al niño
        Pintar(lleno, new Color(0.37f, 0.61f, 0.55f));   // siempre el mismo verde calmo: no cambia a un color de alerta
    }

    // El dino respira despacio y le salen unas "Z" del lado izquierdo de la cabeza (el globo queda a la derecha)
    Vector2 origenZetas;

    void Dormir(Image dino, Font fuente)
    {
        var animacion = dino.GetComponent<Animator>();
        if (animacion != null) animacion.speed = 0.35f;

        var cuerpo = (RectTransform)dino.transform;
        zetas = Rect("Zetas", cuerpo.parent);
        zetas.SetAsLastSibling();   // por encima del globo y de todo lo demás
        zetas.anchorMin = zetas.anchorMax = cuerpo.anchorMin;
        zetas.pivot = new Vector2(1f, 0f);
        zetas.sizeDelta = new Vector2(110, 44);
        Vector2 tamano = Vector2.Scale(cuerpo.rect.size, new Vector2(Mathf.Abs(cuerpo.localScale.x), Mathf.Abs(cuerpo.localScale.y)));
        // Arriba a la izquierda de la cabeza
        origenZetas = cuerpo.anchoredPosition + new Vector2(-tamano.x * (0.5f - (1 - cuerpo.pivot.x)) - tamano.x * 0.25f,
                                                            tamano.y * (1 - cuerpo.pivot.y) - tamano.y * 0.15f);
        zetas.anchoredPosition = origenZetas;
        var texto = Escribir(zetas, fuente, "Z z z", 28);
        texto.alignment = TextAnchor.LowerRight;
        var borde = zetas.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(1f, 1f, 1f, 0.8f);
        borde.effectDistance = new Vector2(2, -2);
    }

    void Update()
    {
        if (zetas == null) return;
        // Suben despacio hacia arriba a la izquierda y se desvanecen
        float ciclo = Mathf.Repeat(Time.unscaledTime * 0.5f, 1f);
        zetas.anchoredPosition = origenZetas + new Vector2(-14f * ciclo + Mathf.Sin(Time.unscaledTime * 2f) * 3f, 28f * ciclo);
        var texto = zetas.GetComponent<Text>();
        texto.color = new Color(0.25f, 0.35f, 0.55f, ciclo < 0.8f ? 1f : (1f - ciclo) / 0.2f);
    }
}
