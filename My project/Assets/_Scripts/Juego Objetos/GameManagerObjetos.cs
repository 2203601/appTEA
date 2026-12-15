using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Identificar objetos: dos jugadores se turnan para encontrar dibujos escondidos en un paisaje.
// Las reglas están en PartidaObjetos; acá se arma la pantalla (desde el código) y se guardan las métricas.
public class GameManagerObjetos : MonoBehaviour
{
    [SerializeField] private RectTransform canvas;
    [SerializeField] private Font fuente;
    public PanelFinJuego panelFin;
    public Animator personaje;

    static readonly Color[] ColorDeTurno = { new Color(0.65f, 0.72f, 0.89f), new Color(0.95f, 0.8f, 0.55f) };
    static readonly Color Claro = new Color(0.97f, 0.95f, 0.9f);
    static readonly Color Tinta = new Color(0.1f, 0.15f, 0.2f);
    static readonly Vector2 TamanoPaisaje = new Vector2(1200, 460);
    const float AlturaPaisaje = 45;
    const float AlturaBarra = -253;    // entra entera dentro del marco del fondo (no baja de -315)

    // Los paisajes (en Resources/ObjetosFondo, cada uno con su capa "_frente") comparten los escondites
    static readonly string[] Paisajes = { "picnic", "playa", "bosque" };

    // Dónde se puede esconder algo, sobre los dibujos de 300 x 115: x, y el borde de arriba
    // de lo que lo tapa en la capa de adelante
    static readonly Vector2[] Escondites =
    {
        new Vector2(28, 38), new Vector2(272, 38), new Vector2(92, 46), new Vector2(200, 47),
        new Vector2(48, 74), new Vector2(108, 73), new Vector2(166, 76), new Vector2(222, 70), new Vector2(276, 77),
        new Vector2(22, 103), new Vector2(70, 104), new Vector2(134, 101), new Vector2(200, 104), new Vector2(262, 102)
    };

    class Objeto
    {
        public Sprite Dibujo;
        public GameObject EnElPaisaje, Ficha;
        public Vector2 Posicion;
        public bool Encontrado;
    }

    readonly List<Objeto> objetos = new List<Objeto>();
    readonly System.Random azar = new System.Random();
    readonly string[] nombres = { "", "La otra persona" };

    PartidaObjetos partida;
    string lugarElegido;
    SeguimientoDePartida seguimiento;
    Guid perfilDelOtro;
    Objeto buscado;
    RectTransform raiz, eleccion, opciones;
    Image cartel, zona;
    Text textoCartel;
    readonly Huella[] huellas = new Huella[2];    // una para cada jugador, en su lado
    readonly Text[] textosHuella = new Text[2];
    Image dibujoBuscado;                    // en el cartel de arriba, al lado de lo que toca buscar
    Sprite redondeado;
    bool estabaEnPausa;

    // Paso de turno: la huella de quien sigue late dos veces, despacio, y dice "¡te toca!"
    const float SegundosDelAviso = 1.8f;
    float tiempoDelAviso;
    Image aura;                              // resplandor detrás de la huella que late

    void Start()
    {
        raiz = Rect("Objetos", canvas, Vector2.zero, Vector2.zero);
        raiz.anchorMin = Vector2.zero;
        raiz.anchorMax = Vector2.one;
        raiz.SetAsFirstSibling();   // la pausa y el cartel de fin quedan arriba
        ElegirConQuien();
    }

    // ---- Con quién juega ----

    void ElegirConQuien()
    {
        eleccion = Rect("Eleccion", raiz, new Vector2(120, 0), new Vector2(620, 500));
        eleccion.gameObject.AddComponent<Image>().color = Claro;
        Texto(eleccion, "¿Con quién jugás?", new Vector2(0, 195), new Vector2(580, 70), 46);
        opciones = Rect("Opciones", eleccion, new Vector2(0, -40), new Vector2(460, 370));
        var columna = opciones.gameObject.AddComponent<VerticalLayoutGroup>();
        columna.spacing = 10;
        columna.childAlignment = TextAnchor.MiddleCenter;
        columna.childControlWidth = columna.childControlHeight = false;
        columna.childForceExpandWidth = columna.childForceExpandHeight = false;
        Opcion("Otra persona", () => Empezar(Guid.Empty, "La otra persona"));

        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return;
        Guid elegido = PerfilElegido.Obtener(auth.Sesion.UsuarioId);
        StartCoroutine(ServicioPerfiles.Listar((perfiles, error) =>
        {
            // Sin conexión queda solo "Otra persona"
            if (error != null || perfiles == null || partida != null) return;
            foreach (Perfil perfil in perfiles)
            {
                if (!Guid.TryParse(perfil.id, out Guid id)) continue;
                if (id == elegido)
                {
                    nombres[0] = perfil.name;
                    continue;
                }
                string nombre = perfil.name;
                Opcion(nombre, () => Empezar(id, nombre));
            }
        }));
    }

