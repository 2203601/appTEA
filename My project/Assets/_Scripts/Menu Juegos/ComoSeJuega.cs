using System;
using UnityEngine;
using UnityEngine.UI;

// Tarjeta "¿Cómo se juega?": tres pasos dibujados. Aparece la primera vez que cada perfil elige un juego y se
// puede volver a ver con el botón "?". Las imágenes están en Resources/ComoSeJuega, una por juego
// y por color de fondo: la tarjeta y sus botones usan el color que eligió el niño.
public static class ComoSeJuega
{
    static readonly Color Oscuro = new Color(0.1f, 0.18f, 0.15f);

    static string Perfil()
    {
        var auth = ServicioAutenticacion.Instancia;
        return auth != null && auth.HaySesion ? PerfilElegido.Obtener(auth.Sesion.UsuarioId).ToString() : "";
    }

    // El adulto puede apagar las tarjetas de un perfil (Ajustes > Personalizar). Se guarda en la tablet.
    public static bool Activadas(string perfil) => PlayerPrefs.GetInt("tarjetas_" + perfil, 1) == 1;

    public static void Activar(string perfil, bool si)
    {
        PlayerPrefs.SetInt("tarjetas_" + perfil, si ? 1 : 0);
        PlayerPrefs.Save();
    }

    static string Clave(string juego) => "como_se_juega_" + Perfil() + "_" + juego;

    static string Fondo()
    {
        AparienciaElegida.Obtener(Perfil(), out string fondo, out _);
        return fondo;
    }

    // El tono que le toca, en la combinación elegida, a un botón con ese nombre
    public static Color ColorDeBoton(string boton) => Tono(boton);

    static Color Tono(string boton)
    {
        Cielo.Color c = Cielo.Para("botones2_verde", boton, 0, Fondo());
        return new Color(c.R / 255f, c.G / 255f, c.B / 255f);
    }

    static GameObject ventanaDelJuego;
    static string juegoActual;
    static Font fuenteActual;
    static Func<bool> esDificil;

    // Qué tarjeta toca: Identificar emociones en Difícil se juega arrastrando, y tiene la suya
    static string Variante() => juegoActual == "emociones" && esDificil != null && esDificil() ? "emociones_dificil" : juegoActual;

    static Texture2D Dibujo(string variante)
    {
        Texture2D t = Resources.Load<Texture2D>("ComoSeJuega/" + variante + "_" + Fondo());
        return t != null ? t : Resources.Load<Texture2D>("ComoSeJuega/" + variante + "_" + Apariencia.Original);
    }

    // Deja el botón "?" en la ventana del juego y, si es la primera vez, muestra la tarjeta.
    // "dificil" dice si la dificultad elegida es la difícil (cambia la tarjeta de Emociones).
    public static void Preparar(GameObject ventana, string idDelJuego, Font fuente, Func<bool> dificil = null)
    {
        foreach (string nombre in new[] { "AyudaDelJuego", "TarjetaDelJuego" })
        {
            Transform viejo = ventana.transform.Find(nombre);
            if (viejo != null) { viejo.name = "Viejo"; UnityEngine.Object.Destroy(viejo.gameObject); }
        }

        ventanaDelJuego = ventana;
        juegoActual = (idDelJuego ?? "").ToLowerInvariant();
        fuenteActual = fuente;
        esDificil = dificil;
        if (!Activadas(Perfil()) || Dibujo(juegoActual) == null) return;

        Button ayuda = Boton(ventana.transform, "AyudaDelJuego", "?", fuente, new Vector2(70, 70), 44, Tono("BotonVolver"));
        var rect = (RectTransform)ayuda.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-125, -135);     // arriba a la derecha, dentro del recuadro
        ayuda.onClick.AddListener(() => Mostrar(ventanaDelJuego, Dibujo(Variante()), fuenteActual));

