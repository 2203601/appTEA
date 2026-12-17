using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escenas Armario y Tienda (para el niño, sin contraseña); las dos separan las cosas en Cabeza, Ojos y Cuerpo.
// En el armario le pone y le saca lo que ya tiene y le cambia el color (sin costo).
// En la tienda compra con las estrellas que ganó en los juegos.
// Comprar pide un segundo toque; no alcanzar no es un error.
public class PantallaArmario : MonoBehaviour
{
    [Serializable]
    class ListaDeDinos { public Perfil[] items; }

    [SerializeField] private bool esTienda;
    [SerializeField] private Text saldo;             // solo en la tienda
    [SerializeField] private Button[] casillas;      // cada una con "Icono" (Image) y "Precio" (Text)
    [SerializeField] private Button botonComprar;
    [SerializeField] private Button botonVolver;
    [SerializeField] private DinoQueResponde dino;
    [SerializeField] private Button pestañaCabeza;
    [SerializeField] private Button pestañaOjos;
    [SerializeField] private Button pestañaCuerpo;
    [SerializeField] private Button pestañaColores;   // solo en el armario
    [SerializeField] private Button botonOtra;        // del armario a la tienda y al revés

    string perfil;
    int ganadas;
    List<string> comprados = new List<string>();
    List<string> puestos = new List<string>();
    Armario.Accesorio porComprar;
    int color;              // índice en Armario.Colores
    Armario.Ranura parte = Armario.Ranura.Cabeza;
    bool viendoColores;
    bool listo;      // ya llegaron los datos
    bool guardando;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        Guid elegido = auth != null && auth.HaySesion ? PerfilElegido.Obtener(auth.Sesion.UsuarioId) : Guid.Empty;
        if (elegido == Guid.Empty)
        {
            SceneManager.LoadScene(Flujo.EscenaTrasIngreso());
            return;
        }
        perfil = elegido.ToString();

        for (int i = 0; i < casillas.Length; i++)
        {
            int numero = i;
            casillas[i].onClick.AddListener(() =>
            {
                if (viendoColores) ElegirColor(numero);
                else Tocar(numero);
            });
        }
        botonComprar.onClick.AddListener(Comprar);
        pestañaCabeza.onClick.AddListener(() => VerParte(Armario.Ranura.Cabeza));
        pestañaOjos.onClick.AddListener(() => VerParte(Armario.Ranura.Ojos));
        pestañaCuerpo.onClick.AddListener(() => VerParte(Armario.Ranura.Cuerpo));
        if (pestañaColores != null) pestañaColores.onClick.AddListener(VerColores);
        botonOtra.onClick.AddListener(() => SceneManager.LoadScene(esTienda ? Flujo.EscenaArmario : Flujo.EscenaTienda));
        botonVolver.onClick.AddListener(() => SceneManager.LoadScene(Flujo.EscenaInicio));

