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
    }

    public void Mostrar()
    {
        panel.SetActive(true);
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
