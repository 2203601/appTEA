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

    static string Clave(string juego) => "como_se_juega_" + Perfil() + "_" + juego;

    static string Fondo()
    {
        AparienciaElegida.Obtener(Perfil(), out string fondo, out _);
        return fondo;
    }

    // El tono que le toca, en la combinación elegida, a un botón con ese nombre
    static Color Tono(string boton)
    {
        Cielo.Color c = Cielo.Para("botones2_verde", boton, 0, Fondo());
        return new Color(c.R / 255f, c.G / 255f, c.B / 255f);
    }

    // Deja el botón "?" en la ventana del juego y, si es la primera vez, muestra la tarjeta
    public static void Preparar(GameObject ventana, string idDelJuego, Font fuente)
    {
        foreach (string nombre in new[] { "AyudaDelJuego", "TarjetaDelJuego" })
        {
            Transform viejo = ventana.transform.Find(nombre);
            if (viejo != null) { viejo.name = "Viejo"; UnityEngine.Object.Destroy(viejo.gameObject); }
        }

        string juego = (idDelJuego ?? "").ToLowerInvariant();
        Texture2D dibujo = Resources.Load<Texture2D>("ComoSeJuega/" + juego + "_" + Fondo());
        if (dibujo == null) dibujo = Resources.Load<Texture2D>("ComoSeJuega/" + juego + "_" + Apariencia.Original);
        if (dibujo == null) return;

        Button ayuda = Boton(ventana.transform, "AyudaDelJuego", "?", fuente, new Vector2(70, 70), 44, Tono("BotonVolver"));
        var rect = (RectTransform)ayuda.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-125, -135);     // arriba a la derecha, dentro del recuadro
        ayuda.onClick.AddListener(() => Mostrar(ventana, dibujo, fuente));

        if (PlayerPrefs.GetInt(Clave(juego), 0) == 1) return;
        PlayerPrefs.SetInt(Clave(juego), 1);
        PlayerPrefs.Save();
        Mostrar(ventana, dibujo, fuente);
    }

    static void Mostrar(GameObject ventana, Texture2D dibujo, Font fuente)
    {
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
