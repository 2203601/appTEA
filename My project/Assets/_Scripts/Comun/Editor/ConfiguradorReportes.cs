using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Seguimiento > Agregar reportes: suma el botón "Reportes" al historial, arma sus vistas
// y renombra a "Reportes" el botón de la pantalla de inicio (la familia solo ve reportes).
// Se puede correr más de una vez sin duplicar.
public static class ConfiguradorReportes
{
    const string EscenaSeguimiento = "Assets/_Scenes/Seguimiento.unity";

    [MenuItem("appTEA/Seguimiento/Agregar reportes")]
    public static void Agregar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        RenombrarEnInicio();
        AgregarEnEscena();
    }

    static void RenombrarEnInicio()
    {
        var escena = EditorSceneManager.OpenScene("Assets/_Scenes/PantallaInicio.unity");
        GameObject canvas = GameObject.Find("Canvas");
        Transform boton = canvas != null ? canvas.transform.Find("BotonSeguimiento") : null;
        Text texto = boton != null ? boton.GetComponentInChildren<Text>(true) : null;
        if (texto == null)
        {
            Debug.LogError("[Reportes] No encontré el botón de Seguimiento en la pantalla de inicio.");
            return;
        }
        if (texto.text == "Reportes") return;
        texto.text = "Reportes";
        EditorUtility.SetDirty(texto);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
    }

    internal static void AgregarEnEscena()
    {
        var escena = EditorSceneManager.OpenScene(EscenaSeguimiento);
        var pantalla = Object.FindFirstObjectByType<PantallaSeguimiento>();
        if (pantalla == null)
        {
            Debug.LogError("[Reportes] La escena no tiene PantallaSeguimiento.");
            return;
        }
        Transform canvas = pantalla.transform;
        Transform historial = ConfiguradorCuentas.Hijo(canvas, "PanelHistorial");
        InputField modelo = ConfiguradorCuentas.Hijo(canvas, "PanelClave").GetComponentInChildren<InputField>(true);
        Text mensaje = ConfiguradorCuentas.Hijo(canvas, "Mensaje").GetComponent<Text>();
        Font fuente = canvas.Find("Titulo").GetComponent<Text>().font;

        // Cinco botones abajo del historial
        Mover(historial, "BotonAnterior", -248);
        Mover(historial, "BotonVolver", -124);
        Mover(historial, "BotonEvolucion", 0);
        Mover(historial, "BotonSiguiente", 248);
        Button abrir = Boton(historial, "BotonReportes", "Reportes", 124, -132, 116, modelo);

        Transform viejo = canvas.Find("PanelReportes");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        RectTransform panel = ConfiguradorSeguimiento.Panel(canvas, "PanelReportes");
        var reportes = panel.gameObject.AddComponent<PanelReportes>();

        // Lista de reportes guardados
        RectTransform lista = ConfiguradorSeguimiento.Panel(panel, "Lista");
        var filas = new Button[4];
        for (int i = 0; i < filas.Length; i++)
        {
            filas[i] = Boton(lista, "Fila" + (i + 1), "Reporte", 0, 75 - i * 40, 600, modelo);
            filas[i].GetComponentInChildren<Text>().fontSize = 14;
        }
        Button anterior = Boton(lista, "BotonAnterior", "Anterior", -210, -132, 130, modelo);
        Button atras = Boton(lista, "BotonAtras", "Atrás", -70, -132, 130, modelo);
        Button crear = Boton(lista, "BotonNuevo", "Nuevo reporte", 70, -132, 130, modelo);
        Button siguiente = Boton(lista, "BotonSiguiente", "Siguiente", 210, -132, 130, modelo);

        // Elegir el período
        RectTransform nuevo = ConfiguradorSeguimiento.Panel(panel, "Nuevo");
        ConfiguradorCompletar.CrearTexto("TextoDesde", nuevo, "Desde", new Vector2(-170, 75), new Vector2(90, 30), 18, fuente);
        ConfiguradorCompletar.CrearTexto("TextoHasta", nuevo, "Hasta", new Vector2(-170, 30), new Vector2(90, 30), 18, fuente);
        SelectorFecha hasta = ConfiguradorPerfiles.CrearSelectorFecha(modelo, nuevo, "Hasta", new Vector2(40, 30));
        SelectorFecha desde = ConfiguradorPerfiles.CrearSelectorFecha(modelo, nuevo, "Desde", new Vector2(40, 75));
        desde.transform.SetAsLastSibling();   // su lista se abre por encima de la fecha de abajo
        Text explicacion = DinoHablando(nuevo, new Vector2(-245, -55), 140, new Vector2(75, -56), new Vector2(460, 112), 15, fuente);
        explicacion.alignment = TextAnchor.MiddleCenter;
        explicacion.text = ExplicacionMetricas.Reporte;
        Button cancelar = Boton(nuevo, "BotonCancelar", "Atrás", -210, -132, 130, modelo);
        Button comoFunciona = Boton(nuevo, "BotonComoFunciona", "¿Cómo se mide?", 0, -132, 180, modelo);
        Button generar = Boton(nuevo, "BotonGenerar", "Generar", 210, -132, 130, modelo);

        // El reporte
        RectTransform ver = ConfiguradorSeguimiento.Panel(panel, "Ver");
        Text resumen = Texto(ver, "Resumen", 0, 104, 620, 20, 14, fuente);
        Button juego = Boton(ver, "BotonJuego", "Juego", -152, 78, 296, modelo);
        Button metrica = Boton(ver, "BotonMetrica", "Métrica", 152, 78, 296, modelo);
        Text datos = Texto(ver, "Datos", 0, 44, 620, 34, 13, fuente);
        RectTransform grafico = ConfiguradorCompletar.CrearRect("Grafico", ver, new Vector2(10, -5), new Vector2(550, 52));
        Text maximo = Texto(ver, "Maximo", -290, 14, 48, 18, 12, fuente);
        Text primera = Texto(ver, "Primera", -205, -40, 120, 18, 12, fuente);
        Text ultima = Texto(ver, "Ultima", 225, -40, 120, 18, 12, fuente);
        Text comparacion = Texto(ver, "Comparacion", 0, -62, 610, 28, 12, fuente);
        InputField observaciones = ConfiguradorProfesionales.Copia(modelo, ver, "Observaciones",
            "Observación (opcional; la familia la ve si compartís)", new Vector2(0, -95), 600, InputField.ContentType.Standard,
            Reportes.LargoMaximoObservaciones);
        Text nota = Texto(ver, "Nota", 0, -95, 610, 40, 13, fuente);
        Button cerrar = Boton(ver, "BotonCerrar", "Atrás", -250, -132, 110, modelo);
        Button comoSeMide = Boton(ver, "BotonComoSeMide", "¿Cómo se mide?", -80, -132, 180, modelo);
        // Guardar (reporte nuevo) y Compartir (ya guardado) ocupan el mismo lugar: nunca se ven juntos
        Button guardar = Boton(ver, "BotonGuardar", "Guardar", 150, -132, 250, modelo);
        Button compartir = Boton(ver, "BotonCompartir", "Compartir con la familia", 150, -132, 250, modelo);

        // Cómo se mide
        RectTransform panelAyuda = ConfiguradorSeguimiento.Panel(panel, "Ayuda");
        Text ayuda = DinoHablando(panelAyuda, new Vector2(-265, -30), 180, new Vector2(105, 22), new Vector2(500, 316), 17, fuente);
        ConBarra(ayuda);
        // Una tarjeta grande que tapa el resto de la pantalla, para que el texto tenga lugar
        RectTransform tarjeta = ConfiguradorCompletar.CrearRect("Tarjeta", panelAyuda, Vector2.zero, new Vector2(760, 410));
        Pintar(tarjeta, Redondeado(), Color.white).raycastTarget = true;
        tarjeta.SetAsFirstSibling();
        Button cerrarAyuda = Boton(panelAyuda, "BotonCerrarAyuda", "Atrás", -80, -170, 130, modelo);
        Button otraAyuda = Boton(panelAyuda, "BotonOtraAyuda", "Siguiente", 105, -170, 180, modelo);

        var campos = new Dictionary<string, Object>
        {
            { "mensaje", mensaje }, { "panelLista", lista.gameObject }, { "botonNuevo", crear },
            { "botonAnterior", anterior }, { "botonSiguiente", siguiente }, { "botonAtras", atras },
            { "panelNuevo", nuevo.gameObject }, { "desde", desde }, { "hasta", hasta }, { "botonGenerar", generar },
            { "botonCancelar", cancelar }, { "panelVer", ver.gameObject }, { "resumen", resumen }, { "botonJuego", juego },
            { "botonMetrica", metrica }, { "datos", datos }, { "grafico", grafico }, { "maximo", maximo },
            { "primera", primera }, { "ultima", ultima }, { "comparacion", comparacion },
            { "observaciones", observaciones }, { "nota", nota }, { "botonGuardar", guardar }, { "botonCerrar", cerrar },
            { "botonCompartir", compartir }, { "botonComoSeMide", comoSeMide }, { "panelAyuda", panelAyuda.gameObject },
            { "ayuda", ayuda }, { "botonOtraAyuda", otraAyuda }, { "botonComoFunciona", comoFunciona }, { "botonCerrarAyuda", cerrarAyuda },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(reportes, c.Key, c.Value);

        var so = new SerializedObject(reportes);
        SerializedProperty arreglo = so.FindProperty("filas");
        arreglo.arraySize = filas.Length;
        for (int i = 0; i < filas.Length; i++) arreglo.GetArrayElementAtIndex(i).objectReferenceValue = filas[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        ConfiguradorCompletar.Asignar(pantalla, "botonReportes", abrir);
        ConfiguradorCompletar.Asignar(pantalla, "reportes", reportes);
        nuevo.gameObject.SetActive(false);
        ver.gameObject.SetActive(false);
        panelAyuda.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Reportes] Reportes agregados al panel de seguimiento.");
    }

    // El dino a la izquierda y un globo de diálogo con el texto. Va primero en el panel, así las listas
    // de fecha se abren por encima.
    static Text DinoHablando(Transform padre, Vector2 posicionDino, float tamanoDino, Vector2 posicionGlobo,
        Vector2 tamanoGlobo, int letra, Font fuente)
    {
        RectTransform grupo = ConfiguradorSeguimiento.Panel(padre, "DinoHablando");
        grupo.SetAsFirstSibling();
        var color = new Color(0.91f, 0.88f, 0.98f);   // lila suave, como el dino
        Sprite redondeado = Redondeado();

        // El piquito del globo: un cuadrado girado que asoma hacia el dino
        RectTransform pico = ConfiguradorCompletar.CrearRect("Pico", grupo,
            new Vector2(posicionGlobo.x - tamanoGlobo.x / 2, posicionDino.y + 10), new Vector2(20, 20));
        pico.localRotation = Quaternion.Euler(0, 0, 45);
        Pintar(pico, null, color);

        RectTransform globo = ConfiguradorCompletar.CrearRect("Globo", grupo, posicionGlobo, tamanoGlobo);
        Pintar(globo, redondeado, color);
        Text texto = Texto(globo, "Texto", 0, 0, tamanoGlobo.x - 28, tamanoGlobo.y - 18, letra, fuente);
        texto.alignment = TextAnchor.MiddleLeft;
        texto.color = new Color(0.16f, 0.16f, 0.28f);
        texto.resizeTextForBestFit = true;   // las explicaciones largas se achican para entrar
        texto.resizeTextMinSize = 9;
        texto.resizeTextMaxSize = letra;

        var cuadros = new Sprite[4];
        for (int i = 0; i < cuadros.Length; i++)
            cuadros[i] = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Sprites/DINO/idle/dino_animacion_base" + (i + 1) + ".png");
        if (cuadros[0] == null) Debug.LogWarning("[Reportes] No encontré los dibujos del dino.");

        RectTransform dino = ConfiguradorCompletar.CrearRect("Dino", grupo, posicionDino, new Vector2(tamanoDino, tamanoDino));
        Image imagen = Pintar(dino, cuadros[0], Color.white);
        imagen.preserveAspect = true;
        var animacion = dino.gameObject.AddComponent<AnimacionDeCuadros>();
        var so = new SerializedObject(animacion);
        SerializedProperty lista = so.FindProperty("cuadros");
        lista.arraySize = cuadros.Length;
        for (int i = 0; i < cuadros.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = cuadros[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return texto;
    }

    static Sprite Redondeado() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

    // Mete el texto del globo en una zona que se desliza con el dedo, con una barra al costado.
    // La letra queda siempre del mismo tamaño.
    static void ConBarra(Text texto)
    {
        var globo = (RectTransform)texto.transform.parent;
        Vector2 tamano = globo.sizeDelta;

        RectTransform vista = ConfiguradorCompletar.CrearRect("Vista", globo, new Vector2(-14, 0),
            new Vector2(tamano.x - 60, tamano.y - 28));
        var fondo = vista.gameObject.AddComponent<Image>();
        fondo.color = Color.clear;          // invisible, pero recibe el dedo para deslizar
        vista.gameObject.AddComponent<RectMask2D>();

        var rect = (RectTransform)texto.transform;
        rect.SetParent(vista, false);
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(0.5f, 1);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        texto.resizeTextForBestFit = false;
        texto.alignment = TextAnchor.UpperLeft;
        texto.lineSpacing = 1.1f;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform barra = ConfiguradorCompletar.CrearRect("Barra", globo,
            new Vector2(tamano.x / 2 - 20, 0), new Vector2(16, tamano.y - 28));
        Image riel = Pintar(barra, Redondeado(), new Color(1f, 1f, 1f, 0.9f));
        riel.raycastTarget = true;
        RectTransform recorrido = ConfiguradorSeguimiento.Panel(barra, "Recorrido");
        RectTransform manija = ConfiguradorCompletar.CrearRect("Manija", recorrido, Vector2.zero, Vector2.zero);
        Image agarre = Pintar(manija, Redondeado(), new Color(0.50f, 0.44f, 0.72f));
        agarre.raycastTarget = true;

        var control = barra.gameObject.AddComponent<Scrollbar>();
        control.handleRect = manija;
        control.targetGraphic = agarre;
        control.direction = Scrollbar.Direction.BottomToTop;

        var deslizar = globo.gameObject.AddComponent<ScrollRect>();
        deslizar.content = rect;
        deslizar.viewport = vista;
        deslizar.horizontal = false;
        deslizar.movementType = ScrollRect.MovementType.Clamped;
        deslizar.scrollSensitivity = 20;
        deslizar.verticalScrollbar = control;
        deslizar.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;   // solo si no entra
    }

    static Image Pintar(RectTransform rect, Sprite dibujo, Color color)
    {
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = dibujo;
        imagen.type = dibujo != null && dibujo.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    static Text Texto(Transform padre, string nombre, float x, float y, float ancho, float alto, int letra, Font fuente) =>
        ConfiguradorCompletar.CrearTexto(nombre, padre, "", new Vector2(x, y), new Vector2(ancho, alto), letra, fuente);

    static Button Boton(Transform padre, string nombre, string texto, float x, float y, float ancho, InputField modelo) =>
        ConfiguradorCuentas.Boton(padre, nombre, texto, new Vector2(x, y), new Vector2(ancho, 30), modelo);

    static void Mover(Transform panel, string nombre, float x)
    {
        var rect = (RectTransform)ConfiguradorCuentas.Hijo(panel, nombre);
        rect.anchoredPosition = new Vector2(x, -132);
        rect.sizeDelta = new Vector2(116, 30);
        var texto = rect.GetComponentInChildren<Text>(true);
        if (texto != null) texto.rectTransform.sizeDelta = rect.sizeDelta;
        EditorUtility.SetDirty(rect);
    }
}
