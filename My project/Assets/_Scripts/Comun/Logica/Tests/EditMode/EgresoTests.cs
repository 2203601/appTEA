using System;
using System.Text;
using NUnit.Framework;

public class EgresoTests
{
    static Participacion Partida(Guid juego, string inicio, int segundos, int bien, int mal, bool completa = true) => new Participacion
    {
        game_sessions = new DatosSesion { game_id = juego.ToString(), started_at = inicio, duration_sec = segundos, completed = completa },
        metrics = new[] { new DatosMetricas { correct_answers = bien, wrong_answers = mal } },
        game_metrics_detail = new DatosDetalle[0]
    };

    static readonly Participacion[] Partidas =
    {
        Partida(IdsDeJuegos.Memoria, "2026-12-01T12:00:00+00:00", 60, 4, 2),
        Partida(IdsDeJuegos.Memoria, "2026-12-05T12:00:00+00:00", 30, 4, 0),
        Partida(IdsDeJuegos.Emociones, "2026-11-20T12:00:00+00:00", 40, 3, 1),
    };

    // El PDF guarda el texto en WinAnsi: un byte por carácter
    static string Leer(byte[] pdf)
    {
        var s = new StringBuilder(pdf.Length);
        foreach (byte b in pdf) s.Append((char)b);
        return s.ToString();
    }

    static void EsPdfValido(string pdf)
    {
        StringAssert.StartsWith("%PDF-1.4", pdf);
        StringAssert.EndsWith("%%EOF\n", pdf);
        int marca = pdf.LastIndexOf("startxref\n", StringComparison.Ordinal);
        int xref = int.Parse(pdf.Substring(marca + 10).Split('\n')[0]);
        Assert.AreEqual("xref", pdf.Substring(xref, 4));
        string[] filas = pdf.Substring(xref).Split('\n');
        int cantidad = int.Parse(filas[1].Split(' ')[1]);
        for (int i = 1; i < cantidad; i++)
            StringAssert.StartsWith(i + " 0 obj", pdf.Substring(int.Parse(filas[2 + i].Substring(0, 10))));
    }

    [Test]
    public void ElReporteTraeCifrasObservacionYCadaJuego()
    {
        string pdf = Leer(Egreso.PdfReporte("Melani Tula", new DateTime(2026, 11, 1), new DateTime(2026, 12, 10), Partidas,
            "Avanza (bien).", TimeZoneInfo.Utc));
        EsPdfValido(pdf);
        StringAssert.Contains("(Reporte de seguimiento) Tj", pdf);
        StringAssert.Contains("Melani Tula", pdf);
        StringAssert.Contains("(3) Tj", pdf);
        StringAssert.Contains("Avanza \\(bien\\).", pdf);
        StringAssert.Contains("(Memoria) Tj", pdf);
        StringAssert.Contains("(Emociones) Tj", pdf);
        StringAssert.Contains(" re f", pdf);   // dibuja recuadros y barras
    }

    [Test]
    public void ElEgresoTraeElPeriodoYLasTildes()
    {
        string pdf = Leer(Egreso.PdfEgreso("Martina Núñez", Partidas, new DateTime(2026, 12, 11), TimeZoneInfo.Utc));
        EsPdfValido(pdf);
        StringAssert.Contains("Martina Núñez", pdf);
        StringAssert.Contains("del 20/11/2026 al 05/12/2026", pdf);
        StringAssert.Contains("no interpreta", pdf);
        StringAssert.Contains("No hay partidas", Leer(Egreso.PdfEgreso("Ana", new Participacion[0], DateTime.Today, TimeZoneInfo.Utc)));
    }

    [Test]
    public void LaCopiaTraeCadaReporteYUnTextoLargoPasaDePagina()
    {
        var reportes = new DatosReporte[14];
        for (int i = 0; i < reportes.Length; i++)
            reportes[i] = new DatosReporte { date_from = "2026-11-01", date_to = "2026-11-30", total_sessions = i, shared = i % 2 == 0,
                                             observations = i == 0 ? null : "Observación número " + i };
        string pdf = Leer(Egreso.PdfCopia("Melani Tula", reportes, new DateTime(2026, 12, 11)));
        EsPdfValido(pdf);
        StringAssert.Contains("Reporte 14: Del 01/11/2026 al 30/11/2026", pdf);
        StringAssert.Contains("\\(sin observaci\u00f3n\\)", pdf);   // los paréntesis van escapados
        StringAssert.Contains("Página 1 de ", pdf);
        StringAssert.DoesNotContain("/Count 1 ", pdf);
        StringAssert.Contains("Todavía no generaste".Replace("í", "í"), Leer(Egreso.PdfCopia("Ana", new DatosReporte[0], DateTime.Today)));
    }

    [Test]
    public void LasLetrasEspecialesVanEnUnByteYSeEscapanLosParentesis()
    {
        Assert.AreEqual("ñá¿\u0095\\(", DocumentoPdf.Cadena("ñá¿•("));
        Assert.Greater(DocumentoPdf.Medir("Mmmm", 10), DocumentoPdf.Medir("iiii", 10));
    }

    [Test]
    public void LasRutasFiltranPorPacienteYProfesional()
    {
        StringAssert.Contains("profile_id=eq.p1", Egreso.RutaPartidas("p1"));
        string r = Egreso.RutaReportesDelProfesional("p1", "pro2");
        StringAssert.Contains("profile_id=eq.p1", r);
        StringAssert.Contains("generated_by=eq.pro2", r);
    }

    [Test]
    public void ElNombreDelArchivoNoTieneTildesNiEspacios()
    {
        Assert.AreEqual("egreso_martina_nunez_2026-12-11.pdf", Egreso.NombreArchivo("egreso", " Martina Núñez ", new DateTime(2026, 12, 11)));
        Assert.AreEqual("copia_perfil_2026-12-11.pdf", Egreso.NombreArchivo("copia", "", new DateTime(2026, 12, 11)));
    }
}
