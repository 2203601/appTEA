using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tarjetas: en Personalizar (escena Perfiles) agrega una quinta fila, "Tarjetas", copiando la de sonido 46
// unidades más abajo, y baja un poco los botones Guardar y Cancelar para que entre. No mueve nada más.
// Se puede correr más de una vez.
public static class ConfiguradorTarjetas
{
    [MenuItem("appTEA/Tarjetas/Agregar fila de tarjetas en Personalizar")]
    public static void AgregarFilaTarjetas()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Perfiles.unity");
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>(FindObjectsInactive.Include);
        if (pantalla == null) { Debug.LogError("[Tarjetas] No encontré PantallaPerfiles."); return; }

        var datos = new SerializedObject(pantalla);
        SerializedProperty atras = datos.FindProperty("flechasAtras"), adelante = datos.FindProperty("flechasAdelante"),
            opciones = datos.FindProperty("opciones");
        if (atras.arraySize < 4 || adelante.arraySize < 4 || opciones.arraySize < 4)
        {
            Debug.LogError("[Tarjetas] Personalizar no tiene la fila de sonido: corré antes appTEA > Sonido > Agregar fila de sonido en Personalizar.");
            return;
        }
        if (atras.arraySize > 4)
        {
            Debug.Log("[Tarjetas] Personalizar ya tiene la fila de tarjetas.");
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

        Object[] Cinco(SerializedProperty lista, string nombreNuevo)
        {
            var nuevos = new Object[5];
            for (int i = 0; i < 4; i++) nuevos[i] = lista.GetArrayElementAtIndex(i).objectReferenceValue;
            nuevos[4] = Copiar(nuevos[3], nombreNuevo);
            return nuevos;
        }

        var nuevosAtras = Cinco(atras, "AnteriorTarjetas");
        var nuevosAdelante = Cinco(adelante, "SiguienteTarjetas");
        var nuevasOpciones = Cinco(opciones, "OpcionTarjetas");
        ((Text)nuevasOpciones[4]).text = "Tarjetas: Sí";

        // Los botones Guardar y Cancelar bajan una fila
        var guardar = new SerializedObject(pantalla).FindProperty("botonGuardarColores").objectReferenceValue as Button;
        if (guardar != null && guardar.transform.parent != null)
            ((RectTransform)guardar.transform.parent).anchoredPosition += new Vector2(0, -46);

        ConfiguradorPerfiles.Lista(pantalla, "flechasAtras", nuevosAtras);
        ConfiguradorPerfiles.Lista(pantalla, "flechasAdelante", nuevosAdelante);
        ConfiguradorPerfiles.Lista(pantalla, "opciones", nuevasOpciones);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Tarjetas] Listo: Personalizar tiene la fila de tarjetas.");
    }
}
