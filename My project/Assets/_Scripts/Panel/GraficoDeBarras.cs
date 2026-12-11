using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gráfico de barras de una métrica, de la partida más vieja a la más nueva
public static class GraficoDeBarras
{
    // Devuelve el valor más alto (0 si no hay partidas)
    public static double Dibujar(RectTransform grafico, IList<Punto> serie, Color color)
    {
        foreach (Transform barra in grafico) UnityEngine.Object.Destroy(barra.gameObject);

        double tope = 0;
        foreach (Punto p in serie) tope = Math.Max(tope, p.Valor);

        // Líneas guía suaves a la mitad y arriba, para leer las alturas
        if (tope > 0)
            foreach (float nivel in new[] { 0.5f, 1f }) Guia(grafico, nivel, color);

        // Con pocas partidas las barras no se estiran a lo ancho de todo el gráfico
        int lugares = Math.Max(serie.Count, 8);
        for (int i = 0; i < serie.Count; i++)
        {
            float altura = Evolucion.Altura(serie[i].Valor, tope);
            var objeto = new GameObject("Barra", typeof(RectTransform), typeof(CanvasRenderer));
            objeto.layer = grafico.gameObject.layer;
            var rect = (RectTransform)objeto.transform;
            rect.SetParent(grafico, false);
            rect.anchorMin = new Vector2((i + 0.15f) / lugares, 0f);
            rect.anchorMax = new Vector2((i + 0.85f) / lugares, altura);
            rect.offsetMin = Vector2.zero;
            // Un valor cero deja una marca mínima, para que la partida se vea
            rect.offsetMax = new Vector2(0, altura > 0f ? 0f : 2f);
            objeto.AddComponent<Image>().color = color;

            // Estilo pixel art, como los botones: borde oscuro y una luz arriba
            var borde = objeto.AddComponent<Outline>();
            borde.effectColor = Color.Lerp(color, Color.black, 0.55f);
            borde.effectDistance = new Vector2(2f, -2f);
            if (altura > 0f) Luz(rect, Color.Lerp(color, Color.white, 0.45f));
        }
        return tope;
    }

    static void Guia(RectTransform grafico, float nivel, Color color)
    {
        var objeto = new GameObject("Guia", typeof(RectTransform), typeof(CanvasRenderer));
        objeto.layer = grafico.gameObject.layer;
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(grafico, false);
        rect.anchorMin = new Vector2(0f, nivel);
        rect.anchorMax = new Vector2(1f, nivel);
        rect.offsetMin = new Vector2(0f, -1f);
        rect.offsetMax = new Vector2(0f, 1f);
        var imagen = objeto.AddComponent<Image>();
        imagen.color = new Color(color.r, color.g, color.b, 0.25f);
        imagen.raycastTarget = false;
    }

    static void Luz(RectTransform barra, Color color)
    {
        var objeto = new GameObject("Luz", typeof(RectTransform), typeof(CanvasRenderer));
        objeto.layer = barra.gameObject.layer;
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(barra, false);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = new Vector2(2f, -6f);
        rect.offsetMax = new Vector2(-2f, -2f);
        var imagen = objeto.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
    }

    public static string FechaCorta(string iso) => FormatoPanel.Fecha(iso, TimeZoneInfo.Local).Substring(0, 10);
}
