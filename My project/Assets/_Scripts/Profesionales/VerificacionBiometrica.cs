using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// En la pantalla de una cuenta de profesional sin verificar: botón "Verificar mi identidad", ventana de
// consentimiento y estado de la verificación. Se arma desde el código, copiando el botón Actualizar, así
// no hace falta tocar la escena. La verificación es obligatoria: sin ella el administrador no puede resolver la cuenta.
public class VerificacionBiometrica : MonoBehaviour
{
    Button boton;
    Text estado;
    Text mensaje;
    GameObject ventana;
    Profesional profesional;
    bool trabajando;

    static readonly Color Oscuro = new Color(0.1f, 0.18f, 0.15f);

    Image cajaEstado;
    float centro;
    Text cabecera;        // "Verificación pendiente" y la matrícula
    Text explicacion;     // la reemplaza el estado de la identidad mientras la cuenta está pendiente
    Vector2 lugarCabecera, tamanoCabecera;

    // "modelo" es el botón Actualizar y "texto" la explicación: de ahí salen el estilo y la tipografía.
    // La columna queda, de arriba hacia abajo: estado de la cuenta, identidad, verificar y Actualizar.
    public static VerificacionBiometrica Armar(MonoBehaviour dueno, Button modelo, Text texto, Text estadoDeCuenta, Text mensajeDePantalla)
    {
        var v = dueno.gameObject.AddComponent<VerificacionBiometrica>();
        v.mensaje = mensajeDePantalla;
        v.explicacion = texto;
        v.cabecera = estadoDeCuenta;
        v.lugarCabecera = estadoDeCuenta.rectTransform.anchoredPosition;
        v.tamanoCabecera = estadoDeCuenta.rectTransform.sizeDelta;

        Transform padre = modelo.transform.parent;
        // Actualizar ya está centrado en la tarjeta de la escena: todo se alinea con él
        float x = ((RectTransform)modelo.transform).anchoredPosition.x;
        v.centro = x;

        // Cajita de color con el estado de la identidad
        var caja = new GameObject("CajaDeIdentidad", typeof(RectTransform), typeof(Image));
        caja.layer = modelo.gameObject.layer;
        v.cajaEstado = caja.GetComponent<Image>();
        v.cajaEstado.raycastTarget = false;
        v.Redondear(v.cajaEstado);
        var cr = (RectTransform)caja.transform;
        cr.SetParent(padre, false);
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
        cr.anchoredPosition = new Vector2(x, 26);
        cr.sizeDelta = new Vector2(316, 68);

        v.estado = Object.Instantiate(texto, cr);
        v.estado.name = "EstadoDeIdentidad";
        var r = v.estado.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(14, 6); r.offsetMax = new Vector2(-14, -6);
        v.estado.alignment = TextAnchor.MiddleCenter;
        v.estado.color = Oscuro;
        v.estado.resizeTextForBestFit = true;
        v.estado.resizeTextMinSize = 11;
        v.estado.resizeTextMaxSize = 16;
        v.estado.text = "";
        caja.SetActive(false);

        // Botón principal: el mismo dibujo y letra que Actualizar, más ancho y alto para distinguirlo
        v.boton = Object.Instantiate(modelo, padre);
        v.boton.name = "BotonVerificarIdentidad";
        v.boton.onClick = new Button.ButtonClickedEvent();
        var rect = (RectTransform)v.boton.transform;
        rect.anchoredPosition = new Vector2(x, -44);
        rect.sizeDelta = new Vector2(286, 42);
        v.boton.GetComponentInChildren<Text>(true).text = ContratoBiometria.Titulo;
        v.boton.onClick.AddListener(v.PedirConsentimiento);
        v.boton.gameObject.SetActive(false);
        return v;
    }

    Sprite pixelado;

    // Caja de esquinas escalonadas y borde, como las del resto de la app. El borde es un tono más oscuro
    // del color que se le ponga a la imagen. Se estira en 9 partes, así las esquinas no se deforman.
    void Redondear(Image imagen)
    {
        if (pixelado == null)
        {
            const int lado = 12;
            var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var borde = new Color(0.6f, 0.6f, 0.62f);
            for (int x = 0; x < lado; x++)
                for (int y = 0; y < lado; y++)
                {
                    int dx = Mathf.Min(x, lado - 1 - x), dy = Mathf.Min(y, lado - 1 - y);
                    int esquina = dx + dy;   // los píxeles de la punta quedan vacíos
                    Color color = esquina < 2 ? Color.clear : dx == 0 || dy == 0 || esquina == 2 ? borde : Color.white;
                    textura.SetPixel(x, y, color);
                }
            textura.Apply();
            // 100/3 píxeles por unidad: cada píxel del dibujo mide 3 unidades de la pantalla
            pixelado = Sprite.Create(textura, new Rect(0, 0, lado, lado), Vector2.one / 2, 100f / 3, 0, SpriteMeshType.FullRect,
                                     Vector4.one * 4);
        }
        imagen.sprite = pixelado;
        imagen.type = Image.Type.Sliced;
    }

