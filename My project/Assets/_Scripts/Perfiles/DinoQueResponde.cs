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

    [SerializeField] private GameObject globo;
    [SerializeField] private Text texto;
    [SerializeField] private Sprite[] sonriendo;
    [SerializeField] private bool esAmancay;   // pantalla de profesionales: al tocarlo da consejos sobre la app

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
        PonerBorde();
    }

    // Un borde oscuro en el globo y su piquito, para que se distinga del fondo sea cual sea el color
    void PonerBorde()
    {
        if (globo == null) return;
        foreach (Image parte in globo.GetComponentsInChildren<Image>(true))
        {
            if (parte.GetComponent<Outline>() != null) continue;
            var borde = parte.gameObject.AddComponent<Outline>();
            borde.effectColor = new Color(0.16f, 0.16f, 0.28f, 1f);
            borde.effectDistance = new Vector2(2f, -2f);
        }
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

    public void OnPointerClick(PointerEventData evento)
    {
        if (DinoCaminante.Caminando) return;
        if (!esAmancay && TiempoDeJuego.DormidoAca)
        {
            ServicioDeSonido.Reproducir("dormido");
            Decir(LimiteDeTiempo.FraseDormido(toques++, System.DateTime.Now.Hour));
            return;
        }
        ServicioDeSonido.ReproducirConTono("dino", Random.Range(0.92f, 1.12f));   // dormido no hace ruidito
        Decir(esAmancay ? FrasesDeAmancay.Consejo(toques++) : FrasesDelDino.Tocar(VestidorDelDino.Nombre, toques++), true);
    }

    void LateUpdate()
    {
        if (DinoCaminante.Caminando)
        {
            festejando = false;   // la caminata manda
            return;
        }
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
