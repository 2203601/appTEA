using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// El dino camina hacia el botón que se tocó antes de cambiar de pantalla.
// Solo está en la pantalla de inicio y en el menú de juegos. El movimiento es corto y suave.
public class DinoCaminante : MonoBehaviour
{
    const float Segundos = 1.8f;
    const float Distancia = 300;
    const float SegundosPorCuadro = 0.3f;
    const int Cuadros = 6;

    static DinoCaminante instancia;

    public static bool Caminando => instancia != null && instancia.caminando;
    static Sprite[] pasos;

    Image imagen;
    Animator animacion;
    RectTransform rect;
    bool caminando;
    int ultimoCuadro = -1;

    // Cambia de escena; si hay un dino en la pantalla, primero lo hace caminar
    public static void Ir(string escena)
    {
        if (instancia != null && instancia.caminando) return;
        instancia = Buscar();
        if (instancia == null)
        {
            Debug.LogWarning("[Dino] No encontré al dino (un objeto 'Personaje' con Image) en " +
                             SceneManager.GetActiveScene().name + ": cambio de pantalla sin caminar.");
            SceneManager.LoadScene(escena);
            return;
        }
        if (Pasos() == null)
        {
            Debug.LogWarning("[Dino] No encontré Resources/Dino/caminata.png: cambio de pantalla sin caminar.");
            SceneManager.LoadScene(escena);
            return;
        }
        // Camina hacia el lado donde está el botón que se tocó (si no se sabe, hacia la izquierda)
        GameObject tocado = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        float lado = tocado != null && tocado.transform.position.x > instancia.transform.position.x ? 1 : -1;
        instancia.StartCoroutine(instancia.Caminar(escena, lado));
    }

    // El dino de la pantalla actual (solo hay en el inicio y en el menú de juegos)
    static DinoCaminante Buscar()
    {
        foreach (Image candidata in FindObjectsByType<Image>(FindObjectsInactive.Include))
        {
            if (candidata.name != "Personaje") continue;
            // (no usar ?? con GetComponent: en el editor devuelve un "nulo falso" y la comparación falla)
            if (!candidata.TryGetComponent(out DinoCaminante caminante)) caminante = candidata.gameObject.AddComponent<DinoCaminante>();
            caminante.imagen = candidata;
            caminante.animacion = candidata.GetComponent<Animator>();
            caminante.rect = (RectTransform)candidata.transform;
            return caminante;
        }
        return null;
    }

    float desde;
    float lado;

    IEnumerator Caminar(string escena, float haciaDonde)
    {
        caminando = true;
        ultimoCuadro = -1;
        lado = haciaDonde;
        desde = Time.unscaledTime;
        Vector2 inicio = rect.anchoredPosition;
        // Los dibujos miran hacia la izquierda: para ir a la derecha se da vuelta
        rect.localScale = new Vector3(-lado * Mathf.Abs(rect.localScale.x), rect.localScale.y, rect.localScale.z);
        while (Time.unscaledTime - desde < Segundos)
        {
            float avance = Mathf.SmoothStep(0, 1, (Time.unscaledTime - desde) / Segundos);
            rect.anchoredPosition = inicio + new Vector2(lado * Distancia * avance, 0);
            yield return null;
        }
        SceneManager.LoadScene(escena);
    }

    // Después de que otros scripts y la animación de siempre hayan tocado al dino: los cuadros de la caminata mandan
    void LateUpdate()
    {
        if (!caminando) return;
        if (animacion != null && animacion.enabled) animacion.enabled = false;
        int cuadro = (int)((Time.unscaledTime - desde) / SegundosPorCuadro) % Cuadros;
        imagen.sprite = pasos[cuadro];
        if (cuadro != ultimoCuadro)
        {
            ultimoCuadro = cuadro;
            ServicioDeSonido.ReproducirConTono("paso", cuadro % 2 == 0 ? 1f : 0.88f, 0.55f);   // un pasito por cuadro, izquierdo y derecho
        }
    }

    static Sprite[] Pasos()
    {
        if (pasos != null && pasos[0] != null) return pasos;
        var textura = Resources.Load<Texture2D>("Dino/caminata");
        if (textura == null) return null;
        textura.filterMode = FilterMode.Point;
        pasos = new Sprite[Cuadros];
        for (int i = 0; i < Cuadros; i++)
        {
            // Los cuadros miden 256 y están separados por un píxel
            pasos[i] = Sprite.Create(textura, new Rect(1 + 257 * i, 1, 256, 256), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect);
            pasos[i].name = "dino_caminata_" + i;
        }
        return pasos;
    }
}
