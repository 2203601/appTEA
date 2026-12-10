using UnityEngine;

// El dino de la pantalla de inicio, del menú de juegos y de iniciar sesión saluda al abrirse.
public class SaludoDelDino : MonoBehaviour
{
    [SerializeField] private bool esMenu;
    [SerializeField] private bool esSesion;   // pantalla de iniciar sesión: todavía no hay perfil elegido
    [SerializeField] private DinoQueResponde dino;

    void Start()
    {
        if (dino == null) return;
        int numero = Random.Range(0, 1000);
        string frase = esSesion ? FrasesDelDino.Sesion(numero)
                     : esMenu ? FrasesDelDino.Menu(numero)
                     : FrasesDelDino.Inicio(VestidorDelDino.Nombre, numero);
        dino.Decir(frase, true);
    }
}
