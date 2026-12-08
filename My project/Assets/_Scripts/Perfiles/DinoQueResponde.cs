using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// El dino de las pantallas de perfiles y ajustes: habla en un globo, sonríe y da un saltito cuando
// pasa algo o cuando lo tocan. El movimiento es corto y suave, para no sobreestimular.
public class DinoQueResponde : MonoBehaviour, IPointerClickHandler
{
    const float SegundosSonriendo = 1.6f;
    const float SegundosSalto = 0.5f;
    const float AlturaSalto = 18;
    const float SegundosPorCuadro = 0.25f;

    static readonly string[] AlTocar = { "¡Hola!", "¡Me hacés cosquillas!", "¡Qué bueno verte!", "¡Acá estoy!" };

    [SerializeField] private GameObject globo;
    [SerializeField] private Text texto;
    [SerializeField] private Sprite[] sonriendo;

    Image imagen;
    Animator animacion;      // la animación de siempre; se detiene mientras sonríe
    RectTransform rect;
    Vector2 lugar;
    float desde = -10;
    bool festejando;
    int toques;

    void Awake()
    {
        imagen = GetComponent<Image>();
        animacion = GetComponent<Animator>();
        rect = (RectTransform)transform;
        lugar = rect.anchoredPosition;
        if (imagen != null) imagen.raycastTarget = true;
    }

    public void Decir(string frase, bool festejar = false)
    {
        if (globo != null) globo.SetActive(!string.IsNullOrEmpty(frase));
        if (texto != null) texto.text = frase;
        if (!festejar) return;
        desde = Time.unscaledTime;
        festejando = true;
        if (animacion != null) animacion.enabled = false;
    }

    public void OnPointerClick(PointerEventData evento) => Decir(AlTocar[toques++ % AlTocar.Length], true);

    void LateUpdate()
    {
        if (!festejando) return;
        float t = Time.unscaledTime - desde;

        float salto = t < SegundosSalto ? Mathf.Sin(t / SegundosSalto * Mathf.PI) * AlturaSalto : 0;
        rect.anchoredPosition = lugar + new Vector2(0, salto);

        if (imagen != null && sonriendo != null && sonriendo.Length > 0)
            imagen.sprite = sonriendo[(int)(t / SegundosPorCuadro) % sonriendo.Length];

        if (t < SegundosSonriendo) return;
        festejando = false;
        rect.anchoredPosition = lugar;
        if (animacion != null) animacion.enabled = true;
    }
}
