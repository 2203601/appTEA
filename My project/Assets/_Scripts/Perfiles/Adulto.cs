using UnityEngine;
using UnityEngine.SceneManagement;

// Lo que se recuerda mientras el adulto recorre su menú: que ya puso la contraseña
// y para qué se abre la pantalla de perfiles.
public static class Adulto
{
    public enum EntradaAPerfiles { Elegir, Editar, Personalizar }

    public static bool Verificado;               // se olvida al volver a las pantallas del niño
    public static EntradaAPerfiles Entrada;      // la pantalla de perfiles lo lee al abrirse
    public static string Aviso = "";             // mensaje para mostrar al volver al menú

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Empezar()
    {
        Olvidar();
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (escena.name == Flujo.EscenaInicio || escena.name == Flujo.EscenaIngreso || escena.name == "Menu" || escena.name == Flujo.EscenaArmario ||
            escena.name == Flujo.EscenaTienda) Olvidar();
    }

    static void Olvidar()
    {
        Verificado = false;
        Entrada = EntradaAPerfiles.Elegir;
        Aviso = "";
    }
}
