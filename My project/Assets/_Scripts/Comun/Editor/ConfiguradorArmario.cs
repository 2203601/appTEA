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

    // Amancay, el dino de los profesionales: en su pantalla (globo arriba, tarjeta detrás de las opciones y
    // pacientes de colores) y en el seguimiento (chiquito abajo a la izquierda, con el globo al costado)
    [MenuItem("appTEA/Dino/Agregar a Amancay en profesionales")]
    public static void AgregarAmancay()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        const string rutaProfesional = "Assets/_Scenes/Profesional.unity";
        const string rutaSeguimiento = "Assets/_Scenes/Seguimiento.unity";

        // 1. Pantalla del profesional
        ConfiguradorPerfiles.DarVoz<PantallaProfesional>(rutaProfesional);
        var escena = EditorSceneManager.GetActiveScene();
        if (!MarcarAmancay()) return;
        EmbellecerProfesional();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        // 2. Seguimiento: se copia el dino de la pantalla del profesional
        escena = EditorSceneManager.OpenScene(rutaSeguimiento);
        var pantalla = Object.FindFirstObjectByType<PantallaSeguimiento>();
        if (pantalla == null) { Debug.LogError("[Dino] Seguimiento no tiene PantallaSeguimiento."); return; }
        Transform canvas = pantalla.transform;
        if (canvas.Find("Personaje") == null)
        {
            var origen = EditorSceneManager.OpenScene(rutaProfesional, OpenSceneMode.Additive);
            Transform modelo = null;
            foreach (GameObject raiz in origen.GetRootGameObjects())
                if (modelo == null) modelo = raiz.transform.Find("Personaje");
            if (modelo == null) { Debug.LogError("[Dino] No encontré el dino de Profesional para copiarlo."); return; }
            GameObject copia = Object.Instantiate(modelo.gameObject, canvas);
            copia.name = "Personaje";
            EditorSceneManager.CloseScene(origen, true);
        }
        EmbellecerSeguimiento(canvas);
        var dino = (RectTransform)canvas.Find("Personaje");
        dino.anchorMin = dino.anchorMax = new Vector2(0.5f, 0.5f);
        dino.sizeDelta = new Vector2(62, 58);
        dino.anchoredPosition = new Vector2(-366, -196);
        dino.localScale = Vector3.one;
        dino.SetAsLastSibling();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        const float ancho = 560, alto = 46;
        ConfiguradorPerfiles.DarVoz<PantallaSeguimiento>(rutaSeguimiento, 1, ancho, alto);
        escena = EditorSceneManager.GetActiveScene();
        canvas = Object.FindFirstObjectByType<PantallaSeguimiento>().transform;
        dino = (RectTransform)canvas.Find("Personaje");
        var globo = (RectTransform)canvas.Find("GloboDino");
        if (globo != null)
        {
            // Al costado del dino, con el piquito apuntando hacia él
            globo.anchoredPosition = new Vector2(dino.anchoredPosition.x + dino.sizeDelta.x / 2 + 14 + ancho / 2, dino.anchoredPosition.y);
            var pico = (RectTransform)globo.Find("Pico");
            if (pico != null) pico.anchoredPosition = new Vector2(-ancho / 2, 0);
        }
        if (!MarcarAmancay()) return;
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Dino] Listo: Amancay acompaña a los profesionales.");
    }

    static bool MarcarAmancay()
    {
        var dino = Object.FindFirstObjectByType<DinoQueResponde>(FindObjectsInactive.Include);
        if (dino == null) { Debug.LogError("[Dino] No quedó el dino de Amancay en la escena."); return false; }
        var datos = new SerializedObject(dino);
        datos.FindProperty("esAmancay").boolValue = true;
        datos.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    static Sprite PanelProfesional()
    {
        const string ruta = "Assets/_Sprites/BOTONES/panel_profesional.png";
        Preparar(ruta);
        var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
        importador.spriteBorder = new Vector4(32, 32, 32, 32);
        importador.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // Solo colores (no mueve nada): pasa profesional y seguimiento a la gama del fondo, verde salvia y agua
    [MenuItem("appTEA/Dino/Colores originales en profesionales")]
    public static void ColoresOriginales()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Sprite panel = PanelProfesional();
        var filas = FilasQueCombinan();
        const string rutaCinta = "Assets/_Sprites/BOTONES/cinta_profesional.png";
        Preparar(rutaCinta);
        var importador = (TextureImporter)AssetImporter.GetAtPath(rutaCinta);
        importador.spriteBorder = new Vector4(16, 16, 16, 16);
        importador.SaveAndReimport();
        Sprite cinta = AssetDatabase.LoadAssetAtPath<Sprite>(rutaCinta);
        Sprite verde = AssetDatabase.LoadAllAssetsAtPath("Assets/_Sprites/BOTONES/botones2.png").OfType<Sprite>()
            .FirstOrDefault(sp => sp.name == "botones2_verde");
        var globo = new Color(0.92f, 0.95f, 0.9f);   // crema verdoso, como la tarjeta

        foreach (string ruta in new[] { "Assets/_Scenes/Profesional.unity", "Assets/_Scenes/Seguimiento.unity" })
        {
            var escena = EditorSceneManager.OpenScene(ruta);
            foreach (Image imagen in Object.FindObjectsByType<Image>(FindObjectsInactive.Include))
            {
                string nombre = imagen.sprite != null ? imagen.sprite.name : "";
                if (nombre == "panel_ventana") imagen.sprite = panel;
                else if (nombre == "cinta_titulo") imagen.sprite = cinta;
                else if (nombre == "fila_violeta") imagen.sprite = filas[0];
                else if (nombre == "fila_azul") imagen.sprite = filas[1];
                else if (nombre == "botones2_violeta" && verde != null) imagen.sprite = verde;
                else if (imagen.transform.parent != null && imagen.transform.parent.name == "GloboDino") imagen.color = globo;
                // Ayuda y armado de reportes: la tarjeta blanca y los globos lila pasan a la gama del fondo
                else if (imagen.name == "Tarjeta" && !nombre.StartsWith("panel_"))
                {
                    imagen.sprite = panel;
                    imagen.type = Image.Type.Sliced;
                    imagen.pixelsPerUnitMultiplier = 0.7f;
                    imagen.color = Color.white;
                }
                else if (imagen.name == "Globo") imagen.color = globo;
                else if (imagen.name == "Manija") imagen.color = new Color(0.39f, 0.57f, 0.53f);   // la barrita para bajar el texto
                else continue;
                EditorUtility.SetDirty(imagen);
            }
            foreach (MonoBehaviour panelConGrafico in new MonoBehaviour[]
                     { Object.FindFirstObjectByType<PanelEvolucion>(FindObjectsInactive.Include), Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include) })
            {
                if (panelConGrafico == null) continue;
                var datos = new SerializedObject(panelConGrafico);
                SerializedProperty barras = datos.FindProperty("colorBarras");
                if (barras == null) continue;
                barras.colorValue = new Color(0.37f, 0.61f, 0.55f);
                datos.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }
        Debug.Log("[Colores] Listo: profesional y seguimiento con la gama del fondo.");
    }

    // Verde salvia y agua, alternados (la gama del fondo de estas pantallas): combinan con la tarjeta y con el globo
    static Sprite[] FilasQueCombinan()
    {
        string[] nombres = { "salvia", "agua" };
        var filas = new Sprite[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
        {
            string ruta = "Assets/_Sprites/BOTONES/fila_" + nombres[i] + ".png";
            Preparar(ruta);
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.spriteBorder = new Vector4(12, 12, 12, 12);
            importador.SaveAndReimport();
            filas[i] = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        }
        return filas;
    }

    // Seguimiento: tarjeta pastel detrás del contenido, filas que combinan y textos oscuros
    static void EmbellecerSeguimiento(Transform canvas)
    {
        Transform caja = canvas.Find("Caja");
        Transform vieja = canvas.Find("Tarjeta");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
        Sprite panel = PanelProfesional();
        if (panel != null && caja != null)
        {
            var tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)tarjeta.transform;
            rect.SetParent(canvas, false);
            var rectCaja = (RectTransform)caja;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = rectCaja.anchoredPosition;
            rect.sizeDelta = rectCaja.sizeDelta + new Vector2(24, 16);   // justa: deja lugar abajo para Amancay
            rect.SetSiblingIndex(caja.GetSiblingIndex());   // detrás del contenido
            var imagen = tarjeta.GetComponent<Image>();
            imagen.sprite = panel;
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 0.7f;          // borde más fino
            imagen.raycastTarget = false;
        }

        // La caja blanca de antes tapaba la tarjeta: queda transparente
        if (caja != null && caja.TryGetComponent(out Image blanca)) { blanca.color = new Color(1, 1, 1, 0); EditorUtility.SetDirty(blanca); }
        PintarBotones(canvas, null);
        foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
            if (t.name == "Titulo" && t.TryGetComponent(out Text titulo)) { titulo.color = new Color(0.1f, 0.1f, 0.2f); EditorUtility.SetDirty(titulo); }
    }

    // Botones y filas en dos tonos que combinan: los botones comunes, pastilla lila; los muy anchos (filas,
    // filtros, campos), la pastilla que se estira sin deformarse. Las filas de pacientes alternan lila y azul.
    static void PintarBotones(Transform canvas, Sprite[] filasPacientes)
    {
        var filas = FilasQueCombinan();
        Sprite lila = AssetDatabase.LoadAllAssetsAtPath("Assets/_Sprites/BOTONES/botones2.png").OfType<Sprite>()
            .FirstOrDefault(sp => sp.name == "botones2_verde");   // el verde original de estas pantallas
        foreach (Image imagen in canvas.GetComponentsInChildren<Image>(true))
        {
            if (imagen.sprite == null) continue;
            string nombre = imagen.sprite.name;
            if (!nombre.StartsWith("botones2") && !nombre.StartsWith("fila_")) continue;
            var rect = imagen.rectTransform;
            bool esPaciente = imagen.name.StartsWith("Paciente") && imagen.name.Length == 9 && char.IsDigit(imagen.name[8]);
            if (esPaciente && filasPacientes != null)
                imagen.sprite = filasPacientes[(imagen.name[8] - '0') % filasPacientes.Length];
            else if (rect.sizeDelta.y > 0 && rect.sizeDelta.x / rect.sizeDelta.y > 6)
                imagen.sprite = filas[0];
            else if (lila != null)
            {
                imagen.sprite = lila;
                imagen.type = Image.Type.Simple;
                imagen.color = Color.white;
                EditorUtility.SetDirty(imagen);
                continue;
            }
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 1;
            imagen.color = Color.white;
            EditorUtility.SetDirty(imagen);
        }
    }

    // Tarjeta pastel detrás de la columna de la derecha, pacientes como pastillas de colores y textos oscuros
    static void EmbellecerProfesional()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;
        Transform personaje = canvas.transform.Find("Personaje");
        Transform vieja = canvas.transform.Find("Tarjeta");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);

        Sprite panel = PanelProfesional();
        if (panel != null)
        {
            var tarjeta = new GameObject("Tarjeta", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)tarjeta.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(187, -15);
            rect.sizeDelta = new Vector2(370, 330);
            if (personaje != null) rect.SetSiblingIndex(personaje.GetSiblingIndex());   // detrás del dino y de todo lo demás
            var imagen = tarjeta.GetComponent<Image>();
            imagen.sprite = panel;
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 0.7f;
            imagen.raycastTarget = false;
        }

        // Pastillas propias que se estiran sin deformarse (las de botones2 se aplastaban en filas tan anchas)
        var filas = FilasQueCombinan();

        var oscuro = new Color(0.1f, 0.1f, 0.2f);
        foreach (Transform t in canvas.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Paciente") && t.name.Length == 9 && char.IsDigit(t.name[8]) && t.TryGetComponent(out Image fondo))
            {
                Sprite s = filas[(t.name[8] - '0') % filas.Length];
                if (s != null) { fondo.sprite = s; fondo.type = Image.Type.Sliced; fondo.pixelsPerUnitMultiplier = 1; fondo.color = Color.white; }
                var fila = (RectTransform)t;
                fila.sizeDelta = new Vector2(260, 28);   // más chicas, dentro de la tarjeta
                fila.anchoredPosition = new Vector2(fila.anchoredPosition.x, 57 - 34 * (t.name[8] - '0'));   // separadas del título
                foreach (Text texto in t.GetComponentsInChildren<Text>(true)) texto.color = oscuro;
                EditorUtility.SetDirty(fondo);
            }
            if ((t.name == "Titulo" || t.name == "Datos" || t.name == "Estado" || t.name == "Instruccion" || t.name == "Pacientes" || t.name == "Explicacion")
                && t.TryGetComponent(out Text letra))
            {
                letra.color = oscuro;
                EditorUtility.SetDirty(letra);
            }
        }
        PintarBotones(canvas.transform, filas);   // los botones combinan con las filas
    }

    // Títulos de profesional y seguimiento: van en una cinta lila sobre el borde de arriba de la tarjeta, con letra
    // blanca y contorno oscuro. Toma la tarjeta donde esté (respeta lo que se haya movido a mano).
    [MenuItem("appTEA/Dino/Mejorar titulos de profesionales")]
    public static void MejorarTitulos()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        const string ruta = "Assets/_Sprites/BOTONES/cinta_profesional.png";
        Preparar(ruta);
        var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
        importador.spriteBorder = new Vector4(16, 16, 16, 16);
        importador.SaveAndReimport();
        Sprite cinta = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        Font fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);

        foreach (var (escenaRuta, anchoCinta) in new[] { ("Assets/_Scenes/Profesional.unity", 330f), ("Assets/_Scenes/Seguimiento.unity", 460f) })
        {
            var escena = EditorSceneManager.OpenScene(escenaRuta);
            GameObject canvas = GameObject.Find("Canvas");
            Transform titulo = canvas != null ? canvas.transform.Find("Titulo") : null;
            Transform tarjeta = null;
            if (canvas != null)
                foreach (Transform hijo in canvas.transform)
                    if (hijo.name == "Tarjeta" && hijo.TryGetComponent(out Image img) && img.sprite != null
                        && (img.sprite.name == "panel_ventana" || img.sprite.name == "panel_profesional")) tarjeta = hijo;
            if (titulo == null || tarjeta == null || !titulo.TryGetComponent(out Text texto))
            {
                Debug.LogError("[Titulos] En " + escena.name + " no encontré el Titulo o la Tarjeta.");
                continue;
            }
            var rectTarjeta = (RectTransform)tarjeta;
            float arriba = rectTarjeta.anchoredPosition.y + rectTarjeta.sizeDelta.y / 2;
            var lugar = new Vector2(rectTarjeta.anchoredPosition.x, arriba + 4);   // montada sobre el borde de arriba

            Transform vieja = canvas.transform.Find("CintaTitulo");
            if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
            var objeto = new GameObject("CintaTitulo", typeof(RectTransform), typeof(Image));
            var rectCinta = (RectTransform)objeto.transform;
            rectCinta.SetParent(canvas.transform, false);
            rectCinta.anchorMin = rectCinta.anchorMax = new Vector2(0.5f, 0.5f);
            rectCinta.anchoredPosition = lugar;
            rectCinta.sizeDelta = new Vector2(Mathf.Min(anchoCinta, rectTarjeta.sizeDelta.x - 30), 48);
            rectCinta.SetSiblingIndex(tarjeta.GetSiblingIndex() + 1);
            var imagen = objeto.GetComponent<Image>();
            imagen.sprite = cinta;
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 1;
            imagen.raycastTarget = false;

            var rectTitulo = (RectTransform)titulo;
            rectTitulo.anchoredPosition = lugar + new Vector2(0, 2);
            rectTitulo.sizeDelta = rectCinta.sizeDelta - new Vector2(36, 10);
            titulo.SetSiblingIndex(objeto.transform.GetSiblingIndex() + 1);
            if (fuente != null) texto.font = fuente;
            texto.color = Color.white;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.resizeTextForBestFit = true;
            texto.resizeTextMinSize = 14;
            texto.resizeTextMaxSize = 28;
            texto.fontSize = 28;
            var contorno = ConfiguradorCuentas.Componente<Outline>(titulo.gameObject);
            contorno.effectColor = new Color(0.16f, 0.12f, 0.3f, 1f);
            contorno.effectDistance = new Vector2(2, -2);
            EditorUtility.SetDirty(texto);

            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }
        Debug.Log("[Titulos] Listo: títulos en cinta en profesional y seguimiento.");
    }

    // Seguimiento: la tarjeta se alarga hacia abajo y Amancay con su globo quedan adentro, en una franja
    // debajo de los botones. Toma la tarjeta donde esté; solo cambia la altura de la tarjeta y el lugar del dino.
    [MenuItem("appTEA/Dino/Amancay dentro de la tarjeta del seguimiento")]
    public static void AmancayDentroDelSeguimiento()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Seguimiento.unity");
        GameObject canvas = GameObject.Find("Canvas");
        RectTransform tarjeta = null;
        if (canvas != null)
            foreach (Transform hijo in canvas.transform)
                if (hijo.name == "Tarjeta" && hijo.TryGetComponent(out Image img) && img.sprite != null && img.sprite.name.StartsWith("panel_")) tarjeta = (RectTransform)hijo;
        var dino = canvas != null ? canvas.transform.Find("Personaje") as RectTransform : null;
        var globo = canvas != null ? canvas.transform.Find("GloboDino") as RectTransform : null;
        if (tarjeta == null || dino == null || globo == null)
        {
            Debug.LogError("[Dino] En Seguimiento falta la Tarjeta, el dino o su globo.");
            return;
        }

        // El contenido (cada panel y la caja) se achica al 90 % y sube un poco: deja una franja abajo para Amancay
        foreach (string nombre in new[] { "Caja", "PanelClave", "PanelHistorial", "PanelDetalle", "PanelEvolucion", "PanelReportes" })
        {
            var panel = canvas.transform.Find(nombre) as RectTransform;
            if (panel == null) continue;
            panel.localScale = Vector3.one * 0.9f;
            if (nombre != "Caja") panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, 6);
        }

        // La tarjeta: el borde de arriba queda igual y el de abajo no pasa del dibujo del fondo (termina en -195)
        const float abajo = -190, franja = -157;   // los botones ahora terminan en -126
        float arriba = tarjeta.anchoredPosition.y + tarjeta.sizeDelta.y / 2;
        tarjeta.sizeDelta = new Vector2(tarjeta.sizeDelta.x, arriba - abajo);
        tarjeta.anchoredPosition = new Vector2(tarjeta.anchoredPosition.x, (arriba + abajo) / 2);

        // Amancay a la izquierda de la franja y el globo a su lado, todo adentro del borde
        float izquierda = tarjeta.anchoredPosition.x - tarjeta.sizeDelta.x / 2 + 24;
        float derecha = tarjeta.anchoredPosition.x + tarjeta.sizeDelta.x / 2 - 24;
        dino.sizeDelta = new Vector2(50, 47);
        dino.anchoredPosition = new Vector2(izquierda + 30, franja);
        float ancho = derecha - (izquierda + 60 + 16), alto = 40;
        globo.sizeDelta = new Vector2(ancho, alto);
        globo.localScale = Vector3.one;
        globo.anchoredPosition = new Vector2(izquierda + 60 + 16 + ancho / 2, franja);
        foreach (Transform parte in globo)
        {
            var rect = (RectTransform)parte;
            if (parte.name == "Caja") rect.sizeDelta = new Vector2(ancho, alto);
            if (parte.name == "Pico") rect.anchoredPosition = new Vector2(-ancho / 2, 0);
        }
        foreach (Text texto in globo.GetComponentsInChildren<Text>(true))
        {
            texto.rectTransform.sizeDelta = new Vector2(ancho - 20, alto - 6);
            texto.resizeTextMaxSize = 18;
            EditorUtility.SetDirty(texto);
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Dino] Listo: Amancay dentro de la tarjeta del seguimiento.");
    }

    // Letras más claras en profesional y seguimiento: la fuente de píxeles se dibuja nítida (sin suavizar), los
    // textos de filas y botones son más grandes y todos van en un verde muy oscuro que combina con el fondo.
    // No mueve nada.
    [MenuItem("appTEA/Dino/Mejorar letras de profesionales")]
    public static void MejorarLetras()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetImporter.GetAtPath(ConfiguradorPausa.RutaFuente) is TrueTypeFontImporter letra
            && letra.fontRenderingMode != FontRenderingMode.HintedRaster)
        {
            letra.fontRenderingMode = FontRenderingMode.HintedRaster;   // bordes duros, como el resto del pixel art
            letra.SaveAndReimport();
        }
        var oscuro = new Color(0.1f, 0.18f, 0.15f);
        foreach (string ruta in new[] { "Assets/_Scenes/Profesional.unity", "Assets/_Scenes/Seguimiento.unity" })
        {
            var escena = EditorSceneManager.OpenScene(ruta);
            foreach (Text texto in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
            {
                Transform t = texto.transform;
                if (t.name == "Titulo")
                {
                    if (t.TryGetComponent(out Outline contorno)) contorno.effectColor = new Color(0.1f, 0.2f, 0.18f);
                    continue;
                }
                if (t.GetComponentInParent<DinoQueResponde>(true) != null || (t.parent != null && t.parent.parent != null && t.parent.parent.name == "GloboDino"))
                    continue;   // el globo de Amancay ya está bien
                float alto = texto.rectTransform.rect.height;
                if (alto < 22) continue;   // números de los gráficos y fechas chiquitas: quedan como están
                bool enBoton = t.GetComponentInParent<Button>(true) != null || t.GetComponentInParent<InputField>(true) != null;
                int tope = enBoton ? 18 : Mathf.Max(texto.fontSize, 17);
                texto.resizeTextForBestFit = true;
                texto.resizeTextMinSize = 11;
                texto.resizeTextMaxSize = tope;
                texto.fontSize = tope;
                if (t.GetComponentInParent<InputField>(true) == null || t.name != "Placeholder") texto.color = oscuro;
                EditorUtility.SetDirty(texto);
            }
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena);
        }
        Debug.Log("[Letras] Listo: letras más claras en profesional y seguimiento.");
    }

    // El dino de la ayuda y del armado de reportes, más grande (se corre un poco a la izquierda para no tapar el globo)
    [MenuItem("appTEA/Dino/Dino mas grande en reportes")]
    public static void DinoMasGrandeEnReportes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Seguimiento.unity");
        var reportes = Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        if (reportes == null) { Debug.LogError("[Dino] No encontré PanelReportes."); return; }
        int cambiados = 0;
        foreach (Transform t in reportes.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Dino") continue;
            var rect = (RectTransform)t;
            if (rect.localScale.x < 1.3f)
            {
                rect.localScale = Vector3.one * 1.35f;
                rect.anchoredPosition += new Vector2(-18, 0);
            }
            cambiados++;
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Dino] Dinos de reportes agrandados: " + cambiados);
    }

    // Reporte nuevo: una fila de botones para elegir los juegos (encendido = entra en el reporte). Sube las fechas y
    // achica el dino y su globo para que todo entre. Se puede correr más de una vez.
    [MenuItem("appTEA/Dino/Elegir juegos en reportes")]
    public static void ElegirJuegosEnReportes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Seguimiento.unity");
        var reportes = Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        if (reportes == null) { Debug.LogError("[Reportes] No encontré PanelReportes."); return; }
        var datos = new SerializedObject(reportes);
        var nuevo = (datos.FindProperty("panelNuevo").objectReferenceValue as GameObject)?.transform;
        var modelo = datos.FindProperty("botonCancelar").objectReferenceValue as Button;
        if (nuevo == null || modelo == null) { Debug.LogError("[Reportes] Falta el panel Nuevo o su botón Atrás."); return; }

        void Mover(string nombre, float y)
        {
            var rect = nuevo.Find(nombre) as RectTransform;
            if (rect != null) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }
        Mover("TextoDesde", 112); Mover("Desde", 112);
        Mover("TextoHasta", 76); Mover("Hasta", 76);

        // Fila de juegos
        Transform vieja = nuevo.Find("Juegos");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
        // Una grilla de 3 + 2 casillas grandes, cada una con su cuadradito que se tilda
        RectTransform fila = ConfiguradorCompletar.CrearRect("Juegos", nuevo, new Vector2(0, 22), new Vector2(620, 70));
        var filas = FilasQueCombinan();
        var botones = new Object[Reportes.Elegibles.Count];
        for (int i = 0; i < botones.Length; i++)
        {
            GameObject copia = Object.Instantiate(modelo.gameObject, fila);
            copia.name = "Juego" + i;
            var rect = (RectTransform)copia.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(196, 30);
            int columna = i < 3 ? i : i - 3;
            rect.anchoredPosition = i < 3 ? new Vector2(-204 + columna * 204, 17) : new Vector2(-102 + columna * 204, -19);
            var boton = copia.GetComponent<Button>();
            boton.onClick = new Button.ButtonClickedEvent();   // sin el "Atrás" del modelo
            var imagen = copia.GetComponent<Image>();
            imagen.sprite = filas[0];
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 1;
            Text texto = copia.GetComponentInChildren<Text>(true);
            texto.text = FormatoPanel.NombreJuego(Reportes.Elegibles[i].ToString());
            var textoRect = texto.rectTransform;
            textoRect.anchorMin = Vector2.zero; textoRect.anchorMax = Vector2.one;
            textoRect.offsetMin = new Vector2(34, 2); textoRect.offsetMax = new Vector2(-8, -2);
            texto.alignment = TextAnchor.MiddleLeft;
            texto.resizeTextForBestFit = true;
            texto.resizeTextMinSize = 10;
            texto.resizeTextMaxSize = 16;

            // La casilla: cuadrado claro con borde, y adentro el tilde (un cuadrado oscuro) si está elegido
            RectTransform casilla = ConfiguradorCompletar.CrearRect("Casilla", rect, Vector2.zero, new Vector2(18, 18));
            casilla.anchorMin = casilla.anchorMax = new Vector2(0, 0.5f);
            casilla.anchoredPosition = new Vector2(18, 0);
            var fondoCasilla = casilla.gameObject.AddComponent<Image>();
            fondoCasilla.color = new Color(0.97f, 0.98f, 0.95f);
            fondoCasilla.raycastTarget = false;
            var bordeCasilla = casilla.gameObject.AddComponent<Outline>();
            bordeCasilla.effectColor = new Color(0.1f, 0.2f, 0.18f);
            bordeCasilla.effectDistance = new Vector2(2, -2);
            RectTransform tilde = ConfiguradorCompletar.CrearRect("Tilde", casilla, Vector2.zero, new Vector2(10, 10));
            var imagenTilde = tilde.gameObject.AddComponent<Image>();
            imagenTilde.color = new Color(0.18f, 0.42f, 0.37f);
            imagenTilde.raycastTarget = false;
            botones[i] = boton;
        }
        ConfiguradorPerfiles.Lista(reportes, "botonesJuegos", botones);

        // El dino y su globo, debajo de los juegos
        Transform grupo = nuevo.Find("DinoHablando");
        if (grupo != null)
        {
            if (grupo.Find("Dino") is RectTransform dino) { dino.localScale = Vector3.one; dino.sizeDelta = new Vector2(96, 96); dino.anchoredPosition = new Vector2(-250, -78); }
            if (grupo.Find("Globo") is RectTransform globo)
            {
                globo.anchoredPosition = new Vector2(60, -78);
                globo.sizeDelta = new Vector2(500, 68);
                if (globo.Find("Texto") is RectTransform texto) texto.sizeDelta = new Vector2(476, 56);
            }
            if (grupo.Find("Pico") is RectTransform pico) pico.anchoredPosition = new Vector2(60 - 250, -78);
            foreach (Text texto in grupo.GetComponentsInChildren<Text>(true))
                if (texto.text.StartsWith("¡Hola!")) { texto.text = ExplicacionMetricas.Reporte; EditorUtility.SetDirty(texto); }
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Reportes] Listo: se pueden elegir los juegos del reporte.");
    }

    // El reporte, de otra forma: arriba el período y tres cifras grandes (partidas, tiempo, aciertos); en el medio el
    // juego y la métrica; abajo el gráfico en su tarjeta y, al lado, la comparación destacada. Se puede correr de nuevo.
    [MenuItem("appTEA/Dino/Nuevo diseno del reporte")]
    public static void NuevoDisenoDelReporte()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Seguimiento.unity");
        var reportes = Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        if (reportes == null) { Debug.LogError("[Reportes] No encontré PanelReportes."); return; }
        var datos = new SerializedObject(reportes);
        var ver = (datos.FindProperty("panelVer").objectReferenceValue as GameObject)?.transform;
        if (ver == null) { Debug.LogError("[Reportes] Falta el panel Ver."); return; }
        var fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        var oscuro = new Color(0.1f, 0.18f, 0.15f);
        var crema = new Color(0.97f, 0.98f, 0.95f);
        var filas = FilasQueCombinan();

        foreach (string vieja in new[] { "Cifras", "TarjetaGrafico", "TarjetaComparacion" })
        {
            Transform t = ver.Find(vieja);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        RectTransform Ubicar(string nombre, float x, float y, float ancho, float alto)
        {
            var rect = ver.Find(nombre) as RectTransform;
            if (rect == null) { Debug.LogWarning("[Reportes] No encontré " + nombre); return null; }
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(ancho, alto);
            return rect;
        }
        Text Letra(RectTransform rect, int tamano, TextAnchor alineado, bool negrita = false)
        {
            if (rect == null) return null;
            Text texto = rect.GetComponent<Text>();
            if (texto == null) return null;
            texto.resizeTextForBestFit = false;
            texto.fontSize = tamano;
            texto.alignment = alineado;
            texto.color = oscuro;
            texto.supportRichText = true;
            texto.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
            return texto;
        }
        Image Tarjeta(string nombre, Vector2 lugar, Vector2 tamano, Sprite dibujo, Color color)
        {
            RectTransform rect = ConfiguradorCompletar.CrearRect(nombre, ver, lugar, tamano);
            rect.SetAsFirstSibling();   // detrás de los textos
            var imagen = rect.gameObject.AddComponent<Image>();
            imagen.sprite = dibujo;
            imagen.type = Image.Type.Sliced;
            imagen.pixelsPerUnitMultiplier = 1;
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen;
        }

        // Arriba: el período y las tres cifras
        Letra(Ubicar("Resumen", 0, 120, 620, 22), 16, TextAnchor.MiddleCenter, true);
        RectTransform grupo = ConfiguradorCompletar.CrearRect("Cifras", ver, new Vector2(0, 84), new Vector2(620, 52));
        var textos = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            RectTransform caja = ConfiguradorCompletar.CrearRect("Cifra" + i, grupo, new Vector2(-206 + i * 206, 0), new Vector2(196, 56));
            var fondo = caja.gameObject.AddComponent<Image>();
            fondo.sprite = filas[1];
            fondo.type = Image.Type.Sliced;
            fondo.pixelsPerUnitMultiplier = 1;
            fondo.raycastTarget = false;
            Text texto = ConfiguradorCompletar.CrearTexto("Texto", caja, "", Vector2.zero, new Vector2(186, 52), 13, fuente);
            texto.alignment = TextAnchor.MiddleCenter;
            texto.color = oscuro;
            texto.supportRichText = true;
            texto.lineSpacing = 0.85f;
            texto.resizeTextForBestFit = false;
            textos[i] = texto;
        }
        ConfiguradorPerfiles.Lista(reportes, "cifras", textos);

        // El juego y qué se mira, y los promedios de ese juego
        Ubicar("BotonJuego", -152, 40, 296, 30);
        Ubicar("BotonMetrica", 152, 40, 296, 30);
        Letra(Ubicar("Datos", 0, 8, 620, 32), 13, TextAnchor.MiddleCenter);

        // Gráfico en su tarjeta, a la izquierda
        Tarjeta("TarjetaGrafico", new Vector2(-104, -62), new Vector2(412, 92), PanelProfesional(), crema)
            .pixelsPerUnitMultiplier = 2;   // borde más finito, la tarjeta es baja
        Ubicar("Grafico", -96, -54, 370, 62);
        Letra(Ubicar("Maximo", -296, -24, 30, 16), 11, TextAnchor.MiddleRight, true);
        Letra(Ubicar("Primera", -220, -98, 120, 14), 11, TextAnchor.MiddleLeft);
        Letra(Ubicar("Ultima", 30, -98, 120, 14), 11, TextAnchor.MiddleRight);

        // La comparación, destacada a la derecha
        Tarjeta("TarjetaComparacion", new Vector2(206, -62), new Vector2(196, 92), filas[0], Color.white);
        Text comparacion = Letra(Ubicar("Comparacion", 206, -62, 180, 82), 14, TextAnchor.MiddleCenter);
        if (comparacion != null)
        {
            comparacion.resizeTextForBestFit = true;
            comparacion.resizeTextMinSize = 9;
            comparacion.resizeTextMaxSize = 14;
        }

        // Observación y botones, abajo
        Ubicar("Observaciones", 0, -126, 600, 26);
        Letra(Ubicar("Nota", 0, -126, 610, 26), 12, TextAnchor.MiddleCenter);

        // Los botones bajan un poco: abajo sobraba lugar
        foreach (string boton in new[] { "BotonCerrar", "BotonComoSeMide", "BotonGuardar", "BotonCompartir" })
            if (ver.Find(boton) is RectTransform rect) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -158);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Reportes] Listo: nuevo diseño del reporte.");
    }

    // Cumpleaños: agrega el confeti a la pantalla de inicio y lo conecta al saludo del dino. No mueve nada más.
    [MenuItem("appTEA/Dino/Agregar cumpleanos en el inicio")]
    public static void AgregarCumpleanos()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/PantallaInicio.unity");
        var saludo = Object.FindFirstObjectByType<SaludoDelDino>(FindObjectsInactive.Include);
        if (saludo == null) { Debug.LogError("[Cumple] La pantalla de inicio no tiene el saludo del dino."); return; }
        GameObject viejo = GameObject.Find("Confeti");
        if (viejo != null) Object.DestroyImmediate(viejo);
        ConfiguradorCompletar.Asignar(saludo, "confeti", ConfiguradorLinea.CrearConfeti());
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Cumple] Listo: confeti en la pantalla de inicio.");
    }

    // Límite de tiempo: en Personalizar (escena Perfiles) agrega una tercera fila, "Por día", copiando la de
    // intensidad 46 unidades más abajo. No mueve lo que ya está. Se puede correr más de una vez.
    [MenuItem("appTEA/Dino/Agregar limite de tiempo en Personalizar")]
    public static void AgregarLimiteDeTiempo()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Perfiles.unity");
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>(FindObjectsInactive.Include);
        if (pantalla == null) { Debug.LogError("[Tiempo] No encontré PantallaPerfiles."); return; }
        var datos = new SerializedObject(pantalla);
        SerializedProperty atras = datos.FindProperty("flechasAtras"), adelante = datos.FindProperty("flechasAdelante"),
            opciones = datos.FindProperty("opciones");
        if (atras.arraySize < 2 || adelante.arraySize < 2 || opciones.arraySize < 2)
        {
            Debug.LogError("[Tiempo] Personalizar no tiene las filas de fondo e intensidad.");
            return;
        }

        Object Copiar(Object original, string nombreNuevo)
        {
            var componente = (Component)original;
            Transform raiz = componente.transform;
            // Si es el texto de una opción, se copia el objeto de la opción entera
            if (raiz.name == "Texto" && raiz.parent != null && raiz.parent.name.StartsWith("Opcion")) raiz = raiz.parent;
            Transform viejo = raiz.parent.Find(nombreNuevo);
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
            GameObject copia = Object.Instantiate(raiz.gameObject, raiz.parent);
            copia.name = nombreNuevo;
            var rect = (RectTransform)copia.transform;
            rect.anchoredPosition = ((RectTransform)raiz).anchoredPosition + new Vector2(0, -46);
            if (componente is Button)
            {
                var boton = copia.GetComponent<Button>();
                boton.onClick = new Button.ButtonClickedEvent();
                return boton;
            }
            return raiz == componente.transform ? (Object)copia.GetComponent(componente.GetType())
                                                 : copia.transform.Find("Texto").GetComponent(componente.GetType());
        }

        Object[] Tres(SerializedProperty lista, string nombreNuevo)
        {
            var nuevos = new Object[3];
            nuevos[0] = lista.GetArrayElementAtIndex(0).objectReferenceValue;
            nuevos[1] = lista.GetArrayElementAtIndex(1).objectReferenceValue;
            nuevos[2] = Copiar(nuevos[1], nombreNuevo);
            return nuevos;
        }

        var nuevosAtras = Tres(atras, "AnteriorTiempo");
        var nuevosAdelante = Tres(adelante, "SiguienteTiempo");
        var nuevasOpciones = Tres(opciones, "OpcionTiempo");
        ConfiguradorPerfiles.Lista(pantalla, "flechasAtras", nuevosAtras);
        ConfiguradorPerfiles.Lista(pantalla, "flechasAdelante", nuevosAdelante);
        ConfiguradorPerfiles.Lista(pantalla, "opciones", nuevasOpciones);
        ((Text)nuevasOpciones[2]).text = "Por día: Sin límite";

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Tiempo] Listo: Personalizar tiene la fila del límite por día.");
    }

    // Para probar el límite sin jugar todo el tiempo: solo en Play, con un perfil elegido que tenga límite
    [MenuItem("appTEA/Dino/Probar limite: terminar el tiempo de hoy")]
    public static void TerminarTiempo()
    {
        TiempoDeJuego.PonerJugadoHoy(TiempoDeJuego.LimiteActual * 60);
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    [MenuItem("appTEA/Dino/Probar limite: casi terminado (1 min)")]
    public static void CasiTerminado()
    {
        TiempoDeJuego.PonerJugadoHoy(Mathf.Max(0, TiempoDeJuego.LimiteActual * 60 - 60));
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    [MenuItem("appTEA/Dino/Probar limite: reiniciar el tiempo de hoy")]
    public static void ReiniciarTiempo()
    {
        TiempoDeJuego.PonerJugadoHoy(0);
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    [MenuItem("appTEA/Dino/Probar limite: terminar el tiempo de hoy", true)]
    [MenuItem("appTEA/Dino/Probar limite: casi terminado (1 min)", true)]
    [MenuItem("appTEA/Dino/Probar limite: reiniciar el tiempo de hoy", true)]
    static bool SoloEnPlay() => Application.isPlaying;

    // Portada de la app (escena INICIO): la frase del amancay debajo del título. La portada usa dibujos sueltos,
    // no interfaz, así que la frase va en un Canvas propio puesto en el mundo, para quedar siempre bajo el título.
    // También saca la frase de PantallaInicio, donde se había puesto primero.
    [MenuItem("appTEA/Dino/Poner frase del amancay en la portada")]
    public static void AgregarFraseDelAmancay()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var anterior = EditorSceneManager.OpenScene("Assets/_Scenes/PantallaInicio.unity");
        foreach (GameObject raiz in anterior.GetRootGameObjects())
        {
            Transform sobra = raiz.transform.Find("FraseAmancay");
            if (sobra == null) continue;
            Object.DestroyImmediate(sobra.gameObject);
            EditorSceneManager.MarkSceneDirty(anterior);
            EditorSceneManager.SaveScene(anterior);
        }

        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/INICIO.unity");
        foreach (GameObject raiz in escena.GetRootGameObjects())
            if (raiz.name == "FrasePortada") Object.DestroyImmediate(raiz);
        GameObject titulo = GameObject.Find("Titulo");
        var dibujo = titulo != null ? titulo.GetComponent<SpriteRenderer>() : null;
        if (dibujo == null) { Debug.LogError("[Frase] No encontré el título de la portada."); return; }

        var lienzo = new GameObject("FrasePortada", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingLayerID = dibujo.sortingLayerID;
        canvas.sortingOrder = dibujo.sortingOrder + 1;
        lienzo.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 3;   // letra nítida
        var rect = (RectTransform)lienzo.transform;
        rect.sizeDelta = new Vector2(720, 60);
        rect.localScale = Vector3.one / 60f;
        rect.position = new Vector3(dibujo.bounds.center.x, dibujo.bounds.min.y - 0.55f, 0);

        var fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        Text frase = ConfiguradorCompletar.CrearTexto("Texto", rect, "Cada flor crece a su tiempo.",
            Vector2.zero, new Vector2(720, 56), 34, fuente);
        frase.alignment = TextAnchor.MiddleCenter;
        frase.color = new Color(0.1f, 0.18f, 0.15f);
        frase.raycastTarget = false;
        frase.resizeTextForBestFit = false;
        frase.horizontalOverflow = HorizontalWrapMode.Overflow;
        frase.gameObject.AddComponent<FraseFlotante>();

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Frase] Listo: frase del amancay en la portada.");
    }

    // Administrador: botón "Dejar en revisión" (resultado dudoso) debajo de Aprobar / Rechazar.
    // Copia Rechazar; Volver baja un renglón para hacerle lugar. Nada más se mueve.
    [MenuItem("appTEA/Dino/Agregar boton en revision en administrador")]
    public static void AgregarBotonEnRevision()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Administrador.unity");
        var pantalla = Object.FindFirstObjectByType<PantallaAdministrador>(FindObjectsInactive.Include);
        if (pantalla == null) { Debug.LogError("[Revision] No encontré PantallaAdministrador."); return; }
        var datos = new SerializedObject(pantalla);
        var rechazar = datos.FindProperty("botonRechazar").objectReferenceValue as Button;
        var aprobar = datos.FindProperty("botonAprobar").objectReferenceValue as Button;
        var volver = datos.FindProperty("botonVolverTabla").objectReferenceValue as Button;
        var motivo = datos.FindProperty("motivo").objectReferenceValue as InputField;
        if (rechazar == null || aprobar == null || volver == null) { Debug.LogError("[Revision] Faltan los botones del detalle."); return; }
        var padre = rechazar.transform.parent;

        Transform viejo = padre.Find("BotonEnRevision");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        GameObject copia = Object.Instantiate(rechazar.gameObject, padre);
        copia.name = "BotonEnRevision";
        var rect = (RectTransform)copia.transform;
        var rectAprobar = (RectTransform)aprobar.transform;
        var rectRechazar = (RectTransform)rechazar.transform;
        float centro = (rectAprobar.anchoredPosition.x + rectRechazar.anchoredPosition.x) / 2;
        float ancho = rectRechazar.anchoredPosition.x - rectAprobar.anchoredPosition.x + rectRechazar.sizeDelta.x;
        rect.anchoredPosition = new Vector2(centro, rectRechazar.anchoredPosition.y - 38);
        rect.sizeDelta = new Vector2(ancho, 28);
        var boton = copia.GetComponent<Button>();
        boton.onClick = new Button.ButtonClickedEvent();
        Text letras = copia.GetComponentInChildren<Text>(true);
        letras.text = "Dejar en revisión";
        letras.rectTransform.anchorMin = Vector2.zero;
        letras.rectTransform.anchorMax = Vector2.one;
        letras.rectTransform.offsetMin = new Vector2(6, 2);
        letras.rectTransform.offsetMax = new Vector2(-6, -2);
        letras.horizontalOverflow = HorizontalWrapMode.Overflow;
        letras.resizeTextForBestFit = true;
        letras.resizeTextMinSize = 10;
        letras.resizeTextMaxSize = 16;

        // Volver, debajo del botón nuevo (solo si todavía no se movió)
        var rectVolver = (RectTransform)volver.transform;
        float debajo = rect.anchoredPosition.y - 38;
        if (rectVolver.anchoredPosition.y > debajo) rectVolver.anchoredPosition = new Vector2(rectVolver.anchoredPosition.x, debajo);

        if (motivo != null && motivo.placeholder is Text guia) guia.text = "Motivo (rechazo o revisión)";

        ConfiguradorCompletar.Asignar(pantalla, "botonEnRevision", boton);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Revision] Listo: botón Dejar en revisión agregado.");
    }

    // La observación del reporte pasa a una pestaña aparte: en el reporte queda un botón y la pestaña tiene
    // un campo grande. Mueve solo el campo de la observación y la nota; el resto del reporte no se toca.
    [MenuItem("appTEA/Dino/Observacion en pestana aparte")]
    public static void ObservacionEnPestana()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Seguimiento.unity");
        var reportes = Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        if (reportes == null) { Debug.LogError("[Observacion] No encontré PanelReportes."); return; }
        var datos = new SerializedObject(reportes);
        var ver = datos.FindProperty("panelVer").objectReferenceValue as GameObject;
        var campo = datos.FindProperty("observaciones").objectReferenceValue as InputField;
        var nota = datos.FindProperty("nota").objectReferenceValue as Text;
        var cerrar = datos.FindProperty("botonCerrar").objectReferenceValue as Button;
        if (ver == null || campo == null || nota == null || cerrar == null) { Debug.LogError("[Observacion] Falta algo del reporte."); return; }
        var fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        var oscuro = new Color(0.1f, 0.18f, 0.15f);

        Button Copiar(Transform padre, string nombre, string texto, Vector2 lugar, Vector2 tamano)
        {
            Transform viejo = padre.Find(nombre);
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
            GameObject copia = Object.Instantiate(cerrar.gameObject, padre);
            copia.name = nombre;
            copia.SetActive(true);
            var rect = (RectTransform)copia.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = lugar;
            rect.sizeDelta = tamano;
            var boton = copia.GetComponent<Button>();
            boton.onClick = new Button.ButtonClickedEvent();
            Text letras = copia.GetComponentInChildren<Text>(true);
            letras.text = texto;
            // la letra ocupa todo el botón, en un renglón, y se achica si no entra
            letras.rectTransform.anchorMin = Vector2.zero;
            letras.rectTransform.anchorMax = Vector2.one;
            letras.rectTransform.offsetMin = new Vector2(8, 2);
            letras.rectTransform.offsetMax = new Vector2(-8, -2);
            letras.alignment = TextAnchor.MiddleCenter;
            letras.horizontalOverflow = HorizontalWrapMode.Overflow;
            letras.resizeTextForBestFit = true;
            letras.resizeTextMinSize = 10;
            letras.resizeTextMaxSize = 16;
            return boton;
        }

        // La pestaña: mismo lugar y tamaño que el reporte, oculta al empezar
        var padreVer = ver.transform.parent;
        Transform vieja = padreVer.Find("PanelObservacion");
        if (vieja != null)
        {
            // si se corre de nuevo, devolver el campo y la nota antes de borrar la pestaña vieja
            campo.transform.SetParent(ver.transform, false);
            nota.transform.SetParent(ver.transform, false);
            Object.DestroyImmediate(vieja.gameObject);
        }
        var origen = (RectTransform)ver.transform;
        var pestana = new GameObject("PanelObservacion", typeof(RectTransform)).GetComponent<RectTransform>();
        pestana.SetParent(padreVer, false);
        pestana.SetSiblingIndex(origen.GetSiblingIndex() + 1);
        pestana.anchorMin = origen.anchorMin;
        pestana.anchorMax = origen.anchorMax;
        pestana.pivot = origen.pivot;
        pestana.anchoredPosition = origen.anchoredPosition;
        pestana.sizeDelta = origen.sizeDelta;

        Text titulo = ConfiguradorCompletar.CrearTexto("Titulo", pestana, "Observación del profesional",
            new Vector2(0, 118), new Vector2(600, 30), 20, fuente);
        titulo.fontStyle = FontStyle.Bold;
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.color = oscuro;
        Text ayuda = ConfiguradorCompletar.CrearTexto("Ayuda", pestana,
            "Lo que notaste en este período. Se guarda junto con el reporte y sale en el PDF.",
            new Vector2(0, 92), new Vector2(600, 20), 13, fuente);
        ayuda.alignment = TextAnchor.MiddleCenter;
        ayuda.color = new Color(0.32f, 0.38f, 0.35f);

        // El campo, grande y de varios renglones
        campo.transform.SetParent(pestana, false);
        var rectCampo = (RectTransform)campo.transform;
        rectCampo.anchorMin = rectCampo.anchorMax = rectCampo.pivot = new Vector2(0.5f, 0.5f);
        rectCampo.anchoredPosition = new Vector2(0, -20);
        rectCampo.sizeDelta = new Vector2(600, 190);
        campo.lineType = InputField.LineType.MultiLineNewline;
        campo.characterLimit = 0;
        foreach (Graphic letras in new Graphic[] { campo.textComponent, campo.placeholder })
        {
            if (letras == null) continue;
            var r = letras.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(14, 10);
            r.offsetMax = new Vector2(-14, -10);
            if (letras is Text t)
            {
                t.alignment = TextAnchor.UpperLeft;
                t.fontSize = 16;
                t.resizeTextForBestFit = false;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }
        if (campo.placeholder is Text guia) guia.text = "Escribí la observación...";

        // La nota (reporte ya guardado), en el mismo lugar
        nota.transform.SetParent(pestana, false);
        var rectNota = nota.rectTransform;
        rectNota.anchorMin = rectNota.anchorMax = rectNota.pivot = new Vector2(0.5f, 0.5f);
        rectNota.anchoredPosition = new Vector2(0, -20);
        rectNota.sizeDelta = new Vector2(580, 180);
        nota.alignment = TextAnchor.UpperLeft;
        nota.fontSize = 16;
        nota.resizeTextForBestFit = false;
        nota.horizontalOverflow = HorizontalWrapMode.Wrap;
        nota.verticalOverflow = VerticalWrapMode.Truncate;
        nota.color = oscuro;

        Button listo = Copiar(pestana, "BotonListo", "Listo", new Vector2(0, -150), new Vector2(180, 32));

        // En el reporte: un botón donde estaba la observación
        Button abrir = Copiar(ver.transform, "BotonObservacion", "Agregar observación", new Vector2(0, -126), new Vector2(280, 28));

        pestana.gameObject.SetActive(false);
        ConfiguradorCompletar.Asignar(reportes, "panelObservacion", pestana.gameObject);
        ConfiguradorCompletar.Asignar(reportes, "botonListoObservacion", listo);
        ConfiguradorCompletar.Asignar(reportes, "botonObservacion", abrir);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Observacion] Listo: la observación quedó en su propia pestaña.");
    }

    // Política de borrado: botón "Reporte de egreso" al editar un perfil (escena Perfiles) y botón "Exportar mi copia"
    // en la lista de reportes del profesional (escena Seguimiento). Copian un botón que ya existe; no mueven nada.
    [MenuItem("appTEA/Dino/Agregar botones de la politica de borrado")]
    public static void AgregarBotonesDeBorrado()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Button Copiar(Button modelo, Transform padre, string nombre, string texto, Vector2 lugar, Vector2 tamano)
        {
            Transform viejo = padre.Find(nombre);
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
            GameObject copia = Object.Instantiate(modelo.gameObject, padre);
            copia.name = nombre;
            copia.SetActive(true);
            var rect = (RectTransform)copia.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = lugar;
            rect.sizeDelta = tamano;
            var boton = copia.GetComponent<Button>();
            boton.onClick = new Button.ButtonClickedEvent();
            Text letras = copia.GetComponentInChildren<Text>(true);
            letras.text = texto;
            letras.rectTransform.anchorMin = Vector2.zero;
            letras.rectTransform.anchorMax = Vector2.one;
            letras.rectTransform.offsetMin = letras.rectTransform.offsetMax = Vector2.zero;
            letras.resizeTextForBestFit = true;
            letras.resizeTextMinSize = 10;
            letras.resizeTextMaxSize = 16;
            return boton;
        }

        // Perfiles: debajo de Guardar / Eliminar / Cancelar
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/Perfiles.unity");
        var perfiles = Object.FindFirstObjectByType<PantallaPerfiles>(FindObjectsInactive.Include);
        var datos = new SerializedObject(perfiles);
        var cancelar = datos.FindProperty("botonCancelar").objectReferenceValue as Button;
        var crear = (datos.FindProperty("panelCrear").objectReferenceValue as GameObject)?.transform;
        if (cancelar == null || crear == null) { Debug.LogError("[Borrado] Falta el formulario de perfiles."); return; }
        var fila = cancelar.transform.parent as RectTransform;
        Vector2 debajo = (fila != null && fila.parent == crear ? fila.anchoredPosition : new Vector2(185, -104)) + new Vector2(0, -38);
        Button egreso = Copiar(cancelar, crear, "BotonEgreso", "Reporte de egreso", debajo, new Vector2(200, 30));
        egreso.gameObject.SetActive(false);   // la pantalla lo muestra solo al editar
        ConfiguradorCompletar.Asignar(perfiles, "botonEgreso", egreso);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        // Seguimiento: entre la lista de reportes y los botones de abajo
        escena = EditorSceneManager.OpenScene("Assets/_Scenes/Seguimiento.unity");
        var reportes = Object.FindFirstObjectByType<PanelReportes>(FindObjectsInactive.Include);
        datos = new SerializedObject(reportes);
        var atras = datos.FindProperty("botonAtras").objectReferenceValue as Button;
        var lista = (datos.FindProperty("panelLista").objectReferenceValue as GameObject)?.transform;
        if (atras == null || lista == null) { Debug.LogError("[Borrado] Falta la lista de reportes."); return; }
        Button copia = Copiar(atras, lista, "BotonCopia", "Exportar mi copia", new Vector2(0, -92), new Vector2(220, 28));
        ConfiguradorCompletar.Asignar(reportes, "botonCopia", copia);

        // Reporte abierto: "PDF" arriba a la derecha, al lado del período
        var ver = (datos.FindProperty("panelVer").objectReferenceValue as GameObject)?.transform;
        var cerrar = datos.FindProperty("botonCerrar").objectReferenceValue as Button;
        if (ver != null && cerrar != null)
        {
            var resumen = ver.Find("Resumen") as RectTransform;
            float alto = resumen != null ? resumen.anchoredPosition.y : 120;
            Button pdf = Copiar(cerrar, ver, "BotonPdf", "PDF", new Vector2(262, alto), new Vector2(84, 26));
            ConfiguradorCompletar.Asignar(reportes, "botonPdf", pdf);
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Borrado] Listo: reporte de egreso en Perfiles y copia del profesional en Reportes.");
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
