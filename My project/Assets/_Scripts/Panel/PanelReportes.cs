using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Reportes de un niño: la lista de los guardados y el reporte de un período, juego por juego.
// El profesional vinculado genera, guarda y comparte; la familia solo ve los que le compartieron.
public class PanelReportes : MonoBehaviour
{
    [SerializeField] private Text mensaje;

    [Header("Lista")]
    [SerializeField] private GameObject panelLista;
    [SerializeField] private Button[] filas;
    [SerializeField] private Button botonNuevo;
    [SerializeField] private Button botonAnterior;
    [SerializeField] private Button botonSiguiente;
    [SerializeField] private Button botonAtras;
    [SerializeField] private Button botonCopia;        // solo profesionales: exportar sus reportes y observaciones

    [Header("Nuevo")]
    [SerializeField] private GameObject panelNuevo;
    [SerializeField] private SelectorFecha desde;
    [SerializeField] private SelectorFecha hasta;
    public SelectorFecha SelectorDesde => desde;     // la vista de evolución los copia
    public SelectorFecha SelectorHasta => hasta;
    [SerializeField] private Button botonGenerar;
    [SerializeField] private Button botonCancelar;
    [SerializeField] private Button botonComoFunciona;
    [SerializeField] private Button[] botonesJuegos;   // uno por juego, en el orden de Reportes.Elegibles

    [Header("Reporte")]
    [SerializeField] private GameObject panelVer;
    [SerializeField] private Text resumen;
    [SerializeField] private Text[] cifras;            // partidas, tiempo y aciertos, grandes arriba
    [SerializeField] private Button botonJuego;
    [SerializeField] private Button botonMetrica;
    [SerializeField] private Text datos;
    [SerializeField] private RectTransform grafico;
    [SerializeField] private Text maximo;
    [SerializeField] private Text primera;
    [SerializeField] private Text ultima;
    [SerializeField] private Text comparacion;
    [SerializeField] private InputField observaciones;
    [SerializeField] private Text nota;
    [SerializeField] private Button botonGuardar;
    [SerializeField] private Button botonCerrar;
    [SerializeField] private Button botonCompartir;
    [SerializeField] private Button botonComoSeMide;
    [SerializeField] private Button botonPdf;          // descargar el reporte que se está viendo
    [SerializeField] private Button botonObservacion;  // abre la pestaña de la observación

    [Header("Observación (pestaña aparte)")]
    [SerializeField] private GameObject panelObservacion;
    [SerializeField] private Button botonListoObservacion;
    [SerializeField] private Color colorBarras = new Color(0.37f, 0.61f, 0.55f);   // verde azulado, la gama del fondo

    [Header("Cómo se mide")]
    [SerializeField] private GameObject panelAyuda;
    [SerializeField] private Text ayuda;
    [SerializeField] private Button botonOtraAyuda;
    [SerializeField] private Button botonCerrarAyuda;

    Guid perfil;
    bool esProfesional;
    string profesionalId;              // quién está mirando, si es profesional
    DatosReporte actual;               // el reporte guardado que se está viendo
    int paginaAyuda;
    GameObject antesDeLaAyuda;         // la pantalla a la que vuelve "Atrás"
    Action volver;
    bool conectado;
    bool trabajando;
    int pagina;
    int pedido;                        // para descartar respuestas que llegan tarde
    DatosReporte[] reportes = new DatosReporte[0];

    // El reporte que se está viendo
    DateTime inicio, fin;
    Participacion[] partidas;
    List<Guid> juegos;
    int juego, metrica;
    bool nuevo;                        // todavía no se guardó
    readonly HashSet<Guid> elegidos = new HashSet<Guid>();   // los juegos que el profesional quiere en el reporte

    string nombrePaciente = "";

    public void Abrir(Guid perfilId, bool profesional, Action alVolver, string paciente = null)
    {
        if (paciente != null) nombrePaciente = paciente;
        perfil = perfilId;
        esProfesional = profesional;
        volver = alVolver;
        Conectar();
        MostrarLista(0);
    }

