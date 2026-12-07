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
        }
        return tope;
    }

    public static string FechaCorta(string iso) => FormatoPanel.Fecha(iso, TimeZoneInfo.Local).Substring(0, 10);
}
