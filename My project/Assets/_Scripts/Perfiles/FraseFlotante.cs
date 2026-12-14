using UnityEngine;

// La frase de la portada sube y baja apenas, despacio: se nota que está viva sin distraer.
public class FraseFlotante : MonoBehaviour
{
    [SerializeField] private float altura = 5;      // píxeles hacia cada lado
    [SerializeField] private float segundos = 6;    // lo que dura una ida y vuelta

    RectTransform rect;
    Vector2 lugar;

    void Awake()
    {
        rect = (RectTransform)transform;
        lugar = rect.anchoredPosition;
    }

    void Update() =>
        rect.anchoredPosition = lugar + new Vector2(0, Mathf.Sin(Time.unscaledTime * Mathf.PI * 2 / segundos) * altura);
}
