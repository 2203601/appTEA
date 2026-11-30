using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Panel Familia de la pantalla CrearCuenta: crea la cuenta del adulto.
public class FormularioRegistroFamilia : MonoBehaviour
{
    [SerializeField] private InputField email;
    [SerializeField] private InputField contrasena;
    [SerializeField] private InputField repetirContrasena;
    [SerializeField] private Button botonCrear;
    [SerializeField] private Text mensaje;
    [SerializeField] private string escenaSiguiente = "Menu";

    void Awake()
    {
        mensaje.text = "";
        botonCrear.onClick.AddListener(Crear);
    }

    void Crear()
    {
        string problema = ContratoAuth.ValidarRegistro(email.text, contrasena.text, repetirContrasena.text);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }

        botonCrear.interactable = false;
        mensaje.text = "Creando la cuenta...";

        ServicioAutenticacion.Instancia.Registrar(email.text, contrasena.text, "", (bien, aviso) =>
        {
            if (this == null) return;

            // Si el proyecto no pide confirmar el correo, la sesión ya queda iniciada
            if (bien && ServicioAutenticacion.Instancia.HaySesion)
            {
                SceneManager.LoadScene(escenaSiguiente);
                return;
            }
            mensaje.text = aviso;
            botonCrear.interactable = !bien;   // creada: no se vuelve a enviar
        });
    }
}
