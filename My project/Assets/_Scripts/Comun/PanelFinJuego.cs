using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cartel de fin de juego. Va en un objeto siempre activo ("PanelFin"); cuando terminan las rondas
// el GameManager llama a Celebrar() (confeti y después el cartel) o a Mostrar() (solo el cartel).
public class PanelFinJuego : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button botonMenu;
    [SerializeField] private string escenaMenu = "Menu";

    [Header("Celebración")]
    [SerializeField] private ParticleSystem confeti;
    [Tooltip("Segundos hasta que empieza el confeti, para que se vea la última jugada")]
    [SerializeField] private float esperaConfeti;
    [Tooltip("Segundos de confeti antes de que aparezca el cartel")]
    [SerializeField] private float esperaCartel = 1.8f;

    void Awake()
    {
        panel.SetActive(false);
        botonMenu.onClick.AddListener(VolverAlMenu);
        // "Volver al menú" entra entero: la letra se achica si hace falta
        Text rotulo = botonMenu.GetComponentInChildren<Text>(true);
        if (rotulo != null)
        {
            rotulo.resizeTextForBestFit = true;
            rotulo.resizeTextMinSize = 16;
            rotulo.resizeTextMaxSize = rotulo.fontSize;
        }
    }

    public void Mostrar()
    {
        panel.SetActive(true);
        ServicioDeSonido.Reproducir("fin", true);
        Transform mensaje = panel.transform.Find("Caja/Mensaje");
        if (mensaje != null && mensaje.TryGetComponent(out Text texto)) texto.text = FrasesDelDino.Terminar(Random.Range(0, 1000));
        if (botonMenu.targetGraphic is Image fondoBoton && !string.IsNullOrEmpty(HayPerfilJugando())) fondoBoton.color = ComoSeJuega.ColorDeBoton("BotonVolver");
        AvisarEstrella();
        Transform caja = panel.transform.Find("Caja");
        if (caja != null && mensaje != null && mensaje.TryGetComponent(out Text rotulo)) ComoSeJuega.BotonDeFin(caja, rotulo.font);
    }

    // Hay un perfil de la familia jugando (si no, el botón queda como está)
    static string HayPerfilJugando()
    {
        var auth = ServicioAutenticacion.Instancia;
        return auth != null && auth.HaySesion && PerfilElegido.Obtener(auth.Sesion.UsuarioId) != System.Guid.Empty ? "si" : "";
    }

    // Un destello suave cuando aparece la estrella, después de la melodía de cierre
    System.Collections.IEnumerator SonarEstrella()
    {
        yield return new WaitForSecondsRealtime(1.3f);
        ServicioDeSonido.Reproducir("estrella");
    }

    // Cada juego terminado suma una estrella para el armario del dino (solo si juega un perfil de la familia)
    void AvisarEstrella()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion || PerfilElegido.Obtener(auth.Sesion.UsuarioId) == System.Guid.Empty) return;
        Transform caja = panel.transform.Find("Caja");
        var textura = Resources.Load<Texture2D>("Dino/estrella");
        Text modelo = caja != null ? caja.GetComponentInChildren<Text>() : null;
        if (modelo == null || textura == null || caja.Find("Estrella") != null) return;

        textura.filterMode = FilterMode.Point;
        var estrella = new GameObject("Estrella", typeof(RectTransform)).AddComponent<Image>();
        estrella.transform.SetParent(caja, false);
        estrella.sprite = Sprite.Create(textura, new Rect(0, 0, textura.width, textura.height), new Vector2(0.5f, 0.5f));
        estrella.preserveAspect = true;
        estrella.rectTransform.anchoredPosition = new Vector2(-190, -36);
        StartCoroutine(SonarEstrella());
        estrella.rectTransform.sizeDelta = new Vector2(52, 52);

        Text texto = Instantiate(modelo, caja);
        texto.name = "TextoEstrella";
        texto.text = "¡Ganaste una estrella!";
        texto.fontSize = 32;
        texto.rectTransform.anchoredPosition = new Vector2(25, -36);
        texto.rectTransform.sizeDelta = new Vector2(380, 50);
    }

    // En pausa (timeScale = 0) la espera no avanza
    public void Celebrar()
    {
        StartCoroutine(ConfetiYCartel());
    }

    IEnumerator ConfetiYCartel()
    {
        yield return new WaitForSeconds(esperaConfeti);
        if (confeti != null) confeti.Play();

        yield return new WaitForSeconds(esperaCartel);
        Mostrar();
    }

    void VolverAlMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaMenu);
    }
}