    void Opcion(string texto, Action alTocar) =>
        Boton(opciones, texto, Vector2.zero, new Vector2(420, 62), 34, ColorDeTurno[0]).onClick.AddListener(() => alTocar());

    // ---- La partida ----

    void Empezar(Guid otro, string nombreDelOtro)
    {
        if (partida != null) return;
        perfilDelOtro = otro;
        nombres[1] = nombreDelOtro;
        if (nombres[0] == "") nombres[0] = "Vos";
        eleccion.gameObject.SetActive(false);

        partida = new PartidaObjetos(PartidaObjetos.ObjetosPara((int)GameSession.SelectedDifficulty));
        seguimiento = SeguimientoDePartida.Iniciar(gameObject, IdsDeJuegos.Objetos, GameSession.SelectedDifficulty);
        partida.Anotar(seguimiento.Registro, 0);

        // Al terminar (o salir antes), el otro perfil guarda sus propios resultados
        PartidaObjetos reglas = partida;
        Guid perfil = perfilDelOtro;
        seguimiento.AlTerminar += sesion =>
        {
            if (perfil != Guid.Empty && SubidorDeSesiones.Instancia != null)
                SubidorDeSesiones.Instancia.Registrar(reglas.SesionDelOtro(sesion), perfil);
        };

        lugarElegido = OtroPaisaje();
        ArmarPantalla();
        NuevoTurno();
    }

    void ArmarPantalla()
    {
        RectTransform fondo = Rect("Paisaje", raiz, new Vector2(0, AlturaPaisaje), TamanoPaisaje);
        var imagen = fondo.gameObject.AddComponent<RawImage>();
        imagen.texture = Dibujo(lugarElegido);
        var tocarFondo = fondo.gameObject.AddComponent<Button>();
        tocarFondo.transition = Selectable.Transition.None;
        tocarFondo.onClick.AddListener(() => Tocar(null));

        zona = Rect("Zona", fondo, Vector2.zero, new Vector2(280, 280)).gameObject.AddComponent<Image>();
        zona.sprite = CirculoSuave();
        zona.color = new Color(1f, 0.96f, 0.72f, 0f);
        zona.raycastTarget = false;
        zona.gameObject.SetActive(false);

        Esconder(fondo);

        // Delante de los objetos, lo que los tapa; los toques lo atraviesan
        var frente = Rect("Frente", fondo, Vector2.zero, TamanoPaisaje).gameObject.AddComponent<RawImage>();
        frente.texture = Dibujo(lugarElegido + "_frente");
        frente.raycastTarget = false;
        ArmarLista();

        cartel = Rect("Turno", raiz, new Vector2(0, 318), new Vector2(780, 80)).gameObject.AddComponent<Image>();
        Redondear(cartel);
        textoCartel = Texto(cartel.rectTransform, "", new Vector2(-40, 0), new Vector2(660, 74), 38);
        aura = Rect("Aura", raiz, Vector2.zero, new Vector2(300, 270)).gameObject.AddComponent<Image>();
        aura.sprite = CirculoSuave();
        aura.raycastTarget = false;
        aura.gameObject.SetActive(false);
        dibujoBuscado = Rect("Dibujo", cartel.rectTransform, new Vector2(340, 0), new Vector2(70, 70)).gameObject.AddComponent<Image>();
        dibujoBuscado.preserveAspect = true;
        dibujoBuscado.raycastTarget = false;

        for (int i = 0; i < 2; i++)
        {
            Image huella = Rect("Huella " + i, raiz, new Vector2(i == 0 ? -515 : 515, AlturaBarra), new Vector2(160, 122))
                .gameObject.AddComponent<Image>();
            Redondear(huella);
            huellas[i] = huella.gameObject.AddComponent<Huella>();
            textosHuella[i] = Texto(huella.rectTransform, "", Vector2.zero, new Vector2(144, 108), 22);
        }
    }

