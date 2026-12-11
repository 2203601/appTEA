using System;
using NUnit.Framework;

public class CumpleanosTests
{
    [Test]
    public void EsElMismoDiaYMesDeCualquierAño()
    {
        Assert.IsTrue(Cumpleanos.EsHoy("2018-12-11", new DateTime(2026, 12, 11)));
        Assert.IsFalse(Cumpleanos.EsHoy("2018-12-11", new DateTime(2026, 12, 12)));
        Assert.IsFalse(Cumpleanos.EsHoy("2018-11-12", new DateTime(2026, 12, 11)));
    }

    [Test]
    public void El29DeFebreroSeFestejaEl1DeMarzoSiNoEsBisiesto()
    {
        Assert.IsTrue(Cumpleanos.EsHoy("2016-02-29", new DateTime(2027, 3, 1)));
        Assert.IsFalse(Cumpleanos.EsHoy("2016-02-29", new DateTime(2027, 2, 28)));
        Assert.IsTrue(Cumpleanos.EsHoy("2016-02-29", new DateTime(2028, 2, 29)));
        Assert.IsFalse(Cumpleanos.EsHoy("2016-02-29", new DateTime(2028, 3, 1)));
    }

    [Test]
    public void SinFechaNoHayCumple()
    {
        Assert.IsFalse(Cumpleanos.EsHoy(null, DateTime.Today));
        Assert.IsFalse(Cumpleanos.EsHoy("", DateTime.Today));
    }

    [Test]
    public void ElSaludoLlevaElNombre()
    {
        Assert.AreEqual("¡Feliz cumple, Melani!", Cumpleanos.Saludo(" Melani "));
        Assert.AreEqual("¡Feliz cumple!", Cumpleanos.Saludo(""));
    }
}
