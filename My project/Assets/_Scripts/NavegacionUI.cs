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
        // Con el tiempo de hoy terminado, el dino duerme y no se va al menú
        if (!TiempoDeJuego.PuedeJugar())
        {
            TiempoDeJuego.AvisarDormido();
            return;
        }
        DinoCaminante.Ir("Menu");
    }

    // Pantalla de inicio: armario del dino
    public void IrAArmario()
    {
        DinoCaminante.Ir(Flujo.EscenaArmario);
    }

    // Pantalla de inicio: tienda de accesorios del dino
    public void IrATienda()
    {
        DinoCaminante.Ir(Flujo.EscenaTienda);
    }

    // Menú de juegos: volver a la pantalla de inicio
    public void IrAPantallaInicio()
    {
        SceneManager.LoadScene(Flujo.EscenaInicio);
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
