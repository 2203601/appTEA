using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Seguimiento: arma la escena Seguimiento (con el estilo de las pantallas de acceso)
// y agrega en la pantalla de inicio el botón que la abre.
public static class ConfiguradorSeguimiento
{
    const string EscenaModelo = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaSeguimiento = "Assets/_Scenes/Seguimiento.unity";
    const string EscenaInicio = "Assets/_Scenes/PantallaInicio.unity";

    [MenuItem("appTEA/Seguimiento/Armar panel")]
    public static void Armar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Si la escena ya existe no se pisa: para rearmarla hay que borrarla antes
        if (File.Exists(EscenaSeguimiento)) Debug.Log("[Seguimiento] La escena ya existe: no se modifica.");
        else CrearEscena();

        AgregarEvolucion();
        ConfiguradorReportes.AgregarEnEscena();
        AgregarBotonEnInicio();
        AgregarABuild(EscenaSeguimiento);
        EditorSceneManager.OpenScene(EscenaSeguimiento);
    }

    static void CrearEscena()
    {
        AssetDatabase.CopyAsset(EscenaModelo, EscenaSeguimiento);
        var escena = EditorSceneManager.OpenScene(EscenaSeguimiento);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "Seguimiento";
        titulo.fontSize = 28;
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.rectTransform.anchoredPosition = new Vector2(0, 182);
        titulo.rectTransform.sizeDelta = new Vector2(620, 50);

        var sobran = canvas.Cast<Transform>().Where(t => t != campoModelo && t != titulo.transform).ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);

        InputField modelo = campoModelo.GetComponent<InputField>();

        // Fondo claro para que el texto se lea sobre el dibujo
        RectTransform caja = ConfiguradorCompletar.CrearRect("Caja", canvas, new Vector2(0, -5), new Vector2(640, 300));
        caja.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);
        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(0, 124), new Vector2(600, 30));

        // Contraseña
        RectTransform clave = Panel(canvas, "PanelClave");
        ConfiguradorCompletar.CrearTexto("Aviso", clave, "Para ver el seguimiento ingresá tu contraseña.",
            new Vector2(0, 75), new Vector2(600, 30), 16, titulo.font);
        InputField contrasena = Object.Instantiate(modelo, clave);
        contrasena.name = "Contrasena";
        var campo = (RectTransform)contrasena.transform;
        campo.anchoredPosition = new Vector2(0, 25);
        campo.sizeDelta = new Vector2(260, 34);
        contrasena.contentType = InputField.ContentType.Password;
        contrasena.text = "";
        if (contrasena.placeholder is Text ayuda) ayuda.text = "Contraseña";
        Button salir = Boton(clave, "BotonSalir", "Volver", -80, -40, 130, modelo);
        Button entrar = Boton(clave, "BotonEntrar", "Entrar", 80, -40, 130, modelo);

        // Historial
        RectTransform historial = Panel(canvas, "PanelHistorial");
        RectTransform lista = ConfiguradorCompletar.CrearRect("Lista", historial, new Vector2(0, 0), new Vector2(600, 200));
        var disposicion = lista.gameObject.AddComponent<VerticalLayoutGroup>();
        disposicion.spacing = 6;
        disposicion.childAlignment = TextAnchor.UpperCenter;
        disposicion.childControlWidth = disposicion.childControlHeight = true;
        disposicion.childForceExpandWidth = true;
        disposicion.childForceExpandHeight = false;
        Button plantilla = ConfiguradorCuentas.Boton(lista, "Plantilla", "Partida", Vector2.zero, new Vector2(600, 34), modelo);
        plantilla.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
        plantilla.GetComponentInChildren<Text>().fontSize = 14;
        plantilla.gameObject.SetActive(false);
        Button anterior = Boton(historial, "BotonAnterior", "Anterior", -200, -132, 140, modelo);
        Button volver = Boton(historial, "BotonVolver", "Volver", 0, -132, 140, modelo);
        Button siguiente = Boton(historial, "BotonSiguiente", "Siguiente", 200, -132, 140, modelo);

        // Detalle
        RectTransform panelDetalle = Panel(canvas, "PanelDetalle");
        Text detalle = ConfiguradorCompletar.CrearTexto("Detalle", panelDetalle, "", new Vector2(0, 4), new Vector2(580, 232), 16, titulo.font);
        detalle.alignment = TextAnchor.UpperLeft;
        detalle.resizeTextForBestFit = true;   // las partidas con muchas métricas se achican para entrar
        detalle.resizeTextMinSize = 9;
        detalle.resizeTextMaxSize = 16;
        Button atras = Boton(panelDetalle, "BotonAtras", "Atrás", 0, -132, 140, modelo);

        Object.DestroyImmediate(campoModelo.gameObject);
        historial.gameObject.SetActive(false);
        panelDetalle.gameObject.SetActive(false);

        var pantalla = canvas.gameObject.AddComponent<PantallaSeguimiento>();
        var campos = new Dictionary<string, Object>
        {
            { "titulo", titulo }, { "mensaje", mensaje }, { "panelClave", clave.gameObject }, { "contrasena", contrasena },
            { "botonEntrar", entrar }, { "botonSalir", salir }, { "panelHistorial", historial.gameObject }, { "lista", lista },
            { "plantilla", plantilla }, { "botonAnterior", anterior }, { "botonSiguiente", siguiente }, { "botonVolver", volver },
            { "panelDetalle", panelDetalle.gameObject }, { "detalle", detalle }, { "botonAtras", atras },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(pantalla, c.Key, c.Value);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Seguimiento] Escena creada.");
    }

    // Agrega (o rehace) la vista de evolución y su botón en el historial
    static void AgregarEvolucion()
    {
        var escena = EditorSceneManager.OpenScene(EscenaSeguimiento);
        var pantalla = Object.FindFirstObjectByType<PantallaSeguimiento>();
        if (pantalla == null)
        {
            Debug.LogError("[Seguimiento] La escena no tiene PantallaSeguimiento.");
            return;
        }
        Transform canvas = pantalla.transform;
        Transform historial = ConfiguradorCuentas.Hijo(canvas, "PanelHistorial");
        InputField contrasena = ConfiguradorCuentas.Hijo(canvas, "PanelClave").GetComponentInChildren<InputField>(true);
        Font fuente = canvas.Find("Titulo").GetComponent<Text>().font;

        // Cuatro botones abajo del historial
        Mover(historial, "BotonAnterior", -210);
        Mover(historial, "BotonVolver", -70);
        Mover(historial, "BotonSiguiente", 210);
        Button abrir = Boton(historial, "BotonEvolucion", "Evolución", 70, -132, 130, contrasena);

        Transform viejo = canvas.Find("PanelEvolucion");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        RectTransform panel = Panel(canvas, "PanelEvolucion");

        Button juego = Boton(panel, "BotonJuego", "Juego", -152, 106, 296, contrasena);
        Button nivel = Boton(panel, "BotonNivel", "Nivel", 152, 106, 296, contrasena);
        Button periodo = Boton(panel, "BotonPeriodo", "Período", -152, 71, 296, contrasena);
        Button metrica = Boton(panel, "BotonMetrica", "Métrica", 152, 71, 296, contrasena);

        RectTransform grafico = ConfiguradorCompletar.CrearRect("Grafico", panel, new Vector2(10, -8), new Vector2(550, 100));
        Text maximo = ConfiguradorCompletar.CrearTexto("Maximo", panel, "", new Vector2(-290, 36), new Vector2(48, 18), 12, fuente);
        Text cero = ConfiguradorCompletar.CrearTexto("Cero", panel, "0", new Vector2(-290, -52), new Vector2(48, 18), 12, fuente);
        Text desde = ConfiguradorCompletar.CrearTexto("Desde", panel, "", new Vector2(-205, -70), new Vector2(120, 18), 12, fuente);
        Text hasta = ConfiguradorCompletar.CrearTexto("Hasta", panel, "", new Vector2(225, -70), new Vector2(120, 18), 12, fuente);
        Text comparacion = ConfiguradorCompletar.CrearTexto("Comparacion", panel, "", new Vector2(0, -95), new Vector2(610, 34), 13, fuente);
        Text aviso = ConfiguradorCompletar.CrearTexto("Aviso", panel, "", new Vector2(0, -8), new Vector2(560, 60), 15, fuente);
        Button atras = Boton(panel, "BotonAtras", "Atrás", 0, -132, 140, contrasena);

        var evolucion = panel.gameObject.AddComponent<PanelEvolucion>();
        var campos = new Dictionary<string, Object>
        {
            { "botonJuego", juego }, { "botonNivel", nivel }, { "botonPeriodo", periodo }, { "botonMetrica", metrica },
            { "botonAtras", atras }, { "grafico", grafico }, { "maximo", maximo }, { "cero", cero }, { "desde", desde },
            { "hasta", hasta }, { "comparacion", comparacion }, { "aviso", aviso },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(evolucion, c.Key, c.Value);
        ConfiguradorCompletar.Asignar(pantalla, "botonEvolucion", abrir);
        ConfiguradorCompletar.Asignar(pantalla, "evolucion", evolucion);
        panel.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Seguimiento] Vista de evolución lista.");
    }

    static void Mover(Transform panel, string nombre, float x)
    {
        var rect = (RectTransform)ConfiguradorCuentas.Hijo(panel, nombre);
        rect.anchoredPosition = new Vector2(x, -132);
        rect.sizeDelta = new Vector2(130, 30);
        var texto = rect.GetComponentInChildren<Text>(true);
        if (texto != null) texto.rectTransform.sizeDelta = rect.sizeDelta;
        EditorUtility.SetDirty(rect);
    }

    static void AgregarBotonEnInicio()
    {
        var escena = EditorSceneManager.OpenScene(EscenaInicio);
        Transform canvas = GameObject.Find("Canvas").transform;

        Transform viejo = canvas.Find("BotonSeguimiento");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        // Arriba en el centro, entre Usuario y Configuracion
        RectTransform rect = ConfiguradorCompletar.CrearRect("BotonSeguimiento", canvas, new Vector2(0, 300), new Vector2(260, 60));
        var imagen = rect.gameObject.AddComponent<Image>();
        imagen.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Sprites/BOTONES/botones2.png");
        var boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        Font fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        ConfiguradorCompletar.CrearTexto("Texto", rect, "Seguimiento", Vector2.zero, new Vector2(250, 56), 28,
            fuente != null ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        var navegacion = ConfiguradorCuentas.Componente<NavegacionUI>(canvas.gameObject);
        UnityEventTools.AddVoidPersistentListener(boton.onClick, navegacion.IrASeguimiento);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Seguimiento] Botón agregado en la pantalla de inicio.");
    }

    static Button Boton(Transform padre, string nombre, string texto, float x, float y, float ancho, InputField modelo) =>
        ConfiguradorCuentas.Boton(padre, nombre, texto, new Vector2(x, y), new Vector2(ancho, 30), modelo);

    // Panel que ocupa toda la pantalla, para que sus hijos usen las mismas posiciones que el canvas
    internal static RectTransform Panel(Transform canvas, string nombre)
    {
        RectTransform panel = ConfiguradorCompletar.CrearRect(nombre, canvas, Vector2.zero, Vector2.zero);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        return panel;
    }

    static void AgregarABuild(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(e => e.path == ruta)) return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
