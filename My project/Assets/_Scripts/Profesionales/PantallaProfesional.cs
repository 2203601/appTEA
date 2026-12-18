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
    [SerializeField] private Text pacientes;              // aviso cuando no hay pacientes
    [SerializeField] private Button botonAnteriorPacientes;
    [SerializeField] private Button botonSiguientePacientes;
    [SerializeField] private Button botonVolverPacientes;

    [Header("Vincular paciente")]
    [SerializeField] private GameObject panelVincular;
    [SerializeField] private InputField codigo;
    [SerializeField] private Button botonVincular;
    [SerializeField] private Button botonVolverVincular;

    Profesional profesional;
    VerificacionBiometrica verificacion;
    Button[] filasPacientes;      // Paciente0..4: al tocar uno se abre su seguimiento
    Asignacion[] asignaciones = new Asignacion[0];
    int paginaPacientes;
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
        filasPacientes = System.Array.FindAll(panelPacientes.GetComponentsInChildren<Button>(true), b => b.name.StartsWith("Paciente"));
        System.Array.Sort(filasPacientes, (a, b) => string.CompareOrdinal(a.name, b.name));
        for (int i = 0; i < filasPacientes.Length; i++)
        {
            int numero = i;
            filasPacientes[i].onClick.AddListener(() => AbrirPaciente(numero));
        }
        botonAnteriorPacientes.onClick.AddListener(() => CambiarPagina(-1));
        botonSiguientePacientes.onClick.AddListener(() => CambiarPagina(1));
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

        // Amancay cuenta qué es cada sección
        DecirAmancay(FrasesDeAmancay.Panel(panel != null ? panel.name : null));
    }

    DinoQueResponde amancay;

    void DecirAmancay(string frase)
    {
        if (amancay == null) amancay = FindFirstObjectByType<DinoQueResponde>();
        if (amancay != null && !string.IsNullOrEmpty(frase)) amancay.Decir(frase, true);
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
        if (p == null) { estado.text = ""; explicacion.text = ""; if (verificacion != null) verificacion.Mostrar(null); return; }
        explicacion.text = ContratoProfesionales.Explicacion(p.verification_status);
        if (verificacion == null) verificacion = VerificacionBiometrica.Armar(this, botonActualizar, explicacion, estado, mensaje);
        verificacion.Mostrar(p);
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
        if (PacienteElegido.VolverAPacientes)
        {
            PacienteElegido.VolverAPacientes = false;
            Mostrar(panelPacientes, "Mis pacientes");
        }
        else Mostrar(panelInicio, ContratoVinculacion.Saludo(nombreProfesional));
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
        asignaciones = ContratoVinculacion.Ordenar(PedidoSupabase.LeerLista<ListaDeAsignaciones>(texto).items);
        paginaPacientes = Mathf.Clamp(paginaPacientes, 0, ContratoVinculacion.PaginasDePacientes(asignaciones.Length) - 1);
        DibujarPacientes();
    }

    void DibujarPacientes()
    {
        int primera = paginaPacientes * filasPacientes.Length;
        for (int i = 0; i < filasPacientes.Length; i++)
        {
            bool hay = primera + i < asignaciones.Length;
            filasPacientes[i].gameObject.SetActive(hay);
            if (hay) filasPacientes[i].GetComponentInChildren<Text>().text = ContratoVinculacion.TextoPaciente(asignaciones[primera + i].profiles);
        }
        pacientes.text = asignaciones.Length == 0 ? "Todavía no tenés pacientes vinculados." : "";
        int paginas = ContratoVinculacion.PaginasDePacientes(asignaciones.Length);
        botonAnteriorPacientes.gameObject.SetActive(paginas > 1);
        botonSiguientePacientes.gameObject.SetActive(paginas > 1);
        botonAnteriorPacientes.interactable = paginaPacientes > 0;
        botonSiguientePacientes.interactable = paginaPacientes < paginas - 1;
    }

    void CambiarPagina(int paso)
    {
        paginaPacientes = Mathf.Clamp(paginaPacientes + paso, 0, ContratoVinculacion.PaginasDePacientes(asignaciones.Length) - 1);
        DibujarPacientes();
    }

    // Abre el panel de seguimiento (historial y evolución) del paciente tocado
    void AbrirPaciente(int fila)
    {
        int posicion = paginaPacientes * filasPacientes.Length + fila;
        if (posicion >= asignaciones.Length || asignaciones[posicion].profiles == null) return;
        PacienteElegido.Guardar(ServicioAutenticacion.Instancia.Sesion.UsuarioId, asignaciones[posicion].profiles.id);
        SceneManager.LoadScene(Flujo.EscenaSeguimiento);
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
            DecirAmancay(aviso);                         // Amancay festeja el paciente nuevo
        }
        trabajando = false;
    }
}
