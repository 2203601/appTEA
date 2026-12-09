using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Le pone al dino de cualquier pantalla los accesorios del perfil elegido, sin tocar las escenas.
public class VestidorDelDino : MonoBehaviour
{
    const float Intervalo = 0.3f;   // para alcanzar los dinos que se muestran después

    static string Clave(string perfilId) => "dino_puesto_" + perfilId;

    // Lo que tiene puesto el perfil elegido por la familia (vacío en las demás cuentas y sin sesión)
    public static List<string> Puestos { get; private set; } = new List<string>();

    // Cómo se llama el dino del perfil elegido ("" si no tiene nombre)
    public static string Nombre { get; private set; } = "";

    public static int Color { get; private set; }   // índice en Armario.Colores

    static VestidorDelDino instancia;
    float proximo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        var objeto = new GameObject("VestidorDelDino");
        DontDestroyOnLoad(objeto);
        instancia = objeto.AddComponent<VestidorDelDino>();
        SceneManager.sceneLoaded += (escena, modo) => instancia.Actualizar();
        instancia.Actualizar();
    }

    static string ClaveNombre(string perfilId) => "dino_nombre_" + perfilId;

    public static void GuardarNombre(string perfilId, string nombre)
    {
        PlayerPrefs.SetString(ClaveNombre(perfilId), nombre ?? "");
        PlayerPrefs.Save();
        if (instancia != null) instancia.Actualizar();
    }

    // Se recuerda en la tablet, para que se vea también sin conexión
    public static void Guardar(string perfilId, string apariencia)
    {
        PlayerPrefs.SetString(Clave(perfilId), apariencia ?? "");
        PlayerPrefs.Save();
        if (instancia != null) instancia.Actualizar();
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= proximo) Actualizar();
    }

    void Actualizar()
    {
        proximo = Time.unscaledTime + Intervalo;
        string apariencia = DelPerfilElegido();
        Puestos = Armario.Leer(apariencia);
        Color = Armario.IndiceColor(apariencia);
        Nombre = NombreDelPerfilElegido();
        foreach (var imagen in FindObjectsByType<Image>(FindObjectsInactive.Include))
            if (imagen.sprite != null && imagen.sprite.name.StartsWith("dino_animacion") &&
                imagen.GetComponent<RopaDelDino>() == null)
                imagen.gameObject.AddComponent<RopaDelDino>();
    }

    static string NombreDelPerfilElegido()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return "";
        string usuario = auth.Sesion.UsuarioId;
        if (TipoDeCuenta.EsAdministrador(usuario) || TipoDeCuenta.EsProfesional(usuario)) return "";
        System.Guid perfil = PerfilElegido.Obtener(usuario);
        return perfil == System.Guid.Empty ? "" : PlayerPrefs.GetString(ClaveNombre(perfil.ToString()), "");
    }

    static string DelPerfilElegido()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion) return "";
        string usuario = auth.Sesion.UsuarioId;
        if (TipoDeCuenta.EsAdministrador(usuario) || TipoDeCuenta.EsProfesional(usuario)) return "";
        System.Guid perfil = PerfilElegido.Obtener(usuario);
        return perfil == System.Guid.Empty ? "" : PlayerPrefs.GetString(Clave(perfil.ToString()), "");
    }
}
