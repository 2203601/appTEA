using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Panel Profesional de la pantalla CrearCuenta. La cuenta queda pendiente hasta que se verifique.
public class FormularioRegistroProfesional : MonoBehaviour
{
    [SerializeField] private InputField email;
    [SerializeField] private InputField contrasena;
    [SerializeField] private InputField repetirContrasena;
    [SerializeField] private InputField nombre;
    [SerializeField] private InputField dni;
    [SerializeField] private InputField matricula;
    [SerializeField] private Button botonEspecialidad;    // cada toque pasa a la siguiente
    [SerializeField] private Button botonCrear;
    [SerializeField] private Text mensaje;
    [SerializeField] private GameObject pasoDatos;        // paso 1: email, contraseña, nombre y DNI
    [SerializeField] private GameObject pasoMatricula;    // paso 2: matrícula y especialidad
    [SerializeField] private Button botonSiguiente;
    [SerializeField] private Button botonVolver;

    int especialidad = -1;

    void Awake()
    {
        mensaje.text = "";
        botonEspecialidad.onClick.AddListener(() =>
        {
            especialidad = (especialidad + 1) % ContratoProfesionales.Especialidades.Length;
            botonEspecialidad.GetComponentInChildren<Text>().text = ContratoProfesionales.Especialidades[especialidad];
        });
        botonCrear.onClick.AddListener(Crear);
        botonSiguiente.onClick.AddListener(Siguiente);
        botonVolver.onClick.AddListener(() => MostrarPaso(1));
        MostrarPaso(1);
    }

    void MostrarPaso(int paso)
    {
        pasoDatos.SetActive(paso == 1);
        pasoMatricula.SetActive(paso == 2);
        mensaje.text = "";
    }

    // Solo avanza si los datos básicos están bien (la matrícula y la especialidad se piden en el paso 2)
    void Siguiente()
    {
        string problema = ContratoProfesionales.ValidarRegistro(email.text, contrasena.text, repetirContrasena.text,
            nombre.text, dni.text, "pendiente", ContratoProfesionales.Especialidades[0]);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }
        MostrarPaso(2);
    }

    void Crear()
    {
        string elegida = especialidad >= 0 ? ContratoProfesionales.Especialidades[especialidad] : null;
        string problema = ContratoProfesionales.ValidarRegistro(email.text, contrasena.text, repetirContrasena.text,
            nombre.text, dni.text, matricula.text, elegida);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }

        // Una sesión vieja guardada en la tablet no debe confundirse con la cuenta nueva
        if (ServicioAutenticacion.Instancia.HaySesion) ServicioAutenticacion.Instancia.CerrarSesion();

        botonCrear.interactable = false;
        mensaje.text = "Creando la cuenta...";

        string cuerpo = ContratoProfesionales.CuerpoRegistro(email.text, contrasena.text, nombre.text, dni.text,
            matricula.text, elegida);

        ServicioAutenticacion.Instancia.RegistrarConCuerpo(cuerpo, (bien, aviso) =>
        {
            if (this == null) return;

            // Si el proyecto no pide confirmar el correo, la sesión ya queda iniciada
            if (bien && ServicioAutenticacion.Instancia.HaySesion)
            {
                TipoDeCuenta.Guardar(ServicioAutenticacion.Instancia.Sesion.UsuarioId, TipoCuenta.Profesional);
                SceneManager.LoadScene(Flujo.EscenaProfesional);
                return;
            }
            mensaje.text = aviso;
            botonCrear.interactable = !bien;
        });
    }
}
