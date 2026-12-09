using System;
using System.Collections.Generic;
using System.Linq;

// El armario del dino: qué accesorios hay, cuánto cuestan y cómo se compran y se ponen. No usa Unity.
// Cada juego terminado da una estrella; equivocarse nunca resta. Los precios son criterios de trabajo.
public static class Armario
{
    public enum Ranura { Cuerpo, Ojos, Cabeza }   // de cada una se usa uno; en este orden se dibujan

    public class Accesorio
    {
        public string Id, Nombre;
        public Ranura Ranura;
        public int Precio;
        public int X, Y, Ancho, Alto;   // dónde está el dibujo dentro del cuadro de 256 (para el ícono)
    }

    public static readonly Accesorio[] Accesorios =
    {
        A("flor", "Flor", Ranura.Cabeza, 3, 132, 160, 48, 48),
        A("mono", "Moño", Ranura.Cabeza, 3, 60, 148, 64, 60),
        A("panuelo", "Pañuelo", Ranura.Cuerpo, 3, 60, 56, 96, 44),
        A("corbatin", "Corbatín", Ranura.Cuerpo, 3, 100, 44, 52, 40),
        A("lentes", "Lentes", Ranura.Ojos, 5, 72, 116, 108, 36),
        A("gorra", "Gorra", Ranura.Cabeza, 5, 48, 124, 160, 104),
        A("bufanda", "Bufanda", Ranura.Cuerpo, 5, 84, 32, 88, 64),
        A("auriculares", "Auriculares", Ranura.Cabeza, 5, 56, 108, 144, 80),
        A("gorro", "Gorro", Ranura.Cabeza, 5, 72, 104, 116, 124),
        A("sombrero", "Sombrero", Ranura.Cabeza, 5, 64, 156, 132, 64),
        A("antiparras", "Antiparras", Ranura.Cabeza, 5, 72, 128, 112, 64),
        A("chaleco", "Chaleco", Ranura.Cuerpo, 8, 84, 32, 88, 60),
        A("buzo", "Buzo", Ranura.Cuerpo, 8, 76, 24, 104, 68),
        A("corona", "Corona", Ranura.Cabeza, 12, 72, 124, 112, 76),
    };

    static Accesorio A(string id, string nombre, Ranura ranura, int precio, int x, int y, int ancho, int alto) =>
        new Accesorio { Id = id, Nombre = nombre, Ranura = ranura, Precio = precio, X = x, Y = y, Ancho = ancho, Alto = alto };

    public static Accesorio Buscar(string id) => Array.Find(Accesorios, a => a.Id == id);

    // La base guarda las listas como "flor,lentes"; se ignora lo repetido o desconocido
    public static List<string> Leer(string texto) =>
        (texto ?? "").Split(',').Select(t => t.Trim()).Where(t => Buscar(t) != null).Distinct().ToList();

    public static string Escribir(IEnumerable<string> ids) => string.Join(",", ids);

    // De una parte del cuerpo: lo que ya es suyo (para el armario) y lo que todavía no (para la tienda)
    public static Accesorio[] Propios(ICollection<string> comprados, Ranura ranura) =>
        Accesorios.Where(a => a.Ranura == ranura && comprados.Contains(a.Id)).ToArray();

    public static Accesorio[] EnVenta(ICollection<string> comprados, Ranura ranura) =>
        Accesorios.Where(a => a.Ranura == ranura && !comprados.Contains(a.Id)).ToArray();

    // Para las frases del dino: "para la cabeza"
    public static string Parte(Ranura ranura) =>
        ranura == Ranura.Cabeza ? "la cabeza" : ranura == Ranura.Ojos ? "los ojos" : "el cuerpo";

    // Estrellas que quedan: las ganadas menos lo que costó lo que ya se compró
    public static int Saldo(int ganadas, IEnumerable<string> comprados) =>
        Math.Max(0, ganadas - comprados.Sum(id => Buscar(id)?.Precio ?? 0));

    public static int Faltan(Accesorio a, int saldo) => Math.Max(0, a.Precio - saldo);

    // Si lo tiene puesto se lo saca; si no, se lo pone en lugar del que ocupaba esa parte
    public static List<string> Cambiar(IEnumerable<string> puestos, string id)
    {
        var nuevos = puestos.ToList();
        if (nuevos.Remove(id)) return nuevos;
        Ranura ranura = Buscar(id).Ranura;
        nuevos.RemoveAll(p => Buscar(p).Ranura == ranura);
        nuevos.Add(id);
        return nuevos.OrderBy(p => Buscar(p).Ranura).ToList();
    }