    void Conectar()
    {
        if (conectado) return;
        conectado = true;

        botonAtras.onClick.AddListener(() => { pedido++; mensaje.text = ""; volver(); });
        botonNuevo.onClick.AddListener(MostrarNuevo);
        if (botonCopia != null) botonCopia.onClick.AddListener(() => StartCoroutine(ExportarCopia()));
        botonAnterior.onClick.AddListener(() => MostrarLista(pagina - 1));
        botonSiguiente.onClick.AddListener(() => MostrarLista(pagina + 1));
        for (int i = 0; i < filas.Length; i++)
        {
            int fila = i;
            filas[i].onClick.AddListener(() => AbrirGuardado(fila));
        }
        botonCancelar.onClick.AddListener(() => MostrarLista(0));
        if (botonesJuegos != null)
            for (int i = 0; i < botonesJuegos.Length && i < Reportes.Elegibles.Count; i++)
            {
                Guid id = Reportes.Elegibles[i];
                botonesJuegos[i].onClick.AddListener(() =>
                {
                    if (!elegidos.Remove(id)) elegidos.Add(id);
                    PintarJuegos();
                });
            }
        botonGenerar.onClick.AddListener(Generar);
        botonJuego.onClick.AddListener(() => { juego = (juego + 1) % juegos.Count; metrica = 0; Dibujar(); });
        botonMetrica.onClick.AddListener(() =>
        {
            metrica = (metrica + 1) % Evolucion.Metricas(juegos[juego]).Count;
            Dibujar();
        });
        botonGuardar.onClick.AddListener(() => StartCoroutine(Guardar()));
        if (botonPdf != null) botonPdf.onClick.AddListener(DescargarPdf);
        if (ConPestana)
        {
            botonObservacion.onClick.AddListener(() => PestanaObservacion(true));
            botonListoObservacion.onClick.AddListener(() => PestanaObservacion(false));
        }
        botonCompartir.onClick.AddListener(() => StartCoroutine(Compartir()));
        botonComoSeMide.onClick.AddListener(() => MostrarAyuda(panelVer, ExplicacionMetricas.PaginaDe(juegos[juego])));
        botonComoFunciona.onClick.AddListener(() => MostrarAyuda(panelNuevo, 0));
        botonOtraAyuda.onClick.AddListener(() =>
            MostrarAyuda(antesDeLaAyuda, (paginaAyuda + 1) % ExplicacionMetricas.Paginas));
        botonCerrarAyuda.onClick.AddListener(() =>
        {
            panelAyuda.SetActive(false);
            antesDeLaAyuda.SetActive(true);
            if (antesDeLaAyuda == panelVer) Dibujar();
        });
        botonCerrar.onClick.AddListener(() =>
        {
            if (nuevo) MostrarNuevo();
            else MostrarLista(pagina);
        });
    }

    void Mostrar(GameObject panel)
    {
        pedido++;
        mensaje.text = "";
        panelLista.SetActive(panel == panelLista);
        panelNuevo.SetActive(panel == panelNuevo);
        panelVer.SetActive(panel == panelVer);
        panelAyuda.SetActive(false);
        if (ConPestana) panelObservacion.SetActive(false);
    }

    // La observación va en su propia pestaña, para no cargar la pantalla del reporte
    bool ConPestana => panelObservacion != null && botonObservacion != null && botonListoObservacion != null;

    void PestanaObservacion(bool abrir)
    {
        panelObservacion.SetActive(abrir);
        panelVer.SetActive(!abrir);
        mensaje.text = "";
        if (abrir && nuevo) observaciones.Select();
        else { BotonDeObservacion(); Dibujar(); }
    }

    string Observacion => nuevo ? observaciones.text : actual?.observations;

    string TextoNota(string observacion) => string.IsNullOrWhiteSpace(observacion) ? ""
        : ConPestana ? observacion.Trim() : "Observación: " + observacion.Trim();

