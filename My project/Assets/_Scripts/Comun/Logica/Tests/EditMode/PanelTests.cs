using System;
using NUnit.Framework;

public class PanelTests
{
    static readonly TimeZoneInfo Argentina = TimeZoneInfo.CreateCustomTimeZone("AR", TimeSpan.FromHours(-3), "AR", "AR");

    static Participacion Partida(Guid juego, params DatosDetalle[] detalle) => new Participacion
    {
        game_sessions = new DatosSesion
        {
            game_id = juego.ToString(), started_at = "2026-11-30T17:05:12+00:00", duration_sec = 65,
            completed = true, difficulty = "facil", level = 1
        },
        metrics = new[] { new DatosMetricas { correct_answers = 4, wrong_answers = 2 } },
        game_metrics_detail = detalle
    };

    static DatosDetalle Dato(string clave, double valor) => new DatosDetalle { metric_key = clave, metric_value = valor };

    [TestCase(0, "0 s")]
    [TestCase(59, "59 s")]
    [TestCase(60, "1 min 00 s")]
    [TestCase(125, "2 min 05 s")]
    public void Duraciones(int segundos, string esperado)
    {
        Assert.AreEqual(esperado, FormatoPanel.Duracion(segundos));
    }

    [Test]
    public void ElResumenUsaLaHoraLocal()
    {
        Assert.AreEqual("30/11/2026 14:05  ·  Memoria  ·  Fácil  ·  1 min 05 s",
            FormatoPanel.Resumen(Partida(IdsDeJuegos.Memoria), Argentina));
    }

    [Test]
    public void UnaPartidaAbandonadaSeMarca()
    {
        Participacion p = Partida(IdsDeJuegos.Memoria);
        p.game_sessions.completed = false;

        StringAssert.EndsWith("Incompleta", FormatoPanel.Resumen(p, Argentina));
    }

    [Test]
    public void DetalleDeMemoria()
    {
        string texto = FormatoPanel.Detalle(Partida(IdsDeJuegos.Memoria, Dato("intentos", 6)), Argentina);

        StringAssert.Contains("Aciertos: 4  ·  Errores: 2  ·  Pistas: 0", texto);
        StringAssert.Contains("Intentos: 6", texto);
    }

    [Test]
    public void LaLineaNoMuestraAciertosYUsaComaDecimal()
    {
        string texto = FormatoPanel.Detalle(Partida(IdsDeJuegos.Linea, Dato("precision_pct", 93.5)), Argentina);

        StringAssert.DoesNotContain("Aciertos", texto);
        StringAssert.Contains("Precisión del trazo: 93,5 %", texto);
    }

    [Test]
    public void LasConfusionesSeLeenYSeOrdenan()
    {
        string texto = FormatoPanel.Detalle(Partida(IdsDeJuegos.Emociones,
            Dato("confusion:feliz>triste", 1), Dato("confusion:triste>enojado", 2)), Argentina);

        StringAssert.Contains("Era triste y eligió enojado: 2 veces", texto);
        Assert.Less(texto.IndexOf("Era triste"), texto.IndexOf("Era feliz"));
    }

    [Test]
    public void UnaMetricaDesconocidaNoSeOculta()
    {
        StringAssert.Contains("nueva: 3", FormatoPanel.Detalle(Partida(IdsDeJuegos.Memoria, Dato("nueva", 3)), Argentina));
    }

    [Test]
    public void LaConsultaFiltraPorPerfilYPagina()
    {
        string ruta = ContratoPanel.RutaHistorial("p1", 5, 6);

        StringAssert.Contains("profile_id=eq.p1", ruta);
        StringAssert.Contains("offset=5&limit=6", ruta);
    }

    static Participacion Con(string fecha, int aciertos) => new Participacion
    {
        game_sessions = new DatosSesion { game_id = IdsDeJuegos.Memoria.ToString(), started_at = fecha },
        metrics = new[] { new DatosMetricas { correct_answers = aciertos } },
        game_metrics_detail = new DatosDetalle[0]
    };

    [Test]
    public void LaSerieVaDeLaMasViejaALaMasNueva()
    {
        var serie = Evolucion.Serie(new[] { Con("2026-11-30T10:00:00+00:00", 6), Con("2026-11-01T10:00:00+00:00", 4) }, "aciertos");

        Assert.AreEqual(4, serie[0].Valor);
        Assert.AreEqual(6, serie[1].Valor);
    }

    [Test]
    public void LasPartidasSinElDatoSeSaltean()
    {
        Assert.IsEmpty(Evolucion.Serie(new[] { Con("2026-11-30T10:00:00+00:00", 6) }, "intentos"));
    }

    [Test]
    public void LineaNoOfreceAciertos()
    {
        Assert.IsFalse(Evolucion.Metricas(IdsDeJuegos.Linea).Exists(m => m.Clave == "aciertos"));
        Assert.IsTrue(Evolucion.Metricas(IdsDeJuegos.Linea).Exists(m => m.Clave == "precision_pct"));
    }

    static System.Collections.Generic.List<Punto> Serie(params double[] valores)
    {
        var lista = new System.Collections.Generic.List<Punto>();
        foreach (double v in valores) lista.Add(new Punto { Valor = v });
        return lista;
    }

    [Test]
    public void ComparaLasPrimerasConLasUltimasSinSuperponer()
    {
        Assert.AreEqual("Promedio de las primeras 3: 2  ·  de las últimas 3: 6  ·  Diferencia: +4",
            Evolucion.Comparar(Serie(1, 2, 3, 100, 5, 6, 7), ""));
        Assert.AreEqual("Primera partida: 8 %  ·  última: 5 %  ·  Diferencia: -3 %",
            Evolucion.Comparar(Serie(8, 0, 5), " %"));
    }

    [Test]
    public void ConUnaSolaPartidaNoHayComparacion()
    {
        StringAssert.Contains("al menos 2", Evolucion.Comparar(Serie(4), ""));
    }

    [TestCase(5, 10, 0.5f)]
    [TestCase(0, 0, 0f)]
    [TestCase(12, 10, 1f)]
    public void AlturaDeLasBarras(double valor, double maximo, float esperada)
    {
        Assert.AreEqual(esperada, Evolucion.Altura(valor, maximo));
    }

    [Test]
    public void LaEvolucionPideSoloCompletadasConSusFiltros()
    {
        string ruta = ContratoPanel.RutaEvolucion("p1", IdsDeJuegos.Memoria, "facil",
            new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc), 60);

        StringAssert.Contains("game_sessions.completed=is.true", ruta);
        StringAssert.Contains("game_sessions.difficulty=eq.facil", ruta);
        StringAssert.Contains("started_at=gte.2026-11-01T00:00:00Z", ruta);
        StringAssert.DoesNotContain("difficulty=eq", ContratoPanel.RutaEvolucion("p1", IdsDeJuegos.Memoria, null, null, 60));
    }
}
