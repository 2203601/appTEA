using UnityEngine;
using UnityEngine.UI;

// Pantalla IniciarSesion: "Recuperar contraseña". En la misma pantalla, en dos pasos:
// 1) el correo, y Supabase manda un código; 2) el código y la contraseña nueva dos veces.
// Al terminar vuelve al ingreso con el correo ya escrito.
public class RecuperarContrasena : MonoBehaviour
{
    [SerializeField] private Button botonOlvide;
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private InputField email;

    // Lo del ingreso que se esconde mientras se recupera
    [SerializeField] private GameObject contrasena;
    [SerializeField] private GameObject botonIngresar;
    [SerializeField] private GameObject crearCuenta;

    [SerializeField] private GameObject pasoEmail;
    [SerializeField] private Button botonEnviarCodigo;
    [SerializeField] private Button botonVolverEmail;

    [SerializeField] private GameObject pasoCodigo;
    [SerializeField] private InputField codigo;
    [SerializeField] private InputField nueva;
    [SerializeField] private InputField repetir;
    [SerializeField] private Button botonCambiar;
    [SerializeField] private Button botonVolverCodigo;

    string tituloIngreso;

    void Start()
    {
        tituloIngreso = titulo.text;
        botonOlvide.onClick.AddListener(MostrarEmail);
        botonEnviarCodigo.onClick.AddListener(EnviarCodigo);
        botonCambiar.onClick.AddListener(Cambiar);
        botonVolverEmail.onClick.AddListener(VolverAlIngreso);
        botonVolverCodigo.onClick.AddListener(MostrarEmail);
        Mostrar(false, false);
    }

    void Mostrar(bool recuperando, bool conCodigo)
    {
        contrasena.SetActive(!recuperando);
        botonIngresar.SetActive(!recuperando);
        crearCuenta.SetActive(!recuperando);
        botonOlvide.gameObject.SetActive(!recuperando);
        email.gameObject.SetActive(!conCodigo);
        pasoEmail.SetActive(recuperando && !conCodigo);
        pasoCodigo.SetActive(conCodigo);
        titulo.text = recuperando ? "Recuperar contraseña" : tituloIngreso;
    }

    void MostrarEmail()
    {
        Mostrar(true, false);
        botonEnviarCodigo.interactable = true;
        mensaje.text = "Escribí tu correo y te mandamos un código.";
    }

    void VolverAlIngreso()
    {
        Mostrar(false, false);
        mensaje.text = "";
    }

    void EnviarCodigo()
    {
        botonEnviarCodigo.interactable = false;
        mensaje.text = "Enviando...";
        ServicioAutenticacion.Instancia.PedirRecuperacion(email.text, (bien, aviso) =>
        {
            if (this == null) return;
            botonEnviarCodigo.interactable = true;
            mensaje.text = aviso;
            if (!bien) return;

            codigo.text = nueva.text = repetir.text = "";
            Mostrar(true, true);
        });
    }

    void Cambiar()
    {
        botonCambiar.interactable = false;
        mensaje.text = "Cambiando la contraseña...";
        ServicioAutenticacion.Instancia.CambiarContrasena(email.text, codigo.text, nueva.text, repetir.text, (bien, aviso) =>
        {
            if (this == null) return;
            botonCambiar.interactable = true;
            if (bien)
            {
                Mostrar(false, false);
                codigo.text = nueva.text = repetir.text = "";
            }
            mensaje.text = aviso;
        });
    }
}
