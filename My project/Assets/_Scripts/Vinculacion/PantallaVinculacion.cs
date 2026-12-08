using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Vinculacion (cuenta de familia): se abre desde el menú del adulto, muestra qué profesionales ven
// cada perfil, permite quitarles el acceso y genera el código que la familia le pasa al profesional.
public class PantallaVinculacion : MonoBehaviour
{
    [Header("Común")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;

    [Header("Contraseña")]
    [SerializeField] private GameObject panelClave;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonEntrar;
    [SerializeField] private Button botonSalir;

    [Header("Profesionales vinculados")]
    [SerializeField] private GameObject panelLista;
    [SerializeField] private Button botonPerfil;         // con más de un perfil, cada toque pasa al siguiente
    [SerializeField] private Button botonGenerar;
    [SerializeField] private Button botonVolver;

    [Header("Código")]
    [SerializeField] private GameObject panelCodigo;
    [SerializeField] private Text codigo;
    [SerializeField] private Text vencimiento;
    [SerializeField] private Button botonCopiar;
    [SerializeField] private Button botonVolverCodigo;

    Text[] filas;               // Vinculo0..3, cada uno con su botón Quitar0..3
    Button[] quitar;
    Perfil[] perfiles = new Perfil[0];
    int perfilActual;
    VinculoFamilia[] vinculos = new VinculoFamilia[0];
    VinculoFamilia[] visibles = new VinculoFamilia[0];
    int porQuitar = -1;         // quitar pide un segundo toque para confirmar
    bool trabajando;

    Perfil Perfil => perfilActual < perfiles.Length ? perfiles[perfilActual] : null;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }

        filas = new Text[ContratoVinculacion.VinculosVisibles];
        quitar = new Button[filas.Length];
        for (int i = 0; i < filas.Length; i++)
        {
            int numero = i;
            filas[i] = panelLista.transform.Find("Vinculo" + i).GetComponent<Text>();
            quitar[i] = panelLista.transform.Find("Quitar" + i).GetComponent<Button>();
            quitar[i].onClick.AddListener(() => StartCoroutine(Quitar(numero)));
        }

        botonEntrar.onClick.AddListener(Entrar);
        botonSalir.onClick.AddListener(Salir);
        botonVolver.onClick.AddListener(Salir);
        botonPerfil.onClick.AddListener(SiguientePerfil);
        botonGenerar.onClick.AddListener(() => StartCoroutine(Generar()));
        botonCopiar.onClick.AddListener(Copiar);
        botonVolverCodigo.onClick.AddListener(() => StartCoroutine(VolverALaLista()));

