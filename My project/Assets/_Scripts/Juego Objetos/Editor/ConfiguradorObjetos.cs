using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú appTEA > Identificar objetos: crea la escena (a partir de la de Emociones, que no se modifica),
// la agrega a Build Settings y suma el juego al menú. Se puede correr más de una vez.
public static class ConfiguradorObjetos
{
    const string Origen = "Assets/_Scenes/JuegoEmociones.unity";
    const string Escena = "Assets/_Scenes/JuegoObjetos.unity";
    const string Menu = "Assets/_Scenes/Menu.unity";
    const string Seguimiento = "Assets/_Scenes/Seguimiento.unity";
    const string Datos = "Assets/Resources/Juegos/Objetos.asset";
    const string Dibujos = "Assets/Resources/Objetos";

    [MenuItem("appTEA/Identificar objetos/Crear el juego")]
    public static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PrepararDibujos();
        if (!System.IO.File.Exists(Escena)) CrearEscena();
        AgregarABuild();
        CrearDatos();
        AgregarAlMenu();
        AgregarALosReportes();
        Debug.Log("[Objetos] Listo: escena creada y juego agregado al menú y a los reportes.");
    }

    static void PrepararDibujos()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dibujos }))
        {
            var importador = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Single;
            importador.filterMode = FilterMode.Point;
            importador.textureCompression = TextureImporterCompression.Uncompressed;
            importador.SaveAndReimport();
        }
    }

    static void CrearEscena()
    {
        var escena = EditorSceneManager.OpenScene(Origen);
        EditorSceneManager.SaveScene(escena, Escena);   // desde acá se trabaja sobre la copia

        Transform canvas = GameObject.Find("Canvas").transform;
        foreach (string nombre in new[] { "nivelUno", "nivelTres", "Feedback" })
        {
            Transform sobra = canvas.Find(nombre);
            if (sobra != null) Object.DestroyImmediate(sobra.gameObject);
        }

        Transform dino = canvas.Find("Personaje");
        if (dino != null)
        {
            var rect = (RectTransform)dino;
            rect.anchoredPosition = new Vector2(-545, 295);
            rect.localScale = Vector3.one * 0.35f;
        }

        GameObject manager = GameObject.Find("GameManager");
        foreach (MonoBehaviour viejo in manager.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(viejo);
        GameManagerObjetos juego = manager.AddComponent<GameManagerObjetos>();
        ConfiguradorCompletar.Asignar(juego, "canvas", canvas);
        ConfiguradorCompletar.Asignar(juego, "fuente", AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente));
        ConfiguradorCompletar.Asignar(juego, "panelFin", canvas.GetComponentInChildren<PanelFinJuego>(true));
        if (dino != null) ConfiguradorCompletar.Asignar(juego, "personaje", dino.GetComponent<Animator>());

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    static void CrearDatos()
    {
        GameData datos = AssetDatabase.LoadAssetAtPath<GameData>(Datos);
        if (datos == null)
        {
            datos = ScriptableObject.CreateInstance<GameData>();
            AssetDatabase.CreateAsset(datos, Datos);
            datos.gameId = "objetos";
            datos.titulo = "Identificar objetos";
            datos.descripcion = "Busquen por turnos";
            datos.sceneName = "JuegoObjetos";
        }
        if (datos.icono == null) datos.icono = AssetDatabase.LoadAssetAtPath<Sprite>(Dibujos + "/Carpincho.png");
        EditorUtility.SetDirty(datos);
        AssetDatabase.SaveAssets();
    }

    static void AgregarABuild()
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(e => e.path == Escena)) return;
        escenas.Add(new EditorBuildSettingsScene(Escena, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }

    // La grilla de juegos del reporte era de 3 + 2: se copia el último para completar la segunda fila
    static void AgregarALosReportes()
    {
        var escena = EditorSceneManager.OpenScene(Seguimiento);
        PanelReportes panel = Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        if (panel == null)
        {
            Debug.LogError("[Objetos] No encontré los reportes en la escena Seguimiento.");
            return;
        }
        var serializado = new SerializedObject(panel);
        SerializedProperty botones = serializado.FindProperty("botonesJuegos");
        if (botones.arraySize != 5) return;   // ya está el sexto

        var ultimo = (UnityEngine.UI.Button)botones.GetArrayElementAtIndex(4).objectReferenceValue;
        var copia = Object.Instantiate(ultimo, ultimo.transform.parent);
        copia.name = "Juego5";
        copia.GetComponentInChildren<UnityEngine.UI.Text>(true).text = FormatoPanel.NombreJuego(IdsDeJuegos.Objetos.ToString());
        for (int i = 3; i < 6; i++)
        {
            var boton = i < 5 ? (UnityEngine.UI.Button)botones.GetArrayElementAtIndex(i).objectReferenceValue : copia;
            ((RectTransform)boton.transform).anchoredPosition = new Vector2(-204 + (i - 3) * 204, -19);
        }
        botones.arraySize = 6;
        botones.GetArrayElementAtIndex(5).objectReferenceValue = copia;
        serializado.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    static void AgregarAlMenu()
    {
        var escena = EditorSceneManager.OpenScene(Menu);
        // Se carga después de abrir la escena: abrirla descarta de memoria los archivos que no usa
        GameData datos = AssetDatabase.LoadAssetAtPath<GameData>(Datos);
        GamesMenuManager menu = Object.FindFirstObjectByType<GamesMenuManager>(FindObjectsInactive.Include);
        if (menu == null)
        {
            Debug.LogError("[Objetos] No encontré el GamesMenuManager en la escena Menu.");
            return;
        }
        var serializado = new SerializedObject(menu);
        SerializedProperty juegos = serializado.FindProperty("juegos");
        for (int i = juegos.arraySize - 1; i >= 0; i--)
        {
            Object actual = juegos.GetArrayElementAtIndex(i).objectReferenceValue;
            if (actual == datos) return;
            if (actual == null) juegos.DeleteArrayElementAtIndex(i);   // lugares vacíos: rompen el menú
        }
        juegos.arraySize++;
        juegos.GetArrayElementAtIndex(juegos.arraySize - 1).objectReferenceValue = datos;
        serializado.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }
}
