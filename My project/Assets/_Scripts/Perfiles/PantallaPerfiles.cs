using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Perfiles: elegir qué niño va a jugar, crear un perfil o cerrar sesión.
public class PantallaPerfiles : MonoBehaviour
{
    [Header("Lista")]
    [SerializeField] private GameObject panelElegir;
    [SerializeField] private Transform lista;
    [SerializeField] private Button plantilla;          // oculto: se copia uno por perfil
    [SerializeField] private Button botonAgregar;
    [SerializeField] private Button botonVolver;
    [SerializeField] private Button botonProfesionales;  // vincular profesionales (pide la contraseña del adulto)

    [Header("Nuevo perfil")]
    [SerializeField] private GameObject panelCrear;
    [SerializeField] private InputField nombre;
    [SerializeField] private InputField apellido;
    [SerializeField] private InputField edad;
    [SerializeField] private InputField dni;
    [SerializeField] private Button botonGuardar;
    [SerializeField] private Button botonCancelar;

    [Header("Común")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private Button botonCerrarSesion;

    string usuarioId;
    bool hayPerfiles;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }
        usuarioId = auth.Sesion.UsuarioId;

        botonAgregar.onClick.AddListener(MostrarFormulario);
        botonVolver.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaInicio));
        botonGuardar.onClick.AddListener(Guardar);
        botonCancelar.onClick.AddListener(MostrarLista);
        botonCerrarSesion.onClick.AddListener(CerrarSesion);
        if (botonProfesionales != null)
            botonProfesionales.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaVinculacion));
        plantilla.gameObject.SetActive(false);

        Cargar();
    }

    void Cargar()
    {
        MostrarLista();
        botonAgregar.gameObject.SetActive(false);
        mensaje.text = "Cargando...";

        StartCoroutine(ServicioPerfiles.Listar((perfiles, error) =>
        {
            if (error != null)
            {
                mensaje.text = error;
                return;
            }

            mensaje.text = "";
            hayPerfiles = perfiles.Length > 0;
            botonAgregar.gameObject.SetActive(true);
            foreach (Perfil perfil in perfiles) AgregarBoton(perfil);

            if (!hayPerfiles) MostrarFormulario();
        }));
    }

    void AgregarBoton(Perfil perfil)
    {
        Button boton = Instantiate(plantilla, lista);
        bool elegido = PerfilElegido.Obtener(usuarioId).ToString() == perfil.id;
        boton.GetComponentInChildren<Text>().text = (elegido ? "> " : "") + perfil.name;
        boton.onClick.AddListener(() => Elegir(perfil));
        boton.gameObject.SetActive(true);
    }

    void Elegir(Perfil perfil)
    {
        PerfilElegido.Guardar(usuarioId, perfil.id);
        SceneManager.LoadScene(Flujo.EscenaInicio);
    }

    void MostrarLista()
    {
        titulo.text = "¿Quién va a jugar?";
        mensaje.text = "";
        panelCrear.SetActive(false);
        panelElegir.SetActive(true);
        // Solo se puede volver sin elegir si ya había un perfil elegido
        botonVolver.gameObject.SetActive(PerfilElegido.Obtener(usuarioId) != System.Guid.Empty);
    }

    void MostrarFormulario()
    {
        titulo.text = "Nuevo perfil";
        mensaje.text = "";
        nombre.text = edad.text = dni.text = "";
        if (apellido != null) apellido.text = "";
        panelElegir.SetActive(false);
        panelCrear.SetActive(true);
        botonCancelar.gameObject.SetActive(hayPerfiles);
        botonGuardar.interactable = true;
    }

    void Guardar()
    {
        string problema = ContratoPerfiles.Validar(nombre.text, apellido != null ? apellido.text : "", edad.text, dni.text);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }

        botonGuardar.interactable = false;
        mensaje.text = "Guardando...";

        StartCoroutine(ServicioPerfiles.Crear(nombre.text, apellido.text, int.Parse(edad.text.Trim()), dni.text, (perfil, error) =>
        {
            if (error == null)
            {
                Elegir(perfil);
                return;
            }
            mensaje.text = error;
            botonGuardar.interactable = true;
        }));
    }

    void CerrarSesion()
    {
        ServicioAutenticacion.Instancia.CerrarSesion();
        SceneManager.LoadScene(Flujo.EscenaIngreso);
    }
}
