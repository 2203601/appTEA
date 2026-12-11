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
// la pantalla de inicio: BotonJuegos abre el menú, Usuario elige quién juega y el engranaje abre Ajustes.
public static class ConfiguradorPerfiles
{
    const string EscenaIngreso = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaPerfiles = "Assets/_Scenes/Perfiles.unity";
    const string EscenaInicio = "Assets/_Scenes/PantallaInicio.unity";
    const string EscenaMenu = "Assets/_Scenes/Menu.unity";
    const string EscenaAjustes = "Assets/_Scenes/Ajustes.unity";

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

    // Agrega "Eliminar" en el formulario y lleva "Agregar" a su fila y "Volver" abajo a la izquierda.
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

        Transform filaElegir = Fila(elegir, new Vector2(185, -112));
        Mover(elegir, filaElegir, "BotonAgregar");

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

        ConfiguradorCompletar.Asignar(pantalla, "botonEliminar", eliminar);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Eliminar perfiles agregado.");
    }

    // Arma el menú del adulto (escena Ajustes), el panel de colores y deja cada pantalla con lo suyo:
    // el engranaje abre Ajustes y se sacan los botones que ahora están ahí. Se puede correr más de una vez.
    [MenuItem("appTEA/Cuentas/Armar menu del adulto")]
    public static void ArmarMenuDelAdulto()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (File.Exists(EscenaAjustes)) Debug.Log("[Ajustes] La escena Ajustes ya existe: no se modifica.");
        else CrearAjustes();
        // Viene de copiar IniciarSesion: la recuperación de contraseña no va acá (daba un error al abrir)
        Modificar(EscenaAjustes, canvas =>
        {
            var sobra = canvas.GetComponent<RecuperarContrasena>();
            if (sobra != null) Object.DestroyImmediate(sobra);
        });

        OrdenarPerfiles();
        Modificar(EscenaInicio, canvas =>
        {
            Transform reportes = canvas.Find("BotonSeguimiento");
            if (reportes != null) Object.DestroyImmediate(reportes.gameObject);
            ConectarEngranaje(canvas);
        });
        Modificar(EscenaMenu, ConectarEngranaje);
        AgregarABuild(EscenaAjustes);
        EditorSceneManager.OpenScene(EscenaAjustes);
    }

    static void ConectarEngranaje(Transform canvas)
    {
        Image imagen = Buscar<Image>(canvas, "Configuracion");
        if (imagen == null) return;
        imagen.raycastTarget = true;
        Button boton = ConfiguradorCuentas.Componente<Button>(imagen.gameObject);
        boton.targetGraphic = imagen;
        Conectar(boton, ConfiguradorCuentas.Componente<NavegacionUI>(canvas.gameObject).IrAAjustes);
    }

    static void CrearAjustes()
    {
        AssetDatabase.CopyAsset(EscenaIngreso, EscenaAjustes);
        var escena = EditorSceneManager.OpenScene(EscenaAjustes);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "Ajustes";
        var sobran = canvas.Cast<Transform>()
            .Where(t => t != campoModelo && t != titulo.transform && t.name != "Personaje").ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);
        InputField modelo = campoModelo.GetComponent<InputField>();

        RectTransform clave = Panel(canvas, "PanelClave");
        InputField contrasena = ConfiguradorProfesionales.Copia(modelo, clave, "Contrasena", "Contraseña",
            new Vector2(185, 20), 220, InputField.ContentType.Password, 72);
        Button entrar = ConfiguradorCuentas.Boton(clave, "BotonEntrar", "Entrar", new Vector2(185, -30),
            new Vector2(110, 30), modelo);

        RectTransform menu = Panel(canvas, "PanelMenu");
        string[] nombres = { "Perfiles", "Personalizar", "Reportes", "Profesionales", "Cerrar sesión" };
        var botones = new Button[nombres.Length];
        for (int i = 0; i < nombres.Length; i++)
            botones[i] = ConfiguradorCuentas.Boton(menu, "Boton" + i, nombres[i], new Vector2(185, 50 - i * 39),
                new Vector2(220, 33), modelo);
        menu.gameObject.SetActive(false);

        // Volver, abajo a la izquierda, como en las otras pantallas
        Button volver = ConfiguradorCuentas.Boton(canvas, "BotonVolver", "Volver", Vector2.zero, new Vector2(110, 30), modelo);
        var rect = (RectTransform)volver.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(20, 20);

        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(185, -160), new Vector2(380, 36));
        Object.DestroyImmediate(campoModelo.gameObject);

        PantallaAjustes pantalla = canvas.gameObject.AddComponent<PantallaAjustes>();
        var campos = new Dictionary<string, Object>
        {
            { "panelClave", clave.gameObject }, { "contrasena", contrasena }, { "botonEntrar", entrar },
            { "panelMenu", menu.gameObject }, { "botonPerfiles", botones[0] }, { "botonPersonalizar", botones[1] },
            { "botonReportes", botones[2] }, { "botonProfesionales", botones[3] }, { "botonCerrarSesion", botones[4] },
            { "botonVolver", volver }, { "titulo", titulo }, { "mensaje", mensaje },
        };
        foreach (var campo in campos) ConfiguradorCompletar.Asignar(pantalla, campo.Key, campo.Value);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Ajustes] Menú del adulto creado.");
    }

    // Perfiles: se sacan los botones que pasaron a Ajustes y se (re)arma el panel de colores
    static void OrdenarPerfiles()
    {
        var escena = EditorSceneManager.OpenScene(EscenaPerfiles);
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>();
        if (pantalla == null)
        {
            Debug.LogError("[Perfiles] La escena Perfiles no tiene PantallaPerfiles.");
            return;
        }
        Transform canvas = pantalla.transform;
        Transform crear = ConfiguradorCuentas.Hijo(canvas, "PanelCrear");
        Transform nombre = crear != null ? crear.Find("Nombre") : null;
        if (nombre == null) return;
        InputField modelo = nombre.GetComponent<InputField>();

        foreach (string sobra in new[] { "PanelElegir/Botones/BotonEditar", "PanelElegir/Botones/BotonPersonalizar",
                     "PanelElegir/BotonProfesionales", "PanelCrear/Botones/BotonColores", "PanelClave", "PanelColores" })
        {
            Transform t = canvas.Find(sobra);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
        var cerrar = canvas.Find("BotonCerrarSesion") as RectTransform;
        if (cerrar != null) cerrar.anchoredPosition = new Vector2(185, -148);

        RectTransform panel = Panel(canvas, "PanelColores");
        panel.SetSiblingIndex(crear.GetSiblingIndex() + 1);

        var atras = new Button[2];
        var adelante = new Button[2];
        var textos = new Text[2];
        string[] nombres = { "Fondo", "Intensidad" };
        var flecha = new Vector2(34, 34);
        for (int i = 0; i < nombres.Length; i++)
        {
            float y = 40 - i * 46;
            atras[i] = ConfiguradorCuentas.Boton(panel, "Anterior" + nombres[i], "<", new Vector2(48, y), flecha, modelo);
            adelante[i] = ConfiguradorCuentas.Boton(panel, "Siguiente" + nombres[i], ">", new Vector2(322, y), flecha, modelo);
            // La opción elegida se muestra en un recuadro como el de los botones
            Button caja = ConfiguradorCuentas.Boton(panel, "Opcion" + nombres[i], nombres[i], new Vector2(185, y),
                new Vector2(228, 34), modelo);
            textos[i] = caja.GetComponentInChildren<Text>();
            Object.DestroyImmediate(caja);   // queda solo el recuadro con el texto
        }

        Transform botones = Fila(panel, new Vector2(185, -104));
        Button guardar = ConfiguradorCuentas.Boton(botones, "BotonGuardar", "Guardar", Vector2.zero, TamanoBoton, modelo);
        Button cancelar = ConfiguradorCuentas.Boton(botones, "BotonCancelar", "Cancelar", Vector2.zero, TamanoBoton, modelo);
        panel.gameObject.SetActive(false);

        ConfiguradorCompletar.Asignar(pantalla, "panelColores", panel.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "botonGuardarColores", guardar);
        ConfiguradorCompletar.Asignar(pantalla, "botonCancelarColores", cancelar);
        Lista(pantalla, "flechasAtras", atras);
        Lista(pantalla, "flechasAdelante", adelante);
        Lista(pantalla, "opciones", textos);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Perfiles] Pantalla de perfiles ordenada.");
    }

    // Le pone voz al dino de Perfiles y de Ajustes: globo para hablar, sonrisa y saltito.
    // Se puede correr más de una vez.
    [MenuItem("appTEA/Cuentas/Agregar dino que habla")]
    public static void AgregarDino()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        DarVoz<PantallaPerfiles>(EscenaPerfiles);
        DarVoz<PantallaAjustes>(EscenaAjustes);
    }

    internal static void DarVoz<T>(string ruta, float escala = 1, float ancho = 280, float alto = 74) where T : MonoBehaviour
    {
        var escena = EditorSceneManager.OpenScene(ruta);
        var pantalla = Object.FindFirstObjectByType<T>();
        Transform personaje = pantalla != null ? pantalla.transform.Find("Personaje") : null;
        if (personaje == null)
        {
            Debug.LogError("[Dino] No encontré la pantalla o el personaje en " + escena.name);
            return;
        }
        Transform canvas = pantalla.transform;
        Transform viejo = canvas.Find("GloboDino");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        // El globo va arriba del dino, con el piquito apuntando hacia abajo
        Vector2 dino = ((RectTransform)personaje).anchoredPosition;
        RectTransform grupo = ConfiguradorCompletar.CrearRect("GloboDino", canvas,
            new Vector2(dino.x + (escala > 1 ? 49 : 0), dino.y + (escala > 1 ? 187 + alto * escala / 2 : 138)), new Vector2(ancho, alto));   // más grande: más arriba, para no pisar al dino
        grupo.SetSiblingIndex(personaje.GetSiblingIndex() + 1);
        grupo.localScale = Vector3.one * escala;
        var color = new Color(0.91f, 0.88f, 0.98f);
        RectTransform pico = ConfiguradorCompletar.CrearRect("Pico", grupo, new Vector2(0, -alto / 2), new Vector2(20, 20));
        pico.localRotation = Quaternion.Euler(0, 0, 45);
        ConfiguradorReportes.Pintar(pico, null, color);
        RectTransform caja = ConfiguradorCompletar.CrearRect("Caja", grupo, Vector2.zero, new Vector2(ancho, alto));
        ConfiguradorReportes.Pintar(caja, ConfiguradorReportes.Redondeado(), color);

        Font fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        Text texto = ConfiguradorCompletar.CrearTexto("Texto", caja, "", Vector2.zero, new Vector2(ancho - 24, alto - 12), 22,
            fuente != null ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
        texto.color = new Color(0.16f, 0.16f, 0.28f);
        texto.alignment = TextAnchor.MiddleCenter;
        texto.resizeTextForBestFit = true;
        texto.resizeTextMinSize = 12;
        texto.resizeTextMaxSize = 22;

        DinoQueResponde responde = ConfiguradorCuentas.Componente<DinoQueResponde>(personaje.gameObject);
        ConfiguradorCompletar.Asignar(responde, "globo", grupo.gameObject);
        ConfiguradorCompletar.Asignar(responde, "texto", texto);
        var sonrisas = new Object[4];
        for (int i = 0; i < sonrisas.Length; i++)
            sonrisas[i] = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Sprites/DINO/sonriendo/dino_animacion_sonriendo" + (i + 1) + ".png");
        if (sonrisas[0] == null) Debug.LogWarning("[Dino] No encontré los dibujos del dino sonriendo.");
        Lista(responde, "sonriendo", sonrisas);
        // Solo algunas pantallas guardan al dino en un campo "dino" (profesional y seguimiento lo buscan solas)
        if (new SerializedObject(pantalla).FindProperty("dino") != null) ConfiguradorCompletar.Asignar(pantalla, "dino", responde);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Dino] Listo: " + escena.name);
    }

    internal static void Lista(Object destino, string campo, Object[] valores)
    {
        var serializado = new SerializedObject(destino);
        SerializedProperty lista = serializado.FindProperty(campo);
        lista.arraySize = valores.Length;
        for (int i = 0; i < valores.Length; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
        serializado.ApplyModifiedPropertiesWithoutUndo();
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