    // Cada dibujo va detrás de algo del picnic; cuanto más difícil, más chico y más tapado
    void Esconder(RectTransform fondo)
    {
        var dibujos = new List<Sprite>(Resources.LoadAll<Sprite>("Objetos"));
        var lugares = new List<Vector2>(Escondites);
        int dificultad = (int)GameSession.SelectedDifficulty;
        float lado = dificultad == 0 ? 92 : dificultad == 1 ? 78 : 68;
        float tapado = dificultad == 0 ? 0.4f : dificultad == 1 ? 0.5f : 0.6f;
        float escala = TamanoPaisaje.x / 300f;

        for (int i = 0; i < partida.Total && dibujos.Count > 0; i++)
        {
            var objeto = new Objeto { Dibujo = Sacar(dibujos) };
            Vector2 lugar = Sacar(lugares);
            float borde = TamanoPaisaje.y / 2 - lugar.y * escala;
            objeto.Posicion = new Vector2(lugar.x * escala - TamanoPaisaje.x / 2, borde + lado * (0.5f - tapado));
            RectTransform rect = Rect(objeto.Dibujo.name, fondo, objeto.Posicion, new Vector2(lado, lado));
            var imagen = rect.gameObject.AddComponent<Image>();
            imagen.sprite = objeto.Dibujo;
            imagen.preserveAspect = true;
            var boton = rect.gameObject.AddComponent<Button>();
            boton.transition = Selectable.Transition.None;
            boton.onClick.AddListener(() => Tocar(objeto));
            objeto.EnElPaisaje = rect.gameObject;
            objetos.Add(objeto);
        }
    }

    // Nunca el mismo paisaje dos partidas seguidas
    string OtroPaisaje()
    {
        int anterior = PlayerPrefs.GetInt("objetos_paisaje", -1);
        int indice = azar.Next(Paisajes.Length);
        if (indice == anterior) indice = (indice + 1) % Paisajes.Length;
        PlayerPrefs.SetInt("objetos_paisaje", indice);
        return Paisajes[indice];
    }

    static Texture2D Dibujo(string nombre)
    {
        var textura = Resources.Load<Texture2D>("ObjetosFondo/" + nombre);
        if (textura != null) textura.filterMode = FilterMode.Point;
        return textura;
    }

    // Abajo: a la izquierda lo que toca buscar, en grande, y al lado la lista completa en dos filas
    void ArmarLista()
    {
        Image bandeja = Rect("Bandeja", raiz, new Vector2(0, AlturaBarra), new Vector2(850, 122)).gameObject.AddComponent<Image>();
        bandeja.color = Claro;
        bandeja.raycastTarget = false;
        Redondear(bandeja);

        var mezclados = new List<Objeto>(objetos);
        int columnas = (mezclados.Count + 1) / 2;
        for (int i = 0; mezclados.Count > 0; i++)
        {
            Objeto objeto = Sacar(mezclados);
            var lugar = new Vector2((i % columnas - (columnas - 1) / 2f) * 140, AlturaBarra + (i < columnas ? 28 : -28));
            Image ficha = Rect("Ficha " + objeto.Dibujo.name, raiz, lugar, new Vector2(132, 52)).gameObject.AddComponent<Image>();
            ficha.color = Color.white;
            ficha.raycastTarget = false;
            Redondear(ficha);
            var dibujo = Rect("Dibujo", ficha.rectTransform, new Vector2(-42, 0), new Vector2(40, 40)).gameObject.AddComponent<Image>();
            dibujo.sprite = objeto.Dibujo;
            dibujo.preserveAspect = true;
            dibujo.raycastTarget = false;
            Text nombre = Texto(ficha.rectTransform, objeto.Dibujo.name, new Vector2(21, 0), new Vector2(80, 42), 19);
            nombre.resizeTextMinSize = 8;
            ficha.gameObject.AddComponent<CanvasGroup>();
            objeto.Ficha = ficha.gameObject;
        }
    }

    // Rectángulo de esquinas redondeadas con borde oscuro, para las piezas de abajo
    void Redondear(Image imagen)
    {
        if (redondeado == null)
        {
            const int lado = 48, radio = 14, borde = 3;
            var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var centro = new Vector2(lado, lado) / 2;
            for (int x = 0; x < lado; x++)
                for (int y = 0; y < lado; y++)
                {
                    // Distancia al borde del rectángulo redondeado (negativa adentro)
                    var q = new Vector2(Mathf.Abs(x + 0.5f - centro.x), Mathf.Abs(y + 0.5f - centro.y)) - centro + Vector2.one * radio;
                    float d = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radio;
                    Color color = d > 0 ? Color.clear : d > -borde ? new Color(0.35f, 0.4f, 0.45f) : Color.white;
                    textura.SetPixel(x, y, color);
                }
            textura.Apply();
            redondeado = Sprite.Create(textura, new Rect(0, 0, lado, lado), Vector2.one / 2, 100, 0, SpriteMeshType.FullRect,
                                       Vector4.one * (radio + 1));
        }
        imagen.sprite = redondeado;
        imagen.type = Image.Type.Sliced;
    }