    // Verde si está verificada, rojo si no se pudo, celeste mientras se revisa y amarillo si falta
    static Color ColorDe(EstadoDeIdentidad e)
    {
        if (e != null && e.dni_coincide == "no_coincide") return new Color(0.98f, 0.85f, 0.83f);
        if (e != null && e.identity_result == "aprobado") return new Color(0.82f, 0.93f, 0.83f);
        if (e != null && e.identity_result == "rechazado") return new Color(0.98f, 0.85f, 0.83f);
        if (e != null && (e.identity_result == "dudoso" || e.provider_status == "In Progress")) return new Color(0.83f, 0.90f, 0.97f);
        return new Color(0.99f, 0.93f, 0.76f);
    }

    // Lo llama la pantalla cada vez que carga el estado de la cuenta
    public void Mostrar(Profesional p)
    {
        profesional = p;
        bool sinVerificar = p != null && p.verification_status == "pending";
        boton.gameObject.SetActive(sinVerificar);
        cajaEstado.gameObject.SetActive(sinVerificar);
        cajaEstado.color = ColorDe(null);
        explicacion.gameObject.SetActive(!sinVerificar);
        // Se sube un poco el estado de la cuenta para que entre lo de abajo
        cabecera.rectTransform.anchoredPosition = sinVerificar ? new Vector2(centro, 92) : lugarCabecera;
        cabecera.rectTransform.sizeDelta = sinVerificar ? new Vector2(320, 50) : tamanoCabecera;
        if (sinVerificar) StartCoroutine(CargarEstado());
    }

