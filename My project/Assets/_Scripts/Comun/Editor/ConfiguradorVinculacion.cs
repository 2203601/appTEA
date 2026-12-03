using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Profesionales > Armar vinculación (familia): arma la escena Vinculacion y agrega
// el botón "Profesionales" en la pantalla de perfiles. Se puede correr más de una vez (rehace la escena).
public static class ConfiguradorVinculacion
{
    const string EscenaModelo = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaVinculacion = "Assets/_Scenes/Vinculacion.unity";
    const string EscenaPerfiles = "Assets/_Scenes/Perfiles.unity";

    [MenuItem("appTEA/Profesionales/Armar vinculación (familia)")]
    public static void Armar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CrearEscena();
        AgregarBotonEnPerfiles();
        AgregarABuild(EscenaVinculacion);
        EditorSceneManager.OpenScene(EscenaVinculacion);
    }

    static void CrearEscena()
    {
        if (File.Exists(EscenaVinculacion)) AssetDatabase.DeleteAsset(EscenaVinculacion);
        AssetDatabase.CopyAsset(EscenaModelo, EscenaVinculacion);
        var escena = EditorSceneManager.OpenScene(EscenaVinculacion);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "Profesionales";
        titulo.fontSize = 28;
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.rectTransform.anchoredPosition = new Vector2(0, 182);
        titulo.rectTransform.sizeDelta = new Vector2(620, 50);

        var sobran = canvas.Cast<Transform>().Where(t => t != campoModelo && t != titulo.transform).ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);

        InputField modelo = campoModelo.GetComponent<InputField>();
        Font fuente = titulo.font;

        // Fondo claro para que el texto se lea sobre el dibujo (igual que Seguimiento)
        RectTransform caja = ConfiguradorCompletar.CrearRect("Caja", canvas, new Vector2(0, -5), new Vector2(640, 300));
        caja.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.92f);
        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(0, 124), new Vector2(600, 30));

        // Contraseña
        RectTransform clave = Panel(canvas, "PanelClave");
        ConfiguradorCompletar.CrearTexto("Aviso", clave, "Para vincular profesionales ingresá tu contraseña.",
            new Vector2(0, 75), new Vector2(600, 30), 16, fuente);
        InputField contrasena = ConfiguradorProfesionales.Copia(modelo, clave, "Contrasena", "Contraseña",
            new Vector2(0, 25), 260, InputField.ContentType.Password, 72);
        Button salir = Boton(clave, "BotonSalir", "Volver", new Vector2(-80, -40), 130, modelo);
        Button entrar = Boton(clave, "BotonEntrar", "Entrar", new Vector2(80, -40), 130, modelo);

        // Profesionales vinculados al perfil
        RectTransform lista = Panel(canvas, "PanelLista");
        Button perfil = Boton(lista, "BotonPerfil", "Perfil", new Vector2(0, 92), 340, modelo);
        Text encabezado = ConfiguradorCompletar.CrearTexto("Encabezado", lista, "Profesionales que ven sus datos",
            new Vector2(0, 60), new Vector2(560, 24), 16, fuente);
        encabezado.fontStyle = FontStyle.Bold;
        for (int i = 0; i < ContratoVinculacion.VinculosVisibles; i++)
        {
            float y = 28 - i * 34;
            Text fila = ConfiguradorCompletar.CrearTexto("Vinculo" + i, lista, "", new Vector2(-70, y), new Vector2(440, 30), 16, fuente);
            fila.alignment = TextAnchor.MiddleLeft;
            Boton(lista, "Quitar" + i, "Quitar", new Vector2(230, y), 110, modelo);
        }
        Button volver = Boton(lista, "BotonVolver", "Volver", new Vector2(-130, -125), 140, modelo);
        Button generar = Boton(lista, "BotonGenerar", "Generar código", new Vector2(90, -125), 220, modelo);

        // Código generado
        RectTransform panelCodigo = Panel(canvas, "PanelCodigo");
        ConfiguradorCompletar.CrearTexto("Instruccion", panelCodigo,
            "Pasale este código al profesional. Sirve una sola vez y, si generás otro, este deja de valer.",
            new Vector2(0, 78), new Vector2(560, 44), 16, fuente);
        Text codigo = ConfiguradorCompletar.CrearTexto("Codigo", panelCodigo, "", new Vector2(0, 28), new Vector2(420, 50), 34, fuente);
        codigo.fontStyle = FontStyle.Bold;
        Text vencimiento = ConfiguradorCompletar.CrearTexto("Vencimiento", panelCodigo, "", new Vector2(0, -12), new Vector2(420, 24), 15, fuente);
        Button copiar = Boton(panelCodigo, "BotonCopiar", "Copiar código", new Vector2(0, -55), 180, modelo);
        Button volverCodigo = Boton(panelCodigo, "BotonVolver", "Volver", new Vector2(0, -125), 140, modelo);

        Object.DestroyImmediate(campoModelo.gameObject);
        lista.gameObject.SetActive(false);
        panelCodigo.gameObject.SetActive(false);

        var pantalla = canvas.gameObject.AddComponent<PantallaVinculacion>();
        var campos = new Dictionary<string, Object>
        {
            { "titulo", titulo }, { "mensaje", mensaje },
            { "panelClave", clave.gameObject }, { "contrasena", contrasena }, { "botonEntrar", entrar }, { "botonSalir", salir },
            { "panelLista", lista.gameObject }, { "botonPerfil", perfil }, { "botonGenerar", generar }, { "botonVolver", volver },
            { "panelCodigo", panelCodigo.gameObject }, { "codigo", codigo }, { "vencimiento", vencimiento },
            { "botonCopiar", copiar }, { "botonVolverCodigo", volverCodigo },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(pantalla, c.Key, c.Value);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Vinculacion] Escena creada.");
    }

    // En Perfiles: "Profesionales" al lado de "Cerrar sesión" (solo se ve en la lista de perfiles)
    static void AgregarBotonEnPerfiles()
    {
        var escena = EditorSceneManager.OpenScene(EscenaPerfiles);
        var pantalla = Object.FindFirstObjectByType<PantallaPerfiles>();
        if (pantalla == null)
        {
            Debug.LogError("[Vinculacion] La escena Perfiles no tiene PantallaPerfiles.");
            return;
        }
        Transform canvas = pantalla.transform;
        Transform elegir = ConfiguradorCuentas.Hijo(canvas, "PanelElegir");
        Transform cerrar = ConfiguradorCuentas.Hijo(canvas, "BotonCerrarSesion");
        InputField modelo = canvas.GetComponentsInChildren<InputField>(true).FirstOrDefault();
        if (elegir == null || cerrar == null || modelo == null) return;

        var rectCerrar = (RectTransform)cerrar;
        rectCerrar.anchoredPosition = new Vector2(255, -148);
        rectCerrar.sizeDelta = new Vector2(130, 28);
        ResizeTexto(cerrar, rectCerrar.sizeDelta);

        Button profesionales = ConfiguradorCuentas.Boton(elegir, "BotonProfesionales", "Profesionales",
            new Vector2(115, -148), new Vector2(130, 28), modelo);
        ConfiguradorCompletar.Asignar(pantalla, "botonProfesionales", profesionales);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Vinculacion] Botón agregado en Perfiles.");
    }

    static void ResizeTexto(Transform boton, Vector2 tamano)
    {
        Transform texto = boton.Find("Texto");
        if (texto != null) ((RectTransform)texto).sizeDelta = tamano;
    }

    static Button Boton(Transform padre, string nombre, string texto, Vector2 posicion, float ancho, InputField modelo) =>
        ConfiguradorCuentas.Boton(padre, nombre, texto, posicion, new Vector2(ancho, 30), modelo);

    static RectTransform Panel(Transform canvas, string nombre)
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
