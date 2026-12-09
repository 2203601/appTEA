using UnityEngine;

// El dino de la pantalla de inicio y del menú de juegos saluda al abrirse.
public class SaludoDelDino : MonoBehaviour
{
    [SerializeField] private bool esMenu;
    [SerializeField] private DinoQueResponde dino;

    void Start()
    {
        if (dino == null) return;
        int numero = Random.Range(0, 1000);
        dino.Decir(esMenu ? FrasesDelDino.Menu(numero) : FrasesDelDino.Inicio(VestidorDelDino.Nombre, numero), true);
    }
}
