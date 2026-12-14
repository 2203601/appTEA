using System;
using NUnit.Framework;

public class ReportesTests
{
    static readonly TimeZoneInfo Argentina = TimeZoneInfo.CreateCustomTimeZone("AR", TimeSpan.FromHours(-3), "AR", "AR");
    static readonly DateTime Hoy = new DateTime(2026, 12, 7);

    static Participacion Partida(Guid juego, int segundos, int bien, int mal, bool completa = true) => new Participacion
    {
        game_sessions = new DatosSesion
        {
            game_id = juego.ToString(), started_at = "2026-12-01T12:00:00+00:00", duration_sec = segundos,
            completed = completa
        },
        metrics = new[] { new DatosMetricas { correct_answers = bien, wrong_answers = mal } },
        game_metrics_detail = new DatosDetalle[0]
    };

    [TestCase("01/12/2026", "07/12/2026", null)]
    [TestCase("07/12/2026", "07/12/2026", null)]
    [TestCase("", "07/12/2026", "Elegí las dos fechas.")]
    [TestCase("31/02/2026", "07/12/2026", "Esa fecha no existe. Revisá el día y el mes.")]
    [TestCase("07/12/2026", "01/12/2026", "La fecha \"Desde\" tiene que ser anterior a \"Hasta\".")]
    [TestCase("08/12/2026", "09/12/2026", "La fecha \"Desde\" no puede ser posterior a hoy.")]
    public void ValidaElPeriodo(string desde, string hasta, string esperado)
    {
        Assert.AreEqual(esperado, Reportes.Validar(desde, hasta, Hoy));
    }

    [Test]
    public void ElResumenSumaPartidasYTiempoYPromediaAciertos()
    {
        ResumenReporte r = Reportes.Resumir(new[]
        {
            Partida(IdsDeJuegos.Memoria, 60, 4, 0),
            Partida(IdsDeJuegos.Completar, 30, 1, 1, false),
            Partida(IdsDeJuegos.Linea, 10, 0, 0),
        });
        Assert.AreEqual(3, r.Partidas);
        Assert.AreEqual(2, r.Completadas);
        Assert.AreEqual(100, r.TiempoSeg);
        Assert.AreEqual(75.0, r.PorcentajeAciertos);
    }

    [Test]
    public void SinRespuestasNoHayPorcentaje()
    {
        Assert.IsNull(Reportes.Resumir(new[] { Partida(IdsDeJuegos.Linea, 10, 0, 0) }).PorcentajeAciertos);
    }

    [Test]
    public void LosJuegosSalenEnOrdenYSinRepetir()
    {
        var juegos = Reportes.Juegos(new[]
        {
            Partida(IdsDeJuegos.Emociones, 1, 0, 0), Partida(IdsDeJuegos.Memoria, 1, 0, 0),
            Partida(IdsDeJuegos.Emociones, 1, 0, 0),
        });
        CollectionAssert.AreEqual(new[] { IdsDeJuegos.Memoria, IdsDeJuegos.Emociones }, juegos);
    }

    [Test]
    public void SoloEntranLosJuegosElegidos()
    {
        var partidas = new[] { Partida(IdsDeJuegos.Memoria, 1, 0, 0), Partida(IdsDeJuegos.Emociones, 1, 0, 0), Partida(IdsDeJuegos.Linea, 1, 0, 0) };
        var elegidas = Reportes.Filtrar(partidas, new System.Collections.Generic.HashSet<System.Guid> { IdsDeJuegos.Memoria, IdsDeJuegos.Linea });
        CollectionAssert.AreEqual(new[] { IdsDeJuegos.Memoria, IdsDeJuegos.Linea }, Reportes.Juegos(elegidas));
        Assert.AreEqual(3, Reportes.Filtrar(partidas, new System.Collections.Generic.HashSet<System.Guid>()).Length);   // reportes viejos: todos
        Assert.AreEqual(3, Reportes.Filtrar(partidas, null).Length);
    }

    [Test]
    public void HayQueElegirAlMenosUnJuego()
    {
        Assert.IsNotNull(Reportes.ValidarJuegos(new System.Collections.Generic.HashSet<System.Guid>()));
        Assert.IsNull(Reportes.ValidarJuegos(new System.Collections.Generic.HashSet<System.Guid> { IdsDeJuegos.Memoria }));
        Assert.AreEqual(6, Reportes.Elegibles.Count);
    }

