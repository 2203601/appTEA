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
        SelectorFecha nacimiento = CrearSelectorFecha(modelo, crear, -12);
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
            { "nombre", nombre }, { "nacimiento", nacimiento }, { "dni", dni }, { "botonGuardar", guardar },
            { "botonCancelar", cancelar }, { "titulo", titulo }, { "mensaje", mensaje }, { "botonCerrarSesion", cerrar },
        };
        foreach (var campo in campos) ConfiguradorCompletar.Asignar(pantalla, campo.Key, campo.Value);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Escena Perfiles creada.");
    }

    // Agrega el campo Apellido (obligatorio) al formulario de nuevo perfil de la escena Perfiles ya armada
    [MenuItem("appTEA/Cuentas/Agregar apellido al perfil")]
    public static void AgregarApellido()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene(EscenaPerfiles);
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>();
        if (pantalla == null)
        {
            Debug.LogError("[Perfiles] La escena Perfiles no tiene PantallaPerfiles.");
            return;
        }
        Transform crear = ConfiguradorCuentas.Hijo(pantalla.transform, "PanelCrear");
        Transform nombre = crear != null ? ConfiguradorCuentas.Hijo(crear, "Nombre") : null;
        if (nombre == null) return;

        Transform viejo = crear.Find("Apellido");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        // Un renglón más: se corren los campos y los botones
        Posicion(crear, "Nombre", 58);
        InputField apellido = Object.Instantiate(nombre.GetComponent<InputField>(), crear);
        apellido.name = "Apellido";
        apellido.transform.SetSiblingIndex(nombre.GetSiblingIndex() + 1);
        ((RectTransform)apellido.transform).anchoredPosition = new Vector2(((RectTransform)nombre).anchoredPosition.x, 18);
        apellido.text = "";
        apellido.characterLimit = ContratoPerfiles.LargoMaximoNombre;
        if (apellido.placeholder is Text ayuda) ayuda.text = "Apellido";
        Posicion(crear, "Edad", -22);
        Posicion(crear, "Nacimiento", -22);
        Posicion(crear, "Dni", -62);
        Posicion(crear, "BotonGuardar", -104);
        Posicion(crear, "BotonCancelar", -104);

        ConfiguradorCompletar.Asignar(pantalla, "apellido", apellido);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Campo Apellido agregado.");
    }

    // Agrega "Editar" en la lista de perfiles, "Eliminar" en el formulario y el panel que pide la contraseña;
    // además lleva "Volver" abajo a la izquierda.
    // Se puede correr más de una vez.
    [MenuItem("appTEA/Cuentas/Agregar editar perfiles")]
    public static void AgregarEditar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene(EscenaPerfiles);
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>();
        if (pantalla == null)
        {
            Debug.LogError("[Perfiles] La escena Perfiles no tiene PantallaPerfiles.");
            return;
        }
        Transform canvas = pantalla.transform;
        Transform elegir = ConfiguradorCuentas.Hijo(canvas, "PanelElegir");
        Transform crear = ConfiguradorCuentas.Hijo(canvas, "PanelCrear");
        Transform campoNombre = crear != null ? ConfiguradorCuentas.Hijo(crear, "Nombre") : null;
        if (elegir == null || campoNombre == null) return;
        InputField modelo = campoNombre.GetComponent<InputField>();

        // Lista: Editar y Agregar en una fila que se centra sola cuando alguno se oculta
        Transform filaElegir = Fila(elegir, new Vector2(185, -112));
        Button editar = ConfiguradorCuentas.Boton(filaElegir, "BotonEditar", "Editar", Vector2.zero, TamanoBoton, modelo);
        Button agregar = Mover(elegir, filaElegir, "BotonAgregar");
        Ordenar(editar, agregar);

        // Volver, abajo a la izquierda de la pantalla
        Transform volver = elegir.Find("BotonVolver") ?? filaElegir.Find("BotonVolver");
        if (volver != null)
        {
            volver.SetParent(elegir, false);
            var rect = (RectTransform)volver;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(20, 20);
            rect.sizeDelta = new Vector2(110, 30);
            Transform texto = volver.Find("Texto");
            if (texto != null) ((RectTransform)texto).sizeDelta = rect.sizeDelta;
        }

        // Formulario: Guardar, Eliminar (solo al editar) y Cancelar
        Transform filaCrear = Fila(crear, new Vector2(185, -104));
        Button guardar = Mover(crear, filaCrear, "BotonGuardar");
        Button eliminar = ConfiguradorCuentas.Boton(filaCrear, "BotonEliminar", "Eliminar", Vector2.zero, TamanoBoton, modelo);
        Button cancelar = Mover(crear, filaCrear, "BotonCancelar");
        Ordenar(guardar, eliminar, cancelar);
        eliminar.gameObject.SetActive(false);

        // Contraseña del adulto antes de editar
        Transform vieja = canvas.Find("PanelClave");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
        RectTransform clave = Panel(canvas, "PanelClave");
        clave.SetSiblingIndex(crear.GetSiblingIndex() + 1);
        InputField contrasena = ConfiguradorProfesionales.Copia(modelo, clave, "Contrasena", "Contraseña",
            new Vector2(185, 20), 220, InputField.ContentType.Password, 72);
        Transform filaClave = Fila(clave, new Vector2(185, -30));
        Button entrar = ConfiguradorCuentas.Boton(filaClave, "BotonEntrar", "Entrar", Vector2.zero, TamanoBoton, modelo);
        Button cancelarClave = ConfiguradorCuentas.Boton(filaClave, "BotonCancelar", "Cancelar", Vector2.zero, TamanoBoton, modelo);
        clave.gameObject.SetActive(false);

        var campos = new Dictionary<string, Object>
        {
            { "botonEditar", editar }, { "botonEliminar", eliminar }, { "panelClave", clave.gameObject },
            { "contrasena", contrasena }, { "botonEntrar", entrar }, { "botonCancelarClave", cancelarClave },
        };
        foreach (var campo in campos) ConfiguradorCompletar.Asignar(pantalla, campo.Key, campo.Value);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Editar y eliminar perfiles agregado.");
    }

    // El campo Edad pasa a ser la fecha de nacimiento, elegida con tres listas (día, mes y año).
    // Se puede correr más de una vez.
    [MenuItem("appTEA/Cuentas/Cambiar edad por fecha de nacimiento")]
    public static void CambiarEdadPorFecha()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene(EscenaPerfiles);
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>();
        if (pantalla == null)
        {
            Debug.LogError("[Perfiles] La escena Perfiles no tiene PantallaPerfiles.");
            return;
        }
        Transform crear = ConfiguradorCuentas.Hijo(pantalla.transform, "PanelCrear");
        Transform viejo = crear != null ? (crear.Find("Edad") ?? crear.Find("Nacimiento")) : null;
        Transform nombre = crear != null ? crear.Find("Nombre") : null;
        if (viejo == null || nombre == null)
        {
            Debug.LogError("[Perfiles] No encontré los campos Nombre y Edad en PanelCrear.");
            return;
        }
        float y = ((RectTransform)viejo).anchoredPosition.y;
        int lugar = viejo.GetSiblingIndex();
        Object.DestroyImmediate(viejo.gameObject);

        SelectorFecha selector = CrearSelectorFecha(nombre.GetComponent<InputField>(), crear, y);
        selector.transform.SetSiblingIndex(lugar);
        ConfiguradorCompletar.Asignar(pantalla, "nacimiento", selector);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] El campo Edad ahora es la fecha de nacimiento.");
    }

    static SelectorFecha CrearSelectorFecha(InputField modelo, Transform padre, float y) =>
        CrearSelectorFecha(modelo, padre, "Nacimiento", new Vector2(185, y));

    // Las tres listas (día, mes y año); también las usan los reportes
    internal static SelectorFecha CrearSelectorFecha(InputField modelo, Transform padre, string nombre, Vector2 posicion)
    {
        Transform viejo = padre.Find(nombre);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        RectTransform caja = ConfiguradorCompletar.CrearRect(nombre, padre, posicion, new Vector2(292, 34.91f));
        SelectorFecha selector = caja.gameObject.AddComponent<SelectorFecha>();
        // Anchos 70, 130 y 80, separados por 6: "Septiembre" y los años entran completos
        // La lista que se abre es más ancha que la cerrada, para que "Septiembre" entre con la barra de desplazamiento
        ConfiguradorCompletar.Asignar(selector, "dia", Desplegable(modelo, caja, "Dia", -111, 70, 20));
        ConfiguradorCompletar.Asignar(selector, "mes", Desplegable(modelo, caja, "Mes", -5, 130, 60));
        ConfiguradorCompletar.Asignar(selector, "anio", Desplegable(modelo, caja, "Anio", 106, 80, 20));
        return selector;
    }

    // Lista desplegable con el mismo fondo y la misma letra que los campos de texto
    static Dropdown Desplegable(InputField modelo, Transform padre, string nombre, float x, float ancho, float extraAbierta)
    {
        var recursos = new DefaultControls.Resources
        {
            standard = Piel("UISprite"), background = Piel("Background"), inputField = Piel("InputFieldBackground"),
            knob = Piel("Knob"), checkmark = Piel("Checkmark"), dropdown = Piel("DropdownArrow"), mask = Piel("UIMask"),
        };
        GameObject objeto = DefaultControls.CreateDropdown(recursos);
        objeto.name = nombre;
        foreach (Transform t in objeto.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = modelo.gameObject.layer;
        objeto.transform.SetParent(padre, false);

        var rect = (RectTransform)objeto.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0);
        rect.sizeDelta = new Vector2(ancho, 34.91f);

        var fondo = objeto.GetComponent<Image>();
        var fondoModelo = modelo.GetComponent<Image>();
        fondo.sprite = fondoModelo.sprite;
        fondo.type = fondoModelo.type;
        fondo.color = fondoModelo.color;

        Dropdown lista = objeto.GetComponent<Dropdown>();
        Letra(lista.captionText, modelo.textComponent);
        Letra(lista.itemText, modelo.textComponent);
        lista.itemText.color = new Color(0.2f, 0.2f, 0.2f);   // la lista que se abre tiene fondo blanco
        lista.itemText.fontSize = 18;                          // opciones grandes, fáciles de tocar en la tablet
        lista.options.Clear();

        // Con esta fuente, en 20 de alto el texto no entra y Unity no lo dibuja: opciones más altas
        // y el texto se ve aunque el alto sea justo (igual que en los campos de texto)
        lista.captionText.verticalOverflow = lista.itemText.verticalOverflow = VerticalWrapMode.Overflow;
        lista.captionText.horizontalOverflow = lista.itemText.horizontalOverflow = HorizontalWrapMode.Overflow;
        var opcion = (RectTransform)lista.itemText.transform.parent;
        opcion.gameObject.AddComponent<OpcionDeFecha>();   // avisa al selector aunque se toque la opción ya marcada
        opcion.sizeDelta = new Vector2(opcion.sizeDelta.x, AltoOpcion);
        var contenido = (RectTransform)opcion.parent;
        contenido.sizeDelta = new Vector2(contenido.sizeDelta.x, AltoOpcion);
        // Cinco opciones a la vez: así la lista entra debajo del campo y no se abre para arriba
        ((RectTransform)lista.template).sizeDelta = new Vector2(extraAbierta, 5 * AltoOpcion);
        return lista;
    }

    const float AltoOpcion = 34;

    static Sprite Piel(string nombre) => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/" + nombre + ".psd");

    static void Letra(Text texto, Text modelo)
    {
        texto.font = modelo.font;
        texto.fontSize = modelo.fontSize;
        texto.color = modelo.color;
    }

    static readonly Vector2 TamanoBoton = new Vector2(85, 30);

    static Transform Fila(Transform panel, Vector2 posicion)
    {
        Transform existente = panel.Find("Botones");
        if (existente != null) return existente;
        RectTransform fila = ConfiguradorCompletar.CrearRect("Botones", panel, posicion, new Vector2(280, 30));
        var disposicion = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        disposicion.spacing = 8;
        disposicion.childAlignment = TextAnchor.MiddleCenter;
        disposicion.childControlWidth = disposicion.childControlHeight = false;
        disposicion.childForceExpandWidth = disposicion.childForceExpandHeight = false;
        return fila;
    }

    // Pasa un botón que ya existe a la fila (si ya estaba ahí, lo deja) y lo achica al tamaño común
    static Button Mover(Transform panel, Transform fila, string nombre)
    {
        Transform t = panel.Find(nombre) ?? fila.Find(nombre);
        if (t == null)
        {
            Debug.LogError("[Perfiles] No encontré '" + nombre + "' en " + panel.name);
            return null;
        }
        t.SetParent(fila, false);
        ((RectTransform)t).sizeDelta = TamanoBoton;
        Transform texto = t.Find("Texto");
        if (texto != null) ((RectTransform)texto).sizeDelta = TamanoBoton;
        return t.GetComponent<Button>();
    }

    static void Ordenar(params Button[] botones)
    {
        for (int i = 0; i < botones.Length; i++)
            if (botones[i] != null) botones[i].transform.SetSiblingIndex(i);
    }

    static void Posicion(Transform padre, string nombre, float y)
    {
        Transform t = padre.Find(nombre);
        if (t == null) return;
        var rect = (RectTransform)t;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }

    static void ConfigurarInicio(Transform canvas)
    {
        // Las tarjetas de juegos van en el menú, no acá. Este objeto además ocultaba BotonArmario.
        foreach (var tarjetas in Object.FindObjectsByType<GamesMenuManager>(FindObjectsInactive.Include))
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