    void NuevoTurno()
    {
        List<Objeto> quedan = objetos.FindAll(o => !o.Encontrado);
        buscado = quedan[azar.Next(quedan.Count)];
        zona.gameObject.SetActive(false);
        estabaEnPausa = partida.EnPausa;
        ActualizarCartel();
        if (partida.EnPausa) EmpezarViaje();
    }

    void EmpezarViaje()
    {
        tiempoDelAviso = 0;
        ServicioDeSonido.Reproducir("turno");
    }

    // Dos latidos suaves y bien visibles en la huella de quien sigue: se agranda, se pinta de su color
    // y un resplandor aparece detrás; el cartel de arriba también se agranda un poco
    void Latir()
    {
        float latido = Mathf.Abs(Mathf.Sin(Mathf.Clamp01(tiempoDelAviso / SegundosDelAviso) * 2f * Mathf.PI));
        Transform pad = huellas[partida.Turno].transform;
        pad.localScale = Vector3.one * (1f + 0.16f * latido);

        aura.gameObject.SetActive(true);
        aura.rectTransform.anchoredPosition = pad.GetComponent<RectTransform>().anchoredPosition;
        aura.rectTransform.SetSiblingIndex(Mathf.Max(0, pad.GetSiblingIndex() - 1));
        Color color = ColorDeTurno[partida.Turno];
        color.a = 0.35f + 0.55f * latido;
        aura.color = color;

        cartel.rectTransform.localScale = Vector3.one * (1f + 0.04f * latido);
    }

    void TerminarViaje()
    {
        foreach (Huella huella in huellas) huella.transform.localScale = Vector3.one;
        aura.gameObject.SetActive(false);
        cartel.rectTransform.localScale = Vector3.one;
    }

    void ActualizarCartel()
    {
        cartel.color = ColorDeTurno[partida.Turno];
        textoCartel.text = TextoDelTurno();
        dibujoBuscado.sprite = buscado.Dibujo;
        dibujoBuscado.enabled = !partida.EnPausa;
        buscado.Ficha.GetComponent<Image>().color = partida.EnPausa ? Color.white : ColorDeTurno[partida.Turno];
    }

    string TextoDelTurno() => partida.EnPausa
        ? "Ahora le toca a " + nombres[partida.Turno]
        : nombres[partida.Turno] + ", buscá: " + buscado.Dibujo.name;

    void Tocar(Objeto objeto)
    {
        if (partida == null || partida.Terminada) return;
        int quien = partida.Turno;   // las métricas del primer jugador son las de este perfil
        switch (partida.Tocar(objeto == buscado))
        {
            case PartidaObjetos.Toque.Acierto:
                if (quien == 0) seguimiento.Registro.RegistrarAcierto();
                Encontrar(objeto);
                break;
            case PartidaObjetos.Toque.Error:
                if (quien == 0) seguimiento.Registro.RegistrarError();
                break;
            case PartidaObjetos.Toque.Pista:
                if (quien == 0)
                {
                    seguimiento.Registro.RegistrarError();
                    seguimiento.Registro.RegistrarPista();
                }
                // La zona no queda centrada en el objeto, para que haya que mirar
                zona.rectTransform.anchoredPosition = buscado.Posicion + new Vector2(azar.Next(-70, 71), azar.Next(-60, 61));
                zona.color = new Color(zona.color.r, zona.color.g, zona.color.b, 0f);
                zona.gameObject.SetActive(true);
                break;
        }
    }

    void Encontrar(Objeto objeto)
    {
        objeto.Encontrado = true;
        objeto.EnElPaisaje.SetActive(false);
        // Lo encontrado queda en verde y apagado, para ver cuánto falta
        objeto.Ficha.GetComponent<Image>().color = new Color(0.72f, 0.85f, 0.66f);
        objeto.Ficha.GetComponent<CanvasGroup>().alpha = 0.5f;
        if (personaje != null) { personaje.SetTrigger("Sonreir"); ServicioDeSonido.Reproducir("acierto"); }
        partida.Anotar(seguimiento.Registro, 0);

        if (!partida.Terminada)
        {
            NuevoTurno();
            return;
        }
        zona.gameObject.SetActive(false);
        TerminarViaje();
        foreach (Huella huella in huellas) huella.gameObject.SetActive(false);
        dibujoBuscado.enabled = false;
        cartel.color = Claro;
        textoCartel.text = "¡Encontraron todo!";
        seguimiento.Terminar(true);
        if (panelFin != null) panelFin.Celebrar();
    }

