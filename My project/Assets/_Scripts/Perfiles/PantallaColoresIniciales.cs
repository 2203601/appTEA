using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena ColoresIniciales: lo primero que se hace con un perfil nuevo. Se elige cómo se ve la pantalla
// (fondo e intensidad) y de qué color es el dino, y mientras se elige ya se ve el resultado.
// "Más tarde" deja todo con los colores originales.
public class PantallaColoresIniciales : MonoBehaviour
{
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private InputField nombreDino;
    [SerializeField] private Button[] flechasAtras;      // en orden: fondo, intensidad, color del dino
    [SerializeField] private Button[] flechasAdelante;
    [SerializeField] private Text[] opciones;
    [SerializeField] private Button botonGuardar;
    [SerializeField] private Button botonMasTarde;
    [SerializeField] private DinoQueResponde dino;

    readonly int[] colores = new int[3];
    string usuarioId;
    string perfilId;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion || !PerfilNuevo.Hay)
        {
            SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
            return;
        }
        usuarioId = auth.Sesion.UsuarioId;
        perfilId = PerfilNuevo.Id;

        titulo.text = "¡Hola, " + PerfilNuevo.Nombre + "!";
        mensaje.text = "";
        for (int i = 0; i < colores.Length; i++)
        {
            int cual = i;
            flechasAtras[i].onClick.AddListener(() => Cambiar(cual, -1));
            flechasAdelante[i].onClick.AddListener(() => Cambiar(cual, 1));
        }
        botonGuardar.onClick.AddListener(Guardar);
        botonMasTarde.onClick.AddListener(Seguir);

        MostrarOpciones();
        Decir("¡Elegime un nombre y un color!", true);
    }

    void Cambiar(int cual, int paso)
    {
        int cantidad = cual == 0 ? Apariencia.Fondos.Length : cual == 1 ? Apariencia.Intensidades.Length : Armario.Colores.Length;
        colores[cual] = Apariencia.Mover(colores[cual], paso, cantidad);
        mensaje.text = "";
        MostrarOpciones();
        Decir(cual == 0 ? Apariencia.FraseFondo(colores[0]) :
              cual == 1 ? Apariencia.FraseIntensidad(colores[1]) : Armario.FraseColor(colores[2]), true);
    }

    void MostrarOpciones()
    {
        opciones[0].text = "Fondo: " + Apariencia.Fondos[colores[0]].Nombre;
        opciones[1].text = "Intensidad: " + Apariencia.Intensidades[colores[1]].Nombre;
        opciones[2].text = "Dino: " + Armario.Colores[colores[2]].Nombre;
        AplicadorDeApariencia.Previsualizar(colores[0], colores[1], colores[2]);
    }

    void Guardar()
    {
        string fondo = Apariencia.Fondos[colores[0]].Id;
        string intensidad = Apariencia.Intensidades[colores[1]].Id;
        string apariencia = Armario.Apariencia(new string[0], colores[2]);
        string problema = Armario.ProblemaDelNombre(nombreDino.text);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }
        string nombre = Armario.LimpiarNombre(nombreDino.text);
        botonGuardar.interactable = botonMasTarde.interactable = false;
        mensaje.text = "Guardando...";

        StartCoroutine(ServicioPerfiles.GuardarColores(perfilId, fondo, intensidad, error =>
        {
            if (error != null)
            {
                NoSeGuardo(error);
                return;
            }
            StartCoroutine(ServicioPerfiles.GuardarApariencia(perfilId, apariencia, nombre, errorDino =>
            {
                if (errorDino != null)
                {
                    NoSeGuardo(errorDino);
                    return;
                }
                AparienciaElegida.Guardar(perfilId, fondo, intensidad);
                VestidorDelDino.Guardar(perfilId, apariencia);
                VestidorDelDino.GuardarNombre(perfilId, nombre);
                Seguir();
            }));
        }));
    }

    void NoSeGuardo(string error)
    {
        botonGuardar.interactable = botonMasTarde.interactable = true;
        mensaje.text = error;
    }

    // El perfil nuevo pasa a ser el elegido, venga de donde venga, y se va directo al inicio
    void Seguir()
    {
        PerfilNuevo.Terminar();
        PerfilElegido.Guardar(usuarioId, perfilId);
        SceneManager.LoadScene(Flujo.EscenaInicio);
    }

    void Decir(string frase, bool festejar = false)
    {
        if (dino != null) dino.Decir(frase, festejar);
    }
}
