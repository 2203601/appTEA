using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Va en cada opción de las listas de SelectorFecha. Avisa que se tocó una opción, aunque sea la que ya
// estaba marcada: la lista de Unity no avisa en ese caso, y el selector necesita saber que ya se eligió.
public class OpcionDeFecha : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData evento)
    {
        Dropdown lista = GetComponentInParent<Dropdown>();
        SelectorFecha selector = GetComponentInParent<SelectorFecha>();
        if (lista != null && selector != null) selector.Elegido(lista);
    }
}