    [Test]
    public void SeLeenLosJuegosDeUnReporteGuardado()
    {
        string id = System.Guid.NewGuid().ToString();
        StringAssert.Contains("report_id=eq." + id, ContratoReportes.RutaJuegosDe(id));
        var lista = new ListaDeJuegosDelReporte { items = new[] {
            new JuegoDelReporte { game_id = IdsDeJuegos.Memoria.ToString() }, new JuegoDelReporte { game_id = "x" },
            new JuegoDelReporte { game_id = IdsDeJuegos.Memoria.ToString() } } };
        CollectionAssert.AreEqual(new[] { IdsDeJuegos.Memoria }, ContratoReportes.LeerJuegos(lista));
        Assert.AreEqual(0, ContratoReportes.LeerJuegos(null).Count);
    }

    [Test]
    public void ElTextoDelJuegoPromediaSoloLasCompletadas()
    {
        string texto = Reportes.TextoJuego(new[]
        {
            Partida(IdsDeJuegos.Memoria, 60, 4, 2), Partida(IdsDeJuegos.Memoria, 30, 2, 0),
            Partida(IdsDeJuegos.Memoria, 5, 0, 9, false),
        }, IdsDeJuegos.Memoria);
        Assert.AreEqual("3 partidas (2 completadas)  ·  Tiempo: 1 min 35 s\n" +
                        "Promedio por partida: Aciertos 3  ·  Errores 1  ·  Pistas 0", texto);
    }

    [Test]
    public void ElPeriodoSePideConLosDiasEnterosDeAcá()
    {
        string ruta = ContratoReportes.RutaPartidas("abc", new DateTime(2026, 12, 1), new DateTime(2026, 12, 7), Argentina);
        StringAssert.Contains("&profile_id=eq.abc", ruta);
        StringAssert.Contains("started_at=gte.2026-12-01T03:00:00Z", ruta);
        StringAssert.Contains("started_at=lt.2026-12-08T03:00:00Z", ruta);
    }

    [Test]
    public void ElCuerpoDelReporte()
    {
        var resumen = new ResumenReporte { Partidas = 3, TiempoSeg = 100, PorcentajeAciertos = 62.5 };
        Assert.AreEqual("{\"profile_id\":\"p\",\"generated_by\":\"q\",\"report_type\":\"periodo\"," +
            "\"date_from\":\"2026-12-01\",\"date_to\":\"2026-12-07\",\"total_sessions\":3,\"total_time_sec\":100," +
            "\"avg_correct_pct\":62.5,\"observations\":\"Más atento\"}",
            ContratoReportes.CuerpoCrear("p", "q", new DateTime(2026, 12, 1), Hoy, resumen, "  Más atento "));
        StringAssert.EndsWith("\"avg_correct_pct\":null,\"observations\":null}",
            ContratoReportes.CuerpoCrear("p", "q", Hoy, Hoy, new ResumenReporte(), " "));
    }

    [Test]
    public void UnaFilaDeLaLista()
    {
        var reporte = new DatosReporte { date_from = "2026-12-01", date_to = "2026-12-07", total_sessions = 1, observations = "" };
        Assert.AreEqual("Del 01/12/2026 al 07/12/2026  ·  1 partida", Reportes.TextoFila(reporte, true));
    }

    [Test]
    public void SoloElProfesionalVeLaMarcaDeCompartido()
    {
        var reporte = new DatosReporte { date_from = "2026-12-01", date_to = "2026-12-07", total_sessions = 2, shared = true };
        StringAssert.EndsWith("compartido", Reportes.TextoFila(reporte, true));
        StringAssert.EndsWith("2 partidas", Reportes.TextoFila(reporte, false));
        Assert.AreEqual("{\"shared\":true}", ContratoReportes.CuerpoCompartir(true));
        Assert.AreEqual("{\"shared\":false}", ContratoReportes.CuerpoCompartir(false));
    }

    [Test]
    public void CadaJuegoImplementadoTieneSuExplicacion()
    {
        foreach (var juego in new[] { IdsDeJuegos.Memoria, IdsDeJuegos.Encajar, IdsDeJuegos.Completar,
                                      IdsDeJuegos.Linea, IdsDeJuegos.Emociones, IdsDeJuegos.Objetos })
            StringAssert.StartsWith(FormatoPanel.NombreJuego(juego.ToString()), ExplicacionMetricas.De(juego));
    }

    [Test]
    public void LasPaginasDeAyudaEmpiezanPorLoGeneral()
    {
        Assert.AreEqual(7, ExplicacionMetricas.Paginas);
        Assert.AreEqual(ExplicacionMetricas.General, ExplicacionMetricas.Pagina(0));
        Assert.AreEqual(ExplicacionMetricas.De(IdsDeJuegos.Linea),
            ExplicacionMetricas.Pagina(ExplicacionMetricas.PaginaDe(IdsDeJuegos.Linea)));
    }
}
