using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
public class GameManagerEncajar : MonoBehaviour
{
    public static GameManagerEncajar Instancia { get; private set; }

    [Header("Datos")]
    public string carpetaPiezasAEncajar1 = "Piezas A Encajar 1";
    public string carpetaPiezasDondeEncajar1 = "Piezas Donde Encajar 1";
    public string carpetaPiezasAEncajar2 = "Piezas A Encajar 2";
    public string carpetaPiezasDondeEncajar2 = "Piezas Donde Encajar 2";

    List<PiezaInfo> todasLasPiezasAEncajar;
    List<PiezaInfo> todasLasPiezasDondeEncajar;


    [Header("Paneles")]
    [SerializeField] private GameObject panelFacilMedio;
    [SerializeField] private GameObject panelDificil;

    [Header("Referencias de escena")]
    public Image piezaAEncajar;
    public Transform contenedorPiezas;    // objeto vacío con Grid Layout Group
    public PiezaArrastrable piezaPrefab;

    [Header("Rompecabezas (Difícil)")]
    [Tooltip("La zona donde arrancan desparramadas las piezas del rompecabezas")]
    public RectTransform contenedorPiezasRompecabezas;

    public Text feedbackText;               // texto tipo "¡Correcto!" / "Intentá de nuevo"
    public Text rondaText;                  // opcional: "Ronda 1/4"

    [Header("Config")]
    public int totalRondas = 4;
    public float delayEntreRondas = 1.2f;
    int opcionesObjetivo;

    [Header("Pista")]
    [Tooltip("Segundos sin que el chico toque la pantalla antes de que una pieza empiece a brillar")]
    public float segundosParaPista = 20f;

    TemporizadorInactividad inactividad;
    GameObject piezaConPista;
    bool pistaPorFallos;   // la pista salió de los errores: no se apaga al tocar la pantalla, sino al acertar

    private static readonly Dictionary<Difficulty, int> opcionesPorDificultad = new Dictionary<Difficulty, int>
    {
        { Difficulty.Facil, 3 },
        { Difficulty.Medio, 4 },
    };

    // frases que se eligen al azar

    public string[] frasesCorrecto ={
        "Correcto ! Muy bien!",
        "Excelente! Sigue así!",
        "Así es! ",
        "Genial!"

    };
    public string[] frasesReintentar ={
            "Intentá de nuevo, vos podes!",
            "Casi, proba otra vez!",
            "No es esa, cuál será?",
            "Ups, elegí otra opción!"

    };

    [Tooltip("Usa {0} donde va el nombre de la pieza correcta")]
    public string[] frasesRevelar ={
        "La respuesta correcta era {0}",
        "Esta vez era {0}",
        "Tranquilo, la próxima la sacás. Era {0}",
        "¡Buen intento! Era {0}"

    };


    // nivel uno y dos
    PiezaInfo piezaActual;
    PiezaInfo piezaCorrecta;

    // nivel tres
    PiezaRompecabezas[] piezasRompecabezas;
    PiezaRompecabezas piezaAgarrada;
    int piezasColocadasCorrectas;

    // Las imágenes extra están en Resources/Rompecabezas; la de la escena (Chimuelo) también participa
    const string CarpetaRompecabezas = "Rompecabezas";
    static string ultimoRompecabezas;   // para no repetir el mismo en dos partidas seguidas

    List<PiezaArrastrable> piezasActuales = new List<PiezaArrastrable>();

    int rondaActual;
    RondaDeOpciones ronda = new RondaDeOpciones(2);   // reglas de la ronda (lógica pura, con pruebas unitarias)
    readonly System.Random azar = new System.Random();
    bool esperandoSiguienteRonda;

    // métricas de esta partida
    SeguimientoDePartida partida;
    MetricasEncajar metricas;
    PiezaArrastrable piezaSobreSilueta;   // la última que se soltó sobre la silueta
    bool piezaSobreSiluetaEsCorrecta;
    float momentoAgarre;                  // rompecabezas

    // animación del personaje
    public Animator personaje;
    public PanelFinJuego panelFin;          // cartel "¡Muy bien!" al terminar

