using UnityEngine;
using UnityEngine.EventSystems;

// El lugar donde quien espera su turno deja el dedo. Con varios dedos a la vez, la otra persona puede buscar.
public class Huella : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public bool Apoyada { get; private set; }

    public void OnPointerDown(PointerEventData e) => Apoyada = true;
    public void OnPointerUp(PointerEventData e) => Apoyada = false;
    void OnDisable() => Apoyada = false;
    void OnApplicationPause(bool pausada) => Apoyada = false;
}