        contrasena.text = "";
        mensaje.text = "";
        Mostrar(panelClave, "Profesionales");
        if (Adulto.Verificado)
        {
            panelClave.SetActive(false);
            StartCoroutine(CargarPerfiles());
        }
    }

    void Mostrar(GameObject panel, string textoTitulo)
    {
        panelClave.SetActive(panel == panelClave);
        panelLista.SetActive(panel == panelLista);
        panelCodigo.SetActive(panel == panelCodigo);
        titulo.text = textoTitulo;
    }

    void Salir() => SceneManager.LoadScene(Flujo.EscenaAjustes);

    // Se comprueba la contraseña ingresando de nuevo con el correo de la sesión (igual que en Seguimiento)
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
            StartCoroutine(CargarPerfiles());
        });
    }

    IEnumerator CargarPerfiles()
    {
        mensaje.text = "Cargando...";
        string error = null;
        yield return ServicioPerfiles.Listar((lista, e) => { perfiles = lista ?? new Perfil[0]; error = e; });
        if (error != null) { mensaje.text = error; yield break; }
        if (perfiles.Length == 0)
        {
            mensaje.text = "Primero creá el perfil de tu hijo o hija.";
            yield break;
        }

        // Arranca con el perfil elegido para jugar
        string elegido = PerfilElegido.Obtener(ServicioAutenticacion.Instancia.Sesion.UsuarioId).ToString();
        perfilActual = Math.Max(0, Array.FindIndex(perfiles, p => p.id == elegido));
        yield return VolverALaLista();
    }

    IEnumerator VolverALaLista()
    {
        Mostrar(panelLista, "Profesionales de " + Perfil.name);
        yield return CargarVinculos();
    }

    IEnumerator CargarVinculos()
    {
        trabajando = true;
        mensaje.text = "Cargando...";
        int codigoHttp = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaVinculos, ContratoVinculacion.CuerpoVacio, (c, t) => { codigoHttp = c; texto = t; });
        trabajando = false;

        if (!PedidoSupabase.Exito(codigoHttp))
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(codigoHttp);
            yield break;
        }
        vinculos = PedidoSupabase.LeerLista<ListaDeVinculos>(texto).items ?? new VinculoFamilia[0];
        mensaje.text = "";
        porQuitar = -1;
        DibujarLista();
    }

    void DibujarLista()
    {
        Perfil perfil = Perfil;
        titulo.text = "Profesionales de " + perfil.name;
        botonPerfil.gameObject.SetActive(perfiles.Length > 1);
        botonPerfil.GetComponentInChildren<Text>().text = "Perfil: " + perfil.name + "  (tocar para cambiar)";

        visibles = ContratoVinculacion.DelPerfil(vinculos, perfil.id);
        for (int i = 0; i < filas.Length; i++)
        {
            bool hay = i < visibles.Length;
            filas[i].text = hay ? ContratoVinculacion.TextoVinculo(visibles[i]) : "";
            quitar[i].gameObject.SetActive(hay);
            quitar[i].GetComponentInChildren<Text>().text = porQuitar == i ? "¿Seguro?" : "Quitar";
        }
        if (visibles.Length == 0) filas[0].text = "Todavía no hay profesionales vinculados.";
        else if (visibles.Length > filas.Length) mensaje.text = "Hay más profesionales de los que entran en la lista.";
    }

    void SiguientePerfil()
    {
        if (trabajando || perfiles.Length < 2) return;
        perfilActual = (perfilActual + 1) % perfiles.Length;
        porQuitar = -1;
        mensaje.text = "";
        DibujarLista();
    }

    IEnumerator Quitar(int fila)
    {
        if (trabajando || fila >= visibles.Length) yield break;
        if (porQuitar != fila)
        {
            porQuitar = fila;
            mensaje.text = "Tocá ¿Seguro? para quitarle el acceso. Va a dejar de ver los datos de " + Perfil.name + ".";
            DibujarLista();
            yield break;
        }

        trabajando = true;
        mensaje.text = "Quitando...";
        int codigoHttp = 0;
        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaRevocar, ContratoVinculacion.CuerpoRevocar(visibles[fila].assignment_id),
            (c, t) => codigoHttp = c);
        trabajando = false;

        if (!PedidoSupabase.Exito(codigoHttp))
        {
            porQuitar = -1;
            mensaje.text = ContratoPerfiles.MensajeDeError(codigoHttp);
            DibujarLista();
            yield break;
        }
        yield return CargarVinculos();
        mensaje.text = "Listo: ese profesional ya no tiene acceso.";
    }

    IEnumerator Generar()
    {
        if (trabajando) yield break;
        trabajando = true;
        botonGenerar.interactable = false;
        mensaje.text = "Generando...";

        int codigoHttp = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoVinculacion.RutaGenerar, ContratoVinculacion.CuerpoGenerar(Perfil.id),
            (c, t) => { codigoHttp = c; texto = t; });
        trabajando = false;
        botonGenerar.interactable = true;

        CodigoGenerado[] lista = PedidoSupabase.Exito(codigoHttp) ? PedidoSupabase.LeerLista<ListaDeCodigos>(texto).items : null;
        if (lista == null || lista.Length == 0)
        {
            mensaje.text = ContratoPerfiles.MensajeDeError(PedidoSupabase.Exito(codigoHttp) ? -1 : codigoHttp);
            yield break;
        }

        codigo.text = lista[0].code;
        vencimiento.text = ContratoVinculacion.Vencimiento(lista[0].valid_until, TimeZoneInfo.Local);
        mensaje.text = "";
        Mostrar(panelCodigo, "Código para " + Perfil.name);
    }

    void Copiar()
    {
        if (string.IsNullOrEmpty(codigo.text)) return;
        GUIUtility.systemCopyBuffer = codigo.text;
        mensaje.text = "Código copiado.";
    }
}