    // nombre del parámetro Trigger que armaste en el Animator Controller
    static readonly int SonreirTrigger = Animator.StringToHash("Sonreir");
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    void Awake()
    {
        Instancia = this;
        inactividad = new TemporizadorInactividad(segundosParaPista);

        opcionesObjetivo = opcionesPorDificultad.TryGetValue(GameSession.SelectedDifficulty, out int opciones)
            ? opciones
            : 4; // valor de resguardo por si no hay selección

        if (GameSession.SelectedDifficulty == Difficulty.Facil)
        {
            todasLasPiezasAEncajar = new List<PiezaInfo>(Resources.LoadAll<PiezaInfo>(carpetaPiezasAEncajar1));
            todasLasPiezasDondeEncajar = new List<PiezaInfo>(Resources.LoadAll<PiezaInfo>(carpetaPiezasDondeEncajar1));
        }
        else if (GameSession.SelectedDifficulty == Difficulty.Medio)
        {
            todasLasPiezasAEncajar = new List<PiezaInfo>(Resources.LoadAll<PiezaInfo>(carpetaPiezasAEncajar2));
            todasLasPiezasDondeEncajar = new List<PiezaInfo>(Resources.LoadAll<PiezaInfo>(carpetaPiezasDondeEncajar2));
        }


    }
    private void ConfigurarVista()
    {
        bool esDificil = GameSession.SelectedDifficulty == Difficulty.Dificil;

        panelFacilMedio.SetActive(!esDificil);
        panelDificil.SetActive(esDificil);
    }
    void Start()
    {
        ConfigurarVista();
        rondaActual = 0;

        partida = SeguimientoDePartida.Iniciar(gameObject, IdsDeJuegos.Encajar, GameSession.SelectedDifficulty);
        metricas = new MetricasEncajar(partida.Registro);

        NuevaRonda();
    }

    void NuevaRonda()
    {
        if (GameSession.SelectedDifficulty == Difficulty.Dificil)
        {
            NuevaRondaRompecabezas();
        }
        else
        {
            NuevaRondaPiezas();
        }

    }

    void NuevaRondaPiezas()
    {
        if (rondaActual >= totalRondas)
        {
            TerminarJuego();
            return;
        }
        rondaActual++;
        if (rondaText != null) rondaText.text = $"Ronda {rondaActual}/{totalRondas}";

        esperandoSiguienteRonda = false;
        ronda = new RondaDeOpciones(2);
        if (feedbackText != null) feedbackText.text = "";
        QuitarPista();
        inactividad.Reiniciar();

        // 0) Limpiar los emojis de la ronda anterior
        foreach (var pieza in piezasActuales)
        {
            Destroy(pieza.gameObject);
        }
        piezasActuales.Clear();

        // 1) Elegir la situación y su emoción correcta
        piezaActual = todasLasPiezasDondeEncajar[Random.Range(0, todasLasPiezasDondeEncajar.Count)];
        piezaAEncajar.sprite = piezaActual.piezaSprite;

        piezaCorrecta = todasLasPiezasAEncajar.Find(e => e.piezaNombre == piezaActual.piezaNombre);
        if (piezaCorrecta == null)
        {
            Debug.LogError($"La pieza '{piezaActual.name}' tiene piezaCorrecta = " +
                $"'{piezaActual.piezaNombre}', que no matchea con ningún PiezaInfo cargado.");
            return;
        }

        // 2) La correcta más distractores, mezclados
        List<PiezaInfo> seleccionadas = RondaDeOpciones.ElegirOpciones(todasLasPiezasAEncajar, piezaCorrecta, opcionesObjetivo, azar);

        // 3) Instanciar un emoji arrastrable por opción
        foreach (var info in seleccionadas)
        {
            PiezaArrastrable nuevo = Instantiate(piezaPrefab, contenedorPiezas);
            nuevo.Configurar(info);
            piezasActuales.Add(nuevo);
        }

    }

    void NuevaRondaRompecabezas()
    {

        if (rondaText != null) rondaText.text = "";

        esperandoSiguienteRonda = false;
        ronda = new RondaDeOpciones(2);
        if (feedbackText != null) feedbackText.text = "";

        piezasColocadasCorrectas = 0;
        piezaAgarrada = null;
        QuitarPista();
        inactividad.Reiniciar();
        PiezaRompecabezas.ReiniciarOrden();

        // Las piezas ya están armadas en la escena, dentro del panel difícil
        piezasRompecabezas = panelDificil.GetComponentsInChildren<PiezaRompecabezas>();
        if (piezasRompecabezas.Length == 0)
        {
            Debug.LogError("No hay ninguna PiezaRompecabezas dentro de " + panelDificil.name +
                ". Agregale el componente a cada pieza del rompecabezas.");
            return;
        }

        ElegirImagenRompecabezas();

        // Repartirlas en una grilla prolija dentro de la bandeja, en orden mezclado
        Rect zona = contenedorPiezasRompecabezas.rect;
        int total = piezasRompecabezas.Length;
        int columnas = Mathf.CeilToInt(Mathf.Sqrt(total));
        int filas = Mathf.CeilToInt(total / (float)columnas);
        Vector2 celda = new Vector2(zona.width / columnas, zona.height / filas);

        List<int> casillas = new List<int>();
        for (int i = 0; i < total; i++) casillas.Add(i);
        Barajar(casillas);

        for (int i = 0; i < total; i++)
        {
            int columna = casillas[i] % columnas;
            int fila = casillas[i] / columnas;
            Vector2 punto = new Vector2(
                zona.xMin + (columna + 0.5f) * celda.x,
                zona.yMax - (fila + 0.5f) * celda.y);

            piezasRompecabezas[i].Desparramar(contenedorPiezasRompecabezas.TransformPoint(punto));
        }

    }


