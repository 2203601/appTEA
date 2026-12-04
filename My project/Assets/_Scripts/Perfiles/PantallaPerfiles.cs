using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Perfiles: elegir qué niño va a jugar, crear un perfil o cerrar sesión.
// "Editar" pide la contraseña del adulto y deja cambiar los datos de un perfil o eliminarlo.
public class PantallaPerfiles : MonoBehaviour
{
    [Header("Lista")]
    [SerializeField] private GameObject panelElegir;
    [SerializeField] private Transform lista;
    [SerializeField] private Button plantilla;          // oculto: se copia uno por perfil
    [SerializeField] private Button botonAgregar;
    [SerializeField] private Button botonEditar;
    [SerializeField] private Button botonVolver;
    [SerializeField] private Button botonProfesionales;  // vincular profesionales (pide la contraseña del adulto)

    [Header("Nuevo perfil o edición")]
    [SerializeField] private GameObject panelCrear;
    [SerializeField] private InputField nombre;
    [SerializeField] private InputField apellido;
    [FormerlySerializedAs("edad")]
    [SerializeField] private SelectorFecha nacimiento;  // día, mes y año en tres listas
    [SerializeField] private InputField dni;
    [SerializeField] private Button botonGuardar;
    [SerializeField] private Button botonEliminar;       // solo al editar; pide un segundo toque para confirmar
    [SerializeField] private Button botonCancelar;

    [Header("Contraseña para editar")]
    [SerializeField] private GameObject panelClave;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonEntrar;
    [SerializeField] private Button botonCancelarClave;

    [Header("Común")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private Button botonCerrarSesion;

    string usuarioId;
    Perfil[] perfiles = new Perfil[0];
    bool hayPerfiles;
    bool editando;          // la lista está en modo "elegí el perfil que querés editar"
    bool claveOk;           // la contraseña se pide una sola vez por visita a la escena
    Perfil enEdicion;       // null: el formulario crea un perfil nuevo
    bool porEliminar;
    string textoEliminar;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }
        usuarioId = auth.Sesion.UsuarioId;