    // Nuevo: "Agregar observación" o "Editar observación". Guardado: "Ver observación", solo si tiene.
    void BotonDeObservacion()
    {
        if (!ConPestana) return;
        bool escrita = !string.IsNullOrWhiteSpace(Observacion);
        botonObservacion.gameObject.SetActive(nuevo || escrita);
        Escribir(botonObservacion, nuevo ? (escrita ? "Editar observación" : "Agregar observación") : "Ver observación");
    }

    // Cómo se mide: lo general y cada juego, una página por vez
    void MostrarAyuda(GameObject origen, int pagina)
    {
        mensaje.text = "";
        antesDeLaAyuda = origen;
        paginaAyuda = pagina;
        origen.SetActive(false);
        panelAyuda.SetActive(true);
        ayuda.supportRichText = true;
        ayuda.text = TextoLindo.Explicacion(ExplicacionMetricas.Pagina(pagina));
        ayuda.GetComponentInParent<ScrollRect>().StopMovement();
        ((RectTransform)ayuda.transform).anchoredPosition = Vector2.zero;   // cada página arranca arriba
        Escribir(botonOtraAyuda, "Siguiente (" + (pagina + 1) + " de " + ExplicacionMetricas.Paginas + ")");
    }

    void MostrarLista(int nuevaPagina)
    {
        Mostrar(panelLista);
        pagina = Math.Max(nuevaPagina, 0);
        reportes = new DatosReporte[0];
        foreach (Button fila in filas) fila.gameObject.SetActive(false);
        botonNuevo.gameObject.SetActive(esProfesional);
        if (botonCopia != null) botonCopia.gameObject.SetActive(esProfesional);
        botonAnterior.gameObject.SetActive(false);
        botonSiguiente.gameObject.SetActive(false);
        mensaje.text = "Cargando...";
        StartCoroutine(CargarLista(pedido));
    }

