using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pinta cada pantalla con los colores del perfil elegido, sin tocar las escenas ni las imágenes:
// cambia el material de los fondos, los botones y el dino y, si hay intensidad, del resto de los dibujos.
public class AplicadorDeApariencia : MonoBehaviour
{
    const float MezclaDelFondo = 0.3f;   // cuánto tiñe el color elegido: deja ver el dibujo original
    const float MezclaDelBoton = 0.8f;    // los botones tiñen más, para que se distingan del fondo
    const float Intervalo = 0.2f;   // para alcanzar lo que se crea después (cartas, piezas, listas)

    static AplicadorDeApariencia instancia;

    Material fondo, boton, dino, resto;
    readonly Dictionary<string, Material> cielo = new Dictionary<string, Material>();   // uno por color de la gama
    string gama = Apariencia.Original;                                                 // la combinación del fondo elegido
    Shader sombreador;
    Apariencia.Intensidad intensidadActual;
    bool usarFondo, usarDino, usarResto;
    bool hayPrevia;
    int previaFondo, previaIntensidad, previaDino;
    float proximo;
    bool escenaNueva;
    readonly Dictionary<SpriteRenderer, Material> originales = new Dictionary<SpriteRenderer, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        Shader shader = Resources.Load<Shader>("Apariencia");
        if (shader == null) return;
        var objeto = new GameObject("AplicadorDeApariencia");
        DontDestroyOnLoad(objeto);
        instancia = objeto.AddComponent<AplicadorDeApariencia>();
        instancia.sombreador = shader;
        instancia.fondo = new Material(shader);
        instancia.boton = new Material(shader);
        instancia.dino = new Material(shader);
        instancia.resto = new Material(shader);
        SceneManager.sceneLoaded += instancia.AlCargar;
        instancia.Actualizar();
    }

    // Muestra cómo quedarían estos colores mientras el adulto los elige
    public static void Previsualizar(int fondo, int intensidad, int colorDino = -1)
    {
        if (instancia == null) return;
        instancia.hayPrevia = true;
        instancia.previaDino = colorDino;
        instancia.previaFondo = fondo;
        instancia.previaIntensidad = intensidad;
        instancia.Actualizar();
    }

    // Vuelve a los colores del perfil elegido
    public static void Refrescar()
    {
        if (instancia == null) return;
        instancia.hayPrevia = false;
        instancia.Actualizar();
    }

    void AlCargar(Scene escena, LoadSceneMode modo)
    {
        hayPrevia = false;
        escenaNueva = true;
        originales.Clear();
        Actualizar();
    }

    void LateUpdate()
    {
        // En el primer cuadro de la escena ya están creados los objetos que arman los Start
        if (!escenaNueva && Time.unscaledTime < proximo) return;
        escenaNueva = false;
        Actualizar();
    }

    void Actualizar()
    {
        proximo = Time.unscaledTime + Intervalo;
        Elegir(out int f, out int i);
        Preparar(Apariencia.Fondos[f], Apariencia.Intensidades[i]);
        usarFondo = f > 0 || i > 0;
        usarDino = ColorDelDino > 0 || i > 0;
        usarResto = i > 0;
        gama = Apariencia.Fondos[f].Id;

        foreach (var imagen in FindObjectsByType<Image>(FindObjectsInactive.Include)) Pintar(imagen, imagen.sprite);
        foreach (var texto in FindObjectsByType<Text>(FindObjectsInactive.Include)) Pintar(texto, null);
        foreach (var dibujo in FindObjectsByType<RawImage>(FindObjectsInactive.Include)) Pintar(dibujo, null);
        foreach (var sprite in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include)) Pintar(sprite);
    }

    // El de la vista previa, si se está eligiendo; si no, el del perfil elegido
    int ColorDelDino => hayPrevia && previaDino >= 0 ? previaDino : EsCuentaAdulta() ? 0 : VestidorDelDino.Color;

    // Profesionales y administradores ven todo con los colores originales (Amancay incluido)
    static bool EsCuentaAdulta()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return false;
        string usuario = auth.Sesion.UsuarioId;
        return TipoDeCuenta.EsProfesional(usuario) || TipoDeCuenta.EsAdministrador(usuario);
    }

    // Los del perfil elegido por la familia; en las demás cuentas y sin sesión, los originales
    void Elegir(out int f, out int i)
    {
        f = i = 0;
        if (hayPrevia)
        {
            f = previaFondo;
            i = previaIntensidad;
            return;
        }
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return;
        string usuario = auth.Sesion.UsuarioId;
        if (TipoDeCuenta.EsAdministrador(usuario) || TipoDeCuenta.EsProfesional(usuario)) return;
        System.Guid perfil = PerfilElegido.Obtener(usuario);
        if (perfil == System.Guid.Empty) return;

        AparienciaElegida.Obtener(perfil.ToString(), out string fondoId, out string intensidadId);
        f = Apariencia.IndiceFondo(fondoId);
        i = Apariencia.IndiceIntensidad(intensidadId);
    }

    static void Intensificar(Material material, Apariencia.Intensidad i)
    {
        material.SetFloat("_Saturacion", i.Saturacion);
        material.SetFloat("_Contraste", i.Contraste);
        material.SetFloat("_Brillo", i.Brillo);
        material.SetFloat("_Tinte", i.Tinte);
    }

    // El material de un color de la gama Cielo; se crea la primera vez que hace falta
    Material DeCielo(Cielo.Color color)
    {
        if (cielo.TryGetValue(color.Clave, out Material material)) return material;
        material = new Material(sombreador);
        material.SetFloat("_Pintar", 1);
        material.SetVector("_PintarColor", Tono(new[] { color.R, color.G, color.B }));
        material.SetFloat("_PintarReferencia", color.Referencia);
        material.SetFloat("_Paisaje", color.Paisaje);
        Intensificar(material, intensidadActual);
        cielo[color.Clave] = material;
        return material;
    }

    void Preparar(Apariencia.Fondo f, Apariencia.Intensidad i)
    {
        intensidadActual = i;
        foreach (Material material in new[] { fondo, boton, dino, resto }) Intensificar(material, i);
        foreach (Material material in cielo.Values) Intensificar(material, i);
        Teñir(fondo, f, MezclaDelFondo);
        Teñir(boton, f, MezclaDelBoton);

        Armario.ColorDino color = Armario.Colores[ColorDelDino];
        dino.SetFloat("_TonoDino", color.Tono);
        dino.SetFloat("_SatDino", color.Saturacion);
        dino.SetFloat("_LuzDino", color.Luz);
    }

    static void Teñir(Material material, Apariencia.Fondo f, float mezcla)
    {
        material.SetFloat("_Mezcla", f.Oscuro == null ? 0 : mezcla);
        if (f.Oscuro == null) return;
        material.SetVector("_Oscuro", Tono(f.Oscuro));
        material.SetVector("_Medio", Tono(f.Medio));
        material.SetVector("_Claro", Tono(f.Claro));
    }

    static Vector4 Tono(int[] rgb) => new Vector4(rgb[0] / 255f, rgb[1] / 255f, rgb[2] / 255f, 1);

    // El material que le toca a un dibujo según su imagen; null si va sin cambios
    Material Para(Sprite sprite, Transform objeto)
    {
        string nombre = sprite != null ? sprite.name : "";
        Cielo.Color color = Cielo.Para(nombre, objeto.name, objeto.GetSiblingIndex(), gama);
        if (color != null) return DeCielo(color);
        if (nombre.StartsWith("fondoinicio") || nombre.StartsWith("fondoiniciarsesion") || nombre.StartsWith("fondomemocard"))
            return usarFondo ? fondo : null;
        if (nombre.StartsWith("dino_animacion") || nombre.StartsWith("dino_caminata")) return usarDino ? dino : null;
        // Los botones acompañan al fondo (los de jugar y cerrar conservan su verde y su rojo)
        if (nombre.StartsWith("botones2_") || nombre == "botones_0" || nombre == "botones_1" ||
            nombre == "botones_home" || nombre == "botones_config" || nombre == "botones_tienda" || nombre == "botones_usuario" || nombre == "panel_ventana")
            return usarFondo ? boton : null;
        return usarResto ? resto : null;
    }

    bool EsMio(Material material) => material == fondo || material == boton || material == dino || material == resto ||
                                     cielo.ContainsValue(material);

    // El globo de texto del dino (la caja y el piquito) se tiñe como los botones; el texto no
    static bool EsGlobo(Graphic grafico) =>
        grafico is Image && grafico.transform.parent != null && grafico.transform.parent.name == "GloboDino";

    void Pintar(Graphic grafico, Sprite sprite)
    {
        // Lo que ya tiene un material propio se deja como está
        bool mio = EsMio(grafico.material);
        if (!mio && grafico.material != grafico.defaultMaterial) return;
        Material nuevo = EsGlobo(grafico) ? (usarFondo ? boton : null) : Para(sprite, grafico.transform);
        if (nuevo != null) { if (grafico.material != nuevo) grafico.material = nuevo; }
        else if (mio) grafico.material = null;
    }

    void Pintar(SpriteRenderer dibujo)
    {
        Material nuevo = Para(dibujo.sprite, dibujo.transform);
        bool mio = EsMio(dibujo.sharedMaterial);
        if (nuevo != null)
        {
            if (!mio) originales[dibujo] = dibujo.sharedMaterial;
            dibujo.sharedMaterial = nuevo;
        }
        else if (mio && originales.TryGetValue(dibujo, out Material original)) dibujo.sharedMaterial = original;
    }
}
