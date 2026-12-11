using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// Documento PDF con diseño, sin librerías: hoja A4, franja de encabezado, secciones, cifras en recuadros,
// gráficos de barras, notas destacadas y pie con el número de página. Letra Helvetica (viene en todo lector de PDF).
// Se usa para el reporte de seguimiento, el reporte de egreso y la copia del profesional.
public class DocumentoPdf
{
    public const float Ancho = 595f, Alto = 842f, Margen = 48f;

    // Colores de la app (gama verde del profesional)
    static readonly float[] Verde = { 0.18f, 0.42f, 0.37f };
    static readonly float[] VerdeClaro = { 0.37f, 0.61f, 0.55f };
    static readonly float[] VerdeSuave = { 0.85f, 0.93f, 0.90f };
    static readonly float[] Crema = { 0.96f, 0.97f, 0.94f };
    static readonly float[] Borde = { 0.82f, 0.86f, 0.83f };
    static readonly float[] Tinta = { 0.13f, 0.16f, 0.15f };
    static readonly float[] Gris = { 0.38f, 0.42f, 0.40f };
    static readonly float[] Blanco = { 1f, 1f, 1f };
    static readonly float[] Ambar = { 0.99f, 0.95f, 0.84f };
    static readonly float[] AmbarBorde = { 0.91f, 0.73f, 0.33f };

    enum Letra { Normal, Negrita, Cursiva }

    readonly string titulo;
    readonly string subtitulo;
    readonly List<StringBuilder> paginas = new List<StringBuilder>();
    StringBuilder c;
    float y;

    public int Paginas => paginas.Count;
    float AnchoUtil => Ancho - 2 * Margen;

    public DocumentoPdf(string titulo, string subtitulo)
    {
        this.titulo = titulo ?? "";
        this.subtitulo = subtitulo ?? "";
        NuevaPagina();
    }

    void NuevaPagina()
    {
        c = new StringBuilder();
        paginas.Add(c);
        if (paginas.Count == 1)
        {
            Rect(0, Alto - 112, Ancho, 112, Verde, null);
            Rect(0, Alto - 118, Ancho, 6, VerdeClaro, null);
            Texto("AMANCAY", Margen, Alto - 40, 9, Letra.Negrita, VerdeSuave);
            Texto(titulo, Margen, Alto - 70, 24, Letra.Negrita, Blanco);
            Texto(subtitulo, Margen, Alto - 94, 12, Letra.Normal, VerdeSuave);
            y = Alto - 148;
        }
        else
        {
            Texto("Amancay · " + titulo, Margen, Alto - 36, 9, Letra.Normal, Gris);
            Linea(Margen, Alto - 44, Ancho - Margen, Alto - 44, Borde, 0.8f);
            y = Alto - 68;
        }
    }

    void Asegurar(float alto)
    {
        if (y - alto < Margen + 24) NuevaPagina();
    }

    // ---- Bloques

    public void Seccion(string nombre)
    {
        Asegurar(64);
        y -= 12;
        Texto(nombre, Margen, y, 14, Letra.Negrita, Verde);
        Linea(Margen, y - 7, Ancho - Margen, y - 7, VerdeClaro, 1.2f);
        y -= 26;
    }

    public void Subtitulo(string texto)
    {
        Asegurar(30);
        Texto(texto, Margen, y, 11, Letra.Negrita, Tinta);
        y -= 16;
    }

    public void Parrafo(string texto, float tamano = 10.5f, bool cursiva = false, bool gris = false)
    {
        Letra letra = cursiva ? Letra.Cursiva : Letra.Normal;
        foreach (string renglon in Partir(texto ?? "", tamano, letra, AnchoUtil))
        {
            Asegurar(tamano + 5);
            Texto(renglon, Margen, y, tamano, letra, gris ? Gris : Tinta);
            y -= tamano + 5;
        }
        y -= 4;
    }