        botonAgregar.onClick.AddListener(() => MostrarFormulario(null));
        botonVolver.onClick.AddListener(Volver);
        botonGuardar.onClick.AddListener(Guardar);
        botonCancelar.onClick.AddListener(Cancelar);
        botonCerrarSesion.onClick.AddListener(CerrarSesion);
        if (botonProfesionales != null)
            botonProfesionales.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaVinculacion));
        if (botonEditar != null) botonEditar.onClick.AddListener(Editar);
        if (botonEliminar != null)
        {
            botonEliminar.onClick.AddListener(Eliminar);
            textoEliminar = botonEliminar.GetComponentInChildren<Text>().text;
        }
        if (botonEntrar != null) botonEntrar.onClick.AddListener(Entrar);
        if (botonCancelarClave != null) botonCancelarClave.onClick.AddListener(() => MostrarLista());
        plantilla.gameObject.SetActive(false);

        Cargar(false, "");
    }

    // Vuelve a pedir los perfiles; al terminar muestra la lista común o la de edición
    void Cargar(bool paraEditar, string aviso)
    {
        perfiles = new Perfil[0];
        MostrarLista(paraEditar);
        botonAgregar.gameObject.SetActive(false);
        if (botonEditar != null) botonEditar.gameObject.SetActive(false);
        mensaje.text = "Cargando...";

        StartCoroutine(ServicioPerfiles.Listar((leidos, error) =>
        {
            if (error != null)
            {
                mensaje.text = error;
                return;
            }

            perfiles = leidos;
            hayPerfiles = perfiles.Length > 0;
            if (!hayPerfiles) MostrarFormulario(null);
            else MostrarLista(paraEditar);
            mensaje.text = aviso;
        }));
    }

    void AgregarBoton(Perfil perfil)
    {
        Button boton = Instantiate(plantilla, lista);
        bool elegido = PerfilElegido.Obtener(usuarioId).ToString() == perfil.id;
        // Al editar se ve el nombre completo
        boton.GetComponentInChildren<Text>().text = editando
            ? ContratoPerfiles.NombreCompleto(perfil.name, perfil.last_name)
            : (elegido ? "> " : "") + perfil.name;
        boton.onClick.AddListener(() =>
        {
            if (editando) MostrarFormulario(perfil);
            else Elegir(perfil);
        });
        boton.gameObject.SetActive(true);
    }

    void Elegir(Perfil perfil)
    {
        PerfilElegido.Guardar(usuarioId, perfil.id);
        SceneManager.LoadScene(Flujo.EscenaInicio);
    }

    void MostrarPanel(GameObject panel)
    {
        panelElegir.SetActive(panel == panelElegir);
        panelCrear.SetActive(panel == panelCrear);
        if (panelClave != null) panelClave.SetActive(panel == panelClave);
    }

    void MostrarLista(bool paraEditar = false)
    {
        editando = paraEditar;
        titulo.text = editando ? "¿Qué perfil querés editar?" : "¿Quién va a jugar?";
        mensaje.text = "";
        MostrarPanel(panelElegir);

        botonAgregar.gameObject.SetActive(!editando);
        if (botonEditar != null) botonEditar.gameObject.SetActive(!editando);
        if (botonProfesionales != null) botonProfesionales.gameObject.SetActive(!editando);
        botonCerrarSesion.gameObject.SetActive(!editando);
        // Solo se puede volver sin elegir si ya había un perfil elegido (al editar, Volver sale de la edición)
        botonVolver.gameObject.SetActive(editando || PerfilElegido.Obtener(usuarioId) != System.Guid.Empty);

        // Los botones se rehacen porque muestran distinto texto en cada modo
        foreach (Transform hijo in lista)
            if (hijo != plantilla.transform) Destroy(hijo.gameObject);
        foreach (Perfil perfil in perfiles) AgregarBoton(perfil);
    }

    void Volver()
    {
        if (editando) MostrarLista(false);
        else SceneManager.LoadScene(Flujo.EscenaInicio);
    }

    void Editar()
    {
        if (claveOk || panelClave == null)
        {
            MostrarLista(true);
            return;
        }
        titulo.text = "Editar perfiles";
        contrasena.text = "";
        MostrarPanel(panelClave);
        botonCerrarSesion.gameObject.SetActive(false);
        botonEntrar.interactable = true;
        mensaje.text = "Escribí tu contraseña para editar los perfiles.";
    }

    // Se comprueba la contraseña ingresando de nuevo con el correo de la sesión (igual que en Vinculacion)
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
            claveOk = true;
            MostrarLista(true);
        });
    }

    void MostrarFormulario(Perfil perfil)
    {
        enEdicion = perfil;
        titulo.text = perfil == null ? "Nuevo perfil" : "Editar perfil";
        mensaje.text = "";
        nombre.text = perfil != null ? perfil.name : "";
        if (apellido != null) apellido.text = perfil != null ? perfil.last_name ?? "" : "";
        nacimiento.UsarAños(ContratoPerfiles.AñosParaElegir(DateTime.Today, perfil == null));
        nacimiento.Poner(perfil != null ? ContratoPerfiles.FechaParaMostrar(perfil.birth_date) : "");
        dni.text = perfil != null ? perfil.dni ?? "" : "";
        MostrarPanel(panelCrear);
        botonCerrarSesion.gameObject.SetActive(perfil == null);   // mientras se edita no se cierra sesión
        botonCancelar.gameObject.SetActive(hayPerfiles);
        botonGuardar.interactable = true;
        if (botonEliminar != null)
        {
            botonEliminar.gameObject.SetActive(perfil != null);
            botonEliminar.interactable = true;
            NoEliminar();
        }
    }

    void Cancelar()
    {
        if (enEdicion != null) MostrarLista(true);
        else MostrarLista(false);
    }

    void Guardar()
    {
        string problema = ContratoPerfiles.Validar(nombre.text, apellido != null ? apellido.text : "", nacimiento.Texto, dni.text,
            DateTime.Today, enEdicion == null);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }

        NoEliminar();
        botonGuardar.interactable = false;
        mensaje.text = "Guardando...";
        DateTime fecha = ContratoPerfiles.LeerFecha(nacimiento.Texto).Value;

        if (enEdicion != null)
        {
            StartCoroutine(ServicioPerfiles.Editar(enEdicion.id, nombre.text, apellido.text, fecha, dni.text, (perfil, error) =>
            {
                if (error == null)
                {
                    Cargar(true, "Cambios guardados.");
                    return;
                }
                mensaje.text = error;
                botonGuardar.interactable = true;
            }));
            return;
        }

        StartCoroutine(ServicioPerfiles.Crear(nombre.text, apellido.text, fecha, dni.text, (perfil, error) =>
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

    // Primer toque: avisa qué se borra. Segundo toque: elimina.
    void Eliminar()
    {
        if (enEdicion == null) return;
        if (!porEliminar)
        {
            porEliminar = true;
            botonEliminar.GetComponentInChildren<Text>().text = "Confirmar";
            mensaje.text = "Se borran el perfil, sus partidas y el acceso de sus profesionales. Tocá Confirmar para eliminarlo.";
            return;
        }

        string id = enEdicion.id;
        botonEliminar.interactable = botonGuardar.interactable = false;
        mensaje.text = "Eliminando...";

        StartCoroutine(ServicioPerfiles.Eliminar(id, error =>
        {
            if (error != null)
            {
                mensaje.text = error;
                botonEliminar.interactable = botonGuardar.interactable = true;
                NoEliminar();
                return;
            }
            if (PerfilElegido.Obtener(usuarioId).ToString() == id) PerfilElegido.Olvidar(usuarioId);
            Cargar(true, "Perfil eliminado.");
        }));
    }

    void NoEliminar()
    {
        porEliminar = false;
        if (botonEliminar != null && textoEliminar != null)
            botonEliminar.GetComponentInChildren<Text>().text = textoEliminar;
    }

    void CerrarSesion()
    {
        ServicioAutenticacion.Instancia.CerrarSesion();
        SceneManager.LoadScene(Flujo.EscenaIngreso);
    }
}
