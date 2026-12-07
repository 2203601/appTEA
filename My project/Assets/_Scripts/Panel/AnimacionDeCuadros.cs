using UnityEngine;
using UnityEngine.UI;

// Pasa los dibujos de una animación en una imagen de la interfaz (el dino que explica los reportes)
[RequireComponent(typeof(Image))]
public class AnimacionDeCuadros : MonoBehaviour
{
    [SerializeField] private Sprite[] cuadros;
    [SerializeField] private float segundosPorCuadro = 0.25f;

    Image imagen;

    void Awake() => imagen = GetComponent<Image>();

    void Update()
    {
        if (cuadros == null || cuadros.Length == 0) return;
        imagen.sprite = cuadros[(int)(Time.unscaledTime / segundosPorCuadro) % cuadros.Length];
    }
}
