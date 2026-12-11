using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Seguimiento. El profesional ve el historial, la evolución y los reportes de un paciente.
// La familia solo ve los reportes que le compartieron; llega desde el menú del adulto, que ya pidió
// la contraseña (el niño usa la misma tablet).
public class PantallaSeguimiento : MonoBehaviour
{
    const int PorPagina = 5;

    [Header("Común")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;

    [Header("Contraseña")]
    [SerializeField] private GameObject panelClave;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonEntrar;
    [SerializeField] private Button botonSalir;

    [Header("Historial")]
    [SerializeField] private GameObject panelHistorial;
    [SerializeField] private Transform lista;
    [SerializeField] private Button plantilla;          // oculto: se copia uno por partida
    [SerializeField] private Button botonAnterior;
    [SerializeField] private Button botonSiguiente;
    [SerializeField] private Button botonVolver;

    [Header("Evolución")]
    [SerializeField] private Button botonEvolucion;
    [SerializeField] private PanelEvolucion evolucion;

    [Header("Reportes")]
    [SerializeField] private Button botonReportes;
    [SerializeField] private PanelReportes reportes;

    [Header("Detalle")]
    [SerializeField] private GameObject panelDetalle;
    [SerializeField] private Text detalle;
    [SerializeField] private Button botonAtras;

    Guid perfil;
    int pagina;
    bool cargando;
    bool esProfesional;   // el profesional ve a un paciente vinculado: no se le pide contraseña y vuelve a sus pacientes

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        esProfesional = auth != null && auth.HaySesion && TipoDeCuenta.EsProfesional(auth.Sesion.UsuarioId);
        perfil = auth == null || !auth.HaySesion ? Guid.Empty
            : esProfesional ? PacienteElegido.Obtener(auth.Sesion.UsuarioId)
            : PerfilElegido.Obtener(auth.Sesion.UsuarioId);
        if (perfil == Guid.Empty)
        {
            SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
            return;
        }

        botonEntrar.onClick.AddListener(Entrar);
        botonSalir.onClick.AddListener(Salir);
        botonVolver.onClick.AddListener(Salir);
        botonAnterior.onClick.AddListener(() => Cargar(pagina - 1));
        botonSiguiente.onClick.AddListener(() => Cargar(pagina + 1));
        botonAtras.onClick.AddListener(() => Mostrar(panelHistorial));
        if (botonEvolucion != null && evolucion != null)
            botonEvolucion.onClick.AddListener(() =>
            {
                mensaje.text = "";
                Mostrar(evolucion.gameObject);
                evolucion.Abrir(perfil, () => Mostrar(panelHistorial));
            });
        else
            Debug.LogWarning("[Seguimiento] Falta la vista de evolución: usá el menú appTEA > Seguimiento > Armar panel.");
        if (botonReportes != null && reportes != null)
            botonReportes.onClick.AddListener(() =>
            {
                mensaje.text = "";
                Mostrar(reportes.gameObject);
                reportes.Abrir(perfil, esProfesional, () => Mostrar(panelHistorial), nombrePaciente);
            });
        else
            Debug.LogWarning("[Seguimiento] Faltan los reportes: usá el menú appTEA > Seguimiento > Agregar reportes.");
        plantilla.gameObject.SetActive(false);

        titulo.text = Encabezado();
        Transform aviso = panelClave.transform.Find("Aviso");
        if (aviso != null) aviso.GetComponent<Text>().text = "Para ver los reportes ingresá tu contraseña.";
        mensaje.text = "";
        contrasena.text = "";
        if (esProfesional)
        {
            Mostrar(panelHistorial);
            PonerNombre();
            Cargar(0);
            return;
        }
        if (Adulto.Verificado)
        {
            PonerNombre();
            AbrirReportesDeLaFamilia();
            return;
        }
        Mostrar(panelClave);
    }

    void Mostrar(GameObject panel)
    {
        panelClave.SetActive(panel == panelClave);
        panelHistorial.SetActive(panel == panelHistorial);
        panelDetalle.SetActive(panel == panelDetalle);
        if (evolucion != null) evolucion.gameObject.SetActive(panel == evolucion.gameObject);
        if (reportes != null) reportes.gameObject.SetActive(panel == reportes.gameObject);

        // Amancay acompaña solo a los profesionales; a la familia no se le muestra
        if (amancay == null) amancay = FindFirstObjectByType<DinoQueResponde>(FindObjectsInactive.Include);
        if (amancay == null) return;
        amancay.gameObject.SetActive(esProfesional);
        Transform globo = amancay.transform.parent != null ? amancay.transform.parent.Find("GloboDino") : null;
        if (!esProfesional) { if (globo != null) globo.gameObject.SetActive(false); return; }
        amancay.Decir(FrasesDeAmancay.Panel(panel != null ? panel.name : null), true);
    }