        MostrarSiEsNueva();
    }

    // La primera vez que un perfil ve cada tarjeta, aparece sola; también al pasar a Difícil en Emociones
    public static void MostrarSiEsNueva()
    {
        if (ventanaDelJuego == null || !ventanaDelJuego.activeInHierarchy || !Activadas(Perfil())) return;
        string variante = Variante();
        Texture2D dibujo = Dibujo(variante);
        if (dibujo == null || PlayerPrefs.GetInt(Clave(variante), 0) == 1) return;
        PlayerPrefs.SetInt(Clave(variante), 1);
        PlayerPrefs.Save();
        Mostrar(ventanaDelJuego, dibujo, fuenteActual);
    }

    static string IdDeEscena(string escena)
    {
        switch (escena)
        {
            case "JuegoMemoria": return "memoria";
            case "JuegoEncajarPiezas": return "piezas";
            case "JuegoCompletar": return "completar";
            case "JuegoLinea": return "linea";
            case "JuegoEmociones": return "emociones";
            case "JuegoObjetos": return "objetos";
            default: return "";
        }
    }

    // En el cartel de fin de un juego: un "?" para repasar cómo se juega (si las tarjetas están activadas)
    public static void BotonDeFin(Transform caja, Font fuente)
    {
        if (caja == null || caja.Find("AyudaDelJuego") != null || !Activadas(Perfil())) return;
        string juego = IdDeEscena(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        string variante = juego == "emociones" && GameSession.SelectedDifficulty == Difficulty.Dificil ? "emociones_dificil" : juego;
        if (juego == "" || Dibujo(variante) == null) return;

        Button ayuda = Boton(caja, "AyudaDelJuego", "?", fuente, new Vector2(60, 60), 38, Tono("BotonVolver"));
        var rect = (RectTransform)ayuda.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-45, -45);
        GameObject ventana = caja.gameObject;
        ayuda.onClick.AddListener(() => Mostrar(ventana, Dibujo(variante), fuente));
    }

    static void Mostrar(GameObject ventana, Texture2D dibujo, Font fuente)
    {
        if (ventana.transform.Find("TarjetaDelJuego") != null) return;
        var fondo = new GameObject("TarjetaDelJuego", typeof(RectTransform), typeof(Image));
        fondo.layer = ventana.layer;
        var rect = (RectTransform)fondo.transform;
        rect.SetParent(ventana.transform, false);
        // Tapa toda la pantalla, mida lo que mida la ventana
        Canvas lienzo = ventana.GetComponentInParent<Canvas>().rootCanvas;
        Vector2 pantalla = ((RectTransform)lienzo.transform).rect.size;
        rect.sizeDelta = pantalla * 2;
        rect.position = lienzo.transform.position;
        fondo.GetComponent<Image>().color = new Color(0.1f, 0.18f, 0.15f, 0.7f);
        // En una capa propia, por encima de todo: el dino y su globo quedan detrás
        var capa = fondo.AddComponent<Canvas>();
        capa.overrideSorting = true;
        capa.sortingOrder = 500;
        fondo.AddComponent<GraphicRaycaster>();

        float ancho = Mathf.Min(pantalla.x * 0.9f, pantalla.y * 0.72f * 2f);
        var imagen = new GameObject("Dibujo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        imagen.gameObject.layer = fondo.layer;
        imagen.rectTransform.SetParent(rect, false);
        imagen.rectTransform.sizeDelta = new Vector2(ancho, ancho / 2f);
        imagen.rectTransform.anchoredPosition = new Vector2(0, pantalla.y * 0.08f);
        imagen.texture = dibujo;

        Button jugar = Boton(rect, "Listo", "¡A jugar!", fuente, new Vector2(260, 68), 34, Tono("BotonJugar"));
        ((RectTransform)jugar.transform).anchoredPosition = new Vector2(0, pantalla.y * 0.08f - ancho / 4f - 50);
        jugar.onClick.AddListener(() => UnityEngine.Object.Destroy(fondo));
    }

    static Button Boton(Transform padre, string nombre, string texto, Font fuente, Vector2 tamano, int letra, Color color)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        objeto.layer = padre.gameObject.layer;
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(padre, false);
        rect.sizeDelta = tamano;
        objeto.GetComponent<Image>().color = color;
        var borde = objeto.GetComponent<Outline>();
        borde.effectColor = Oscuro;
        borde.effectDistance = new Vector2(3, -3);

        var t = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.gameObject.layer = objeto.layer;
        t.rectTransform.SetParent(rect, false);
        t.rectTransform.sizeDelta = tamano;
        t.font = fuente;
        t.fontSize = letra;
        t.color = Oscuro;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.text = texto;
        return objeto.GetComponent<Button>();
    }
}
