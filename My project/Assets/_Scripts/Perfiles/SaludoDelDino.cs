using UnityEngine;

// El dino de la pantalla de inicio, del menú de juegos y de iniciar sesión saluda al abrirse.
public class SaludoDelDino : MonoBehaviour
{
    [SerializeField] private bool esMenu;
    [SerializeField] private bool esSesion;   // pantalla de iniciar sesión: todavía no hay perfil elegido
    [SerializeField] private DinoQueResponde dino;
    [SerializeField] private ParticleSystem confeti;   // solo en la pantalla de inicio, para el cumpleaños

    void Start()
    {
        if (dino == null) return;
        int numero = Random.Range(0, 1000);
        string frase = esSesion ? FrasesDelDino.Sesion(numero)
                     : esMenu ? FrasesDelDino.Menu(numero)
                     : FrasesDelDino.Inicio(VestidorDelDino.Nombre, numero);
        // El día del cumpleaños, la pantalla de inicio lo festeja (el confeti, una vez por día)
        if (!esSesion && !esMenu)
        {
            string cumple = CumpleDelPerfil.SaludoDeHoy(out bool conConfeti);
            if (cumple != null)
            {
                frase = cumple;
                if (conConfeti && confeti != null) confeti.Play();
            }
        }
        // Al volver de crear una cuenta, el dino da el aviso en lugar de saludar
        if (esSesion && !string.IsNullOrEmpty(FormularioIngreso.Aviso))
        {
            frase = FormularioIngreso.Aviso;
            FormularioIngreso.Aviso = null;
        }
        if (!esSesion && TiempoDeJuego.DormidoAca)
        {
            dino.Decir(LimiteDeTiempo.FraseDormido(numero, System.DateTime.Now.Hour));
            return;
        }
        dino.Decir(frase, true);
    }
}
