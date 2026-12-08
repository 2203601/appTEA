using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Ajustes: el menú del adulto, que se abre con el engranaje. Pide la contraseña y reúne
// perfiles, personalizar, reportes, profesionales y cerrar sesión.
public class PantallaAjustes : MonoBehaviour
{
    [Header("Contraseña")]
    [SerializeField] private GameObject panelClave;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonEntrar;

    [Header("Menú")]
    [SerializeField] private GameObject panelMenu;
    [SerializeField] private Button botonPerfiles;
    [SerializeField] private Button botonPersonalizar;
    [SerializeField] private Button botonReportes;
    [SerializeField] private Button botonProfesionales;
    [SerializeField] private Button botonCerrarSesion;

    [Header("Común")]
    [SerializeField] private Button botonVolver;
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private DinoQueResponde dino;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }

        botonEntrar.onClick.AddListener(Entrar);
        botonPerfiles.onClick.AddListener(() => AbrirPerfiles(Adulto.EntradaAPerfiles.Editar));
        botonPersonalizar.onClick.AddListener(() => AbrirPerfiles(Adulto.EntradaAPerfiles.Personalizar));
        botonReportes.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaSeguimiento));
        botonProfesionales.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaVinculacion));
        botonCerrarSesion.onClick.AddListener(CerrarSesion);
        botonVolver.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaTrasIngreso()));

        titulo.text = "Ajustes";
        contrasena.text = "";
        if (Adulto.Verificado) MostrarMenu();
        else
        {
            panelClave.SetActive(true);
            panelMenu.SetActive(false);
            mensaje.text = "Escribí tu contraseña para entrar.";
            Decir("Esta parte es para el adulto.");
        }
    }

    // Se comprueba la contraseña ingresando de nuevo con el correo de la sesión
    void Entrar()
    {
        var auth = ServicioAutenticacion.Instancia;
        botonEntrar.interactable = false;
        mensaje.text = "Comprobando...";

        auth.IniciarSesion(auth.Sesion.Email, contrasena.text, (bien, aviso) =>
        {
            if (this == null) return;
            botonEntrar.interactable = true;
            contrasena.text = "";
            if (!bien)
            {
                mensaje.text = aviso;
                return;
            }
            Adulto.Verificado = true;
            MostrarMenu();
        });
    }

    void MostrarMenu()
    {
        panelClave.SetActive(false);
        panelMenu.SetActive(true);
        mensaje.text = Adulto.Aviso;
        // Si se vuelve de guardar algo, lo festeja
        if (Adulto.Aviso.Length > 0) Decir("¡Listo! Quedó guardado.", true);
        else Decir("¿Qué querés hacer?", true);
        Adulto.Aviso = "";

        // Personalizar y Reportes son del perfil elegido: sin uno, no hay de quién
        bool hayPerfil = PerfilElegido.Obtener(ServicioAutenticacion.Instancia.Sesion.UsuarioId) != System.Guid.Empty;
        botonPersonalizar.interactable = botonReportes.interactable = hayPerfil;
    }

    void Decir(string frase, bool festejar = false)
    {
        if (dino != null) dino.Decir(frase, festejar);
    }

    void AbrirPerfiles(Adulto.EntradaAPerfiles entrada)
    {
        Adulto.Entrada = entrada;
        SceneManager.LoadScene(Flujo.EscenaPerfiles);
    }

    void CerrarSesion()
    {
        ServicioAutenticacion.Instancia.CerrarSesion();
        SceneManager.LoadScene(Flujo.EscenaIngreso);
    }
}