    IEnumerator CargarLista(int enviado)
    {
        int codigo = 0;
        string texto = "";
        if (esProfesional && profesionalId == null) yield return BuscarProfesional();
        // Se pide uno de más para saber si hay otra página
        string ruta = ContratoReportes.RutaListar(perfil.ToString(), pagina * filas.Length, filas.Length + 1);
        yield return PedidoSupabase.Enviar(ruta, null, (c, t) => { codigo = c; texto = t; });
        if (enviado != pedido) yield break;

        if (!PedidoSupabase.Exito(codigo))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigo);
            yield break;
        }
        reportes = PedidoSupabase.LeerLista<ListaDeReportes>(texto).items;
        for (int i = 0; i < filas.Length && i < reportes.Length; i++)
        {
            filas[i].GetComponentInChildren<Text>().text = Reportes.TextoFila(reportes[i], esProfesional);
            filas[i].gameObject.SetActive(true);
        }
        botonAnterior.gameObject.SetActive(pagina > 0);
        botonSiguiente.gameObject.SetActive(reportes.Length > filas.Length);
        mensaje.text = reportes.Length > 0 ? ""
            : esProfesional ? "Todavía no hay reportes guardados." : "Todavía no hay reportes compartidos.";
    }

    // Copia para el profesional: sus reportes y observaciones de este paciente. La puede exportar cuando quiera,
    // porque si la familia elimina el perfil, se borra todo en el momento.
    IEnumerator ExportarCopia()
    {
        if (trabajando) yield break;
        trabajando = true;
        botonCopia.interactable = false;
        mensaje.text = "Armando la copia...";
        int enviado = pedido;
        if (profesionalId == null) yield return BuscarProfesional();

        int codigo = 0;
        string texto = "";
        if (profesionalId != null)
            yield return PedidoSupabase.Enviar(Egreso.RutaReportesDelProfesional(perfil.ToString(), profesionalId), null,
                (c, t) => { codigo = c; texto = t; });
        trabajando = false;
        botonCopia.interactable = true;
        if (enviado != pedido) yield break;
        if (profesionalId == null || !PedidoSupabase.Exito(codigo))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigo);
            yield break;
        }
        DatosReporte[] suyos = PedidoSupabase.LeerLista<ListaDeReportes>(texto).items ?? new DatosReporte[0];
        byte[] copia = Egreso.PdfCopia(nombrePaciente, suyos, DateTime.Today);
        mensaje.text = Exportar.Entregar(Egreso.NombreArchivo("copia", nombrePaciente, DateTime.Today), copia);
    }

    IEnumerator BuscarProfesional()
    {
        int codigo = 0;
        string texto = "";
        var auth = ServicioAutenticacion.Instancia;
        yield return PedidoSupabase.Enviar(ContratoProfesionales.RutaPropio(auth.Sesion.UsuarioId), null,
            (c, t) => { codigo = c; texto = t; });
        if (PedidoSupabase.Exito(codigo))
            profesionalId = PedidoSupabase.LeerLista<ListaDeProfesionales>(texto).items.FirstOrDefault()?.id;
    }

    // Por defecto, los últimos 30 días
    void MostrarNuevo()
    {
        bool volviendo = panelVer.activeSelf;
        Mostrar(panelNuevo);
        if (volviendo) return;          // se mantienen las fechas y los juegos que estaban elegidos
        elegidos.Clear();
        foreach (Guid id in Reportes.Elegibles) elegidos.Add(id);   // por defecto, todos
        PintarJuegos();
        DateTime hoy = DateTime.Today;
        int[] años = { hoy.Year, hoy.Year - 1, hoy.Year - 2 };
        desde.UsarAños(años);
        hasta.UsarAños(años);
        DateTime hace = hoy.AddDays(-30);
        desde.Poner(ContratoPerfiles.TextoFecha(hace.Day, hace.Month, hace.Year));
        hasta.Poner(ContratoPerfiles.TextoFecha(hoy.Day, hoy.Month, hoy.Year));
    }

    // Elegido: pastilla llena; sin elegir: apagada
    void PintarJuegos()
    {
        if (botonesJuegos == null) return;
        for (int i = 0; i < botonesJuegos.Length && i < Reportes.Elegibles.Count; i++)
        {
            Guid id = Reportes.Elegibles[i];
            bool si = elegidos.Contains(id);
            var fondo = botonesJuegos[i].GetComponent<Image>();
            if (fondo != null) fondo.color = si ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            Transform tilde = botonesJuegos[i].transform.Find("Casilla/Tilde");
            if (tilde != null) tilde.gameObject.SetActive(si);
            Text texto = botonesJuegos[i].GetComponentInChildren<Text>();
            if (texto != null)
            {
                texto.text = FormatoPanel.NombreJuego(id.ToString());
                texto.color = si ? new Color(0.1f, 0.18f, 0.15f) : new Color(0.1f, 0.18f, 0.15f, 0.55f);
            }
        }
    }

    void Generar()
    {
        string problema = Reportes.ValidarJuegos(elegidos) ?? Reportes.Validar(desde.Texto, hasta.Texto, DateTime.Today);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }
        Pedir(ContratoPerfiles.LeerFecha(desde.Texto).Value, ContratoPerfiles.LeerFecha(hasta.Texto).Value, null, elegidos);
    }

    void AbrirGuardado(int fila)
    {
        if (fila >= reportes.Length) return;
        DateTime? d = ContratoPerfiles.LeerFechaDeLaBase(reportes[fila].date_from);
        DateTime? h = ContratoPerfiles.LeerFechaDeLaBase(reportes[fila].date_to);
        if (d != null && h != null) StartCoroutine(AbrirConSusJuegos(d.Value, h.Value, reportes[fila]));
    }

    // Un reporte guardado muestra solo los juegos que se eligieron al generarlo (los viejos, todos)
    IEnumerator AbrirConSusJuegos(DateTime d, DateTime h, DatosReporte guardado)
    {
        mensaje.text = "Cargando...";
        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoReportes.RutaJuegosDe(guardado.id), null, (c, t) => { codigo = c; texto = t; });
        var suyos = PedidoSupabase.Exito(codigo)
            ? ContratoReportes.LeerJuegos(PedidoSupabase.LeerLista<ListaDeJuegosDelReporte>(texto))
            : new List<Guid>();
        Pedir(d, h, guardado, suyos);
    }

    // Trae las partidas del período; con "guardado" en null es un reporte nuevo
    void Pedir(DateTime d, DateTime h, DatosReporte guardado, ICollection<Guid> soloEstos)
    {
        mensaje.text = "Cargando...";
        int enviado = ++pedido;
        string ruta = ContratoReportes.RutaPartidas(perfil.ToString(), d, h, TimeZoneInfo.Local);

        StartCoroutine(ServicioPanel.Listar(ruta, (recibidas, error) =>
        {
            if (enviado != pedido) return;
            if (error != null)
            {
                mensaje.text = error;
                return;
            }
            if (recibidas.Length == 0)
            {
                mensaje.text = "No hay partidas en ese período.";
                return;
            }
            recibidas = Reportes.Filtrar(recibidas, soloEstos);
            if (recibidas.Length == 0)
            {
                mensaje.text = "No hay partidas de esos juegos en ese período.";
                return;
            }
            if (recibidas.Length >= ContratoReportes.MaximoPartidas)
            {
                mensaje.text = "Son demasiadas partidas: elegí un período más corto.";
                return;
            }
            inicio = d;
            fin = h;
            partidas = recibidas;
            juegos = Reportes.Juegos(recibidas);
            juego = metrica = 0;
            nuevo = guardado == null;

            Mostrar(panelVer);
            ResumenReporte totales = Reportes.Resumir(partidas);
            bool conCifras = cifras != null && cifras.Length == 3;
            resumen.text = conCifras ? Reportes.TextoPeriodo(inicio, fin) : Reportes.TextoResumen(inicio, fin, totales);
            if (conCifras)
            {
                string[] valores = Reportes.Cifras(totales);
                for (int i = 0; i < 3; i++) { cifras[i].supportRichText = true; cifras[i].text = valores[i]; }
            }
            observaciones.text = "";
            observaciones.gameObject.SetActive(nuevo);
            botonGuardar.gameObject.SetActive(nuevo);
            botonComoSeMide.gameObject.SetActive(esProfesional);
            actual = guardado;
            BotonDeCompartir();
            nota.text = nuevo ? "" : TextoNota(guardado.observations);
            BotonDeObservacion();
            Dibujar();
        }));
    }

    void Dibujar()
    {
        if (juegos == null || juegos.Count == 0) return;
        Guid id = juegos[juego];
        List<Participacion> delJuego = Reportes.DelJuego(partidas, id);
        Metrica elegida = Evolucion.Metricas(id)[metrica];

        Escribir(botonJuego, "Juego: " + FormatoPanel.NombreJuego(id.ToString()) +
                             " (" + (juego + 1) + " de " + juegos.Count + ")");
        Escribir(botonMetrica, "Ver: " + elegida.Nombre);
        datos.supportRichText = true;
        datos.text = TextoLindo.Detalle(Reportes.TextoJuego(delJuego, id));

        List<Punto> serie = Evolucion.Serie(delJuego.Where(p => p.game_sessions.completed), elegida.Clave);
        double tope = GraficoDeBarras.Dibujar(grafico, serie, colorBarras);
        maximo.text = serie.Count == 0 ? "" : FormatoPanel.Numero(tope);
        primera.text = serie.Count == 0 ? "" : GraficoDeBarras.FechaCorta(serie[0].Fecha);
        ultima.text = serie.Count > 1 ? GraficoDeBarras.FechaCorta(serie[serie.Count - 1].Fecha) : "";
        comparacion.supportRichText = true;
        comparacion.text = serie.Count == 0 ? "" : TextoLindo.Renglones(Evolucion.Comparar(serie, elegida.Unidad));
    }

    // El reporte que se está viendo, con los juegos elegidos, como PDF
    void DescargarPdf()
    {
        if (partidas == null || partidas.Length == 0) return;
        byte[] pdf = Egreso.PdfReporte(nombrePaciente, inicio, fin, partidas, Observacion, TimeZoneInfo.Local);
        mensaje.text = Exportar.Entregar(Egreso.NombreArchivo("reporte", nombrePaciente, fin), pdf);
    }

    IEnumerator Guardar()
    {
        if (trabajando || !nuevo) yield break;
        trabajando = true;
        botonGuardar.interactable = false;
        mensaje.text = "Guardando...";
        int enviado = pedido;

        int codigo = 0;
        string texto = "";
        void Recibir(int c, string t) { codigo = c; texto = t; }

        if (profesionalId == null) yield return BuscarProfesional();

        if (profesionalId != null)
        {
            yield return PedidoSupabase.Enviar(ContratoReportes.RutaCrear, ContratoReportes.CuerpoCrear(
                perfil.ToString(), profesionalId, inicio, fin, Reportes.Resumir(partidas), observaciones.text), Recibir);
        }
        bool bien = profesionalId != null && PedidoSupabase.Exito(codigo);

        DatosReporte creado = null;
        if (bien)
        {
            // Qué juegos entraron en el reporte. Si fallara, el reporte igual quedó guardado.
            creado = PedidoSupabase.LeerLista<ListaDeReportes>(texto).items.FirstOrDefault();
            if (creado != null)
                yield return PedidoSupabase.Enviar(ContratoReportes.RutaJuegos,
                    ContratoReportes.CuerpoJuegos(creado.id, juegos), (c, t) => { });
        }

        trabajando = false;
        botonGuardar.interactable = true;
        if (enviado != pedido) yield break;   // mientras tanto se salió del reporte

        if (!bien)
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigo);
            yield break;
        }
        nuevo = false;
        botonGuardar.gameObject.SetActive(false);
        observaciones.gameObject.SetActive(false);
        nota.text = TextoNota(observaciones.text);
        pagina = 0;
        actual = creado;
        if (actual != null && string.IsNullOrEmpty(actual.observations)) actual.observations = observaciones.text.Trim();
        BotonDeObservacion();
        BotonDeCompartir();
        mensaje.text = "Reporte guardado.";
    }

    // Solo quien generó un reporte guardado puede compartirlo
    void BotonDeCompartir()
    {
        bool puede = esProfesional && actual != null && actual.generated_by == profesionalId;
        botonCompartir.gameObject.SetActive(puede);
        if (puede) Escribir(botonCompartir, actual.shared ? "Dejar de compartir" : "Compartir con la familia");
    }

    IEnumerator Compartir()
    {
        if (trabajando || actual == null) yield break;
        trabajando = true;
        botonCompartir.interactable = false;
        mensaje.text = "Guardando...";
        int enviado = pedido;
        DatosReporte reporte = actual;
        bool compartido = !reporte.shared;

        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoReportes.RutaCompartir(reporte.id),
            ContratoReportes.CuerpoCompartir(compartido), (c, t) => { codigo = c; texto = t; }, "PATCH");

        trabajando = false;
        botonCompartir.interactable = true;
        // Si la base no dejó cambiarlo no da error: devuelve una lista vacía
        bool bien = PedidoSupabase.Exito(codigo) && PedidoSupabase.LeerLista<ListaDeReportes>(texto).items.Length == 1;
        if (bien) reporte.shared = compartido;
        if (enviado != pedido) yield break;

        mensaje.text = !bien ? ContratoPerfiles.MensajeDeError(codigo == 0 ? 0 : -1)
            : compartido ? "La familia ya puede ver este reporte." : "La familia ya no ve este reporte.";
        BotonDeCompartir();
    }

    // La primera línea es el título (en negrita) y cada punto queda separado del anterior
    static void Escribir(Button boton, string texto) => boton.GetComponentInChildren<Text>().text = texto;
}