    DinoQueResponde amancay;
    // En reportes no aparece: esas pantallas tienen su propio dino que explica
    void Update()
    {
        if (amancay == null || !esProfesional || reportes == null) return;
        bool hayOtro = reportes.gameObject.activeInHierarchy;
        if (amancay.gameObject.activeSelf != hayOtro) return;   // ya está como corresponde
        amancay.gameObject.SetActive(!hayOtro);
        Transform globo = amancay.transform.parent != null ? amancay.transform.parent.Find("GloboDino") : null;
        if (globo != null) globo.gameObject.SetActive(!hayOtro);
    }

    void Salir()
    {
        if (esProfesional)
        {
            PacienteElegido.VolverAPacientes = true;
            SceneManager.LoadScene(Flujo.EscenaProfesional);
            return;
        }
        SceneManager.LoadScene(Flujo.EscenaAjustes);
    }

    // Se comprueba la contraseña ingresando de nuevo con el correo de la sesión
    void Entrar()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (!auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }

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
            PonerNombre();
            AbrirReportesDeLaFamilia();
        });
    }

    // La familia no ve el historial ni la evolución: entra directo a los reportes compartidos
    void AbrirReportesDeLaFamilia()
    {
        if (reportes == null)
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(-1);
            return;
        }
        Mostrar(reportes.gameObject);
        reportes.Abrir(perfil, false, Salir);
    }

    string Encabezado() => esProfesional ? "Seguimiento" : "Reportes";

    string nombrePaciente;   // para la copia que exporta el profesional

    void PonerNombre()
    {
        StartCoroutine(PedidoSupabase.Enviar(ContratoPerfiles.RutaPerfil(perfil.ToString()), null, (codigo, texto) =>
        {
            if (this == null || !PedidoSupabase.Exito(codigo)) return;
            Perfil[] perfiles = PedidoSupabase.LeerLista<ListaDePerfiles>(texto).items;
            if (perfiles.Length > 0)
            {
                nombrePaciente = ContratoPerfiles.NombreCompleto(perfiles[0].name, perfiles[0].last_name);
                titulo.text = Encabezado() + " de " + nombrePaciente;
            }
        }));
    }

    void Cargar(int nueva)
    {
        if (cargando || nueva < 0) return;
        cargando = true;
        mensaje.text = "Cargando...";
        botonAnterior.interactable = botonSiguiente.interactable = false;

        // Se pide una de más para saber si hay otra página
        string ruta = ContratoPanel.RutaHistorial(perfil.ToString(), nueva * PorPagina, PorPagina + 1);
        StartCoroutine(ServicioPanel.Listar(ruta, (partidas, error) =>
        {
            cargando = false;
            botonAnterior.interactable = botonSiguiente.interactable = true;

            if (error != null)
            {
                mensaje.text = error;
                return;
            }

            pagina = nueva;
            foreach (Transform hijo in lista)
                if (hijo != plantilla.transform) Destroy(hijo.gameObject);

            mensaje.text = partidas.Length == 0 ? "Todavía no hay partidas guardadas." : "";
            for (int i = 0; i < partidas.Length && i < PorPagina; i++) AgregarFila(partidas[i]);

            botonAnterior.gameObject.SetActive(pagina > 0);
            botonSiguiente.gameObject.SetActive(partidas.Length > PorPagina);
        }));
    }

    void AgregarFila(Participacion partida)
    {
        Button fila = Instantiate(plantilla, lista);
        fila.GetComponentInChildren<Text>().text = FormatoPanel.Resumen(partida, TimeZoneInfo.Local);
        fila.onClick.AddListener(() =>
        {
            mensaje.text = "";
            detalle.supportRichText = true;
            detalle.text = TextoLindo.Detalle(FormatoPanel.Detalle(partida, TimeZoneInfo.Local));
            Mostrar(panelDetalle);
        });
        fila.gameObject.SetActive(true);
    }
}
