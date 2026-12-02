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
