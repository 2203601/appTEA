using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Vista de evolución: se elige juego, nivel, período y métrica (cada botón pasa a la siguiente opción)
// y se muestra un gráfico de barras con la comparación entre las primeras partidas y las últimas.
public class PanelEvolucion : MonoBehaviour
{
    const int MaximoPartidas = 60;

    static readonly Guid[] Juegos =
    {
        IdsDeJuegos.Memoria, IdsDeJuegos.Encajar, IdsDeJuegos.Completar, IdsDeJuegos.Linea, IdsDeJuegos.Emociones,
        IdsDeJuegos.Objetos
    };
    static readonly string[] Niveles = { null, "facil", "medio", "dificil" };
    static readonly int[] Dias = { 0, 7, 30, -1 };     // 0 = todo el historial, -1 = entre dos fechas elegidas

    [Header("Filtros")]
    [SerializeField] private Button botonJuego;
    [SerializeField] private Button botonNivel;
    [SerializeField] private Button botonPeriodo;
    [SerializeField] private Button botonMetrica;
    [SerializeField] private Button botonAtras;

    [Header("Gráfico")]
    [SerializeField] private RectTransform grafico;
    [SerializeField] private Text maximo;
    [SerializeField] private Text cero;
    [SerializeField] private Text desde;
    [SerializeField] private Text hasta;
    [SerializeField] private Text comparacion;
    [SerializeField] private Text aviso;
    [SerializeField] private Color colorBarras = new Color(0.37f, 0.61f, 0.55f);   // verde azulado, la gama del fondo

    Guid perfil;
    Action volver;
    int juego, nivel, periodo, metrica;
    int pedido;                          // para descartar respuestas de filtros anteriores
    Participacion[] partidas;
    bool conectado;

    DateTime fechaDesde, fechaHasta;     // el período elegido a mano
    GameObject ventanaFechas;
    SelectorFecha selectorDesde, selectorHasta;
    Text avisoFechas;
    readonly List<GameObject> tapados = new List<GameObject>();   // lo que se oculta mientras se eligen las fechas

    public void Abrir(Guid perfilId, Action alVolver)
    {
        perfil = perfilId;
        volver = alVolver;
        MostrarVentana(false);
        Conectar();
        Cargar();
    }

    void Conectar()
    {
        if (conectado) return;
        conectado = true;

        botonJuego.onClick.AddListener(() => { juego = (juego + 1) % Juegos.Length; metrica = 0; Cargar(); });
        botonNivel.onClick.AddListener(() => { nivel = (nivel + 1) % Niveles.Length; Cargar(); });
        botonPeriodo.onClick.AddListener(() =>
        {
            periodo = (periodo + 1) % Dias.Length;
            if (Dias[periodo] < 0) ElegirFechas();
            else Cargar();
        });
        botonMetrica.onClick.AddListener(() =>
        {
            metrica = (metrica + 1) % Evolucion.Metricas(Juegos[juego]).Count;
            Dibujar();
        });
        botonAtras.onClick.AddListener(() => volver());
    }

    void Cargar()
    {
        partidas = null;
        Escribir(botonJuego, "Juego: " + FormatoPanel.NombreJuego(Juegos[juego].ToString()));
        Escribir(botonNivel, "Nivel: " + (Niveles[nivel] == null ? "Todos" : FormatoPanel.Dificultad(Niveles[nivel])));
        Escribir(botonPeriodo, "Período: " + (Dias[periodo] == 0 ? "Todo" : Dias[periodo] > 0 ? "últimos " + Dias[periodo] + " días"
            : fechaDesde.ToString("dd/MM") + " a " + fechaHasta.ToString("dd/MM")));
        Dibujar();
        aviso.text = "Cargando...";

        DateTime? inicio = Dias[periodo] == 0 ? (DateTime?)null : DateTime.UtcNow.AddDays(-Dias[periodo]);
        DateTime? fin = null;
        if (Dias[periodo] < 0)
        {
            inicio = fechaDesde;                   // desde las 0 h del primer día
            fin = fechaHasta.AddDays(1);           // hasta el final del último
        }
        string ruta = ContratoPanel.RutaEvolucion(perfil.ToString(), Juegos[juego], Niveles[nivel], inicio, MaximoPartidas, fin);
        int actual = ++pedido;

        StartCoroutine(ServicioPanel.Listar(ruta, (recibidas, error) =>
        {
            if (actual != pedido) return;
            if (error != null)
            {
                aviso.text = error;
                return;
            }
            partidas = recibidas;
            Dibujar();
        }));
    }

    void Dibujar()
    {
        Metrica elegida = Evolucion.Metricas(Juegos[juego])[metrica];
        Escribir(botonMetrica, "Ver: " + elegida.Nombre);

        GraficoDeBarras.Dibujar(grafico, new List<Punto>(), colorBarras);   // borra las barras anteriores
        maximo.text = desde.text = hasta.text = comparacion.text = aviso.text = "";
        cero.enabled = false;
        if (partidas == null) return;

        List<Punto> serie = Evolucion.Serie(partidas, elegida.Clave);
        if (serie.Count == 0)
        {
            aviso.text = "No hay partidas completadas con estos filtros.";
            return;
        }

        double tope = GraficoDeBarras.Dibujar(grafico, serie, colorBarras);

        maximo.text = FormatoPanel.Numero(tope);
        cero.enabled = true;
        desde.text = GraficoDeBarras.FechaCorta(serie[0].Fecha);
        hasta.text = serie.Count > 1 ? GraficoDeBarras.FechaCorta(serie[serie.Count - 1].Fecha) : "";
        comparacion.text = Evolucion.Comparar(serie, elegida.Unidad) +
            (partidas.Length == MaximoPartidas ? "  (las " + MaximoPartidas + " más recientes)" : "");
    }

