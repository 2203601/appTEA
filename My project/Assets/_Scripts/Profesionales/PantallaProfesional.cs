using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Profesional. Si la cuenta todavía no está verificada muestra el estado; si lo está, el panel
// con los pacientes vinculados y el campo para vincular a uno nuevo con el código que genera la familia.
public class PantallaProfesional : MonoBehaviour
{
    [Header("Comunes")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private Button botonCerrarSesion;

    [Header("Cuenta sin verificar")]
    [SerializeField] private GameObject panelEstado;
    [SerializeField] private Text estado;
    [SerializeField] private Text explicacion;
    [SerializeField] private Button botonActualizar;

    [Header("Cuenta verificada")]
    [SerializeField] private GameObject panelInicio;
    [SerializeField] private Text datos;
    [SerializeField] private Button botonPacientes;
    [SerializeField] private Button botonIrAVincular;

    [Header("Pacientes")]
    [SerializeField] private GameObject panelPacientes;
    [SerializeField] private Text pacientes;
    [SerializeField] private Button botonVolverPacientes;

    [Header("Vincular paciente")]
    [SerializeField] private GameObject panelVincular;
    [SerializeField] private InputField codigo;
    [SerializeField] private Button botonVincular;
    [SerializeField] private Button botonVolverVincular;

    Profesional profesional;
    string nombreProfesional = "";
    bool trabajando;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }
        botonActualizar.onClick.AddListener(() => StartCoroutine(Cargar()));
        botonVincular.onClick.AddListener(() => StartCoroutine(Vincular()));
        botonPacientes.onClick.AddListener(() => { mensaje.text = ""; Mostrar(panelPacientes, "Mis pacientes"); });
        botonIrAVincular.onClick.AddListener(() => { mensaje.text = ""; Mostrar(panelVincular, "Vincular paciente"); });
        botonVolverPacientes.onClick.AddListener(VolverAlInicio);
        botonVolverVincular.onClick.AddListener(VolverAlInicio);
        botonCerrarSesion.onClick.AddListener(() =>
        {
            ServicioAutenticacion.Instancia.CerrarSesion();
            SceneManager.LoadScene(Flujo.EscenaIngreso);
        });
        StartCoroutine(Cargar());
    }

    IEnumerator Cargar()
    {
        trabajando = true;
        mensaje.text = "Cargando...";
        botonActualizar.interactable = false;

        string error = null;
        yield return ServicioProfesional.Resolver((p, e) => { profesional = p; error = e; });
        botonActualizar.interactable = true;

        if (profesional == null)
        {
            trabajando = false;
            MostrarEstado(error ?? "Esta cuenta no es de profesional.", null);
            yield break;
        }
        if (profesional.verification_status != "verified")
        {
            trabajando = false;
            MostrarEstado(null, profesional);
            yield break;
        }

        yield return CargarInicio();
        trabajando = false;
    }

    // Una sola vista a la vez; cerrar sesión solo está en las dos principales
    void Mostrar(GameObject panel, string textoTitulo)
    {
        panelEstado.SetActive(panel == panelEstado);
        panelInicio.SetActive(panel == panelInicio);
        panelPacientes.SetActive(panel == panelPacientes);
        panelVincular.SetActive(panel == panelVincular);
        botonCerrarSesion.gameObject.SetActive(panel == panelEstado || panel == panelInicio);
        titulo.text = textoTitulo;
    }

    void VolverAlInicio()
    {
        mensaje.text = "";
        Mostrar(panelInicio, ContratoVinculacion.Saludo(nombreProfesional));
    }

    void MostrarEstado(string error, Profesional p)
    {
        Mostrar(panelEstado, "Mi cuenta profesional");
        mensaje.text = error ?? "";
        if (p == null) { estado.text = ""; explicacion.text = ""; return; }
        explicacion.text = ContratoProfesionales.Explicacion(p.verification_status);
        estado.text = ContratoProfesionales.Estado(p.verification_status) + "\nMatrícula " + p.license_number;
    }

    IEnumerator CargarInicio()
    {
        int codigoHttp = 0;
        string texto = "";
        void Guardar(int c, string t) { codigoHttp = c; texto = t; }

        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaNombre(ServicioAutenticacion.Instancia.Sesion.UsuarioId), null, Guardar);
        string nombre = "";
        if (PedidoSupabase.Exito(codigoHttp))
        {
            var nombres = PedidoSupabase.LeerLista<ListaDeNombres>(texto).items;
            if (nombres.Length > 0) nombre = nombres[0].name;
        }
        nombreProfesional = nombre;

        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaEspecialidades(profesional.id), null, Guardar);
        string especialidad = "";
        if (PedidoSupabase.Exito(codigoHttp))
        {
            var filas = PedidoSupabase.LeerLista<ListaDeEspecialidades>(texto).items;
            if (filas.Length > 0 && filas[0].specialties != null) especialidad = filas[0].specialties.name;
        }
        datos.text = ContratoVinculacion.Datos(especialidad, profesional.license_number);

        yield return CargarPacientes();
        Mostrar(panelInicio, ContratoVinculacion.Saludo(nombreProfesional));
        if (mensaje.text == "Cargando...") mensaje.text = "";
    }

    IEnumerator CargarPacientes()
    {
        int codigoHttp = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaPacientes(profesional.id), null, (c, t) => { codigoHttp = c; texto = t; });

        if (!PedidoSupabase.Exito(codigoHttp))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigoHttp);
            yield break;
        }
        Asignacion[] lista = ContratoVinculacion.Ordenar(PedidoSupabase.LeerLista<ListaDeAsignaciones>(texto).items);
        pacientes.text = lista.Length == 0
            ? "Todavía no tenés pacientes vinculados."
            : string.Join("\n", System.Array.ConvertAll(lista, a => ContratoVinculacion.TextoPaciente(a.profiles)));
    }

    IEnumerator Vincular()
    {
        if (trabajando || profesional == null) yield break;
        string problema = ContratoVinculacion.ValidarCodigo(codigo.text);
        if (problema != null) { mensaje.text = problema; yield break; }

        trabajando = true;
        botonVincular.interactable = false;
        mensaje.text = "Vinculando...";

        int codigoHttp = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaCanjear, ContratoVinculacion.CuerpoCanjear(codigo.text),
            (c, t) => { codigoHttp = c; texto = t; });
        botonVincular.interactable = true;

        if (!PedidoSupabase.Exito(codigoHttp))
        {
            trabajando = false;
            mensaje.text = ContratoPerfiles.MensajeDeError(codigoHttp);
            yield break;
        }
        RespuestaCodigo respuesta = JsonUtility.FromJson<RespuestaCodigo>(texto);
        mensaje.text = ContratoVinculacion.MensajeCanje(respuesta);
        if (respuesta != null && respuesta.ok)
        {
            codigo.text = "";
            string aviso = mensaje.text;
            yield return CargarPacientes();
            Mostrar(panelPacientes, "Mis pacientes");   // se ve al paciente recién vinculado
            mensaje.text = aviso;
        }
        trabajando = false;
    }
}
