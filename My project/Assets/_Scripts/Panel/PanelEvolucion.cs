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
        IdsDeJuegos.Memoria, IdsDeJuegos.Encajar, IdsDeJuegos.Completar, IdsDeJuegos.Linea, IdsDeJuegos.Emociones
    };
    static readonly string[] Niveles = { null, "facil", "medio", "dificil" };
    static readonly int[] Dias = { 0, 7, 30 };     // 0 = todo el historial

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

    public void Abrir(Guid perfilId, Action alVolver)
    {
        perfil = perfilId;
        volver = alVolver;
        Conectar();
        Cargar();
    }

    void Conectar()
    {
        if (conectado) return;
        conectado = true;

        botonJuego.onClick.AddListener(() => { juego = (juego + 1) % Juegos.Length; metrica = 0; Cargar(); });
        botonNivel.onClick.AddListener(() => { nivel = (nivel + 1) % Niveles.Length; Cargar(); });
        botonPeriodo.onClick.AddListener(() => { periodo = (periodo + 1) % Dias.Length; Cargar(); });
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
        Escribir(botonPeriodo, "Período: " + (Dias[periodo] == 0 ? "Todo" : "últimos " + Dias[periodo] + " días"));
        Dibujar();
        aviso.text = "Cargando...";

        DateTime? inicio = Dias[periodo] == 0 ? (DateTime?)null : DateTime.UtcNow.AddDays(-Dias[periodo]);
        string ruta = ContratoPanel.RutaEvolucion(perfil.ToString(), Juegos[juego], Niveles[nivel], inicio, MaximoPartidas);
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

    static void Escribir(Button boton, string texto) => boton.GetComponentInChildren<Text>().text = texto;
}
