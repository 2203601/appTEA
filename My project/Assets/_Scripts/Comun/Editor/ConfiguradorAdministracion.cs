using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Menú appTEA > Administración: arma la escena Administrador (panel para verificar profesionales).
// Se puede correr más de una vez: si la escena existe, la rehace.
public static class ConfiguradorAdministracion
{
    const string EscenaIngreso = "Assets/_Scenes/IniciarSesion.unity";
    const string EscenaAdministrador = "Assets/_Scenes/Administrador.unity";

    [MenuItem("appTEA/Administración/Armar panel de administrador")]
    public static void Armar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(EscenaAdministrador)) AssetDatabase.DeleteAsset(EscenaAdministrador);
        AssetDatabase.CopyAsset(EscenaIngreso, EscenaAdministrador);
        var escena = EditorSceneManager.OpenScene(EscenaAdministrador);
        Transform canvas = GameObject.Find("Canvas").transform;

        Object.DestroyImmediate(canvas.GetComponent<FormularioIngreso>());
        Object.DestroyImmediate(canvas.GetComponent<NavegacionUI>());

        Transform campoModelo = ConfiguradorCuentas.Hijo(canvas, "Email");
        Text titulo = ConfiguradorCuentas.Hijo(canvas, "Text (Legacy)").GetComponent<Text>();
        titulo.name = "Titulo";
        titulo.text = "¡Hola!";

        var sobran = canvas.Cast<Transform>().Where(t => t != campoModelo && t != titulo.transform).ToList();
        foreach (Transform t in sobran) Object.DestroyImmediate(t.gameObject);

        InputField modelo = campoModelo.GetComponent<InputField>();
        Font fuente = titulo.font;
        Vector2 cero = Vector2.zero;

        // Un panel por vista: los tres comparten el título y el mensaje
        Transform inicio = ConfiguradorCompletar.CrearRect("PanelInicio", canvas, cero, new Vector2(10, 10));
        Transform tabla = ConfiguradorCompletar.CrearRect("PanelTabla", canvas, cero, new Vector2(10, 10));
        Transform detalle = ConfiguradorCompletar.CrearRect("PanelDetalle", canvas, cero, new Vector2(10, 10));
        Text mensaje = ConfiguradorCuentas.Mensaje(canvas, new Vector2(0, -200), new Vector2(660, 36));

        // Inicio: números y el botón para ir a aprobar profesionales
        Text estadisticas = ConfiguradorCompletar.CrearTexto("Estadisticas", inicio, "", new Vector2(0, 10), new Vector2(640, 130), 20, fuente);
        estadisticas.verticalOverflow = VerticalWrapMode.Overflow;
        Button aprobarProfesionales = ConfiguradorCuentas.Boton(inicio, "BotonAprobarProfesionales", "Aprobar profesionales",
            new Vector2(0, -75), new Vector2(300, 38), modelo);
        Button verificados = ConfiguradorCuentas.Boton(inicio, "BotonVerificados", "Profesionales verificados",
            new Vector2(0, -120), new Vector2(300, 38), modelo);
        Button cerrar = ConfiguradorCuentas.Boton(inicio, "BotonCerrarSesion", "Cerrar sesión", new Vector2(0, -163), new Vector2(180, 28), modelo);

        // Tabla: encabezado, 5 filas que se tocan, y paginado
        float[] x = { -240, -95, 30, 215 };
        float[] ancho = { 170, 120, 160, 120 };
        string[] columnas = { "Nombre", "Matricula", "Especialidad", "Estado" };
        string[] encabezado = { "Nombre", "Matrícula", "Especialidad", "Estado" };
        for (int c = 0; c < columnas.Length; c++)
        {
            Text t = ConfiguradorCompletar.CrearTexto("Encabezado" + columnas[c], tabla, encabezado[c], new Vector2(x[c], 62), new Vector2(ancho[c], 24), 16, fuente);
            t.alignment = TextAnchor.MiddleLeft;
            t.fontStyle = FontStyle.Bold;
        }
        for (int i = 0; i < ContratoAdministracion.FilasPorPagina; i++)
        {
            Button fila = ConfiguradorCuentas.Boton(tabla, "Fila" + (i + 1), "", new Vector2(0, 30 - i * 32), new Vector2(660, 30), modelo);
            Object.DestroyImmediate(fila.transform.Find("Texto").gameObject);
            for (int c = 0; c < columnas.Length; c++)
            {
                Text t = ConfiguradorCompletar.CrearTexto(columnas[c], fila.transform, "", new Vector2(x[c], 0), new Vector2(ancho[c], 28), 15, fuente);
                t.alignment = TextAnchor.MiddleLeft;
            }
        }
        Button volverInicio = ConfiguradorCuentas.Boton(tabla, "BotonVolverInicio", "Volver", new Vector2(-250, -140), new Vector2(120, 30), modelo);
        Button anterior = ConfiguradorCuentas.Boton(tabla, "BotonAnterior", "Anterior", new Vector2(-90, -140), new Vector2(110, 30), modelo);
        Text pagina = ConfiguradorCompletar.CrearTexto("Pagina", tabla, "", new Vector2(40, -140), new Vector2(130, 30), 16, fuente);
        Button siguiente = ConfiguradorCuentas.Boton(tabla, "BotonSiguiente", "Siguiente", new Vector2(170, -140), new Vector2(110, 30), modelo);

        // Detalle: un renglón por dato con su botón de copiar (el ícono universal), y las acciones a la derecha
        for (int i = 0; i < ContratoAdministracion.Etiquetas.Length; i++)
        {
            float y = 85 - i * 35;
            Text dato = ConfiguradorCompletar.CrearTexto("Dato" + i, detalle, "", new Vector2(-205, y), new Vector2(330, 28), 17, fuente);
            dato.alignment = TextAnchor.MiddleLeft;
            IconoCopiar(detalle, "Copiar" + i, new Vector2(-15, y), modelo);
        }
        Text estadoDetalle = ConfiguradorCompletar.CrearTexto("DatoEstado", detalle, "", new Vector2(-205, -90), new Vector2(330, 28), 17, fuente);
        estadoDetalle.alignment = TextAnchor.MiddleLeft;
        Button refeps = ConfiguradorCuentas.Boton(detalle, "BotonRefeps", "Abrir REFEPS", new Vector2(185, 70), new Vector2(240, 32), modelo);
        InputField motivo = ConfiguradorProfesionales.Copia(modelo, detalle, "MotivoInput", "Motivo (solo si rechazás)",
            new Vector2(185, 20), 240, InputField.ContentType.Standard, 200);
        Button aprobar = ConfiguradorCuentas.Boton(detalle, "BotonAprobar", "Aprobar", new Vector2(125, -25), new Vector2(115, 32), modelo);
        Button rechazar = ConfiguradorCuentas.Boton(detalle, "BotonRechazar", "Rechazar", new Vector2(245, -25), new Vector2(115, 32), modelo);
        Button volverTabla = ConfiguradorCuentas.Boton(detalle, "BotonVolverTabla", "Volver", new Vector2(185, -80), new Vector2(140, 30), modelo);

        Object.DestroyImmediate(campoModelo.gameObject);

        var pantalla = canvas.gameObject.AddComponent<PantallaAdministrador>();
        var campos = new System.Collections.Generic.Dictionary<string, Object>
        {
            { "titulo", titulo }, { "mensaje", mensaje },
            { "panelInicio", inicio.gameObject }, { "estadisticas", estadisticas },
            { "botonAprobarProfesionales", aprobarProfesionales }, { "botonVerificados", verificados }, { "botonCerrarSesion", cerrar },
            { "panelTabla", tabla.gameObject }, { "paginaTexto", pagina }, { "botonAnterior", anterior },
            { "botonSiguiente", siguiente }, { "botonVolverInicio", volverInicio },
            { "panelDetalle", detalle.gameObject }, { "estadoDetalle", estadoDetalle }, { "motivo", motivo }, { "botonAbrirRefeps", refeps },
            { "botonAprobar", aprobar }, { "botonRechazar", rechazar }, { "botonVolverTabla", volverTabla },
        };
        foreach (var c in campos) ConfiguradorCompletar.Asignar(pantalla, c.Key, c.Value);

        // Se ve el inicio; los otros se prenden al navegar
        tabla.gameObject.SetActive(false);
        detalle.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AgregarABuild(EscenaAdministrador);
        Debug.Log("[Administracion] Escena Administrador creada.");
    }

    // Botón chico con el ícono de copiar: dos hojas superpuestas (se dibuja con imágenes, no depende de la fuente)
    static void IconoCopiar(Transform padre, string nombre, Vector2 posicion, InputField modelo)
    {
        Button boton = ConfiguradorCuentas.Boton(padre, nombre, "", posicion, new Vector2(32, 28), modelo);
        Object.DestroyImmediate(boton.transform.Find("Texto").gameObject);
        Hoja(boton.transform, new Vector2(-3, 3));
        Hoja(boton.transform, new Vector2(3, -3));
    }

    static void Hoja(Transform padre, Vector2 posicion)
    {
        Color borde = new Color(0.2f, 0.2f, 0.2f, 1f);
        RectTransform marco = ConfiguradorCompletar.CrearRect("Hoja", padre, posicion, new Vector2(12, 14));
        var imagenMarco = marco.gameObject.AddComponent<Image>();
        imagenMarco.color = borde;
        imagenMarco.raycastTarget = false;
        RectTransform relleno = ConfiguradorCompletar.CrearRect("Relleno", marco, Vector2.zero, new Vector2(8, 10));
        var imagenRelleno = relleno.gameObject.AddComponent<Image>();
        imagenRelleno.color = Color.white;
        imagenRelleno.raycastTarget = false;
    }

    static void AgregarABuild(string ruta)
    {
        var escenas = EditorBuildSettings.scenes.ToList();
        if (escenas.Any(e => e.path == ruta)) return;
        escenas.Add(new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
    }
}
