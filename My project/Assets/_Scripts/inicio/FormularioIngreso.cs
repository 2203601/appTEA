using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla IniciarSesion: manda el correo y la contraseña y, si son correctos, sigue (ver Flujo).
// Si ya hay una sesión guardada en la tablet, pasa directo.
public class FormularioIngreso : MonoBehaviour
{
    [SerializeField] private InputField email;
    [SerializeField] private InputField contrasena;
    [SerializeField] private Button botonIngresar;
    [SerializeField] private Text mensaje;

    // Mensaje que deja otra pantalla para que el dino lo diga al volver acá (por ejemplo, tras crear una cuenta)
    public static string Aviso;

    void Start()
    {
        mensaje.text = "";
        botonIngresar.onClick.AddListener(Ingresar);

        var servicio = ServicioAutenticacion.Instancia;
        if (servicio != null && servicio.HaySesion) SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
    }

    void Ingresar()
    {
        botonIngresar.interactable = false;
        mensaje.text = "Ingresando...";

        ServicioAutenticacion.Instancia.IniciarSesion(email.text, contrasena.text, (bien, aviso) =>
        {
            if (this == null) return;   // se cambió de pantalla mientras esperaba

            if (bien)
            {
                StartCoroutine(Identificar());
                return;
            }
            mensaje.text = aviso;
            botonIngresar.interactable = true;
        });
    }

    // Con la sesión iniciada, primero se mira si es administrador; si no, si es profesional o familia
    IEnumerator Identificar()
    {
        string usuario = ServicioAutenticacion.Instancia.Sesion.UsuarioId;
        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoAdministracion.RutaRol(usuario), null, (c, t) => { codigo = c; texto = t; });

        if (!PedidoSupabase.Exito(codigo))
        {
            Continuar(null, ContratoPerfiles.MensajeDeError(codigo));
            yield break;
        }
        if (ContratoAdministracion.EsAdministrador(PedidoSupabase.LeerLista<ListaDeRoles>(texto)))
        {
            TipoDeCuenta.Guardar(usuario, TipoCuenta.Administrador);
            SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
            yield break;
        }
        yield return ServicioProfesional.Resolver(Continuar);
    }

    // Con la sesión iniciada: según el tipo de cuenta, a los perfiles o a la pantalla del profesional
    void Continuar(Profesional profesional, string error)
    {
        var auth = ServicioAutenticacion.Instancia;
        if (error != null || !auth.HaySesion)
        {
            // Sin saber qué cuenta es no se sigue: se cierra la sesión para reintentar
            auth.CerrarSesion();
            mensaje.text = error;
            botonIngresar.interactable = true;
            return;
        }
        TipoDeCuenta.Guardar(auth.Sesion.UsuarioId, profesional != null ? TipoCuenta.Profesional : TipoCuenta.Familia);
        SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
    }
}
