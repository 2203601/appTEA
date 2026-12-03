using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Cuentas: agrega los botones y mensajes a las pantallas que ya existen y las conecta.
// No mueve ni reemplaza nada de lo que está. Se puede correr más de una vez sin duplicar.
public static class ConfiguradorCuentas
{
    const string EscenaIngreso = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaRegistro = "Assets/_Scenes/CrearCuenta.unity";

    [MenuItem("appTEA/Cuentas/Conectar ingreso y registro")]
    public static void Conectar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Aplicar(EscenaIngreso, ConfigurarIngreso);
        Aplicar(EscenaRegistro, ConfigurarRegistro);
    }

    [MenuItem("appTEA/Cuentas/Agregar recuperar contraseña")]
    public static void AgregarRecuperar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Aplicar(EscenaIngreso, ConfigurarRecuperar);
    }

    // Usa el botón "Recuperar contrasena" que ya estaba en la pantalla y agrega los dos pasos
    static bool ConfigurarRecuperar(Transform canvas)
    {
        Transform olvide = Hijo(canvas, "OlvideCon");
        Transform contrasena = Hijo(canvas, "Contrasena");
        Transform ingresar = Hijo(canvas, "BotonIngresar");
        Transform crear = Hijo(canvas, "CrearCuenta");
        Transform mensaje = Hijo(canvas, "Mensaje");
        Transform titulo = Hijo(canvas, "Text (Legacy)");
        InputField email = Hijo(canvas, "Email")?.GetComponent<InputField>();
        if (olvide == null || contrasena == null || ingresar == null || crear == null || mensaje == null ||
            titulo == null || email == null) return false;

        foreach (string viejo in new[] { "PasoEmail", "PasoCodigo" })
        {
            Transform t = canvas.Find(viejo);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        RectTransform pasoEmail = ConfiguradorCompletar.CrearRect("PasoEmail", canvas, Vector2.zero, Vector2.zero);
        Button enviar = Boton(pasoEmail, "BotonEnviarCodigo", "Enviar código", new Vector2(110, -45), new Vector2(130, 32), email);
        Button volverEmail = Boton(pasoEmail, "BotonVolver", "Volver", new Vector2(245, -45), new Vector2(110, 32), email);

        RectTransform pasoCodigo = ConfiguradorCompletar.CrearRect("PasoCodigo", canvas, Vector2.zero, Vector2.zero);
        float ancho = ((RectTransform)email.transform).sizeDelta.x;
        InputField codigo = ConfiguradorProfesionales.Copia(email, pasoCodigo, "CodigoInput", "Código del correo",
            new Vector2(174, 30), ancho, InputField.ContentType.IntegerNumber, 10);
        InputField nueva = ConfiguradorProfesionales.Copia(email, pasoCodigo, "NuevaInput", "Contraseña nueva",
            new Vector2(174, -10), ancho, InputField.ContentType.Password, 72);
        InputField repetir = ConfiguradorProfesionales.Copia(email, pasoCodigo, "RepetirInput", "Repetir contraseña",
            new Vector2(174, -50), ancho, InputField.ContentType.Password, 72);
        Button cambiar = Boton(pasoCodigo, "BotonCambiar", "Cambiar", new Vector2(110, -100), new Vector2(130, 32), email);
        Button volverCodigo = Boton(pasoCodigo, "BotonVolver", "Volver", new Vector2(245, -100), new Vector2(110, 32), email);

        // Que quede adelante del personaje y los demás elementos
        pasoEmail.SetAsLastSibling();
        pasoCodigo.SetAsLastSibling();
        mensaje.SetAsLastSibling();

        RecuperarContrasena pantalla = Componente<RecuperarContrasena>(canvas.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "botonOlvide", olvide.GetComponent<Button>());
        ConfiguradorCompletar.Asignar(pantalla, "titulo", titulo.GetComponent<Text>());
        ConfiguradorCompletar.Asignar(pantalla, "mensaje", mensaje.GetComponent<Text>());
        ConfiguradorCompletar.Asignar(pantalla, "email", email);
        ConfiguradorCompletar.Asignar(pantalla, "contrasena", contrasena.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "botonIngresar", ingresar.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "crearCuenta", crear.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "pasoEmail", pasoEmail.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "botonEnviarCodigo", enviar);
        ConfiguradorCompletar.Asignar(pantalla, "botonVolverEmail", volverEmail);
        ConfiguradorCompletar.Asignar(pantalla, "pasoCodigo", pasoCodigo.gameObject);
        ConfiguradorCompletar.Asignar(pantalla, "codigo", codigo);
        ConfiguradorCompletar.Asignar(pantalla, "nueva", nueva);
        ConfiguradorCompletar.Asignar(pantalla, "repetir", repetir);
        ConfiguradorCompletar.Asignar(pantalla, "botonCambiar", cambiar);
        ConfiguradorCompletar.Asignar(pantalla, "botonVolverCodigo", volverCodigo);
        return true;
    }

    // Para volver a probar el ingreso: la sesión queda guardada en la computadora
    [MenuItem("appTEA/Cuentas/Borrar sesión guardada")]
    public static void BorrarSesion()
    {
        new AlmacenArchivoSesion().Borrar();
        Debug.Log("[Cuentas] Sesión guardada borrada.");
    }

    static void Aplicar(string ruta, System.Func<Transform, bool> configurar)
    {
        var escena = EditorSceneManager.OpenScene(ruta);
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null || !configurar(canvas.transform))
        {
            Debug.LogError("[Cuentas] No se pudo configurar " + Path.GetFileName(ruta));
            return;
        }
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Cuentas] Listo: " + escena.name);
    }

    static bool ConfigurarIngreso(Transform canvas)
    {
        InputField email = Campo(canvas, "Email", "Email", InputField.ContentType.EmailAddress);
        InputField contrasena = Campo(canvas, "Contrasena", "Contraseña", InputField.ContentType.Password);
        if (email == null || contrasena == null) return false;

        Button boton = Boton(canvas, "BotonIngresar", "Ingresar", new Vector2(174, -110), new Vector2(150, 32), email);
        Text mensaje = Mensaje(canvas, new Vector2(185, -182), new Vector2(380, 40));

        FormularioIngreso formulario = Componente<FormularioIngreso>(canvas.gameObject);
        ConfiguradorCompletar.Asignar(formulario, "email", email);
        ConfiguradorCompletar.Asignar(formulario, "contrasena", contrasena);
        ConfiguradorCompletar.Asignar(formulario, "botonIngresar", boton);
        ConfiguradorCompletar.Asignar(formulario, "mensaje", mensaje);
        return true;
    }

    static bool ConfigurarRegistro(Transform canvas)
    {
        Transform panel = Hijo(canvas, "PanelFamilia");
        if (panel == null) return false;

        InputField email = Campo(panel, "EmailInput", "Email", InputField.ContentType.EmailAddress);
        InputField contrasena = Campo(panel, "ConInput", "Contraseña", InputField.ContentType.Password);
        InputField repetir = Campo(panel, "ConInput2", "Contraseña", InputField.ContentType.Password);
        if (email == null || contrasena == null || repetir == null) return false;

        Button boton = Boton(panel, "BotonCrear", "Crear cuenta", new Vector2(-221.5f, -158), new Vector2(180, 36), email);
        Text mensaje = Mensaje(panel, new Vector2(70, -155), new Vector2(370, 60));

        // El componente va en el panel: solo funciona cuando se elige "Familia"
        FormularioRegistroFamilia formulario = Componente<FormularioRegistroFamilia>(panel.gameObject);
        ConfiguradorCompletar.Asignar(formulario, "email", email);
        ConfiguradorCompletar.Asignar(formulario, "contrasena", contrasena);
        ConfiguradorCompletar.Asignar(formulario, "repetirContrasena", repetir);
        ConfiguradorCompletar.Asignar(formulario, "botonCrear", boton);
        ConfiguradorCompletar.Asignar(formulario, "mensaje", mensaje);
        return true;
    }

    // Busca un hijo directo por nombre (alguno tiene un espacio de más al principio)
    internal static Transform Hijo(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre)
            if (hijo.name.Trim() == nombre) return hijo;
        Debug.LogError("[Cuentas] No encontré '" + nombre + "' dentro de " + padre.name);
        return null;
    }

    internal static InputField Campo(Transform padre, string nombre, string ayuda, InputField.ContentType tipo)
    {
        Transform t = Hijo(padre, nombre);
        InputField campo = t != null ? t.GetComponent<InputField>() : null;
        if (campo == null) return null;

        campo.contentType = tipo;
        campo.text = "";
        if (campo.placeholder is Text texto)
        {
            texto.text = ayuda;
            EditorUtility.SetDirty(texto);
        }
        EditorUtility.SetDirty(campo);
        return campo;
    }

    // Botón con la misma imagen que los campos de texto
    internal static Button Boton(Transform padre, string nombre, string contenido, Vector2 posicion, Vector2 tamano, InputField modelo)
    {
        Quitar(padre, nombre);
        RectTransform rect = ConfiguradorCompletar.CrearRect(nombre, padre, posicion, tamano);
        var imagen = rect.gameObject.AddComponent<Image>();
        var original = modelo.GetComponent<Image>();
        if (original != null)
        {
            imagen.sprite = original.sprite;
            imagen.type = original.type;
            imagen.color = original.color;
        }
        var boton = rect.gameObject.AddComponent<Button>();
        boton.targetGraphic = imagen;
        ConfiguradorCompletar.CrearTexto("Texto", rect, contenido, Vector2.zero, tamano, 16, Fuente());
        return boton;
    }

    internal static Text Mensaje(Transform padre, Vector2 posicion, Vector2 tamano)
    {
        Quitar(padre, "Mensaje");
        return ConfiguradorCompletar.CrearTexto("Mensaje", padre, "", posicion, tamano, 15, Fuente());
    }

    static void Quitar(Transform padre, string nombre)
    {
        Transform viejo = padre.Find(nombre);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
    }

    internal static T Componente<T>(GameObject objeto) where T : Component
    {
        T existente = objeto.GetComponent<T>();
        return existente != null ? existente : objeto.AddComponent<T>();
    }

    static Font Fuente()
    {
        Font fuente = AssetDatabase.LoadAssetAtPath<Font>(ConfiguradorPausa.RutaFuente);
        return fuente != null ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
