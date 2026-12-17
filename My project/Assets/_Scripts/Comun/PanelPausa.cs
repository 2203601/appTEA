using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Va en un objeto siempre activo ("Pausa"). BotonMenu llama a Abrir().
// El panel tapa toda la pantalla, así no se puede tocar el juego mientras está en pausa.
public class PanelPausa : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button botonSeguir;
    [SerializeField] private Button botonSalir;
    [SerializeField] private string escenaSalida = "Menu";

    void Awake()
    {
        panel.SetActive(false);
        botonSeguir.onClick.AddListener(Cerrar);
        botonSalir.onClick.AddListener(Salir);
    }

    public void Abrir()
    {
        panel.SetActive(true);
        MostrarReloj();
        Time.timeScale = 0f;
    }

    // Cuánto queda de tiempo hoy: solo aparece al pausar, así el niño no ve un reloj mientras juega.
    // Cuenta las partidas ya terminadas; la que está en curso se suma al terminar.
    void MostrarReloj()
    {
        Transform caja = panel.transform.Find("Caja");
        if (caja == null) return;
        Transform viejo = caja.Find("Reloj");
        string frase = TiempoDeJuego.TextoDeHoy();
        if (frase.Length == 0) { if (viejo != null) viejo.gameObject.SetActive(false); return; }
        if (viejo == null)
        {
            Transform titulo = caja.Find("Titulo");
            if (titulo == null) return;
            viejo = Instantiate(titulo, caja);
            viejo.name = "Reloj";
            var rect = (RectTransform)viejo;
            rect.anchoredPosition = new Vector2(0, 52);
            rect.sizeDelta = new Vector2(480, 40);
            Text t = viejo.GetComponent<Text>();
            t.fontSize = 28;
            t.resizeTextForBestFit = false;
        }
        viejo.gameObject.SetActive(true);
        viejo.GetComponent<Text>().text = frase;
    }

    public void Cerrar()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
    }

    void Salir()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaSalida);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}
