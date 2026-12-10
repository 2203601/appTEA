using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Dino > Armar armario: arma las escenas Armario y Tienda (cada una con su fondo), conecta
// el botón del armario de la pantalla de inicio, agrega el de la tienda y prepara los dibujos.
// Se puede correr más de una vez (rehace las dos escenas).
public static class ConfiguradorArmario
{
    const string EscenaModelo = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaArmario = "Assets/_Scenes/Armario.unity";
    const string EscenaTienda = "Assets/_Scenes/Tienda.unity";
    const string EscenaColores = "Assets/_Scenes/ColoresIniciales.unity";
    const string EscenaInicio = "Assets/_Scenes/PantallaInicio.unity";
    const string FondoTienda = "Assets/_Sprites/MEMOCARD/fondomemocard.png";
    const string IconoTienda = "Assets/_Sprites/BOTONES/botones_tienda.png";
    const string IconoUsuario = "Assets/_Sprites/BOTONES/botones_usuario.png";
    const int Casillas = 9;

    [MenuItem("appTEA/Dino/Armar armario")]
    public static void Armar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        PrepararDibujos();
        Preparar(IconoTienda);
        CrearEscena(EscenaArmario, false);
        CrearEscena(EscenaTienda, true);
        ConectarBotones();
        AgregarABuild(EscenaArmario);
        AgregarABuild(EscenaTienda);
        EditorSceneManager.OpenScene(EscenaArmario);
    }

    // Dibujos de píxeles: sin suavizado ni compresión, para que no se vean borrosos
    static void PrepararDibujos()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Dino" }))
            Preparar(AssetDatabase.GUIDToAssetPath(guid));
    }

    static void Preparar(string ruta)
    {
        var importador = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importador == null) return;
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.filterMode = FilterMode.Point;
        importador.mipmapEnabled = false;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.alphaIsTransparency = true;
        importador.SaveAndReimport();
    }

    // El dino de la pantalla de inicio y del menú de juegos saluda en un globo (más grande: esas pantallas son más anchas)
    [MenuItem("appTEA/Dino/Agregar saludo del dino en inicio y menu")]
    public static void AgregarSaludos()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Preparar(IconoUsuario);
        foreach (var (ruta, esMenu) in new[] { (EscenaInicio, false), ("Assets/_Scenes/Menu.unity", true) })
        {
            var escena = EditorSceneManager.OpenScene(ruta);
            GameObject canvas = GameObject.Find("Canvas");
            ArreglarBotonUsuario(canvas.transform);
            var saludo = ConfiguradorCuentas.Componente<SaludoDelDino>(canvas);
            var datos = new SerializedObject(saludo);
            datos.FindProperty("esMenu").boolValue = esMenu;
            datos.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
            ConfiguradorPerfiles.DarVoz<SaludoDelDino>(ruta, 1.2f, 340, 96);
        }
        AgregarBotonInicio("Assets/_Scenes/Menu.unity");
        Debug.Log("[Dino] Listo: el dino saluda en el inicio y en el menú.");
    }

    // Botones de la lista de perfiles: pastillas de colores (uno por niño), más altas y con letra más grande
    [MenuItem("appTEA/Dino/Mejorar botones de perfiles")]
    public static void MejorarBotonesDePerfiles()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Perfiles.unity");
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>();
        if (pantalla == null)
        {
            Debug.LogError("[Perfiles] La escena Perfiles no tiene PantallaPerfiles.");
            return;
        }
        var datos = new SerializedObject(pantalla);
        var plantilla = datos.FindProperty("plantilla").objectReferenceValue as Button;
        var lista = datos.FindProperty("lista").objectReferenceValue as RectTransform;
        if (plantilla == null || lista == null) return;

        var todos = AssetDatabase.LoadAllAssetsAtPath("Assets/_Sprites/BOTONES/botones2.png").OfType<Sprite>().ToArray();
        var estilos = new List<Object>();
        foreach (string color in new[] { "azul", "rosa", "verde", "amarillo", "violeta", "naranja" })
        {
            Sprite s = todos.FirstOrDefault(sp => sp.name == "botones2_" + color);
            if (s != null) estilos.Add(s);
        }
        if (estilos.Count == 0)
        {
            Debug.LogError("[Perfiles] No encontré los botones de colores (botones2).");
            return;
        }
        ConfiguradorPerfiles.Lista(pantalla, "estilosDeBoton", estilos.ToArray());

        // Plantilla: pastilla más alta, con la letra grande y oscura
        plantilla.GetComponent<Image>().sprite = (Sprite)estilos[0];
        plantilla.GetComponent<Image>().type = Image.Type.Simple;
        plantilla.GetComponent<Image>().color = Color.white;
        Text texto = plantilla.GetComponentInChildren<Text>(true);
        texto.fontSize = 22;
        texto.resizeTextForBestFit = true;
        texto.resizeTextMinSize = 12;
        texto.resizeTextMaxSize = 22;
        texto.color = new Color(0.1f, 0.1f, 0.2f);
        var medida = ConfiguradorCuentas.Componente<LayoutElement>(plantilla.gameObject);
        medida.preferredHeight = 38;
        medida.minHeight = 30;
        lista.anchoredPosition = new Vector2(185, -24);
        lista.sizeDelta = new Vector2(220, 140);
        lista.GetComponent<VerticalLayoutGroup>().spacing = 8;

        EditorUtility.SetDirty(plantilla);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Botones de la lista mejorados.");
    }

    // El dino de iniciar sesión también saluda (globo del tamaño normal: la pantalla es de 800×600)
    [MenuItem("appTEA/Dino/Agregar saludo del dino en iniciar sesion")]
    public static void AgregarSaludoSesion()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        const string ruta = "Assets/_Scenes/IniciarSesion.unity";
        var escena = EditorSceneManager.OpenScene(ruta);
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null || canvas.transform.Find("Personaje") == null)
        {
            Debug.LogError("[Dino] En IniciarSesion no encontré el Canvas con el dino (Personaje).");
            return;
        }
        var saludo = ConfiguradorCuentas.Componente<SaludoDelDino>(canvas);
        var datos = new SerializedObject(saludo);
        datos.FindProperty("esSesion").boolValue = true;
        datos.FindProperty("esMenu").boolValue = false;
        datos.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        ConfiguradorPerfiles.DarVoz<SaludoDelDino>(ruta);
        Debug.Log("[Dino] Listo: el dino saluda en iniciar sesión.");
    }

    // Ventana de dificultad: panel pastel redondeado (se tiñe con el color de la pantalla) en vez del gris con marco negro
    [MenuItem("appTEA/Dino/Mejorar ventana de dificultad")]
    public static void MejorarVentanaDeDificultad()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        const string ruta = "Assets/_Sprites/BOTONES/panel_ventana.png";
        var importador = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importador == null) { Debug.LogError("[Menu] Falta " + ruta); return; }
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.filterMode = FilterMode.Point;
        importador.mipmapEnabled = false;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.alphaIsTransparency = true;
        importador.spriteBorder = new Vector4(32, 32, 32, 32);   // esquina redondeada completa (8 píxeles del dibujo)
        importador.SaveAndReimport();
        Sprite panel = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);

        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Menu.unity");
        int cambiados = 0;
        foreach (Image imagen in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
        {
            if (imagen.sprite == null || (imagen.sprite.name != "fondomenuexp" && imagen.sprite.name != "panel_ventana")) continue;
            imagen.sprite = panel;
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 0.45f;   // borde y esquinas ~2 veces más gruesos, como los botones
            imagen.color = Color.white;
            EditorUtility.SetDirty(imagen);
            cambiados++;
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Menu] Fondos de la ventana cambiados: " + cambiados);
    }

    // Dificultad con estrellas (1, 2 y 3) y palabras con la misma letra de píxeles; título del juego legible
    [MenuItem("appTEA/Dino/Mejorar textos y dificultad de la ventana")]
    public static void MejorarDificultad()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string[] nombres = { "dificultad_facil", "dificultad_medio", "dificultad_dificil",
                             "dificultad_facil_nombre", "dificultad_medio_nombre", "dificultad_dificil_nombre" };
        foreach (string n in nombres) Preparar("Assets/_Sprites/BOTONES/" + n + ".png");
        Sprite Dibujo(string n) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Sprites/BOTONES/" + n + ".png");

        // Palabras más grandes: el cartel del botón pasa de 97×39 a 150×60
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/General/PrefabBoton.prefab");
        Transform rotulo = null;
        if (prefab != null)
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true)) if (t.name == "Nombre") rotulo = t;
        if (rotulo == null) Debug.LogError("[Menu] No encontré el cartel 'Nombre' en PrefabBoton.");
        if (rotulo != null)
        {
            var rectRotulo = (RectTransform)rotulo;
            rectRotulo.sizeDelta = new Vector2(150, 60);
            rectRotulo.anchoredPosition = new Vector2(rectRotulo.anchoredPosition.x, 110);
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
        }

        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Menu.unity");
        var modal = Object.FindFirstObjectByType<DifficultyModalUI>(FindObjectsInactive.Include);
        if (modal == null) { Debug.LogError("[Menu] No encontré DifficultyModalUI."); return; }
        var datos = new SerializedObject(modal);
        string[] campos = { "iconoFacil", "iconoMedio", "iconoDificil", "nombreFacilSprite", "nombreMedioSprite", "nombreDificilSprite" };
        for (int i = 0; i < campos.Length; i++)
        {
            Sprite dibujo = Dibujo(nombres[i]);
            if (dibujo == null) { Debug.LogError("[Menu] Falta el dibujo " + nombres[i]); return; }
            datos.FindProperty(campos[i]).objectReferenceValue = dibujo;
        }
        datos.ApplyModifiedPropertiesWithoutUndo();

        // Temáticas del memorama (Países, Animales, Comida): mismo dibujo, con la forma de los de dificultad
        var memoria = Resources.Load<GameData>("Juegos/Memoria");
        if (memoria != null)
        {
            var juego = new SerializedObject(memoria);
            SerializedProperty lista = juego.FindProperty("tematicas");
            for (int i = 0; i < lista.arraySize; i++)
            {
                SerializedProperty tema = lista.GetArrayElementAtIndex(i);
                string clave = tema.FindPropertyRelative("nombre").stringValue.ToLowerInvariant();
                string archivo = clave.StartsWith("pa") ? "tematica_paises" : clave.StartsWith("an") ? "tematica_animales" : clave.StartsWith("co") ? "tematica_comida" : null;
                if (archivo == null) continue;
                Preparar("Assets/_Sprites/BOTONES/" + archivo + ".png");
                Preparar("Assets/_Sprites/BOTONES/" + archivo + "_nombre.png");
                tema.FindPropertyRelative("icono").objectReferenceValue = Dibujo(archivo);
                tema.FindPropertyRelative("nombreSprite").objectReferenceValue = Dibujo(archivo + "_nombre");
            }
            juego.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(memoria);
            AssetDatabase.SaveAssets();
        }

        // Más aire entre los botones: las palabras (150 de ancho) ya no se tocan entre sí
        foreach (string nombreContenedor in new[] { "Dificultad", "TematicaContainer" })
        {
            GameObject contenedor = BuscarOculto(nombreContenedor);
            if (contenedor == null || !contenedor.TryGetComponent(out GridLayoutGroup grilla)) continue;
            grilla.cellSize = new Vector2(125, grilla.cellSize.y);
            grilla.spacing = new Vector2(55, grilla.spacing.y);
            EditorUtility.SetDirty(grilla);
        }

        QuitarDecoracion();

        // Título del juego: letra oscura que se ajusta al ancho, un poco más arriba
        if (datos.FindProperty("tituloJuego").objectReferenceValue is Text titulo)
        {
            var rectTitulo = (RectTransform)titulo.transform;
            if (rectTitulo.anchoredPosition.y < 205) rectTitulo.anchoredPosition = new Vector2(rectTitulo.anchoredPosition.x, 215);
            titulo.color = new Color(0.1f, 0.1f, 0.2f);
            titulo.resizeTextForBestFit = true;
            titulo.resizeTextMinSize = 30;
            titulo.resizeTextMaxSize = 80;
            titulo.alignment = TextAnchor.MiddleCenter;
            EditorUtility.SetDirty(titulo);
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Menu] Dificultad y textos de la ventana mejorados.");
    }

    // GameObject.Find no ve los objetos apagados (la ventana de dificultad lo está hasta que se elige un juego)
    static GameObject BuscarOculto(string nombre)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == nombre && t.gameObject.scene.IsValid()) return t.gameObject;
        return null;
    }

    // Tarjetas del carrusel: una pastel por juego, título oscuro que se ajusta, y ícono para los que no tenían
    [MenuItem("appTEA/Dino/Mejorar tarjetas del carrusel")]
    public static void MejorarTarjetas()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Tarjetas" }))
            Preparar(AssetDatabase.GUIDToAssetPath(guid));
        Preparar("Assets/_Sprites/BOTONES/icono_linea.png");
        Preparar("Assets/_Sprites/BOTONES/icono_completar.png");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/General/PrefabJuego.prefab");
        if (prefab == null) { Debug.LogError("[Menu] Falta PrefabJuego."); return; }
        foreach (Text texto in prefab.GetComponentsInChildren<Text>(true))
        {
            texto.color = new Color(0.1f, 0.1f, 0.2f);
            texto.alignment = TextAnchor.MiddleCenter;
            texto.resizeTextForBestFit = true;
            texto.resizeTextMinSize = 14;
            texto.resizeTextMaxSize = 26;
            var rect = (RectTransform)texto.transform;
            rect.sizeDelta = new Vector2(190, 78);
        }
        // Íconos más chicos: entran en el círculo claro con aire alrededor
        foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            if (t.name == "Icono")
            {
                var rectIcono = (RectTransform)t;
                rectIcono.sizeDelta = new Vector2(92, 92);
                rectIcono.anchoredPosition = new Vector2(rectIcono.anchoredPosition.x, -50);   // sobre el círculo, que bajó 12
            }
        EditorUtility.SetDirty(prefab);

        foreach (var (juego, icono) in new[] { ("Juegos/Linea", "icono_linea"), ("Juegos/Completar", "icono_completar") })
        {
            var datos = Resources.Load<GameData>(juego);
            Sprite dibujo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Sprites/BOTONES/" + icono + ".png");
            if (datos == null || dibujo == null) { Debug.LogWarning("[Menu] No pude poner el ícono de " + juego); continue; }
            datos.icono = dibujo;
            EditorUtility.SetDirty(datos);
        }
        var piezas = Resources.Load<GameData>("Juegos/EncajarPiezas");
        if (piezas != null) { piezas.escalaIcono = 0.7f; EditorUtility.SetDirty(piezas); }
        AssetDatabase.SaveAssets();
        Debug.Log("[Menu] Tarjetas del carrusel mejoradas.");
    }

    // La ventana quedó con degradé y sin dibujos: saca los que se hayan agregado antes
    static void QuitarDecoracion()
    {
        GameObject modal = BuscarOculto("PanelModal");
        if (modal == null) return;
        for (int i = modal.transform.childCount - 1; i >= 0; i--)
        {
            Transform hijo = modal.transform.GetChild(i);
            if (hijo.name == "Decoracion" || hijo.name.StartsWith("Deco_")) Object.DestroyImmediate(hijo.gameObject);
        }
    }

    // El botón de usuario (cambiar de niño) era un cuadrado negro: ahora es un botón como los demás, con una persona
    static void ArreglarBotonUsuario(Transform canvas)
    {
        Transform usuario = canvas.Find("Usuario");
        Transform engranaje = canvas.Find("Configuracion");
        Sprite dibujo = AssetDatabase.LoadAssetAtPath<Sprite>(IconoUsuario);
        if (usuario == null || engranaje == null || dibujo == null || !usuario.TryGetComponent(out Image imagen))
        {
            Debug.LogError("[Dino] No pude arreglar el botón de usuario (falta el botón, el engranaje o el dibujo).");
            return;
        }
        imagen.sprite = dibujo;
        imagen.color = Color.white;
        imagen.type = Image.Type.Simple;
        var rect = (RectTransform)usuario;
        var rectEngranaje = (RectTransform)engranaje;
        rect.sizeDelta = rectEngranaje.sizeDelta;   // del mismo tamaño que el engranaje, en el otro extremo
        rect.anchoredPosition = new Vector2(-rectEngranaje.anchoredPosition.x, rectEngranaje.anchoredPosition.y);
        EditorUtility.SetDirty(imagen);
    }

    // Botón "< Volver" abajo a la izquierda del menú de juegos, para regresar a la pantalla de inicio
    static void AgregarBotonInicio(string ruta)
    {
        var escena = EditorSceneManager.OpenScene(ruta);
        GameObject objCanvas = GameObject.Find("Canvas");
        Transform canvas = objCanvas.transform;
        Sprite pastilla = AssetDatabase.LoadAllAssetsAtPath("Assets/_Sprites/BOTONES/botones2.png")
            .OfType<Sprite>().FirstOrDefault(sp => sp.name == "botones2_azul");
        if (pastilla == null)
        {
            Debug.LogError("[Dino] No encontré el dibujo del botón (botones2_azul).");
            return;
        }
        // Se sacan el botón de la casita de antes y el que hubiera de otra corrida
        foreach (string viejo in new[] { "BotonInicio", "BotonVolver" })
        {
            Transform t = canvas.Find(viejo);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        RectTransform rect = ConfiguradorCompletar.CrearRect("BotonVolver", canvas, new Vector2(20, 20), new Vector2(144, 33));
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;   // abajo a la izquierda
        rect.anchoredPosition = new Vector2(40, 0);
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = pastilla;
        var boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        ConfiguradorCompletar.CrearTexto("Texto", rect, "< Volver", Vector2.zero, new Vector2(140, 30), 20, Fuente());
        rect.SetAsLastSibling();   // por encima de todo, para que se pueda tocar
        Conectar(boton, ConfiguradorCuentas.Componente<NavegacionUI>(objCanvas).IrAPantallaInicio);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    // Escena ColoresIniciales: lo primero que se ve al crear un perfil (fondo, intensidad y color del dino)
    [MenuItem("appTEA/Dino/Armar pantalla de colores del perfil nuevo")]
    public static void ArmarColoresIniciales()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (System.IO.File.Exists(EscenaColores)) AssetDatabase.DeleteAsset(EscenaColores);
        AssetDatabase.CopyAsset(EscenaModelo, EscenaColores);
        var escena = EditorSceneManager.OpenScene(EscenaColores);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());
        var recuperar = canvas.GetComponent<RecuperarContrasena>();
        if (recuperar != null) Object.DestroyImmediate(recuperar);

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "¡Hola!";
        titulo.rectTransform.anchoredPosition = new Vector2(185, 166);
        titulo.rectTransform.sizeDelta = new Vector2(360, 46);
        var sobran = canvas.Cast<Transform>()
            .Where(t => t != campoModelo && t != titulo.transform && t.name != "Personaje" && t.name != "Fondo").ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);
        InputField modelo = campoModelo.GetComponent<InputField>();

        var atras = new Button[3];
        var adelante = new Button[3];
        var textos = new Text[3];
        string[] nombres = { "Fondo", "Intensidad", "Dino" };
        var flecha = new Vector2(34, 34);
        for (int i = 0; i < nombres.Length; i++)
        {
            float y = 66 - i * 44;
            atras[i] = ConfiguradorCuentas.Boton(canvas, "Anterior" + nombres[i], "<", new Vector2(48, y), flecha, modelo);
            adelante[i] = ConfiguradorCuentas.Boton(canvas, "Siguiente" + nombres[i], ">", new Vector2(322, y), flecha, modelo);
            // La opción elegida se muestra en un recuadro como el de los botones
            Button caja = ConfiguradorCuentas.Boton(canvas, "Opcion" + nombres[i], nombres[i], new Vector2(185, y),
                new Vector2(228, 34), modelo);
            textos[i] = caja.GetComponentInChildren<Text>();
            Object.DestroyImmediate(caja);   // queda solo el recuadro con el texto
        }

        InputField nombreDino = ConfiguradorProfesionales.Copia(modelo, canvas, "NombreDino", "¿Cómo se llama tu dino?",
            new Vector2(185, 114), 260, InputField.ContentType.Standard, Armario.LargoDelNombre);
        Button guardar = ConfiguradorCuentas.Boton(canvas, "BotonGuardar", "Guardar", new Vector2(125, -76), new Vector2(110, 34), modelo);
        Button masTarde = ConfiguradorCuentas.Boton(canvas, "BotonMasTarde", "Más tarde", new Vector2(245, -76), new Vector2(110, 34), modelo);
        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(185, -122), new Vector2(340, 40));
        Object.DestroyImmediate(campoModelo.gameObject);

        PantallaColoresIniciales pantalla = canvas.gameObject.AddComponent<PantallaColoresIniciales>();
        ConfiguradorCompletar.Asignar(pantalla, "titulo", titulo);
        ConfiguradorCompletar.Asignar(pantalla, "mensaje", mensaje);
        ConfiguradorCompletar.Asignar(pantalla, "nombreDino", nombreDino);
        ConfiguradorCompletar.Asignar(pantalla, "botonGuardar", guardar);
        ConfiguradorCompletar.Asignar(pantalla, "botonMasTarde", masTarde);
        ConfiguradorPerfiles.Lista(pantalla, "flechasAtras", atras);
        ConfiguradorPerfiles.Lista(pantalla, "flechasAdelante", adelante);
        ConfiguradorPerfiles.Lista(pantalla, "opciones", textos);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        ConfiguradorPerfiles.DarVoz<PantallaColoresIniciales>(EscenaColores);
        AgregarABuild(EscenaColores);
        Debug.Log("[Armario] Escena creada: " + EscenaColores);
    }

    static void CrearEscena(string ruta, bool esTienda)
    {
        if (System.IO.File.Exists(ruta)) AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CopyAsset(EscenaModelo, ruta);
        var escena = EditorSceneManager.OpenScene(ruta);
        Transform canvas = GameObject.Find("Canvas").transform;

        // Todo lo propio del ingreso se saca; quedan el fondo, el personaje y el título
        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());
        var recuperar = canvas.GetComponent<RecuperarContrasena>();
        if (recuperar != null) Object.DestroyImmediate(recuperar);

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        if (esTienda)
        {
            GameObject fondo = GameObject.Find("Fondo");
            Sprite dibujo = AssetDatabase.LoadAssetAtPath<Sprite>(FondoTienda);
            if (fondo != null && dibujo != null)
            {
                if (fondo.TryGetComponent(out Image imagenFondo)) imagenFondo.sprite = dibujo;
                else if (fondo.TryGetComponent(out SpriteRenderer render)) render.sprite = dibujo;
            }
        }

        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = esTienda ? "Tienda" : "Mi armario";
        titulo.rectTransform.anchoredPosition = new Vector2(185, 166);
        titulo.rectTransform.sizeDelta = new Vector2(360, 46);
        var sobran = canvas.Cast<Transform>()
            .Where(t => t != campoModelo && t != titulo.transform && t.name != "Personaje" && t.name != "Fondo").ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);
        InputField modelo = campoModelo.GetComponent<InputField>();

        // Pestañas por parte del cuerpo (y colores, que están solo en el armario)
        string[] nombres = esTienda ? new[] { "Cabeza", "Ojos", "Cuerpo" } : new[] { "Cabeza", "Ojos", "Cuerpo", "Colores" };
        var pestañas = new Button[nombres.Length];
        float paso = esTienda ? 105 : 86;
        for (int i = 0; i < nombres.Length; i++)
        {
            var posicion = new Vector2(185 + (i - (nombres.Length - 1) / 2f) * paso, 120);
            pestañas[i] = ConfiguradorCuentas.Boton(canvas, "Pestana" + nombres[i], nombres[i], posicion,
                new Vector2(paso - 6, 34), modelo);
        }

        // Estrellas que tiene, en la tienda
        Text saldo = null;
        if (esTienda)
        {
            var estrella = ConfiguradorCompletar.CrearRect("Estrella", canvas, new Vector2(110, 79), new Vector2(34, 34))
                .gameObject.AddComponent<Image>();
            estrella.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Dino/estrella.png");
            estrella.preserveAspect = true;
            Button cajaSaldo = ConfiguradorCuentas.Boton(canvas, "Saldo", "...", new Vector2(215, 79), new Vector2(160, 32), modelo);
            saldo = cajaSaldo.GetComponentInChildren<Text>();
            Object.DestroyImmediate(cajaSaldo);
        }

        // Tres filas de tres accesorios
        var casillas = new Button[Casillas];
        for (int i = 0; i < Casillas; i++)
        {
            var posicion = new Vector2(80 + (i % 3) * 105, 23 - (i / 3) * 72);
            Button casilla = ConfiguradorCuentas.Boton(canvas, "Casilla" + i, "", posicion, new Vector2(100, 68), modelo);
            Object.DestroyImmediate(casilla.transform.Find("Texto").gameObject);
            var imagen = casilla.GetComponent<Image>();
            imagen.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            imagen.type = Image.Type.Sliced;
            imagen.color = new Color(0.96f, 0.94f, 1f);

            var icono = ConfiguradorCompletar.CrearRect("Icono", casilla.transform, new Vector2(0, 8), new Vector2(84, 42))
                .gameObject.AddComponent<Image>();
            icono.preserveAspect = true;
            icono.raycastTarget = false;
            Text precio = ConfiguradorCompletar.CrearTexto("Precio", casilla.transform, "", new Vector2(0, -23),
                new Vector2(96, 20), 14, Fuente());
            precio.color = new Color(0.16f, 0.16f, 0.28f);
            casillas[i] = casilla;
        }

        Button comprar = ConfiguradorCuentas.Boton(canvas, "BotonComprar", "Comprar", new Vector2(150, -190), new Vector2(140, 34), modelo);
        comprar.gameObject.SetActive(false);

        Button otra = ConfiguradorCuentas.Boton(canvas, "BotonOtra", esTienda ? "Mi armario" : "Ir a la tienda",
            Vector2.zero, new Vector2(120, 30), modelo);
        var esquina = (RectTransform)otra.transform;
        esquina.anchorMin = esquina.anchorMax = esquina.pivot = new Vector2(1, 0);
        esquina.anchoredPosition = new Vector2(-20, 20);

        Button volver = ConfiguradorCuentas.Boton(canvas, "BotonVolver", "Volver", Vector2.zero, new Vector2(110, 30), modelo);
        var rect = (RectTransform)volver.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(20, 20);
        Object.DestroyImmediate(campoModelo.gameObject);

        PantallaArmario pantalla = canvas.gameObject.AddComponent<PantallaArmario>();
        var campos = new Dictionary<string, Object>
        {
            { "botonComprar", comprar }, { "botonVolver", volver }, { "botonOtra", otra },
            { "pestañaCabeza", pestañas[0] }, { "pestañaOjos", pestañas[1] }, { "pestañaCuerpo", pestañas[2] },
        };
        if (esTienda) campos.Add("saldo", saldo);
        else campos.Add("pestañaColores", pestañas[3]);
        foreach (var campo in campos) ConfiguradorCompletar.Asignar(pantalla, campo.Key, campo.Value);
        ConfiguradorPerfiles.Lista(pantalla, "casillas", casillas);
        var datos = new SerializedObject(pantalla);
        datos.FindProperty("esTienda").boolValue = esTienda;
        datos.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        // El globo para que hable (lo mismo que en Perfiles y Ajustes)
        ConfiguradorPerfiles.DarVoz<PantallaArmario>(ruta);
        Debug.Log("[Armario] Escena creada: " + ruta);
    }

    static void ConectarBotones()
    {
        var escena = EditorSceneManager.OpenScene(EscenaInicio);
        GameObject canvas = GameObject.Find("Canvas");
        Button armario = canvas.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "BotonArmario");
        if (armario == null)
        {
            Debug.LogError("[Armario] No encontré BotonArmario en la pantalla de inicio.");
            return;
        }
        armario.gameObject.SetActive(true);
        var navegacion = ConfiguradorCuentas.Componente<NavegacionUI>(canvas);
        Conectar(armario, navegacion.IrAArmario);

        // El de la tienda va arriba del armario, igual pero con una bolsa
        Transform viejo = armario.transform.parent.Find("BotonTienda");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        Button tienda = Object.Instantiate(armario, armario.transform.parent);
        tienda.name = "BotonTienda";
        var rect = (RectTransform)tienda.transform;
        rect.anchoredPosition += new Vector2(0, rect.sizeDelta.y + 15);
        tienda.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconoTienda);
        Conectar(tienda, navegacion.IrATienda);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    static void Conectar(Button boton, UnityEngine.Events.UnityAction accion)
    {
        for (int i = boton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(boton.onClick, i);
        UnityEventTools.AddVoidPersistentListener(boton.onClick, accion);
        EditorUtility.SetDirty(boton);
    }

    static Font Fuente()
    {
        Font fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        return fuente != null ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    static void AgregarABuild(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(e => e.path == ruta)) return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
