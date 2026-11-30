using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Menú appTEA > Cuentas: arma la escena Perfiles (copiando el estilo de IniciarSesion) y conecta
// la pantalla de inicio: BotonJuegos abre el menú y Usuario abre los perfiles.
public static class ConfiguradorPerfiles
{
    const string EscenaIngreso = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaPerfiles = "Assets/_Scenes/Perfiles.unity";
    const string EscenaInicio = "Assets/_Scenes/PantallaInicio.unity";
    const string EscenaMenu = "Assets/_Scenes/Menu.unity";

    [MenuItem("appTEA/Cuentas/Armar perfiles y pantalla de inicio")]
    public static void Armar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Si la escena ya existe no se pisa: para rearmarla hay que borrarla antes
        if (File.Exists(EscenaPerfiles)) Debug.Log("[Perfiles] La escena Perfiles ya existe: no se modifica.");
        else CrearPerfiles();

        Modificar(EscenaInicio, ConfigurarInicio);
        Modificar(EscenaMenu, canvas => ConectarUsuario(canvas));

        // Se agregan al final: hay botones que cargan escenas por su número
        AgregarABuild(EscenaInicio);
        AgregarABuild(EscenaPerfiles);
        EditorSceneManager.OpenScene(EscenaPerfiles);
    }

    static void CrearPerfiles()
    {
        AssetDatabase.CopyAsset(EscenaIngreso, EscenaPerfiles);
        var escena = EditorSceneManager.OpenScene(EscenaPerfiles);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "¿Quién va a jugar?";

        // Todo lo propio del ingreso se saca; quedan el fondo, el personaje y el título
        var sobran = canvas.Cast<Transform>()
            .Where(t => t != campoModelo && t != titulo.transform && t.name != "Personaje").ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);

        InputField modelo = campoModelo.GetComponent<InputField>();
        RectTransform elegir = Panel(canvas, "PanelElegir");
        RectTransform crear = Panel(canvas, "PanelCrear");

        RectTransform lista = ConfiguradorCompletar.CrearRect("Lista", elegir, new Vector2(185, -22), new Vector2(220, 130));
        var disposicion = lista.gameObject.AddComponent<VerticalLayoutGroup>();
        disposicion.spacing = 6;
        disposicion.childAlignment = TextAnchor.MiddleCenter;
        disposicion.childControlWidth = disposicion.childControlHeight = true;
        disposicion.childForceExpandWidth = true;
        disposicion.childForceExpandHeight = false;

        Button plantilla = ConfiguradorCuentas.Boton(lista, "Plantilla", "Perfil", Vector2.zero, new Vector2(220, 32), modelo);
        var medida = plantilla.gameObject.AddComponent<LayoutElement>();
        medida.minHeight = 20;
        medida.preferredHeight = 32;
        plantilla.gameObject.SetActive(false);

        Button volver = ConfiguradorCuentas.Boton(elegir, "BotonVolver", "Volver", new Vector2(120, -112), new Vector2(110, 30), modelo);
        Button agregar = ConfiguradorCuentas.Boton(elegir, "BotonAgregar", "Agregar", new Vector2(250, -112), new Vector2(110, 30), modelo);

        InputField nombre = Campo(modelo, crear, "Nombre", "Nombre", 28, InputField.ContentType.Standard, ContratoPerfiles.LargoMaximoNombre);
        InputField edad = Campo(modelo, crear, "Edad", "Edad", -12, InputField.ContentType.IntegerNumber, 2);
        InputField dni = Campo(modelo, crear, "Dni", "DNI (opcional)", -52, InputField.ContentType.IntegerNumber, 8);
        Button guardar = ConfiguradorCuentas.Boton(crear, "BotonGuardar", "Guardar", new Vector2(120, -96), new Vector2(110, 30), modelo);
        Button cancelar = ConfiguradorCuentas.Boton(crear, "BotonCancelar", "Cancelar", new Vector2(250, -96), new Vector2(110, 30), modelo);

        Button cerrar = ConfiguradorCuentas.Boton(canvas, "BotonCerrarSesion", "Cerrar sesión", new Vector2(185, -148), new Vector2(150, 28), modelo);
        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(185, -186), new Vector2(380, 36));
        Object.DestroyImmediate(campoModelo.gameObject);
        crear.gameObject.SetActive(false);

        PantallaPerfiles pantalla = canvas.gameObject.AddComponent<PantallaPerfiles>();
        var campos = new Dictionary<string, Object>
        {
            { "panelElegir", elegir.gameObject }, { "lista", lista }, { "plantilla", plantilla },
            { "botonAgregar", agregar }, { "botonVolver", volver }, { "panelCrear", crear.gameObject },
            { "nombre", nombre }, { "edad", edad }, { "dni", dni }, { "botonGuardar", guardar },
            { "botonCancelar", cancelar }, { "titulo", titulo }, { "mensaje", mensaje }, { "botonCerrarSesion", cerrar },
        };
        foreach (var campo in campos) ConfiguradorCompletar.Asignar(pantalla, campo.Key, campo.Value);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Escena Perfiles creada.");
    }

    static void ConfigurarInicio(Transform canvas)
    {
        // Las tarjetas de juegos van en el menú, no acá. Este objeto además ocultaba BotonArmario.
        foreach (var tarjetas in Object.FindObjectsByType<GamesMenuManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(tarjetas.gameObject);

        // BotonArmario (izquierda) queda visible y sin acción hasta que exista la pantalla del personaje
        Button juegos = Buscar<Button>(canvas, "BotonJuegos");
        if (juegos != null)
        {
            juegos.gameObject.SetActive(true);
            Conectar(juegos, ConfiguradorCuentas.Componente<NavegacionUI>(canvas.gameObject).IrAMenu);
        }
        Button armario = Buscar<Button>(canvas, "BotonArmario");
        if (armario != null) armario.gameObject.SetActive(true);

        ConectarUsuario(canvas);
    }

    static void ConectarUsuario(Transform canvas)
    {
        Image imagen = Buscar<Image>(canvas, "Usuario");
        if (imagen == null) return;

        imagen.raycastTarget = true;
        Button boton = ConfiguradorCuentas.Componente<Button>(imagen.gameObject);
        boton.targetGraphic = imagen;
        Conectar(boton, ConfiguradorCuentas.Componente<NavegacionUI>(canvas.gameObject).IrAPerfiles);
    }

    static void Conectar(Button boton, UnityAction accion)
    {
        for (int i = boton.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(boton.onClick, i);
        UnityEventTools.AddVoidPersistentListener(boton.onClick, accion);
        EditorUtility.SetDirty(boton);
    }

    static T Buscar<T>(Transform canvas, string nombre) where T : Component
    {
        T encontrado = canvas.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == nombre);
        if (encontrado == null) Debug.LogError("[Perfiles] No encontré '" + nombre + "' en " + canvas.gameObject.scene.name);
        return encontrado;
    }

    // Panel que ocupa toda la pantalla, para que sus hijos usen las mismas posiciones que el canvas
    static RectTransform Panel(Transform canvas, string nombre)
    {
        RectTransform panel = ConfiguradorCompletar.CrearRect(nombre, canvas, Vector2.zero, Vector2.zero);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        return panel;
    }

    static InputField Campo(InputField modelo, Transform padre, string nombre, string ayuda, float y,
        InputField.ContentType tipo, int largo)
    {
        InputField campo = Object.Instantiate(modelo, padre);
        campo.name = nombre;
        var rect = (RectTransform)campo.transform;
        rect.anchoredPosition = new Vector2(185, y);
        rect.sizeDelta = new Vector2(220, 30);
        campo.contentType = tipo;
        campo.characterLimit = largo;
        campo.text = "";
        if (campo.placeholder is Text texto) texto.text = ayuda;
        return campo;
    }

    static void Modificar(string ruta, System.Action<Transform> cambios)
    {
        var escena = EditorSceneManager.OpenScene(ruta);
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("[Perfiles] " + escena.name + " no tiene un 'Canvas'.");
            return;
        }
        cambios(canvas.transform);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Listo: " + escena.name);
    }

    static void AgregarABuild(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(e => e.path == ruta)) return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