    // Renglones "Nombre: valor" con el nombre en negrita
    public void Dato(string nombre, string valor, float tamano = 10.5f)
    {
        Asegurar(tamano + 6);
        string etiqueta = nombre + ": ";
        Texto(etiqueta, Margen, y, tamano, Letra.Negrita, Tinta);
        float x = Margen + Medir(etiqueta, tamano, Letra.Negrita) + 2;
        var renglones = Partir(valor ?? "", tamano, Letra.Normal, Ancho - Margen - x);
        for (int i = 0; i < renglones.Count; i++)
        {
            if (i > 0) Asegurar(tamano + 5);
            Texto(renglones[i], x, y, tamano, Letra.Normal, Tinta);
            y -= tamano + 5;
        }
        if (renglones.Count == 0) y -= tamano + 5;
    }

    // Recuadros con un número grande y, debajo, qué es
    public void Cifras(IList<(string valor, string que)> cifras)
    {
        if (cifras == null || cifras.Count == 0) return;
        const float alto = 62, separacion = 12;
        Asegurar(alto + 16);
        float ancho = (AnchoUtil - separacion * (cifras.Count - 1)) / cifras.Count;
        for (int i = 0; i < cifras.Count; i++)
        {
            float x = Margen + i * (ancho + separacion);
            Rect(x, y - alto, ancho, alto, Crema, Borde);
            Rect(x, y - 4, ancho, 4, VerdeClaro, null);
            Centrado(cifras[i].valor, x + ancho / 2, y - 32, 20, Letra.Negrita, Verde);
            Centrado(cifras[i].que, x + ancho / 2, y - 50, 9, Letra.Normal, Gris);
        }
        y -= alto + 18;
    }

    // Recuadro ámbar suave, para la observación del profesional
    public void Nota(string nombre, string texto)
    {
        var renglones = Partir(texto ?? "", 10.5f, Letra.Normal, AnchoUtil - 24);
        float alto = 26 + renglones.Count * 15 + 8;
        Asegurar(alto + 10);
        Rect(Margen, y - alto, AnchoUtil, alto, Ambar, AmbarBorde);
        Rect(Margen, y - alto, 4, alto, AmbarBorde, null);
        Texto(nombre, Margen + 14, y - 18, 10, Letra.Negrita, Tinta);
        float renglonY = y - 34;
        foreach (string r in renglones)
        {
            Texto(r, Margen + 14, renglonY, 10.5f, Letra.Normal, Tinta);
            renglonY -= 15;
        }
        y -= alto + 14;
    }

    // Gráfico de barras de una métrica, de la partida más vieja a la más nueva, y la comparación debajo
    public void Grafico(string nombre, IList<(string fecha, double valor)> puntos, string unidad, string comparacion)
    {
        const float alto = 92;
        Asegurar(alto + 70);
        Texto(nombre, Margen, y, 10.5f, Letra.Negrita, Tinta);
        y -= 10;
        if (puntos == null || puntos.Count == 0)
        {
            y -= 6;
            Parrafo("Sin partidas completadas para graficar.", 9.5f, true, true);
            return;
        }

        float izquierda = Margen + 34, ancho = AnchoUtil - 34, abajo = y - alto;
        Rect(izquierda, abajo, ancho, alto, Crema, Borde);
        double tope = 0;
        foreach (var p in puntos) tope = Math.Max(tope, p.valor);
        foreach (float nivel in new[] { 0.5f, 1f })
            Linea(izquierda, abajo + alto * nivel * 0.9f, izquierda + ancho, abajo + alto * nivel * 0.9f, Borde, 0.6f);
        Texto(Numero(tope) + unidad, Margen, abajo + alto * 0.9f - 3, 8, Letra.Normal, Gris);
        Texto("0", Margen + 20, abajo + 2, 8, Letra.Normal, Gris);

        int lugares = Math.Max(puntos.Count, 8);
        float lugar = ancho / lugares;
        for (int i = 0; i < puntos.Count; i++)
        {
            float altura = tope <= 0 ? 0 : (float)(puntos[i].valor / tope) * alto * 0.9f;
            float x = izquierda + i * lugar + lugar * 0.18f, barra = lugar * 0.64f;
            if (altura < 1.5f) altura = 1.5f;   // un cero se ve como una marca
            Rect(x, abajo, barra, altura, VerdeClaro, null);
            Rect(x, abajo + altura - Math.Min(3, altura), barra, Math.Min(3, altura), Verde, null);
        }
        Texto(puntos[0].fecha, izquierda, abajo - 11, 8, Letra.Normal, Gris);
        if (puntos.Count > 1)
        {
            string ultima = puntos[puntos.Count - 1].fecha;
            Texto(ultima, izquierda + ancho - Medir(ultima, 8, Letra.Normal), abajo - 11, 8, Letra.Normal, Gris);
        }
        y = abajo - 26;
        if (!string.IsNullOrEmpty(comparacion)) Parrafo(comparacion, 9.5f, false, true);
        y -= 6;
    }

