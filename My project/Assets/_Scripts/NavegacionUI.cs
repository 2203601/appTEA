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

    // Pantalla de inicio: armario del dino
    public void IrAArmario()
    {
        SceneManager.LoadScene(Flujo.EscenaArmario);
    }

    // Pantalla de inicio: tienda de accesorios del dino
    public void IrATienda()
    {
        SceneManager.LoadScene(Flujo.EscenaTienda);
    }

    // Engranaje: menú del adulto
    public void IrAAjustes()
    {
        SceneManager.LoadScene(Flujo.EscenaAjustes);
    }

    // Botón "Usuario": cambiar quién va a jugar
    public void IrAPerfiles()
    {
        SceneManager.LoadScene(Flujo.EscenaPerfiles);
    }
 
 
}
