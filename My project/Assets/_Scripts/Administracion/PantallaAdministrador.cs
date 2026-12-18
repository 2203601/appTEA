using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Administrador, en tres vistas: inicio (saludo y números), tabla de profesionales y detalle de uno.
// La verificación es manual: se copia la matrícula, se busca en REFEPS y se aprueba o se rechaza.
public class PantallaAdministrador : MonoBehaviour
{
    [Header("Comunes")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;

    [Header("Inicio")]
    [SerializeField] private GameObject panelInicio;
    [SerializeField] private Text estadisticas;
    [SerializeField] private Button botonAprobarProfesionales;
    [SerializeField] private Button botonVerificados;
    [SerializeField] private Button botonCerrarSesion;

    [Header("Tabla")]
    [SerializeField] private GameObject panelTabla;
    [SerializeField] private Text paginaTexto;
    [SerializeField] private Button botonAnterior;
    [SerializeField] private Button botonSiguiente;
    [SerializeField] private Button botonVolverInicio;

    [Header("Detalle")]
    [SerializeField] private GameObject panelDetalle;
    [SerializeField] private Text estadoDetalle;
    [SerializeField] private InputField motivo;
    [SerializeField] private Button botonAbrirRefeps;
    [SerializeField] private Button botonAprobar;
    [SerializeField] private Button botonRechazar;
    [SerializeField] private Button botonEnRevision;   // resultado dudoso: queda pendiente, con una nota
    [SerializeField] private Button botonVolverTabla;

    enum Accion { Ninguna, Aprobar, Rechazar, EnRevision }

    Text[] datosDetalle;            // un renglón por dato (Dato0..Dato4), cada uno con su botón Copiar0..Copiar4
    Button[] filas;                 // las filas de la tabla: cada una tiene los textos Nombre, Matricula, Especialidad y Estado
    Solicitud[] todas = new Solicitud[0];
    Solicitud[] solicitudes = new Solicitud[0];   // las que muestra la tabla según el filtro
    string filtro = ContratoAdministracion.Pendientes;
    int pagina;
    Solicitud actual;
    Accion porConfirmar = Accion.Ninguna;   // aprobar y rechazar piden un segundo toque para confirmar
    bool trabajando;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }

        filas = System.Array.FindAll(panelTabla.GetComponentsInChildren<Button>(true), b => b.name.StartsWith("Fila"));
        for (int i = 0; i < filas.Length; i++)
        {
            int numero = i;
            filas[i].onClick.AddListener(() => Elegir(numero));
        }

        datosDetalle = new Text[ContratoAdministracion.Etiquetas.Length];
        for (int i = 0; i < datosDetalle.Length; i++)
        {
            int numero = i;
            datosDetalle[i] = panelDetalle.transform.Find("Dato" + i).GetComponent<Text>();
            panelDetalle.transform.Find("Copiar" + i).GetComponent<Button>().onClick.AddListener(() => CopiarDato(numero));
        }

        botonAprobarProfesionales.onClick.AddListener(() => StartCoroutine(IrALaTabla(ContratoAdministracion.Pendientes)));
        botonVerificados.onClick.AddListener(() => StartCoroutine(IrALaTabla(ContratoAdministracion.Verificadas)));
        botonCerrarSesion.onClick.AddListener(() =>
        {
            ServicioAutenticacion.Instancia.CerrarSesion();
            SceneManager.LoadScene(Flujo.EscenaIngreso);
        });
        botonAnterior.onClick.AddListener(() => CambiarPagina(-1));
        botonSiguiente.onClick.AddListener(() => CambiarPagina(1));
        botonVolverInicio.onClick.AddListener(() => StartCoroutine(IrAlInicio()));

        botonAbrirRefeps.onClick.AddListener(() => Application.OpenURL(ContratoAdministracion.UrlRefeps));
        botonAprobar.onClick.AddListener(() => Pedir(Accion.Aprobar));
        botonRechazar.onClick.AddListener(() => Pedir(Accion.Rechazar));
        if (botonEnRevision != null) botonEnRevision.onClick.AddListener(() => Pedir(Accion.EnRevision));
        botonVolverTabla.onClick.AddListener(() => { Mostrar(panelTabla, ContratoAdministracion.TituloDeLista(filtro)); mensaje.text = ""; DibujarTabla(); });

