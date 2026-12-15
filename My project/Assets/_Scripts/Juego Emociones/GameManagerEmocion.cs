
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
 
public class GameManagerEmocion : MonoBehaviour
{
    [Header("Datos")]
    [Tooltip("Carpeta dentro de Assets/Resources/ de donde se cargan los EmocionInfo")]
    public string carpetaEmociones = "Emociones";

    public string carpetaSituaciones = "Situaciones";

    // Se llena solo en Awake() leyendo Assets/Resources/<carpetaEmociones>.
    // No hace falta arrastrar nada a mano en el Inspector.
    List<EmocionInfo> todasLasEmociones;
    List<SituacionInfo> todasLasSituaciones;

    [Header("Paneles")]
    [SerializeField] private GameObject panelFacilMedio;
    [SerializeField] private GameObject panelDificil;
    
    [Header("Referencias de escena")]
    public Emocion tarjetaObjetivo;         // el emoji grande a adivinar
    public Transform contenedorOpciones;    // objeto vacío con Grid Layout Group
    public OpcionEmocion opcionPrefab;      // prefab del botón de respuesta
    public Text feedbackText;               // texto tipo "¡Correcto!" / "Intentá de nuevo"
    public Text rondaText;                  // opcional: "Ronda 1/4"

    // para situacion
    public Image situacionImage;
    public Text situacionTexto;
    public Transform contenedorEmojis;
    public EmojiArrastrable emojiPrefab;




    [Header("Config")]
 
    public int totalRondas = 4;
    public float delayEntreRondas = 1.2f;
 
    int opcionesObjetivo;
 
    private static readonly Dictionary<Difficulty, int> opcionesPorDificultad = new Dictionary<Difficulty, int>
    {
        { Difficulty.Facil, 3 },
        { Difficulty.Medio, 6 },
        {Difficulty.Dificil, 4},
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
 
    [Tooltip("Usa {0} donde va el nombre de la emoción correcta")]
    public string[] frasesRevelar ={
        "La respuesta correcta era {0}",
        "Esta vez era {0}",
        "Tranquilo, la próxima la sacás. Era {0}",
        "¡Buen intento! Era {0}"
 
    };

    // situacion
    SituacionInfo situacionActual;
    EmocionInfo emocionCorrectaActual;
    List<EmojiArrastrable> emojisActuales = new List<EmojiArrastrable>();

    EmocionInfo emocionActual;
    List<OpcionEmocion> opcionesActuales = new List<OpcionEmocion>();
    int rondaActual;
    RondaDeOpciones ronda = new RondaDeOpciones(2);   // reglas de la ronda (lógica pura, con pruebas unitarias)
    readonly System.Random azar = new System.Random();
    bool esperandoSiguienteRonda;

    // mazos mezclados: no se repite nada hasta haber usado todo
    readonly List<EmocionInfo> mazoEmociones = new List<EmocionInfo>();
    readonly List<SituacionInfo> mazoSituaciones = new List<SituacionInfo>();

    // métricas de esta partida (un ítem = una ronda)
    SeguimientoDePartida partida;
    int items;
    int itemsPrimerIntento;


    // animación del personaje
    public Animator personaje;
    public PanelFinJuego panelFin;          // cartel "¡Muy bien!" al terminar
 
    static readonly int SonreirTrigger = Animator.StringToHash("Sonreir");

    void Awake()
    {
        opcionesObjetivo = opcionesPorDificultad.TryGetValue(GameSession.SelectedDifficulty, out int opciones)
            ? opciones
            : 4; // valor de resguardo por si no hay selección

        todasLasEmociones = new List<EmocionInfo>(Resources.LoadAll<EmocionInfo>(carpetaEmociones));
        todasLasSituaciones = new List<SituacionInfo>(Resources.LoadAll<SituacionInfo>(carpetaSituaciones));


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

        partida = SeguimientoDePartida.Iniciar(gameObject, IdsDeJuegos.Emociones, GameSession.SelectedDifficulty);
        partida.Registro.FijarDetalle("items", 0);
        partida.Registro.FijarDetalle("items_primer_intento", 0);

        NuevaRonda();
    }

    void NuevaRonda()
    {
        if (GameSession.SelectedDifficulty == Difficulty.Dificil)
        {
            NuevaRondaSituacion();
        }
        else
        {
            NuevaRondaEmociones();
        }
        
    }
 
    void NuevaRondaEmociones()
    {
        // Si ya jugamos las rondas que tocaban, cerramos el juego acá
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
 
        // 0) Limpiar las opciones de la ronda anterior
        foreach (var opcion in opcionesActuales)
        {
            Destroy(opcion.gameObject);
        }
        opcionesActuales.Clear();
 
        // 1) Elegir la emoción correcta
        emocionActual = SacarDelMazo(mazoEmociones, todasLasEmociones);
        tarjetaObjetivo.SetCard(emocionActual);
 
        // 2) La correcta más distractores, mezclados
        List<EmocionInfo> seleccionadas = RondaDeOpciones.ElegirOpciones(todasLasEmociones, emocionActual, opcionesObjetivo, azar);
 
       
        foreach (var info in seleccionadas)
        {
            OpcionEmocion nueva = Instantiate(opcionPrefab, contenedorOpciones);
            nueva.Configurar(info, this);
            opcionesActuales.Add(nueva);
        }
    }
    
     void NuevaRondaSituacion()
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

        // 0) Limpiar los emojis de la ronda anterior
        foreach (var emoji in emojisActuales)
        {
            Destroy(emoji.gameObject);
        }
        emojisActuales.Clear();

        // 1) Elegir la situación y su emoción correcta
        situacionActual = SacarDelMazo(mazoSituaciones, todasLasSituaciones);
        situacionImage.sprite = situacionActual.situacionSprite;
        if (situacionTexto != null) situacionTexto.text = situacionActual.descripcion;

        emocionCorrectaActual = todasLasEmociones.Find(e => e.emocionNombre == situacionActual.emocionCorrecta);
        if (emocionCorrectaActual == null)
        {
            Debug.LogError($"La situación '{situacionActual.name}' tiene emocionCorrecta = " +
                $"'{situacionActual.emocionCorrecta}', que no matchea con ningún EmocionInfo cargado.");
            return;
        }

        // 2) La correcta más distractores, mezclados
        List<EmocionInfo> seleccionadas = RondaDeOpciones.ElegirOpciones(todasLasEmociones, emocionCorrectaActual, opcionesObjetivo, azar);

        // 3) Instanciar un emoji arrastrable por opción
        foreach (var info in seleccionadas)
        {
            EmojiArrastrable nuevo = Instantiate(emojiPrefab, contenedorEmojis);
            nuevo.Configurar(info);
            emojisActuales.Add(nuevo);
        }
    }
 
