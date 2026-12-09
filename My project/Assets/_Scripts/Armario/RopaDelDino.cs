using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Dibuja los accesorios encima de un dino, siguiendo el cuadro de su animación.
[RequireComponent(typeof(Image))]
public class RopaDelDino : MonoBehaviour
{
    const int Cuadro = 256;
    const int Cuadros = 4;   // cada dibujo trae los cuatro cuadros uno al lado del otro

    static readonly Dictionary<string, Sprite[]> dibujos = new Dictionary<string, Sprite[]>();

    Image dino;
    readonly List<Image> capas = new List<Image>();

    void Awake() => dino = GetComponent<Image>();

    void LateUpdate()
    {
        List<string> puestos = VestidorDelDino.Puestos;
        // El número del cuadro es el último carácter del nombre: dino_animacion_base3
        string nombre = dino.sprite != null ? dino.sprite.name : "";
        bool dePie = nombre.StartsWith("dino_animacion");   // de perfil (caminando) no se dibujan
        int cuadro = nombre.Length > 0 ? Mathf.Clamp(nombre[nombre.Length - 1] - '1', 0, Cuadros - 1) : 0;

        for (int i = 0; i < puestos.Count || i < capas.Count; i++)
        {
            if (i >= capas.Count) capas.Add(NuevaCapa());
            Sprite[] sprites = i < puestos.Count ? Dibujos(puestos[i]) : null;
            capas[i].enabled = sprites != null && dino.enabled && dePie;
            if (sprites == null) continue;
            capas[i].sprite = sprites[cuadro];
            capas[i].preserveAspect = dino.preserveAspect;
        }
    }

    Image NuevaCapa()
    {
        var objeto = new GameObject("Ropa", typeof(RectTransform));
        objeto.layer = gameObject.layer;
        var rect = (RectTransform)objeto.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var imagen = objeto.AddComponent<Image>();
        imagen.raycastTarget = false;
        return imagen;
    }

    static Sprite[] Dibujos(string id)
    {
        if (dibujos.TryGetValue(id, out Sprite[] listos) && listos[0] != null) return listos;
        var textura = Resources.Load<Texture2D>("Dino/" + id);
        if (textura == null) return null;
        textura.filterMode = FilterMode.Point;

        var sprites = new Sprite[Cuadros];
        float lado = textura.width / (float)Cuadros;
        for (int i = 0; i < Cuadros; i++)
        {
            sprites[i] = Sprite.Create(textura, new Rect(i * lado, 0, lado, textura.height), new Vector2(0.5f, 0.5f),
                100, 0, SpriteMeshType.FullRect);
            sprites[i].name = "ropa_" + id;
        }
        dibujos[id] = sprites;
        return sprites;
    }

    // Solo el accesorio, recortado, para los botones del armario
    public static Sprite Icono(Armario.Accesorio a)
    {
        var textura = Resources.Load<Texture2D>("Dino/" + a.Id);
        if (textura == null) return null;
        textura.filterMode = FilterMode.Point;
        float escala = textura.height / (float)Cuadro;
        var sprite = Sprite.Create(textura, new Rect(a.X * escala, a.Y * escala, a.Ancho * escala, a.Alto * escala),
            new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        sprite.name = "ropa_" + a.Id;
        return sprite;
    }
}