        StartCoroutine(Iniciar());
    }

    void Mostrar(GameObject panel, string textoTitulo)
    {
        panelInicio.SetActive(panel == panelInicio);
        panelTabla.SetActive(panel == panelTabla);
        panelDetalle.SetActive(panel == panelDetalle);
        titulo.text = textoTitulo;
    }

    // Solo entra quien tiene el rol de administrador (la base lo vuelve a controlar en cada pedido)
    IEnumerator Iniciar()
    {
        Mostrar(panelInicio, "¡Hola!");
        mensaje.text = "Cargando...";
        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(
            ContratoAdministracion.RutaRol(ServicioAutenticacion.Instancia.Sesion.UsuarioId), null, (c, t) => { codigo = c; texto = t; });

        if (!PedidoSupabase.Exito(codigo))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigo);
            yield break;
        }
        if (!ContratoAdministracion.EsAdministrador(PedidoSupabase.LeerLista<ListaDeRoles>(texto)))
        {
            TipoDeCuenta.Guardar(ServicioAutenticacion.Instancia.Sesion.UsuarioId, TipoCuenta.Familia);
            SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
            yield break;
        }
        yield return IrAlInicio();
    }

    IEnumerator IrAlInicio()
    {
        Mostrar(panelInicio, "¡Hola!");
        estadisticas.text = "";
        mensaje.text = "Cargando...";
        trabajando = true;

        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoAdministracion.RutaEstadisticas, ContratoAdministracion.CuerpoEstadisticas,
            (c, t) => { codigo = c; texto = t; });
        trabajando = false;

        if (!PedidoSupabase.Exito(codigo))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigo);
            yield break;
        }
        estadisticas.text = ContratoAdministracion.TextoEstadisticas(JsonUtility.FromJson<Estadisticas>(texto));
        mensaje.text = "";
    }

    IEnumerator IrALaTabla(string estado)
    {
        if (trabajando) yield break;
        filtro = estado;
        pagina = 0;
        mensaje.text = "Cargando...";
        yield return CargarTabla();
        if (mensaje.text == "Cargando...") mensaje.text = "";
    }

    IEnumerator CargarTabla()
    {
        trabajando = true;
        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoAdministracion.RutaProfesionales, null, (c, t) => { codigo = c; texto = t; });
        trabajando = false;

        if (!PedidoSupabase.Exito(codigo))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigo);
            yield break;
        }
        todas = ContratoAdministracion.Ordenar(PedidoSupabase.LeerLista<ListaDeSolicitudes>(texto).items);
        solicitudes = ContratoAdministracion.Filtrar(todas, filtro);
        pagina = Mathf.Clamp(pagina, 0, ContratoAdministracion.Paginas(solicitudes.Length) - 1);
        Mostrar(panelTabla, ContratoAdministracion.TituloDeLista(filtro));
        DibujarTabla();
    }

    void DibujarTabla()
    {
        int primera = pagina * filas.Length;
        for (int i = 0; i < filas.Length; i++)
        {
            Solicitud s = primera + i < solicitudes.Length ? solicitudes[primera + i] : null;
            filas[i].gameObject.SetActive(s != null);
            if (s == null) continue;
            Columna(filas[i], "Nombre").text = s.users != null ? s.users.name : "-";
            Columna(filas[i], "Matricula").text = s.license_number;
            Columna(filas[i], "Especialidad").text = ContratoAdministracion.Especialidad(s);
            Text estado = Columna(filas[i], "Estado");
            estado.text = ContratoAdministracion.EstadoDe(s);
            estado.fontStyle = s.verification_status == "pending" ? FontStyle.Bold : FontStyle.Normal;
        }
        paginaTexto.text = ContratoAdministracion.TextoPagina(pagina, solicitudes.Length);
        botonAnterior.interactable = pagina > 0;
        botonSiguiente.interactable = pagina < ContratoAdministracion.Paginas(solicitudes.Length) - 1;
        if (solicitudes.Length == 0) mensaje.text = ContratoAdministracion.ListaVacia(filtro);
    }

    static Text Columna(Button fila, string nombre) => fila.transform.Find(nombre).GetComponent<Text>();

    void CambiarPagina(int paso)
    {
        pagina = Mathf.Clamp(pagina + paso, 0, ContratoAdministracion.Paginas(solicitudes.Length) - 1);
        DibujarTabla();
    }

    void Elegir(int fila)
    {
        int posicion = pagina * filas.Length + fila;
        if (posicion >= solicitudes.Length) return;

        actual = solicitudes[posicion];
        porConfirmar = Accion.Ninguna;
        motivo.text = "";
        mensaje.text = "";
        Mostrar(panelDetalle, actual.verification_status == ContratoAdministracion.Pendientes ? "Verificar profesional" : "Profesional");
        RefrescarDetalle();
    }

    void RefrescarDetalle()
    {
        string[] valores = actual != null ? ContratoAdministracion.Valores(actual) : new string[datosDetalle.Length];
        for (int i = 0; i < datosDetalle.Length; i++)
            datosDetalle[i].text = actual != null ? ContratoAdministracion.Etiquetas[i] + ": " + valores[i] : "";
        estadoDetalle.text = actual != null ? ContratoAdministracion.TextoEstado(actual) : "";

        // Aprobar y rechazar solo tienen sentido mientras la solicitud está pendiente
        bool pendiente = actual != null && actual.verification_status == ContratoAdministracion.Pendientes;
        botonAprobar.gameObject.SetActive(pendiente);
        botonRechazar.gameObject.SetActive(pendiente);
        motivo.gameObject.SetActive(pendiente);
        if (botonEnRevision != null)
        {
            botonEnRevision.gameObject.SetActive(pendiente);
            botonEnRevision.interactable = !trabajando && ContratoAdministracion.IdentidadConfirmada(actual);
            Texto(botonEnRevision).text = porConfirmar == Accion.EnRevision ? "¿Confirmar?" : "Dejar en revisión";
        }

        botonAprobar.interactable = !trabajando && ContratoAdministracion.PuedeAprobar(actual);
        botonRechazar.interactable = !trabajando && ContratoAdministracion.IdentidadConfirmada(actual);
        Texto(botonAprobar).text = porConfirmar == Accion.Aprobar ? "¿Confirmar?" : "Aprobar";
        Texto(botonRechazar).text = porConfirmar == Accion.Rechazar ? "¿Confirmar?" : "Rechazar";
    }

    void CopiarDato(int numero)
    {
        if (actual == null) return;
        Copiar(ContratoAdministracion.Etiquetas[numero], ContratoAdministracion.Valores(actual)[numero]);
    }

    void Copiar(string nombre, string valor)
    {
        if (string.IsNullOrEmpty(valor)) return;
        GUIUtility.systemCopyBuffer = valor;
        mensaje.text = nombre + " copiada: " + valor;
    }

    void Pedir(Accion accion)
    {
        if (actual == null || trabajando) return;

        if (accion == Accion.Rechazar || accion == Accion.EnRevision)
        {
            string problema = ContratoAdministracion.ValidarMotivo(motivo.text, accion == Accion.EnRevision);
            if (problema != null) { mensaje.text = problema; return; }
        }
        if (porConfirmar != accion)
        {
            porConfirmar = accion;
            mensaje.text = accion == Accion.Aprobar
                ? "¿Revisaste la matrícula en REFEPS? Tocá Aprobar de nuevo para confirmar."
                : accion == Accion.EnRevision
                    ? "La cuenta sigue pendiente, con tu nota. Tocá de nuevo para confirmar."
                    : "Tocá Rechazar de nuevo para confirmar.";
            RefrescarDetalle();
            return;
        }
        StartCoroutine(Revisar(accion));
    }

    IEnumerator Revisar(Accion accion)
    {
        trabajando = true;
        RefrescarDetalle();
        string cuerpo = accion == Accion.Aprobar ? ContratoAdministracion.CuerpoAprobar(actual.id)
            : accion == Accion.EnRevision ? ContratoAdministracion.CuerpoEnRevision(actual.id, motivo.text)
            : ContratoAdministracion.CuerpoRechazar(actual.id, motivo.text);

        int codigo = 0;
        yield return PedidoSupabase.Enviar(ContratoAdministracion.RutaRevisar, cuerpo, (c, t) => codigo = c);
        trabajando = false;

        if (!PedidoSupabase.Exito(codigo))
        {
            porConfirmar = Accion.Ninguna;
            mensaje.text = codigo == 403 || codigo == 401 ? "Esta cuenta no puede revisar solicitudes." : ContratoPerfiles.MensajeDeError(codigo);
            RefrescarDetalle();
            yield break;
        }

        string resultado = accion == Accion.Aprobar ? "Profesional aprobado."
            : accion == Accion.EnRevision ? "Solicitud en revisión." : "Solicitud rechazada.";
        yield return CargarTabla();
        mensaje.text = resultado;
    }

    static Text Texto(Button boton) => boton.GetComponentInChildren<Text>();
}