    public static string Estrellas(int cantidad) => cantidad + (cantidad == 1 ? " estrella" : " estrellas");

    // ---- colores del dino: no cuestan estrellas
    public class ColorDino
    {
        public string Id, Nombre;
        public float Tono = -1, Saturacion = 1, Luz = 1;   // Tono de 0 a 1; -1 deja el dibujo como está
        public int[] Muestra;                              // RGB del cuadradito para elegirlo
    }

    public static readonly ColorDino[] Colores =
    {
        new ColorDino { Id = "original", Nombre = "Original", Muestra = new[] { 190, 205, 240 } },
        new ColorDino { Id = "lila", Nombre = "Lila", Tono = 0.74f, Muestra = new[] { 215, 190, 245 } },
        new ColorDino { Id = "rosa", Nombre = "Rosa", Tono = 0.93f, Muestra = new[] { 245, 185, 215 } },
        new ColorDino { Id = "verde", Nombre = "Verde", Tono = 0.38f, Saturacion = 0.85f, Muestra = new[] { 180, 232, 195 } },
        new ColorDino { Id = "turquesa", Nombre = "Turquesa", Tono = 0.49f, Muestra = new[] { 170, 235, 232 } },
        new ColorDino { Id = "naranja", Nombre = "Naranja", Tono = 0.06f, Saturacion = 1.1f, Muestra = new[] { 250, 195, 160 } },
        new ColorDino { Id = "amarillo", Nombre = "Amarillo", Tono = 0.12f, Saturacion = 1.1f, Luz = 1.04f, Muestra = new[] { 250, 225, 150 } },
    };

    const string PrefijoColor = "color_";

    // El color va en la misma lista que lo puesto: "flor,color_rosa". Sin nada, el original (0).
    public static int IndiceColor(string apariencia)
    {
        foreach (string parte in (apariencia ?? "").Split(','))
        {
            string p = parte.Trim();
            if (p.StartsWith(PrefijoColor, StringComparison.Ordinal))
                return Math.Max(0, Array.FindIndex(Colores, c => c.Id == p.Substring(PrefijoColor.Length)));
        }
        return 0;
    }

    // Lo que se guarda en pet_appearance: lo puesto y el color
    public static string Apariencia(IEnumerable<string> puestos, int color) =>
        color <= 0 ? Escribir(puestos) : Escribir(puestos.Concat(new[] { PrefijoColor + Colores[color].Id }));

    // ---- pedidos
    public const string RutaEstrellas = "/rest/v1/rpc/pet_stars";

    public static string CuerpoEstrellas(string perfilId) => "{\"p_profile_id\":" + ContratoSubida.Texto(perfilId) + "}";

    public static string RutaDino(string perfilId) =>
        "/rest/v1/profiles?select=id,pet_items,pet_appearance&id=eq." + Uri.EscapeDataString(perfilId);

    // La apariencia y, si se pasa, el nombre del dino (al elegirlos al crear el perfil)
    public static string CuerpoApariencia(string apariencia, string nombre = null) =>
        "{\"pet_appearance\":" + ContratoSubida.Texto(apariencia) +
        (nombre != null ? ",\"pet_name\":" + ContratoSubida.Texto(nombre) : "") + "}";

    // ---- nombre del dino
    public const int LargoDelNombre = 15;

    // Sin espacios de más y con un largo razonable; vacío significa que no tiene nombre
    public static string LimpiarNombre(string texto)
    {
        string limpio = string.Join(" ", (texto ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        return limpio.Length > LargoDelNombre ? limpio.Substring(0, LargoDelNombre).TrimEnd() : limpio;
    }

    // null si está bien: solo letras, números, espacios y guiones
    public static string ProblemaDelNombre(string texto)
    {
        foreach (char c in LimpiarNombre(texto))
            if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-') return "Usá solo letras y números.";
        return null;
    }

    public static string FraseColor(int color) =>
        color <= 0 ? "¡Este es mi color!" : "¡Mirá, soy " + Colores[color].Nombre.ToLowerInvariant() + "!";

    // pet_items: lo comprado; pet_appearance: lo que tiene puesto y su color
    public static string CuerpoDino(IEnumerable<string> comprados, string apariencia) =>
        "{\"pet_items\":" + ContratoSubida.Texto(Escribir(comprados)) +
        ",\"pet_appearance\":" + ContratoSubida.Texto(apariencia) + "}";
}
