using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Sonido: en Personalizar (escena Perfiles) agrega una cuarta fila, "Sonido", copiando la del límite por día 46
// unidades más abajo, y baja un poco los botones Guardar y Cancelar para que entre. No mueve nada más.
// Se puede correr más de una vez.
public static class ConfiguradorSonido
{
    [MenuItem("appTEA/Sonido/Agregar fila de sonido en Personalizar")]
    public static void AgregarFila()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Perfiles.unity");
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>(FindObjectsInactive.Include);
        if (pantalla == null) { Debug.LogError("[Sonido] No encontré PantallaPerfiles."); return; }

        var datos = new SerializedObject(pantalla);
        SerializedProperty atras = datos.FindProperty("flechasAtras"), adelante = datos.FindProperty("flechasAdelante"),
            opciones = datos.FindProperty("opciones");
        if (atras.arraySize < 3 || adelante.arraySize < 3 || opciones.arraySize < 3)
        {
            Debug.LogError("[Sonido] Personalizar no tiene la fila del límite por día: corré antes appTEA > Dino > Agregar limite de tiempo en Personalizar.");
            return;
        }
        if (atras.arraySize > 3)
        {
            Debug.Log("[Sonido] Personalizar ya tiene la fila de sonido.");
            return;
        }

        Object Copiar(Object original, string nombreNuevo)
        {
            var componente = (Component)original;
            Transform raiz = componente.transform;
            if (raiz.name == "Texto" && raiz.parent != null && raiz.parent.name.StartsWith("Opcion")) raiz = raiz.parent;
            GameObject copia = Object.Instantiate(raiz.gameObject, raiz.parent);
            copia.name = nombreNuevo;
            ((RectTransform)copia.transform).anchoredPosition = ((RectTransform)raiz).anchoredPosition + new Vector2(0, -46);
            if (componente is Button)
            {
                var boton = copia.GetComponent<Button>();
                boton.onClick = new Button.ButtonClickedEvent();
                return boton;
            }
            return raiz == componente.transform ? (Object)copia.GetComponent(componente.GetType())
                                                 : copia.transform.Find("Texto").GetComponent(componente.GetType());
        }

        Object[] Cuatro(SerializedProperty lista, string nombreNuevo)
        {
            var nuevos = new Object[4];
            for (int i = 0; i < 3; i++) nuevos[i] = lista.GetArrayElementAtIndex(i).objectReferenceValue;
            nuevos[3] = Copiar(nuevos[2], nombreNuevo);
            return nuevos;
        }

        var nuevosAtras = Cuatro(atras, "AnteriorSonido");
        var nuevosAdelante = Cuatro(adelante, "SiguienteSonido");
        var nuevasOpciones = Cuatro(opciones, "OpcionSonido");
        ((Text)nuevasOpciones[3]).text = "Sonido: Medio";

        // Los botones Guardar y Cancelar bajan una fila
        var guardar = new SerializedObject(pantalla).FindProperty("botonGuardarColores").objectReferenceValue as Button;
        if (guardar != null && guardar.transform.parent != null)
            ((RectTransform)guardar.transform.parent).anchoredPosition += new Vector2(0, -46);

        ConfiguradorPerfiles.Lista(pantalla, "flechasAtras", nuevosAtras);
        ConfiguradorPerfiles.Lista(pantalla, "flechasAdelante", nuevosAdelante);
        ConfiguradorPerfiles.Lista(pantalla, "opciones", nuevasOpciones);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Sonido] Listo: Personalizar tiene la fila de sonido.");
    }
}
