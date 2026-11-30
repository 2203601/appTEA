using UnityEngine;
using UnityEngine.SceneManagement;
 
// Poner este script en un objeto de cada escena (ej: el Canvas)
// para manejar los botones que cambian de escena.
public class NavegacionUI : MonoBehaviour
{
    // Boton "No tenes cuenta? Registrate" (escena IniciarSesion)
    public void IrACrearCuenta()
    {
        SceneManager.LoadScene("CrearCuenta");
    }
 
     public void IrAInicio()
    {
        SceneManager.LoadScene("INICIO");
    }

    // Pantalla de inicio: botón de juegos
    public void IrAMenu()
    {
        SceneManager.LoadScene("Menu");
    }

    // Pantalla de inicio: panel de seguimiento del perfil elegido
    public void IrASeguimiento()
    {
        SceneManager.LoadScene(Flujo.EscenaSeguimiento);
    }

    // Botón "Usuario": cambiar de perfil, agregar otro o cerrar sesión
    public void IrAPerfiles()
    {
        SceneManager.LoadScene(Flujo.EscenaPerfiles);
    }
 
 
}
