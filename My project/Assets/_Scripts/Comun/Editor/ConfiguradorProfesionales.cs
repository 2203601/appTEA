using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Profesionales: completa el panel Profesional de CrearCuenta y arma la escena Profesional.
// El ingreso es el mismo para todos: la app reconoce el tipo de cuenta. Se puede correr más de una vez.
public static class ConfiguradorProfesionales
{
    const string EscenaIngreso = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaRegistro = "Assets/_Scenes/CrearCuenta.unity";
    const string EscenaProfesional = "Assets/_Scenes/Profesional.unity";

    [MenuItem("appTEA/Profesionales/Armar cuenta de profesional")]
    public static void Armar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CrearEscena();   // rehace la escena Profesional completa

        Modificar(EscenaIngreso, ConfigurarIngreso);
        Modificar(EscenaRegistro, ConfigurarRegistro);
        AgregarABuild(EscenaProfesional);
    }

    // Saca el botón "Soy profesional" de una versión anterior
    static void ConfigurarIngreso(Transform canvas)
    {
        Transform viejo = canvas.Find("BotonProfesional");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
    }

    // El registro va en dos pasos: 1) datos básicos (email, contraseña, nombre, DNI) y 2) matrícula y especialidad
    static void ConfigurarRegistro(Transform canvas)
    {
        Transform panel = ConfiguradorCuentas.Hijo(canvas, "PanelProfesional");
        Transform paso1 = Paso(panel, "PasoDatos", 0);
        Transform paso2 = Paso(panel, "PasoMatricula", -160);   // sin la columna izquierda, queda centrado

        // Restos de la versión anterior (todo en un solo panel): si quedan, se ven encimados
        foreach (string viejo in new[] { "TextoNombre", "NombreInput", "TextoDni", "DniInput", "TextoEspecialidad",
                                         "BotonEspecialidad", "BotonCrear", "BotonSiguiente", "BotonVolver" })
        {
            Transform t = panel.Find(viejo);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        foreach (string n in new[] { "Email", "EmailInput", "Contrasena", "ConInput", "Contrasena2", "ConInput2" })
            Mover(panel, n, paso1);
        foreach (string n in new[] { "Matricula", "MatriculaInput" })
            Mover(panel, n, paso2);

        InputField email = Preparar(panel, "EmailInput", "Email", InputField.ContentType.EmailAddress);
        InputField contrasena = Preparar(panel, "ConInput", "Contraseña", InputField.ContentType.Password);
        InputField repetir = Preparar(panel, "ConInput2", "Contraseña", InputField.ContentType.Password);
        InputField matricula = Preparar(panel, "MatriculaInput", "Matrícula", InputField.ContentType.Standard);
        matricula.characterLimit = ContratoProfesionales.LargoMaximoMatricula;

        // Paso 1, columna derecha: nombre y DNI (cada campo con su texto)
        Text modeloTexto = Buscar(panel, "Matricula").GetComponent<Text>();
        InputField modeloCampo = Buscar(panel, "EmailInput").GetComponent<InputField>();
        Etiqueta(modeloTexto, paso1, "TextoNombre", "Ingrese  nombre  y  apellido:", 106);
        InputField nombre = Copia(modeloCampo, paso1, "NombreInput", "Nombre y apellido", 75, InputField.ContentType.Standard, 60);
        Etiqueta(modeloTexto, paso1, "TextoDni", "Ingrese  DNI:", 35);
        InputField dni = Copia(modeloCampo, paso1, "DniInput", "DNI", 4, InputField.ContentType.IntegerNumber, 8);
        Button siguiente = ConfiguradorCuentas.Boton(paso1, "BotonSiguiente", "Siguiente",
            new Vector2(160, -45), new Vector2(180, 34), matricula);

        // Paso 2: especialidad, crear y volver
        Etiqueta(modeloTexto, paso2, "TextoEspecialidad", "Elija  especialidad:", 35);
        Button especialidad = ConfiguradorCuentas.Boton(paso2, "BotonEspecialidad", "Tocar para elegir",
            new Vector2(160, 4), new Vector2(218, 28), matricula);
        Button crear = ConfiguradorCuentas.Boton(paso2, "BotonCrear", "Crear cuenta",
            new Vector2(160, -45), new Vector2(180, 34), matricula);
        Button volver = ConfiguradorCuentas.Boton(paso2, "BotonVolver", "Volver",
            new Vector2(160, -85), new Vector2(180, 30), matricula);

        Transform viejoMensaje = panel.Find("Mensaje");
        Text mensaje = viejoMensaje != null ? viejoMensaje.GetComponent<Text>()
            : ConfiguradorCuentas.Mensaje(panel, new Vector2(0, -158), new Vector2(620, 36));

        // Los textos no deben tapar los toques a los campos
        foreach (Text t in panel.GetComponentsInChildren<Text>(true))
            if (t.GetComponentInParent<InputField>() == null && t.GetComponentInParent<Button>() == null) t.raycastTarget = false;

        var formulario = ConfiguradorCuentas.Componente<FormularioRegistroProfesional>(panel.gameObject);
        var campos = new Dictionary<string, Object>
        {
            { "email", email }, { "contrasena", contrasena }, { "repetirContrasena", repetir }, { "nombre", nombre },
            { "dni", dni }, { "matricula", matricula }, { "botonEspecialidad", especialidad }, { "botonCrear", crear },
            { "mensaje", mensaje }, { "pasoDatos", paso1.gameObject }, { "pasoMatricula", paso2.gameObject },
            { "botonSiguiente", siguiente }, { "botonVolver", volver },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(formulario, c.Key, c.Value);

        paso1.gameObject.SetActive(true);
        paso2.gameObject.SetActive(false);
    }

    // Busca en todo el panel (los objetos pueden estar dentro de un paso)
    static Transform Buscar(Transform panel, string nombre)
    {
        foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
            if (t.name.Trim() == nombre) return t;
        Debug.LogError("[Profesionales] No encontré '" + nombre + "' dentro de " + panel.name);
        return null;
    }

    // Contenedor de un paso: sin imagen, mismo tamaño que el panel, así los hijos conservan su posición
    static Transform Paso(Transform panel, string nombre, float desplazamientoX)
    {
        Transform existente = panel.Find(nombre);
        if (existente == null)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(panel, false);
            existente = go.transform;
        }
        var rect = (RectTransform)existente;
        var rectPanel = (RectTransform)panel;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = rectPanel.sizeDelta;
        rect.anchoredPosition = new Vector2(desplazamientoX, 0);
        rect.localScale = Vector3.one;
        return existente;
    }

    static void Mover(Transform panel, string nombre, Transform paso)
    {
        Transform t = Buscar(panel, nombre);
        if (t != null && t.parent != paso) t.SetParent(paso, false);   // conserva su posición dentro del paso
    }

    static InputField Preparar(Transform panel, string nombre, string ayuda, InputField.ContentType tipo)
    {
        Transform t = Buscar(panel, nombre);
        return t == null ? null : ConfiguradorCuentas.Campo(t.parent, nombre, ayuda, tipo);
    }

    // Campo armado desde cero con los controles estándar de Unity (no se copia otro campo) y con el mismo aspecto que el modelo
    static InputField Copia(InputField modelo, Transform paso, string nombre, string ayuda, float y,
        InputField.ContentType tipo, int largo)
        => Copia(modelo, paso, nombre, ayuda, new Vector2(160, y), 218.18f, tipo, largo);

    internal static InputField Copia(InputField modelo, Transform paso, string nombre, string ayuda, Vector2 posicion,
        float ancho, InputField.ContentType tipo, int largo)
    {
        Transform viejo = paso.Find(nombre);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        GameObject objeto = DefaultControls.CreateInputField(new DefaultControls.Resources());
        objeto.name = nombre;
        objeto.layer = modelo.gameObject.layer;
        objeto.transform.SetParent(paso, false);

        var rect = (RectTransform)objeto.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(ancho, 34.91f);   // igual que los demás: más bajo y el texto no entra

        var imagen = objeto.GetComponent<Image>();
        var imagenModelo = modelo.GetComponent<Image>();
        imagen.sprite = imagenModelo.sprite;
        imagen.type = imagenModelo.type;
        imagen.color = imagenModelo.color;

        InputField campo = objeto.GetComponent<InputField>();
        Estilo(campo.textComponent, modelo.textComponent);
        Estilo((Text)campo.placeholder, (Text)modelo.placeholder);
        ((Text)campo.placeholder).text = ayuda;
        campo.contentType = tipo;
        campo.characterLimit = largo;
        campo.caretColor = modelo.caretColor;
        return campo;
    }

    static void Estilo(Text nuevo, Text modelo)
    {
        nuevo.font = modelo.font;
        nuevo.fontSize = modelo.fontSize;
        nuevo.fontStyle = modelo.fontStyle;
        nuevo.color = modelo.color;
        nuevo.alignment = modelo.alignment;
        nuevo.verticalOverflow = VerticalWrapMode.Overflow;   // aunque el alto sea justo, el texto se ve
        nuevo.raycastTarget = false;
    }

    // Mismo estilo y alineación que el texto "Ingrese matricula"
    static void Etiqueta(Text modelo, Transform paso, string nombre, string contenido, float y)
    {
        Transform viejo = paso.Find(nombre);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        Text texto = Object.Instantiate(modelo, paso);
        texto.name = nombre;
        texto.text = contenido;
        texto.alignment = (TextAnchor)(3 + (int)modelo.alignment % 3);   // centrado en alto, misma alineación horizontal
        var rect = texto.rectTransform;
        rect.anchoredPosition = new Vector2(modelo.rectTransform.anchoredPosition.x, y);
        rect.sizeDelta = new Vector2(modelo.rectTransform.sizeDelta.x, 26);
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.raycastTarget = false;
    }

    // La escena Profesional tiene dos vistas: el estado de la cuenta (sin verificar) y el panel (verificada)
    static void CrearEscena()
    {
        if (File.Exists(EscenaProfesional)) AssetDatabase.DeleteAsset(EscenaProfesional);
        AssetDatabase.CopyAsset(EscenaIngreso, EscenaProfesional);
        var escena = EditorSceneManager.OpenScene(EscenaProfesional);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "Mi cuenta profesional";

        var sobran = canvas.Cast<Transform>()
            .Where(t => t != campoModelo && t != titulo.transform && t.name != "Personaje").ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);

        InputField modelo = campoModelo.GetComponent<InputField>();
        Font fuente = titulo.font;
        Vector2 cero = Vector2.zero;

        Transform vistaEstado = ConfiguradorCompletar.CrearRect("PanelEstado", canvas, cero, new Vector2(10, 10));
        Transform vistaInicio = ConfiguradorCompletar.CrearRect("PanelInicio", canvas, cero, new Vector2(10, 10));
        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(185, -192), new Vector2(380, 36));

        // Cuenta sin verificar
        Text estado = ConfiguradorCompletar.CrearTexto("Estado", vistaEstado, "", new Vector2(185, 40), new Vector2(360, 70), 20, fuente);
        Text explicacion = ConfiguradorCompletar.CrearTexto("Explicacion", vistaEstado, "", new Vector2(185, -30), new Vector2(340, 70), 16, fuente);
        Button actualizar = ConfiguradorCuentas.Boton(vistaEstado, "BotonActualizar", "Actualizar", new Vector2(185, -95), new Vector2(150, 30), modelo);

        // Cuenta verificada: inicio con dos opciones; cada una abre su propio panel
        Text datos = ConfiguradorCompletar.CrearTexto("Datos", vistaInicio, "", new Vector2(185, 60), new Vector2(360, 26), 16, fuente);
        Button irAPacientes = ConfiguradorCuentas.Boton(vistaInicio, "BotonPacientes", "Mis pacientes", new Vector2(185, 15), new Vector2(240, 36), modelo);
        Button irAVincular = ConfiguradorCuentas.Boton(vistaInicio, "BotonIrAVincular", "Vincular paciente", new Vector2(185, -30), new Vector2(240, 36), modelo);

        Transform vistaPacientes = ConfiguradorCompletar.CrearRect("PanelPacientes", canvas, cero, new Vector2(10, 10));
        Text pacientes = ConfiguradorCompletar.CrearTexto("Pacientes", vistaPacientes, "", new Vector2(185, 20), new Vector2(360, 60), 17, fuente);
        for (int i = 0; i < ContratoVinculacion.PacientesPorPagina; i++)
            ConfiguradorCuentas.Boton(vistaPacientes, "Paciente" + i, "", new Vector2(185, 72 - i * 34), new Vector2(300, 30), modelo);
        Button anteriorPacientes = ConfiguradorCuentas.Boton(vistaPacientes, "BotonAnterior", "Anterior", new Vector2(115, -108), new Vector2(110, 28), modelo);
        Button siguientePacientes = ConfiguradorCuentas.Boton(vistaPacientes, "BotonSiguiente", "Siguiente", new Vector2(255, -108), new Vector2(110, 28), modelo);
        Button volverPacientes = ConfiguradorCuentas.Boton(vistaPacientes, "BotonVolver", "Volver", new Vector2(185, -145), new Vector2(140, 30), modelo);

        Transform vistaVincular = ConfiguradorCompletar.CrearRect("PanelVincular", canvas, cero, new Vector2(10, 10));
        ConfiguradorCompletar.CrearTexto("Instruccion", vistaVincular, "Pedile a la familia el código de vinculación e ingresalo acá.",
            new Vector2(185, 40), new Vector2(360, 50), 16, fuente);
        InputField codigo = Copia(modelo, vistaVincular, "CodigoInput", "Código (A1B2C-3D4E5)", new Vector2(185, -10), 240, InputField.ContentType.Standard, 12);
        Button vincular = ConfiguradorCuentas.Boton(vistaVincular, "BotonVincular", "Vincular", new Vector2(185, -58), new Vector2(140, 34), modelo);
        Button volverVincular = ConfiguradorCuentas.Boton(vistaVincular, "BotonVolver", "Volver", new Vector2(185, -105), new Vector2(140, 30), modelo);

        Button cerrar = ConfiguradorCuentas.Boton(canvas, "BotonCerrarSesion", "Cerrar sesión", new Vector2(185, -140), new Vector2(150, 30), modelo);
        Object.DestroyImmediate(campoModelo.gameObject);

        var pantalla = canvas.gameObject.AddComponent<PantallaProfesional>();
        var campos = new Dictionary<string, Object>
        {
            { "titulo", titulo }, { "mensaje", mensaje }, { "botonCerrarSesion", cerrar },
            { "panelEstado", vistaEstado.gameObject }, { "estado", estado }, { "explicacion", explicacion }, { "botonActualizar", actualizar },
            { "panelInicio", vistaInicio.gameObject }, { "datos", datos }, { "botonPacientes", irAPacientes }, { "botonIrAVincular", irAVincular },
            { "panelPacientes", vistaPacientes.gameObject }, { "pacientes", pacientes }, { "botonVolverPacientes", volverPacientes },
            { "botonAnteriorPacientes", anteriorPacientes }, { "botonSiguientePacientes", siguientePacientes },
            { "panelVincular", vistaVincular.gameObject }, { "codigo", codigo }, { "botonVincular", vincular }, { "botonVolverVincular", volverVincular },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(pantalla, c.Key, c.Value);

        vistaInicio.gameObject.SetActive(false);
        vistaPacientes.gameObject.SetActive(false);
        vistaVincular.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Profesionales] Escena Profesional creada.");
    }

    static void Modificar(string ruta, System.Action<Transform> cambios)
    {
        var escena = EditorSceneManager.OpenScene(ruta);
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogError("[Profesionales] " + escena.name + " no tiene un 'Canvas'.");
            return;
        }
        cambios(canvas.transform);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Profesionales] Listo: " + escena.name);
    }

    static void AgregarABuild(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(e => e.path == ruta)) return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
