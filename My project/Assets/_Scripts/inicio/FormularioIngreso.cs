using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla IniciarSesion: manda el correo y la contraseña y, si son correctos, pasa al menú.
// Si ya hay una sesión guardada en la tablet, pasa directo.
public class FormularioIngreso : MonoBehaviour
{
    [SerializeField] private InputField email;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonIngresar;
    [SerializeField] private Text mensaje;
    [SerializeField] private string escenaSiguiente = "Menu";

    void Start()
    {
        mensaje.text = "";
        botonIngresar.onClick.AddListener(Ingresar);

        var servicio = ServicioAutenticacion.Instancia;
        if (servicio != null && servicio.HaySesion) SceneManager.LoadScene(escenaSiguiente);
    }

    void Ingresar()
    {
        botonIngresar.interactable = false;
        mensaje.text = "Ingresando...";

        ServicioAutenticacion.Instancia.IniciarSesion(email.text, contrasena.text, (bien, aviso) =>
        {
            if (this == null) return;   // se cambió de pantalla mientras esperaba

            if (bien)
            {
                SceneManager.LoadScene(escenaSiguiente);
                return;
            }
            mensaje.text = aviso;
            botonIngresar.interactable = true;
        });
    }
}