    IEnumerator CargarEstado()
    {
        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoBiometria.RutaMiVerificacion(profesional.id), null, (c, t) => { codigo = c; texto = t; });
        EstadoDeIdentidad actual = null;
        if (PedidoSupabase.Exito(codigo))
        {
            var lista = PedidoSupabase.LeerLista<ListaDeEstadosDeIdentidad>(texto).items;
            if (lista != null && lista.Length > 0) actual = lista[0];
        }
        estado.text = ContratoBiometria.TextoEstado(actual);
        cajaEstado.color = ColorDe(actual);
        boton.gameObject.SetActive(ContratoBiometria.PuedeIniciar(actual));
        boton.GetComponentInChildren<Text>(true).text = ContratoBiometria.TextoBoton(actual);
    }

    // La ventana usa la misma tarjeta, cinta y letra de título que ya tiene la pantalla
    void PedirConsentimiento()
    {
        if (trabajando || ventana != null) return;
        Canvas lienzo = boton.GetComponentInParent<Canvas>().rootCanvas;

        ventana = new GameObject("ConsentimientoBiometrico", typeof(RectTransform), typeof(Image));
        ventana.layer = boton.gameObject.layer;
        var fondo = (RectTransform)ventana.transform;
        fondo.SetParent(lienzo.transform, false);
        fondo.anchorMin = Vector2.zero; fondo.anchorMax = Vector2.one; fondo.offsetMin = fondo.offsetMax = Vector2.zero;
        ventana.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.2f, 0.7f);
        var capa = ventana.AddComponent<Canvas>();
        capa.overrideSorting = true; capa.sortingOrder = 600;
        ventana.AddComponent<GraphicRaycaster>();

        // Todo va en un contenedor que se achica si la pantalla es baja (a 1920x1080 el lienzo mide 800x450)
        var contenido = new GameObject("Contenido", typeof(RectTransform));
        contenido.layer = ventana.layer;
        var hoja = (RectTransform)contenido.transform;
        hoja.SetParent(fondo, false);
        Colocar(hoja, Vector2.zero, new Vector2(620, 440));
        Vector2 pantalla = ((RectTransform)lienzo.transform).rect.size;
        hoja.localScale = Vector3.one * Mathf.Min(1f, pantalla.x / 640f, pantalla.y / 446f);

        Colocar(Decorado(lienzo, "Tarjeta", hoja), new Vector2(0, -15), new Vector2(600, 402));
        Colocar(Decorado(lienzo, "CintaTitulo", hoja), new Vector2(0, 188), new Vector2(430, 48));

        Transform modeloTitulo = lienzo.transform.Find("Titulo");
        Text titulo = modeloTitulo != null
            ? Object.Instantiate(modeloTitulo.GetComponent<Text>(), hoja)
            : NuevoTexto(hoja, "Titulo", "", 28, FontStyle.Bold);
        titulo.text = ContratoBiometria.Titulo;
        Colocar(titulo.rectTransform, new Vector2(0, 189), new Vector2(400, 40));

        Parrafo(hoja, ContratoBiometria.ConsentimientoIntro, new Vector2(0, 139), new Vector2(520, 44), 16);

        Color[] colores = { new Color(0.83f, 0.90f, 0.97f), new Color(0.82f, 0.93f, 0.83f), new Color(0.99f, 0.93f, 0.76f) };
        for (int i = 0; i < ContratoBiometria.ConsentimientoPuntos.Length; i++)
        {
            var punto = new GameObject("Punto" + i, typeof(RectTransform), typeof(Image));
            punto.layer = ventana.layer;
            punto.transform.SetParent(hoja, false);
            var imagen = punto.GetComponent<Image>();
            Redondear(imagen);
            imagen.color = colores[i % colores.Length];
            var rect = (RectTransform)punto.transform;
            Colocar(rect, new Vector2(0, 85 - i * 57), new Vector2(520, 51));
            Parrafo(rect, ContratoBiometria.ConsentimientoPuntos[i], Vector2.zero, new Vector2(490, 42), 15);
        }

        Parrafo(hoja, ContratoBiometria.ConsentimientoFinal, new Vector2(0, -86), new Vector2(520, 38), 13);

        Button acepto = Copia("Acepto", "Acepto y continúo", hoja);
        Button ahoraNo = Copia("AhoraNo", "Ahora no", hoja);
        Colocar((RectTransform)acepto.transform, new Vector2(-128, -146), new Vector2(234, 40));
        Colocar((RectTransform)ahoraNo.transform, new Vector2(128, -146), new Vector2(234, 40));
        ahoraNo.GetComponent<Image>().color = new Color(0.82f, 0.82f, 0.82f);   // secundario, más apagado
        acepto.onClick.AddListener(() => { Cerrar(); StartCoroutine(Iniciar()); });
        ahoraNo.onClick.AddListener(Cerrar);
    }

    // Copia un dibujo de la escena; si no está, usa una caja lisa para que la ventana igual se lea
    RectTransform Decorado(Canvas lienzo, string nombre, Transform padre)
    {
        Transform modelo = lienzo.transform.Find(nombre);
        if (modelo != null)
        {
            var copia = (RectTransform)Object.Instantiate(modelo, padre);
            copia.gameObject.SetActive(true);
            foreach (Graphic g in copia.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            return copia;
        }
        var caja = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        caja.layer = padre.gameObject.layer;
        caja.transform.SetParent(padre, false);
        Redondear(caja.GetComponent<Image>());
        return (RectTransform)caja.transform;
    }

    static void Colocar(RectTransform rect, Vector2 posicion, Vector2 tamano)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
    }

    void Parrafo(Transform padre, string contenido, Vector2 posicion, Vector2 tamano, int letra)
    {
        Text t = NuevoTexto(padre, "Texto", contenido, letra, FontStyle.Normal);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 11;
        t.resizeTextMaxSize = letra;
        Colocar(t.rectTransform, posicion, tamano);
    }

    Button Copia(string nombre, string texto, Transform padre)
    {
        Button b = Object.Instantiate(boton, padre);
        b.name = nombre;
        b.onClick = new Button.ButtonClickedEvent();
        b.gameObject.SetActive(true);
        b.interactable = true;
        b.GetComponentInChildren<Text>(true).text = texto;
        return b;
    }

    Text NuevoTexto(Transform padre, string nombre, string contenido, int tamano, FontStyle estilo)
    {
        var o = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        o.layer = padre.gameObject.layer;
        o.transform.SetParent(padre, false);
        Text t = o.GetComponent<Text>();
        t.font = estado.font;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.color = new Color(0.1f, 0.18f, 0.15f);
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.text = contenido;
        return t;
    }

    void Cerrar()
    {
        if (ventana != null) Destroy(ventana);
        ventana = null;
    }

    IEnumerator Iniciar()
    {
        trabajando = true;
        boton.interactable = false;
        mensaje.text = "Abriendo la verificación...";

        int codigo = 0;
        string texto = "";
        yield return PedidoSupabase.Enviar(ContratoBiometria.RutaCrearSesion, ContratoBiometria.CuerpoCrearSesion, (c, t) => { codigo = c; texto = t; });
        boton.interactable = true;
        trabajando = false;

        SesionDeVerificacion sesion = null;
        try { sesion = JsonUtility.FromJson<SesionDeVerificacion>(texto); } catch { }
        if (!PedidoSupabase.Exito(codigo) || sesion == null || !ContratoBiometria.EsDireccionDeDidit(sesion.url))
        {
            mensaje.text = ContratoBiometria.MensajeDeError(codigo, sesion != null ? sesion.error : null);
            yield break;
        }
        mensaje.text = "Se abrió la verificación en el navegador. Cuando termines, volvé y tocá Actualizar.";
        Application.OpenURL(sesion.url);
    }
}