    public void Espacio(float alto) => y -= alto;

    // ---- Dibujo

    void Rect(float x, float yAbajo, float ancho, float alto, float[] relleno, float[] borde)
    {
        if (relleno != null) c.Append(Color(relleno, "rg"));
        if (borde != null) c.Append(Color(borde, "RG")).Append("0.8 w ");
        c.Append(N(x)).Append(' ').Append(N(yAbajo)).Append(' ').Append(N(ancho)).Append(' ').Append(N(alto)).Append(" re ")
         .Append(relleno != null && borde != null ? "B" : relleno != null ? "f" : "S").Append('\n');
    }

    void Linea(float x1, float y1, float x2, float y2, float[] color, float grosor)
    {
        c.Append(Color(color, "RG")).Append(N(grosor)).Append(" w ").Append(N(x1)).Append(' ').Append(N(y1)).Append(" m ")
         .Append(N(x2)).Append(' ').Append(N(y2)).Append(" l S\n");
    }

    void Texto(string texto, float x, float yBase, float tamano, Letra letra, float[] color)
    {
        c.Append("BT ").Append(Color(color, "rg")).Append('/').Append(Fuente(letra)).Append(' ').Append(N(tamano)).Append(" Tf ")
         .Append(N(x)).Append(' ').Append(N(yBase)).Append(" Td (").Append(Cadena(texto)).Append(") Tj ET\n");
    }

    void Centrado(string texto, float centro, float yBase, float tamano, Letra letra, float[] color) =>
        Texto(texto, centro - Medir(texto, tamano, letra) / 2, yBase, tamano, letra, color);

    static string Fuente(Letra letra) => letra == Letra.Negrita ? "F2" : letra == Letra.Cursiva ? "F3" : "F1";

    static string Color(float[] c, string operador) => N(c[0]) + " " + N(c[1]) + " " + N(c[2]) + " " + operador + " ";

    static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    static string Numero(double v) => v.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

    // ---- Medidas de Helvetica (milésimas del tamaño), para cortar renglones y centrar

    static readonly int[] Anchos =
    {
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,   // espacio a /
        556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,   // 0 a ?
        1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, // @ a O
        667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,  // P a _
        333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,  // ` a o
        556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584,       // p a ~
    };

    public static float Medir(string texto, float tamano, bool negrita = false) =>
        Medir(texto, tamano, negrita ? Letra.Negrita : Letra.Normal);

    static float Medir(string texto, float tamano, Letra letra)
    {
        float total = 0;
        foreach (char ch in texto ?? "")
        {
            char basica = Basica(ch);
            total += basica >= ' ' && basica <= '~' ? Anchos[basica - ' '] : 556;
        }
        return total / 1000f * tamano * (letra == Letra.Negrita ? 1.1f : 1f);
    }

    static char Basica(char ch)
    {
        string d = ch.ToString().Normalize(NormalizationForm.FormD);
        return d.Length > 0 && d[0] < 128 ? d[0] : ch == '¿' ? '?' : ch == '¡' ? '!' : ch == '·' ? '.' : ch;
    }