    // Todas las imágenes tienen el mismo tamaño, así que sirven las mismas máscaras:
    // solo se cambia el sprite en las piezas y en la guía que ya están armadas en la escena.
    void ElegirImagenRompecabezas()
    {
        var renderers = new List<SpriteRenderer>();
        foreach (var renderer in panelDificil.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.sprite != null && renderer.sprite.name == "chimuelo") renderers.Add(renderer);
        }
        if (renderers.Count == 0) return;

        var opciones = new List<Sprite>(Resources.LoadAll<Sprite>(CarpetaRompecabezas));
        opciones.Add(renderers[0].sprite);
        if (opciones.Count > 1) opciones.RemoveAll(sprite => sprite.name == ultimoRompecabezas);

        Sprite elegida = opciones[Random.Range(0, opciones.Count)];
        ultimoRompecabezas = elegida.name;
        foreach (var renderer in renderers) renderer.sprite = elegida;
    }


    public void ResponderPiezas(PiezaArrastrable piezaSoltada)
    {
        if (esperandoSiguienteRonda)
        {
            piezaSoltada.VolverAPosicionOriginal();
            return;
        }

        bool esCorrecta = piezaSoltada.PiezaNombre == piezaActual.piezaNombre;
        ResultadoRespuesta resultado = ronda.Responder(esCorrecta);
        piezaSobreSilueta = piezaSoltada;
        piezaSobreSiluetaEsCorrecta = esCorrecta;

        if (esCorrecta)
        {
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesCorrecto);
            piezaSoltada.transform.SetParent(piezaAEncajar.transform, true);
            if (personaje != null) { personaje.SetTrigger(SonreirTrigger); ServicioDeSonido.Reproducir("acierto"); }

            TerminarRonda();
            return;
        }

        // Respuesta incorrecta: el emoji vuelve a la bandeja
        piezaSoltada.VolverAPosicionOriginal();
        if (resultado == ResultadoRespuesta.Fallo)
        {
            // Primer error: puede volver a intentar con los emojis que quedan
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesReintentar);
            return;
        }

        // Desde el segundo error la pieza correcta se destaca con un borde suave y la ronda sigue abierta:
        // el chico la tiene que arrastrar él (no se revela la respuesta ni se cierra la ronda)
        if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesReintentar);
        pistaPorFallos = true;
        MostrarPista();
    }


    // Fácil y Medio: lo llama cada pieza al terminar de arrastrarla
    public void TerminarArrastre(PiezaArrastrable pieza, float segundos)
    {
        bool sobreSilueta = pieza == piezaSobreSilueta;
        piezaSobreSilueta = null;

        // Con la ronda ya resuelta solo cuenta el arrastre que la resolvió
        if (!sobreSilueta && esperandoSiguienteRonda) return;

        bool colocada = sobreSilueta && piezaSobreSiluetaEsCorrecta;
        metricas.RegistrarArrastre(rondaActual, segundos, colocada,
            sobreSilueta && !colocada, !sobreSilueta);
    }

    void Update()
    {
        // En pausa (timeScale = 0) no avanza nada: ni la pista ni el arrastre del rompecabezas
        if (ControlPausa.EnPausa(Time.timeScale)) return;

        ActualizarPista();

        if (piezasRompecabezas == null || esperandoSiguienteRonda) return;

        Pointer puntero = Pointer.current;
        Camera camara = Camera.main;
        if (puntero == null || camara == null) return;

        Vector3 punto = camara.ScreenToWorldPoint(puntero.position.ReadValue());

        if (puntero.press.wasPressedThisFrame)
        {
            // De las piezas sueltas que están bajo el dedo, agarrar la de más arriba
            piezaAgarrada = null;
            foreach (var pieza in piezasRompecabezas)
            {
                if (pieza.Colocada || !pieza.Contiene(punto)) continue;
                if (piezaAgarrada == null || pieza.Orden > piezaAgarrada.Orden) piezaAgarrada = pieza;
            }
            if (piezaAgarrada != null)
            {
                piezaAgarrada.Agarrar(punto);
                momentoAgarre = Time.time;
            }
        }
        else if (piezaAgarrada != null && puntero.press.isPressed)
        {
            piezaAgarrada.Arrastrar(punto);
        }
        else if (piezaAgarrada != null)
        {
            bool encajo = piezaAgarrada.Soltar();
            metricas.RegistrarArrastre(System.Array.IndexOf(piezasRompecabezas, piezaAgarrada),
                Time.time - momentoAgarre, encajo, !encajo, !encajo);
            piezaAgarrada = null;
            if (encajo) NotificarPiezaRompecabezasColocada();
        }
    }

    public void NotificarPiezaRompecabezasColocada()
    {
        if (esperandoSiguienteRonda) return;

        piezasColocadasCorrectas++;

        if (piezasRompecabezas != null && piezasColocadasCorrectas >= piezasRompecabezas.Length)
        {
            esperandoSiguienteRonda = true;
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesCorrecto);
            if (personaje != null) { personaje.SetTrigger(SonreirTrigger); ServicioDeSonido.Reproducir("acierto"); }
            Invoke(nameof(TerminarJuego), delayEntreRondas);
        }
    }

    // Pista suave: tras segundosParaPista sin tocar la pantalla, brilla la pieza que corresponde.
    // Cualquier toque la apaga y vuelve a empezar la cuenta.
    void ActualizarPista()
    {
        Pointer puntero = Pointer.current;
        if (puntero != null && puntero.press.wasPressedThisFrame)
        {
            // La pista por errores queda hasta que acierte; la de inactividad se apaga con cualquier toque
            if (!pistaPorFallos) QuitarPista();
            inactividad.Reiniciar();
        }

        if (esperandoSiguienteRonda) return;

        if (inactividad.Avanzar(Time.deltaTime)) MostrarPista();
    }

    void MostrarPista()
    {
        GameObject objetivo = null;

        if (GameSession.SelectedDifficulty == Difficulty.Dificil)
        {
            // La pieza suelta que está más arriba (la que se ve completa)
            PiezaRompecabezas mejor = null;
            if (piezasRompecabezas != null)
            {
                foreach (var pieza in piezasRompecabezas)
                {
                    if (pieza.Colocada) continue;
                    if (mejor == null || pieza.Orden > mejor.Orden) mejor = pieza;
                }
            }
            if (mejor != null) objetivo = mejor.gameObject;
        }
        else if (piezaActual != null)
        {
            // La opción que encaja en la silueta de esta ronda
            foreach (var pieza in piezasActuales)
            {
                if (pieza != null && pieza.PiezaNombre == piezaActual.piezaNombre)
                {
                    objetivo = pieza.gameObject;
                    break;
                }
            }
        }

        if (objetivo == null) return;

        // La pista se cuenta cuando aparece, no si ya estaba brillando
        if (objetivo != piezaConPista)
        {
            int item = GameSession.SelectedDifficulty == Difficulty.Dificil
                ? System.Array.IndexOf(piezasRompecabezas, objetivo.GetComponent<PiezaRompecabezas>())
                : rondaActual;
            metricas.RegistrarPista(item);
        }
        PistaBrillo.Activar(objetivo);
        piezaConPista = objetivo;
    }

    void QuitarPista()
    {
        if (piezaConPista != null) PistaBrillo.Desactivar(piezaConPista);
        piezaConPista = null;
        pistaPorFallos = false;
    }

    void TerminarRonda()
    {
        esperandoSiguienteRonda = true;
        QuitarPista();


        foreach (var pieza in piezasActuales)
        {
            pieza.Bloquear();
        }


        Invoke(nameof(NuevaRonda), delayEntreRondas);
    }
    void TerminarJuego()
    {
        partida.Terminar(true);

        foreach (var pieza in piezasActuales)
        {
            Destroy(pieza.gameObject);
        }
        piezasActuales.Clear();

        if (feedbackText != null) feedbackText.text = "";
        if (panelFin != null) panelFin.Celebrar();

    }
    string FraseAlAzar(string[] frases)
    {
        if (frases == null || frases.Length == 0) return "";
        return frases[UnityEngine.Random.Range(0, frases.Length)];
    }
    void Barajar(List<int> lista)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (lista[i], lista[j]) = (lista[j], lista[i]);
        }
    }
}
