using System;
using System.Collections.Generic;

// La gama de la app: cada color de fondo es una combinación de varios tonos. Con "Original" es "Cielo" (celestes,
// azules, verdes y amarillos); si la familia o el niño eligen rosa, verde, celeste, lila o amarillo, hay una
// combinación alrededor de ese color. Dice de qué tono va cada dibujo según su imagen y el nombre del objeto;
// los dibujos y las escenas no se tocan. No usa Unity.
public static class Cielo
{
    public class Color
    {
        public string Nombre;      // para qué se usa
        public string Gama;        // id del fondo al que pertenece
        public int R, G, B;
        public float Referencia;   // claridad del tono principal del dibujo: ahí queda exactamente este color
        public float Paisaje;      // si es mayor que cero, solo se pinta lo gris; con 1 el resto queda como está dibujado

        public string Clave => Gama + ":" + Nombre;
    }

    // Fondo del menú y de los juegos con "Original": solo se pinta el marco gris; el paisaje no se toca
    static Color Paisaje(Color fondo) =>
        new Color { Gama = fondo.Gama, Nombre = "paisaje", R = fondo.R, G = fondo.G, B = fondo.B, Referencia = 0.664f, Paisaje = 1f };

    // Los tonos de una combinación
    class Tonos
    {
        public Color Principal, Secundario, Campo, FilaCeleste, FilaAmarilla, Cinta, Tarjeta, Fondo;
        public Color[] Filas;
    }

    static Color C(string gama, string nombre, int rgb, float referencia) =>
        new Color { Gama = gama, Nombre = nombre, R = rgb >> 16, G = (rgb >> 8) & 255, B = rgb & 255, Referencia = referencia };

    static Tonos Armar(string gama, int principal, int secundario, int fila1, int fila2, int fila3, int cinta, int tarjeta, int fondo) =>
        new Tonos
        {
            Principal = C(gama, "principal", principal, 0.62f),     // botón de la acción
            Secundario = C(gama, "secundario", secundario, 0.62f),  // volver, flechas, pestañas
            Campo = C(gama, "campo", fila1, 0.62f),                 // donde se escribe
            Filas = new[] { C(gama, "fila 1", fila1, 0.62f), C(gama, "fila 2", fila2, 0.62f), C(gama, "fila 3", fila3, 0.62f) },
            FilaCeleste = C(gama, "renglon 1", fila1, 0.80f),       // renglones del panel del profesional
            FilaAmarilla = C(gama, "renglon 2", fila2, 0.78f),
            Cinta = C(gama, "cinta", cinta, 0.515f),
            Tarjeta = C(gama, "tarjeta", tarjeta, 0.915f),
            Fondo = C(gama, "fondo", fondo, 0.50f),                 // fondo del ingreso, perfiles y ajustes
        };

    static readonly Dictionary<string, Tonos> Gamas = new Dictionary<string, Tonos>
    {
        //                          principal  secundario  fila 1    fila 2    fila 3    cinta     tarjeta   fondo
        { Apariencia.Original, Armar(Apariencia.Original, 0xB3C787, 0xA5B7E2, 0xBBD1EE, 0xF3DDB0, 0xD3DFB4, 0x8F9ED5, 0xF7F2F6, 0xBBD1EE) },
        { "rosa",     Armar("rosa",     0xDBA7BE, 0xC5B8DD, 0xF2E0E9, 0xF5E2D0, 0xE6DCF0, 0xA66988, 0xFCF5F7, 0xE6CBD9) },
        { "verde",    Armar("verde",    0x9CC092, 0xAECFCB, 0xDDECD8, 0xF7ECC3, 0xD4E9E7, 0x628F72, 0xF7FAED, 0xBED6BB) },
        { "celeste",  Armar("celeste",  0x96C7D1, 0xB2C3DB, 0xDCEEF2, 0xD8E0EF, 0xDDEFE7, 0x56879B, 0xF3F9FB, 0xB8D8DF) },
        { "lila",     Armar("lila",     0xBCA7D3, 0xB2C3DB, 0xEAE3F2, 0xF2E0E9, 0xE0E6F2, 0x7F699D, 0xF9F6FC, 0xCCC1DD) },
        { "amarillo", Armar("amarillo", 0xE5CE89, 0xDFB79B, 0xF9F0D2, 0xF4E0CD, 0xE5ECD2, 0xB28D55, 0xFCF9ED, 0xEEE0B6) },
    };

    static bool Empieza(string texto, params string[] inicios)
    {
        foreach (string inicio in inicios)
            if (texto.StartsWith(inicio, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    // null si ese dibujo queda como está. "lugar" es la posición del objeto entre sus hermanos.
    public static Color Para(string imagen, string objeto, int lugar, string fondo = Apariencia.Original)
    {
        if (fondo == null || !Gamas.TryGetValue(fondo, out Tonos t)) t = Gamas[Apariencia.Original];
        imagen = imagen ?? "";
        objeto = (objeto ?? "").Trim(' ', '\'');
        if (imagen.StartsWith("fondoiniciarsesion")) return t.Fondo;
        if (imagen.StartsWith("fondomemomenu"))                            // es todo gris: se pinta entero, en cualquier color
            return new Color { Gama = t.Fondo.Gama, Nombre = "gris", R = t.Fondo.R, G = t.Fondo.G, B = t.Fondo.B, Referencia = 0.664f };
        // Con un color elegido, el paisaje se tiñe entero de ese color (lo hace el aplicador)
        if (imagen.StartsWith("fondomemocard")) return t.Fondo.Gama == Apariencia.Original ? Paisaje(t.Fondo) : null;
        if (imagen.StartsWith("panel_profesional") || imagen.StartsWith("panel_ventana")) return t.Tarjeta;
        if (imagen.StartsWith("cinta_profesional")) return t.Cinta;
        if (imagen.StartsWith("fila_salvia")) return t.FilaCeleste;
        if (imagen.StartsWith("fila_agua")) return t.FilaAmarilla;
        if (imagen.StartsWith("iniciarsesion")) return t.Principal;
        // Los botones de los perfiles conservan su color: es con el que cada niño se reconoce
        if (imagen != "botones2_verde" || objeto.StartsWith("Plantilla")) return null;

        if (Empieza(objeto, "Email", "Contrasena", "Codigo", "Nueva", "Repetir", "ConInput", "Dni", "Apellido", "Anio", "Mes", "Dia", "Saldo", "Motivo")
            || objeto.EndsWith("Input") || objeto == "Nombre" || objeto == "NombreDino")
            return t.Campo;
        if (Empieza(objeto, "Fila", "Boton0", "Boton1", "Boton2", "Boton3", "Boton4", "Opcion", "BotonPerfil", "Perfil", "Paciente"))
            return t.Filas[Math.Abs(lugar) % t.Filas.Length];
        if (Empieza(objeto, "BotonVolver", "BotonAtras", "BotonCancelar", "BotonSalir", "BotonCerrar", "BotonMasTarde",
                "BotonEliminar", "BotonRechazar", "Anterior", "Siguiente", "BotonAnterior", "BotonSiguiente", "Pestana", "Copiar", "Quitar"))
            return t.Secundario;
        return t.Principal;
    }
}