    public void ResponderEmocion(string nombreSeleccionado, OpcionEmocion opcionElegida)
    {
        if (esperandoSiguienteRonda) return;

        bool esCorrecta = nombreSeleccionado == emocionActual.emocionNombre;
        ResultadoRespuesta resultado = ronda.Responder(esCorrecta);

        if (esCorrecta)
        {
            PistaBrillo.Desactivar(opcionElegida.gameObject);
            opcionElegida.MarcarComoCorrecta();
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesCorrecto);

            if (personaje != null) { personaje.SetTrigger(SonreirTrigger); ServicioDeSonido.Reproducir("acierto"); }
            RegistrarRondaResuelta();
            TerminarRonda();
            return;
        }

        // Respuesta incorrecta
        RegistrarFallo(emocionActual.emocionNombre, nombreSeleccionado);
        opcionElegida.MarcarComoIncorrecta();
        opcionElegida.GetComponent<Button>().interactable = false; // esa opción ya no se puede volver a elegir
        if (resultado == ResultadoRespuesta.Fallo)
        {
            // Primer error: puede volver a intentar con las opciones que quedan
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesReintentar);
            return;
        }

        // Desde el segundo error la correcta se destaca con un borde suave; el chico la tiene que tocar
        if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesReintentar);
        foreach (var opcion in opcionesActuales)
        {
            if (opcion.label.text == emocionActual.emocionNombre)
                PistaBrillo.Activar(opcion.gameObject);
        }
    }
 
    public void ResponderSituacion(EmojiArrastrable emojiSoltado)
    {
        Debug.Log("Entró a Responder");
        Debug.Log("Emoji: " + emojiSoltado.EmocionNombre);
        Debug.Log("Correcta: " + situacionActual.emocionCorrecta);
        if (esperandoSiguienteRonda)
        {
            emojiSoltado.VolverAPosicionOriginal();
            return;
        }

        bool esCorrecta = emojiSoltado.EmocionNombre == situacionActual.emocionCorrecta;
        ResultadoRespuesta resultado = ronda.Responder(esCorrecta);

        if (esCorrecta)
        {
            PistaBrillo.Desactivar(emojiSoltado.gameObject);
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesCorrecto);
            emojiSoltado.transform.SetParent(situacionImage.transform, true);
            if (personaje != null) { personaje.SetTrigger(SonreirTrigger); ServicioDeSonido.Reproducir("acierto"); }

            RegistrarRondaResuelta();
            TerminarRonda();
            return;
        }

        // Respuesta incorrecta: el emoji vuelve a la bandeja
        RegistrarFallo(situacionActual.emocionCorrecta, emojiSoltado.EmocionNombre);
        emojiSoltado.VolverAPosicionOriginal();
        if (resultado == ResultadoRespuesta.Fallo)
        {
            // Primer error: puede volver a intentar con los emojis que quedan
            if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesReintentar);
            return;
        }

        // Desde el segundo error el emoji correcto se destaca con un borde suave; el chico lo tiene que arrastrar
        if (feedbackText != null) feedbackText.text = FraseAlAzar(frasesReintentar);
        foreach (var emoji in emojisActuales)
        {
            if (emoji.EmocionNombre == situacionActual.emocionCorrecta)
                PistaBrillo.Activar(emoji.gameObject);
        }
    }
    void RegistrarRondaResuelta()
    {
        items++;
        if (ronda.Fallos == 0) itemsPrimerIntento++;

        partida.Registro.RegistrarAcierto();
        partida.Registro.FijarDetalle("items", items);
        partida.Registro.FijarDetalle("items_primer_intento", itemsPrimerIntento);
        partida.Registro.FijarDetalle("porcentaje_correctas", System.Math.Round(100.0 * itemsPrimerIntento / items, 1));
    }

    // Cada error suma también la confusión: "confusion:<la correcta>><la elegida>"
    void RegistrarFallo(string correcta, string elegida)
    {
        partida.Registro.RegistrarError();
        partida.Registro.SumarDetalle($"confusion:{correcta.ToLowerInvariant()}>{elegida.ToLowerInvariant()}", 1);

        // La pista se cuenta una sola vez por ronda, cuando aparece
        if (ronda.Fallos == ronda.FallosParaPista) partida.Registro.RegistrarPista();
    }

    void TerminarRonda()
    {
        esperandoSiguienteRonda = true;

        if (GameSession.SelectedDifficulty == Difficulty.Dificil)
        {
            foreach (var emoji in emojisActuales)
            {
                emoji.Bloquear();
            }
        }
        else
        {
            foreach (var opcion in opcionesActuales)
            {
                opcion.GetComponent<Button>().interactable = false;
            }
        }


        Invoke(nameof(NuevaRonda), delayEntreRondas);
    }
 
 
    void TerminarJuego()
    {
        partida.Terminar(true);
        if (GameSession.SelectedDifficulty == Difficulty.Dificil)
        {
            foreach (var emoji in emojisActuales)
            {
                Destroy(emoji.gameObject);
            }
            emojisActuales.Clear();
        }
        else
        {// Limpiar la última tanda de opciones y dejar la pantalla lista
            foreach (var opcion in opcionesActuales)
            {
                Destroy(opcion.gameObject);
            }
            opcionesActuales.Clear();
 
        }
        
    
        if (feedbackText != null) feedbackText.text = "";
        if (panelFin != null) panelFin.Celebrar();
 
    }
    // Saca la próxima carta del mazo; cuando se vacía, lo vuelve a armar y mezclar
    T SacarDelMazo<T>(List<T> mazo, List<T> todas)
    {
        if (mazo.Count == 0)
        {
            mazo.AddRange(todas);
            for (int i = mazo.Count - 1; i > 0; i--)
            {
                int j = azar.Next(0, i + 1);
                (mazo[i], mazo[j]) = (mazo[j], mazo[i]);
            }
        }

        T elegida = mazo[mazo.Count - 1];
        mazo.RemoveAt(mazo.Count - 1);
        return elegida;
    }
    string FraseAlAzar(string[] frases)
    {
        if (frases == null || frases.Length == 0) return "";
        return frases[UnityEngine.Random.Range(0, frases.Length)];
    }
}
 


