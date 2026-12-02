using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Profesional: muestra el estado de la verificación de la cuenta.
public class PantallaProfesional : MonoBehaviour
{
    [SerializeField] private Text estado;
    [SerializeField] private Text mensaje;
    [SerializeField] private Button botonActualizar;
    [SerializeField] private Button botonCerrarSesion;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }
        botonActualizar.onClick.AddListener(Cargar);
        botonCerrarSesion.onClick.AddListener(() =>
        {
            ServicioAutenticacion.Instancia.CerrarSesion();
            SceneManager.LoadScene(Flujo.EscenaIngreso);
        });
        Cargar();
    }

    void Cargar()
    {
        estado.text = "";
        mensaje.text = "Cargando...";
        botonActualizar.interactable = false;

        StartCoroutine(ServicioProfesional.Resolver((profesional, error) =>
        {
            botonActualizar.interactable = true;
            if (profesional == null)
            {
                mensaje.text = error ?? "Esta cuenta no es de profesional.";
                return;
            }
            mensaje.text = ContratoProfesionales.Explicacion(profesional.verification_status);
            estado.text = ContratoProfesionales.Estado(profesional.verification_status) +
                          "\nMatrícula " + profesional.license_number;
        }));
    }
}