    void Update()
    {
        if (partida == null || partida.Terminada) return;
        bool apoyada = huellas[1 - partida.Turno].Apoyada;
#if UNITY_EDITOR
        // En la computadora no hay dos dedos: la tecla H hace de huella de quien espera
        apoyada |= UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.hKey.isPressed;
#endif
        partida.Avanzar(Time.deltaTime, apoyada);   // con la pausa del juego no avanza
        PintarHuellas(apoyada);
        partida.Anotar(seguimiento.Registro, 0);

        if (partida.EnPausa)
        {
            tiempoDelAviso += Time.deltaTime;   // con la pausa del juego no avanza
            Latir();
        }

        if (estabaEnPausa && !partida.EnPausa)
        {
            estabaEnPausa = false;
            TerminarViaje();
            ActualizarCartel();
        }
        // La pista de zona aparece de a poco y se queda quieta
        if (zona.gameObject.activeSelf)
        {
            Color c = zona.color;
            c.a = Mathf.MoveTowards(c.a, 0.6f, Time.deltaTime * 0.3f);
            zona.color = c;
        }

        // El recordatorio de los 25 segundos: la ficha se aclara y vuelve, despacio
        if (!partida.EnPausa)
        {
            Color color = ColorDeTurno[partida.Turno];
            if (partida.Recordar) color = Color.Lerp(color, Color.white, (1f - Mathf.Cos(Time.time * 2f * Mathf.PI / 3.5f)) * 0.5f);
            buscado.Ficha.GetComponent<Image>().color = color;
            cartel.color = color;
        }
    }

    void PintarHuellas(bool apoyada)
    {
        for (int i = 0; i < 2; i++)
        {
            bool espera = i != partida.Turno && !partida.EnPausa;
            Image fondo = huellas[i].GetComponent<Image>();
            fondo.color = partida.EnPausa ? (i == partida.Turno ? ColorDeTurno[i] : Claro) : !espera ? Claro : apoyada ? new Color(0.72f, 0.85f, 0.66f) : ColorDeTurno[i];
            textosHuella[i].text = nombres[i] + "\n" +
                (partida.EnPausa ? (i == partida.Turno ? "¡te toca!" : "...") : !espera ? "te toca buscar" : apoyada ? "¡muy bien!" : "dejá tu dedo acá");
        }
    }

    // Un círculo de borde difuso, sin contorno
    static Sprite CirculoSuave()
    {
        const int lado = 128;
        var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < lado; x++)
            for (int y = 0; y < lado; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(lado, lado) / 2) / (lado / 2f);
                textura.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, (1f - d) / 0.45f)));
            }
        textura.Apply();
        return Sprite.Create(textura, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f));
    }

    // ---- Piezas de la pantalla ----

    T Sacar<T>(List<T> lista)
    {
        int i = azar.Next(lista.Count);
        T elemento = lista[i];
        lista.RemoveAt(i);
        return elemento;
    }

    static RectTransform Rect(string nombre, Transform padre, Vector2 posicion, Vector2 tamano)
    {
        var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        rect.gameObject.layer = padre.gameObject.layer;
        rect.SetParent(padre, false);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        return rect;
    }

    Text Texto(Transform padre, string contenido, Vector2 posicion, Vector2 tamano, int letra)
    {
        var texto = Rect("Texto", padre, posicion, tamano).gameObject.AddComponent<Text>();
        texto.text = contenido;
        texto.font = fuente;
        texto.color = Tinta;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.raycastTarget = false;
        texto.resizeTextForBestFit = true;
        texto.resizeTextMinSize = 12;
        texto.resizeTextMaxSize = letra;
        return texto;
    }

    Button Boton(Transform padre, string contenido, Vector2 posicion, Vector2 tamano, int letra, Color color)
    {
        RectTransform rect = Rect("Boton", padre, posicion, tamano);
        rect.gameObject.AddComponent<Image>().color = color;
        var boton = rect.gameObject.AddComponent<Button>();
        Texto(rect, contenido, Vector2.zero, tamano - new Vector2(16, 10), letra);
        return boton;
    }
}