    // Corta en renglones que entran en el ancho, sin partir palabras
    static List<string> Partir(string texto, float tamano, Letra letra, float ancho)
    {
        var renglones = new List<string>();
        foreach (string linea in texto.Replace("\r", "").Split('\n'))
        {
            var actual = new StringBuilder();
            foreach (string palabra in linea.Split(' '))
            {
                string prueba = actual.Length == 0 ? palabra : actual + " " + palabra;
                if (actual.Length > 0 && Medir(prueba, tamano, letra) > ancho)
                {
                    renglones.Add(actual.ToString());
                    actual.Clear().Append(palabra);
                }
                else
                {
                    actual.Clear().Append(prueba);
                }
            }
            renglones.Add(actual.ToString());
        }
        return renglones;
    }

    // Texto en la codificación de las letras estándar del PDF (WinAnsi): un carácter por byte, con ( ) \ escapados
    public static string Cadena(string s)
    {
        var b = new StringBuilder();
        foreach (char ch in s ?? "")
        {
            char valor = (char)Byte(ch);
            if (valor == '(' || valor == ')' || valor == '\\') b.Append('\\');
            b.Append(valor);
        }
        return b.ToString();
    }

    static byte Byte(char ch)
    {
        switch (ch)
        {
            case '•': return 0x95;
            case '–': return 0x96;
            case '—': return 0x97;
            case '“': return 0x93;
            case '”': return 0x94;
            case '‘': return 0x91;
            case '’': return 0x92;
            case '…': return 0x85;
            case '€': return 0x80;
        }
        if (ch < 0x80 || (ch >= 0xA0 && ch <= 0xFF)) return (byte)ch;
        return (byte)'?';
    }

    static byte[] Bytes(string s)
    {
        var b = new byte[s.Length];
        for (int i = 0; i < s.Length; i++) b[i] = (byte)s[i];
        return b;
    }

    // ---- Armado del archivo

    public byte[] Crear()
    {
        // Pie de cada página
        for (int p = 0; p < paginas.Count; p++)
        {
            c = paginas[p];
            Linea(Margen, Margen - 6, Ancho - Margen, Margen - 6, Borde, 0.6f);
            Texto("Amancay", Margen, Margen - 20, 8.5f, Letra.Negrita, VerdeClaro);
            string numero = "Página " + (p + 1) + " de " + paginas.Count;
            Texto(numero, Ancho - Margen - Medir(numero, 8.5f, Letra.Normal), Margen - 20, 8.5f, Letra.Normal, Gris);
        }

        var salida = new MemoryStream();
        var posiciones = new List<long>();
        void Escribir(string s) { byte[] b = Bytes(s); salida.Write(b, 0, b.Length); }
        void Objeto(int numero, string cuerpo)
        {
            while (posiciones.Count < numero) posiciones.Add(0);
            posiciones[numero - 1] = salida.Position;
            Escribir(numero + " 0 obj\n" + cuerpo + "\nendobj\n");
        }

        Escribir("%PDF-1.4\n");
        const int primera = 6;
        var hijos = new StringBuilder();
        for (int p = 0; p < paginas.Count; p++) hijos.Append(primera + 2 * p).Append(" 0 R ");
        Objeto(1, "<< /Type /Catalog /Pages 2 0 R >>");
        Objeto(2, "<< /Type /Pages /Kids [" + hijos.ToString().Trim() + "] /Count " + paginas.Count + " >>");
        Objeto(3, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Objeto(4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        Objeto(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Oblique /Encoding /WinAnsiEncoding >>");
        for (int p = 0; p < paginas.Count; p++)
        {
            int pagina = primera + 2 * p;
            string contenido = paginas[p].ToString();
            Objeto(pagina, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + N(Ancho) + " " + N(Alto) + "] " +
                           "/Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents " + (pagina + 1) + " 0 R >>");
            Objeto(pagina + 1, "<< /Length " + contenido.Length + " >>\nstream\n" + contenido + "\nendstream");
        }

        long xref = salida.Position;
        Escribir("xref\n0 " + (posiciones.Count + 1) + "\n0000000000 65535 f \n");
        foreach (long pos in posiciones) Escribir(pos.ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n");
        Escribir("trailer\n<< /Size " + (posiciones.Count + 1) + " /Root 1 0 R /Info << /Title (" + Cadena(titulo) + ") /Producer (Amancay) >> >>\nstartxref\n" + xref + "\n%%EOF\n");
        return salida.ToArray();
    }
}