    // Ventana para elegir "desde" y "hasta". Usa los mismos selectores de fecha que los reportes.
    void ElegirFechas()
    {
        if (ventanaFechas == null && !ArmarVentana())
        {
            periodo = 0;
            Cargar();
            return;
        }
        DateTime hoy = DateTime.Today;
        DateTime desdeAntes = fechaDesde == default ? hoy.AddDays(-30) : fechaDesde;
        DateTime hastaAntes = fechaHasta == default ? hoy : fechaHasta;
        int[] años = { hoy.Year, hoy.Year - 1, hoy.Year - 2 };
        MostrarVentana(true);
        selectorDesde.UsarAños(años);
        selectorHasta.UsarAños(años);
        selectorDesde.Poner(ContratoPerfiles.TextoFecha(desdeAntes.Day, desdeAntes.Month, desdeAntes.Year));
        selectorHasta.Poner(ContratoPerfiles.TextoFecha(hastaAntes.Day, hastaAntes.Month, hastaAntes.Year));
        avisoFechas.text = "";
    }

    // Con la ventana abierta se ve solo ella, sobre la tarjeta del panel
    void MostrarVentana(bool abierta)
    {
        if (ventanaFechas == null) return;
        if (abierta)
        {
            tapados.Clear();
            foreach (Transform hijo in transform)
                if (hijo.gameObject != ventanaFechas && hijo.gameObject.activeSelf) tapados.Add(hijo.gameObject);
        }
        foreach (GameObject tapado in tapados) tapado.SetActive(!abierta);
        if (!abierta) tapados.Clear();
        ventanaFechas.SetActive(abierta);
    }

    bool ArmarVentana()
    {
        var reportes = FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        if (reportes == null || reportes.SelectorDesde == null) return false;

        var caja = new GameObject("VentanaDeFechas", typeof(RectTransform));
        caja.layer = gameObject.layer;
        var rect = (RectTransform)caja.transform;
        rect.SetParent(transform, false);
        rect.sizeDelta = new Vector2(620, 260);
        rect.anchoredPosition = new Vector2(0, -20);
        ventanaFechas = caja;
        caja.SetActive(false);

        Font fuente = botonPeriodo.GetComponentInChildren<Text>().font;
        Rotulo(rect, fuente, "Desde", new Vector2(-185, 70));
        Rotulo(rect, fuente, "Hasta", new Vector2(-185, 5));
        selectorDesde = Copiar(reportes.SelectorDesde, rect, new Vector2(30, 70));
        selectorHasta = Copiar(reportes.SelectorHasta, rect, new Vector2(30, 5));
        avisoFechas = Rotulo(rect, fuente, "", new Vector2(0, -48));
        avisoFechas.rectTransform.sizeDelta = new Vector2(590, 34);
        avisoFechas.fontSize = 15;

        BotonDeVentana(rect, "Ver", new Vector2(-100, -95), () =>
        {
            string problema = Reportes.Validar(selectorDesde.Texto, selectorHasta.Texto, DateTime.Today);
            if (problema != null) { avisoFechas.text = problema; return; }
            fechaDesde = ContratoPerfiles.LeerFecha(selectorDesde.Texto).Value;
            fechaHasta = ContratoPerfiles.LeerFecha(selectorHasta.Texto).Value;
            MostrarVentana(false);
            Cargar();
        });
        BotonDeVentana(rect, "Cancelar", new Vector2(100, -95), () =>
        {
            MostrarVentana(false);
            periodo = 0;
            Cargar();
        });
        return true;
    }

    static SelectorFecha Copiar(SelectorFecha original, RectTransform padre, Vector2 lugar)
    {
        SelectorFecha copia = Instantiate(original, padre, false);
        var rect = (RectTransform)copia.transform;
        Vector2 tamano = ((RectTransform)original.transform).rect.size;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = tamano;
        rect.anchoredPosition = lugar;
        if (tamano.x > 440) rect.localScale = Vector3.one * (440 / tamano.x);
        copia.gameObject.SetActive(true);
        return copia;
    }

    static Text Rotulo(RectTransform padre, Font fuente, string texto, Vector2 lugar)
    {
        var objeto = new GameObject("Rotulo", typeof(RectTransform), typeof(Text));
        objeto.layer = padre.gameObject.layer;
        var t = objeto.GetComponent<Text>();
        t.rectTransform.SetParent(padre, false);
        t.rectTransform.anchoredPosition = lugar;
        t.rectTransform.sizeDelta = new Vector2(110, 34);
        t.font = fuente;
        t.fontSize = 18;
        t.color = new Color(0.1f, 0.18f, 0.15f);
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.text = texto;
        return t;
    }

    void BotonDeVentana(RectTransform padre, string texto, Vector2 lugar, Action alTocar)
    {
        Button boton = Instantiate(botonPeriodo, padre, false);
        boton.onClick = new Button.ButtonClickedEvent();
        boton.onClick.AddListener(() => alTocar());
        var rect = (RectTransform)boton.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(170, 34);
        rect.anchoredPosition = lugar;
        Escribir(boton, texto);
    }

    static void Escribir(Button boton, string texto) => boton.GetComponentInChildren<Text>().text = texto;
}
