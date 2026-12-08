using NUnit.Framework;

public class AparienciaTests
{
    [Test]
    public void SinNadaGuardadoSeUsaElOriginal()
    {
        Assert.AreEqual(0, Apariencia.IndiceFondo(null));
        Assert.AreEqual(0, Apariencia.IndiceIntensidad(""));
        Assert.AreEqual(0, Apariencia.IndiceFondo("color_que_no_existe"));
    }

    [Test]
    public void CadaOpcionSeEncuentraPorSuId()
    {
        Assert.AreEqual("Verde", Apariencia.Fondos[Apariencia.IndiceFondo("verde")].Nombre);
        Assert.AreEqual("Alto contraste", Apariencia.Intensidades[Apariencia.IndiceIntensidad("contraste")].Nombre);
    }

    [Test]
    public void ElDinoCuentaLoQueSeEligio()
    {
        Assert.AreEqual("¡Mirá! Ahora el fondo es rosa.", Apariencia.FraseFondo(Apariencia.IndiceFondo("rosa")));
        Assert.AreEqual("Así es el fondo de siempre.", Apariencia.FraseFondo(0));
        Assert.AreEqual("Colores más tranquilos.", Apariencia.FraseIntensidad(Apariencia.IndiceIntensidad("suave")));
    }

    [Test]
    public void LasFlechasDanLaVuelta()
    {
        Assert.AreEqual(0, Apariencia.Mover(5, 1, 6));
        Assert.AreEqual(5, Apariencia.Mover(0, -1, 6));
        Assert.AreEqual(3, Apariencia.Mover(2, 1, 6));
    }

    [Test]
    public void GuardaFondoEIntensidadDelPerfil()
    {
        string cuerpo = ContratoPerfiles.CuerpoColores("abc", "rosa", "suave");
        StringAssert.Contains("\"profile_id\":\"abc\"", cuerpo);
        StringAssert.Contains("\"color_palette\":\"rosa\"", cuerpo);
        StringAssert.Contains("\"intensity\":\"suave\"", cuerpo);
    }
}