        Dibujar();
        Cargar();
    }

    void Cargar()
    {
        Decir(esTienda ? "Estoy abriendo la tienda..." : "Estoy abriendo el armario...");
        StartCoroutine(PedidoSupabase.Enviar(Armario.RutaDino(perfil), null, (codigo, texto) =>
        {
            if (this == null) return;
            Perfil[] filas = PedidoSupabase.Exito(codigo) ? PedidoSupabase.LeerLista<ListaDeDinos>(texto).items : null;
            if (filas == null || filas.Length == 0)
            {
                NoSePudo(codigo);
                return;
            }
            comprados = Armario.Leer(filas[0].pet_items);
            puestos = Armario.Leer(filas[0].pet_appearance);
            color = Armario.IndiceColor(filas[0].pet_appearance);
            Mostrar();

            if (!esTienda)
            {
                Listo();
                return;
            }
            StartCoroutine(PedidoSupabase.Enviar(Armario.RutaEstrellas, Armario.CuerpoEstrellas(perfil), (c, t) =>
            {
                if (this == null) return;
                if (!PedidoSupabase.Exito(c) || !int.TryParse(t.Trim(), out ganadas))
                {
                    NoSePudo(c);
                    return;
                }
                Listo();
            }));
        }));
    }

    void Listo()
    {
        listo = true;
        VerParte(parte);
    }

    void NoSePudo(int codigo) =>
        Decir(codigo == 0 ? "No hay internet. Probemos más tarde." : "No pude abrirlo. Probemos más tarde.");

    // El dino de todas las pantallas se ve como quedó guardado
    void Mostrar()
    {
        VestidorDelDino.Guardar(perfil, Armario.Apariencia(puestos, color));
        AplicadorDeApariencia.Refrescar();
    }

    void VerParte(Armario.Ranura nueva)
    {
        parte = nueva;
        viendoColores = false;
        porComprar = null;
        Dibujar();
        if (!listo) return;
        bool hay = Lista().Length > 0;
        if (esTienda)
            Decir(hay ? "¿Qué compramos?" : "¡Ya tenemos todo para " + Armario.Parte(parte) + "!", true);
        else
            Decir(hay ? "¿Qué me pongo?" : "No tengo nada para " + Armario.Parte(parte) + ". ¡Vamos a la tienda!", true);
    }

    void VerColores()
    {
        viendoColores = true;
        porComprar = null;
        Dibujar();
        if (listo) Decir("¿De qué color me querés?", true);
    }

    // Los accesorios de la parte elegida
    Armario.Accesorio[] Lista() =>
        esTienda ? Armario.EnVenta(comprados, parte) : Armario.Propios(comprados, parte);

    void ElegirColor(int indice)
    {
        if (!listo || guardando || indice >= Armario.Colores.Length || indice == color) return;
        Guardar(comprados, puestos, indice,
            indice == 0 ? "¡Volví a mi color!" : "¡Mirá mi color " + Armario.Colores[indice].Nombre.ToLowerInvariant() + "!", true);
    }

    void Tocar(int indice)
    {
        if (!listo || guardando || indice >= Lista().Length) return;
        Armario.Accesorio a = Lista()[indice];
        porComprar = null;

        if (!esTienda)
        {
            var nuevos = Armario.Cambiar(puestos, a.Id);
            bool seLoPone = nuevos.Contains(a.Id);
            if (seLoPone) ServicioDeSonido.Reproducir("ponerse");
            Guardar(comprados, nuevos, color, seLoPone ? "¡Me encanta!" : "Lo guardo en el armario.", seLoPone);
        }
        else
        {
            int faltan = Armario.Faltan(a, Armario.Saldo(ganadas, comprados));
            if (faltan == 0)
            {
                porComprar = a;
                Decir(a.Nombre + ": cuesta " + Armario.Estrellas(a.Precio) + ". ¿Lo querés?");
            }
            else
                Decir("Para " + a.Nombre.ToLowerInvariant() + (faltan == 1 ? " falta " : " faltan ") +
                      Armario.Estrellas(faltan) + ". ¡Juguemos!");
        }
        Dibujar();
    }

    void Comprar()
    {
        if (porComprar == null || guardando) return;
        var nuevosComprados = new List<string>(comprados) { porComprar.Id };
        var nuevosPuestos = puestos.Contains(porComprar.Id) ? puestos : Armario.Cambiar(puestos, porComprar.Id);
        porComprar = null;
        ServicioDeSonido.Reproducir("estrella");
        Guardar(nuevosComprados, nuevosPuestos, color, "¡Gracias! ¡Me queda hermoso!", true);
    }

    void Guardar(List<string> nuevosComprados, List<string> nuevosPuestos, int nuevoColor,
        string frase, bool festejar)
    {
        guardando = true;
        Dibujar();
        StartCoroutine(PedidoSupabase.Enviar(ContratoPerfiles.RutaModificar(perfil),
            Armario.CuerpoDino(nuevosComprados, Armario.Apariencia(nuevosPuestos, nuevoColor)), (codigo, texto) =>
            {
                if (this == null) return;
                guardando = false;
                // Si la base no dejó cambiarlo, devuelve una lista vacía
                if (!PedidoSupabase.Exito(codigo) || texto.Trim() == "[]")
                {
                    NoSePudo(codigo);
                }
                else
                {
                    comprados = nuevosComprados;
                    puestos = nuevosPuestos;
                    color = nuevoColor;
                    Mostrar();
                    Decir(frase, festejar);
                }
                Dibujar();
            }, "PATCH"));
    }

    void Dibujar()
    {
        int quedan = Armario.Saldo(ganadas, comprados);
        if (saldo != null) saldo.text = listo ? Armario.Estrellas(quedan) : "...";
        botonComprar.gameObject.SetActive(porComprar != null);

        // La pestaña abierta se ve apagada
        pestañaCabeza.interactable = viendoColores || parte != Armario.Ranura.Cabeza;
        pestañaOjos.interactable = viendoColores || parte != Armario.Ranura.Ojos;
        pestañaCuerpo.interactable = viendoColores || parte != Armario.Ranura.Cuerpo;
        if (pestañaColores != null) pestañaColores.interactable = !viendoColores;
        if (viendoColores)
        {
            DibujarColores();
            return;
        }

        Armario.Accesorio[] lista = Lista();
        for (int i = 0; i < casillas.Length; i++)
        {
            bool hay = listo && i < lista.Length;
            casillas[i].gameObject.SetActive(hay);
            if (!hay) continue;

            Armario.Accesorio a = lista[i];
            var icono = casillas[i].transform.Find("Icono").GetComponent<Image>();
            if (icono.sprite == null || icono.sprite.name != "ropa_" + a.Id) icono.sprite = RopaDelDino.Icono(a);
            icono.preserveAspect = true;
            casillas[i].transform.Find("Precio").GetComponent<Text>().text =
                esTienda ? a.Precio + " estr." : puestos.Contains(a.Id) ? "Puesto" : a.Nombre;
            // Lo que todavía no alcanza se ve apagado, pero se puede tocar para saber cuánto falta
            icono.color = !esTienda || a.Precio <= quedan ? Color.white : new Color(1, 1, 1, 0.45f);
        }
    }

    // Cada casilla muestra un cuadrado del color y su nombre
    void DibujarColores()
    {
        for (int i = 0; i < casillas.Length; i++)
        {
            bool hay = i < Armario.Colores.Length;
            casillas[i].gameObject.SetActive(hay);
            if (!hay) continue;

            Armario.ColorDino c = Armario.Colores[i];
            var icono = casillas[i].transform.Find("Icono").GetComponent<Image>();
            icono.sprite = null;
            icono.preserveAspect = false;
            icono.color = new Color32((byte)c.Muestra[0], (byte)c.Muestra[1], (byte)c.Muestra[2], 255);
            casillas[i].transform.Find("Precio").GetComponent<Text>().text = i == color ? "> " + c.Nombre : c.Nombre;
        }
    }

    void Decir(string frase, bool festejar = false)
    {
        if (dino != null) dino.Decir(frase, festejar);
    }
}
