using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú appTEA > Fin de juego: agrega el mismo confeti de Escribir siguiendo la línea (que ya lo tiene)
// y lo conecta al cartel final. Se puede correr más de una vez sin duplicar nada.
public static class ConfiguradorConfeti
{
    // En Memoria hay que esperar a que la última carta termine de darse vuelta. En los demás juegos
    // ya hay una pausa antes de terminar, así que el confeti empieza enseguida.
    static readonly (string escena, float espera)[] Juegos =
    {
        ("Assets/_Scenes/JuegoMemoria.unity", 0.7f),
        ("Assets/_Scenes/JuegoCompletar.unity", 0f),
        ("Assets/_Scenes/JuegoEmociones.unity", 0f),
        ("Assets/_Scenes/JuegoEncajarPiezas.unity", 0f),
    };

    [MenuItem("appTEA/Fin de juego/Agregar confeti")]
    public static void Agregar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (var juego in Juegos)
        {
            var escena = EditorSceneManager.OpenScene(juego.escena);
            var cartel = Object.FindFirstObjectByType<PanelFinJuego>(FindObjectsInactive.Include);
            if (cartel == null)
            {
                Debug.LogError("[Confeti] " + escena.name + " no tiene el cartel de fin de juego.");
                continue;
            }

            GameObject viejo = GameObject.Find("Confeti");
            if (viejo != null) Object.DestroyImmediate(viejo);
            ConfiguradorCompletar.Asignar(cartel, "confeti", ConfiguradorLinea.CrearConfeti());

            var datos = new SerializedObject(cartel);
            datos.FindProperty("esperaConfeti").floatValue = juego.espera;
            datos.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            Debug.Log("[Confeti] Listo: " + escena.name);
        }
    }
}
