using NUnit.Framework;

public class TextoLindoTests
{
    [Test]
    public void LaExplicacionTieneTituloYNombresEnNegrita()
    {
        string t = TextoLindo.Explicacion("Memoria\n• Acierto: encontró un par.\nLa app describe.");
        StringAssert.StartsWith("<b><color=" + TextoLindo.ColorTitulo + ">Memoria</color></b>", t);
        StringAssert.Contains("<b>Acierto:</b> encontró un par.", t);
        StringAssert.Contains("<i>La app describe.</i>", t);
        Assert.AreEqual("", TextoLindo.Explicacion(null));
    }

    [Test]
    public void TodasLasPaginasQuedanConFormato()
    {
        for (int i = 0; i < ExplicacionMetricas.Paginas; i++)
            StringAssert.StartsWith("<b><color=", TextoLindo.Explicacion(ExplicacionMetricas.Pagina(i)));
    }

    [Test]
    public void LaComparacionVaEnRenglones()
    {
        Assert.AreEqual("<b>Primera partida:</b> 4\n<b>última:</b> 6\n<b>Diferencia:</b> +2",
            TextoLindo.Renglones("Primera partida: 4  ·  última: 6  ·  Diferencia: +2"));
        Assert.AreEqual("Hacen falta al menos 2 partidas para comparar.",
            TextoLindo.Renglones("Hacen falta al menos 2 partidas para comparar."));
    }

    [Test]
    public void LasCifrasDelReporteDestacanElNumero()
    {
        var c = Reportes.Cifras(new ResumenReporte { Partidas = 3, Completadas = 1, TiempoSeg = 95, PorcentajeAciertos = 75 });
        Assert.AreEqual("<size=26><b>3</b></size>\npartidas (1 completada)", c[0]);
        Assert.AreEqual("<size=26><b>1 min 35 s</b></size>\nde juego", c[1]);
        Assert.AreEqual("<size=26><b>75 %</b></size>\nde aciertos", c[2]);
        StringAssert.Contains("sin aciertos", Reportes.Cifras(new ResumenReporte { Partidas = 1 })[2]);
    }

    [Test]
    public void ElDetalleDestacaCadaNombre()
    {
        string t = TextoLindo.Detalle("Memoria  ·  03/12\nNivel 1 (Fácil)  ·  Completada\nAciertos: 4  ·  Errores: 2\nPares: 4\n");
        StringAssert.StartsWith("<b><color=" + TextoLindo.ColorTitulo + ">Memoria  ·  03/12</color></b>", t);
        StringAssert.Contains("Nivel 1 (Fácil)  ·  Completada", t);
        StringAssert.Contains("<b>Aciertos:</b> 4  ·  <b>Errores:</b> 2", t);
        StringAssert.Contains("<b>Pares:</b> 4", t);
        Assert.IsFalse(t.EndsWith("\n"));
    }
}
