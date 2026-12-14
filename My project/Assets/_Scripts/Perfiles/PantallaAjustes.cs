using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Ajustes: el menú del adulto, que se abre con el engranaje. Pide la contraseña y reúne
// perfiles, personalizar, reportes, profesionales y cerrar sesión.
public class PantallaAjustes : MonoBehaviour
{
    [Header("Contraseña")]
    [SerializeField] private GameObject panelClave;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonEntrar;

    [Header("Menú")]
    [SerializeField] private GameObject panelMenu;
    [SerializeField] private Button botonPerfiles;
    [SerializeField] private Button botonPersonalizar;
    [SerializeField] private Button botonReportes;
    [SerializeField] private Button botonProfesionales;
    [SerializeField] private Button botonCerrarSesion;

    [Header("Común")]
    [SerializeField] private Button botonVolver;
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private DinoQueResponde dino;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }

        botonEntrar.onClick.AddListener(Entrar);
        botonPerfiles.onClick.AddListener(() => AbrirPerfiles(Adulto.EntradaAPerfiles.Editar));
        botonPersonalizar.onClick.AddListener(() => AbrirPerfiles(Adulto.EntradaAPerfiles.Personalizar));
        botonReportes.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaSeguimiento));
        botonProfesionales.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaVinculacion));
        botonCerrarSesion.onClick.AddListener(CerrarSesion);
        botonVolver.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaTrasIngreso()));

        titulo.text = "Ajustes";
        contrasena.text = "";
        if (Adulto.Verificado) MostrarMenu();
        else
        {
            panelClave.SetActive(true);
            panelMenu.SetActive(false);
            mensaje.text = "Escribí tu contraseña para entrar.";
            Decir("Esta parte es para el adulto.");
        }
    }

    // Se comprueba la contraseña ingresando de nuevo con el correo de la sesión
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
            Adulto.Verificado = true;
            MostrarMenu();
        });
    }

    void MostrarMenu()
    {
        panelClave.SetActive(false);
        panelMenu.SetActive(true);
        mensaje.text = Adulto.Aviso;
        // Si se vuelve de guardar algo, lo festeja
        if (Adulto.Aviso.Length > 0) Decir("¡Listo! Quedó guardado.", true);
        else Decir("¿Qué querés hacer?", true);
        Adulto.Aviso = "";

        // Personalizar y Reportes son del perfil elegido: sin uno, no hay de quién
        bool hayPerfil = PerfilElegido.Obtener(ServicioAutenticacion.Instancia.Sesion.UsuarioId) != System.Guid.Empty;
        botonPersonalizar.interactable = botonReportes.interactable = hayPerfil;
        StartCoroutine(MostrarAvisos());
    }

    // Si un profesional se vinculó desde la última vez, el adulto se entera acá
    System.Collections.IEnumerator MostrarAvisos()
    {
        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(AvisosDeVinculacion.RutaSinLeer, null, (c, t) => { codigo = c; texto = t; });
        if (!PedidoSupabase.Exito(codigo)) yield break;
        Aviso[] avisos = PedidoSupabase.LeerLista<ListaDeAvisos>(texto).items;
        if (avisos == null || avisos.Length == 0) yield break;

        var fondo = new GameObject("Avisos", typeof(RectTransform), typeof(Image));
        fondo.layer = panelMenu.layer;
        var rect = (RectTransform)fondo.transform;
        rect.SetParent(panelMenu.GetComponentInParent<Canvas>().transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        fondo.GetComponent<Image>().color = new Color(0.1f, 0.18f, 0.15f, 0.55f);

        var caja = new GameObject("Caja", typeof(RectTransform), typeof(Image));
        caja.layer = fondo.layer;
        var cajaRect = (RectTransform)caja.transform;
        cajaRect.SetParent(rect, false);
        cajaRect.sizeDelta = new Vector2(540, 250);
        caja.GetComponent<Image>().color = new Color(0.97f, 0.98f, 0.95f);

        var letras = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        letras.gameObject.layer = fondo.layer;
        letras.rectTransform.SetParent(cajaRect, false);
        letras.rectTransform.anchoredPosition = new Vector2(0, 30);
        letras.rectTransform.sizeDelta = new Vector2(500, 160);
        letras.font = titulo.font;
        letras.color = new Color(0.1f, 0.18f, 0.15f);
        letras.alignment = TextAnchor.MiddleCenter;
        letras.resizeTextForBestFit = true;
        letras.resizeTextMinSize = 12;
        letras.resizeTextMaxSize = 22;
        var lineas = new System.Collections.Generic.List<string>();
        foreach (Aviso a in avisos) lineas.Add(AvisosDeVinculacion.Texto(a));
        letras.text = string.Join("\n", lineas) + "\n\nSe puede revocar en Profesionales.";

        Button cerrar = Instantiate(botonPerfiles, cajaRect, false);
        cerrar.onClick = new Button.ButtonClickedEvent();
        cerrar.interactable = true;
        var cerrarRect = (RectTransform)cerrar.transform;
        cerrarRect.anchorMin = cerrarRect.anchorMax = cerrarRect.pivot = new Vector2(0.5f, 0.5f);
        cerrarRect.sizeDelta = new Vector2(180, 42);
        cerrarRect.anchoredPosition = new Vector2(0, -88);
        cerrar.GetComponentInChildren<Text>().text = "Entendido";
        cerrar.onClick.AddListener(() =>
        {
            Destroy(fondo);
            StartCoroutine(PedidoSupabase.Enviar(AvisosDeVinculacion.RutaMarcarLeidos(avisos),
                AvisosDeVinculacion.CuerpoLeido, (c, t) => { }, "PATCH"));
        });
    }

    void Decir(string frase, bool festejar = false)
    {
        if (dino != null) dino.Decir(frase, festejar);
    }

    void AbrirPerfiles(Adulto.EntradaAPerfiles entrada)
    {
        Adulto.Entrada = entrada;
        SceneManager.LoadScene(Flujo.EscenaPerfiles);
    }

    void CerrarSesion()
    {
        ServicioAutenticacion.Instancia.CerrarSesion();
        SceneManager.LoadScene(Flujo.EscenaIngreso);
    }
}
